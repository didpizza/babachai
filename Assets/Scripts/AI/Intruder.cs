using System;
using UnityEngine;

/// <summary>
/// Враг-вторжнец: конечный автомат Patrol → Investigate → Chase → Search.
/// Видит игрока (конус зрения + рейкаст), слышит события NoiseSystem,
/// при поимке зовёт GameManager.CatchPlayer(). Умеет "проверять" укрытия:
/// если игрок спрятан, а враг пришёл искать именно сюда — его находят.
///
/// ВАЖНО: этот вариант работает БЕЗ NavMesh (навигация — собственным
/// обходом препятствий лучами). Не требует запекания NavMesh в редакторе.
/// </summary>
public class Intruder : MonoBehaviour
{
    public enum State { Patrol, Investigate, Chase, Search }

    [Header("Ссылки")]
    [Tooltip("Корень игрока (тот объект, что имеет PlayerHiding).")]
    [SerializeField] Transform player;
    [Tooltip("Пустышка на уровне головы врага — отсюда стартует луч зрения.")]
    [SerializeField] Transform eyes;

    [Header("Активность")]
    [Tooltip("Выключить, если враг должен появиться позже по триггеру события.")]
    [SerializeField] bool startsActive = true;

    [Header("Зрение")]
    [SerializeField] float viewDistance = 14f;
    [Range(30f, 180f)] [SerializeField] float fieldOfView = 110f;
    [Tooltip("Слои, которые блокируют взгляд (стены, двери, ИГРОК). НЕ должен содержать слой самого врага.")]
    [SerializeField] LayerMask sightMask = ~0;
    [Tooltip("Сколько растёт 'замеченность' в секунду при полной видимости.")]
    [SerializeField] float awarenessGainPerSecond = 1.1f;
    [SerializeField] float awarenessDecayPerSecond = 0.45f;
    [Tooltip("Пока замеченность выше этого значения — враг преследует.")]
    [SerializeField] float chaseLoseAwareness = 0.35f;
    [Tooltip("Как быстро теряется замеченность во время погони.")]
    [SerializeField] float chaseLoseRate = 0.6f;

    [Header("Слух")]
    [Tooltip("Множитель радиуса слышимости шумов.")]
    [SerializeField] float hearingMultiplier = 1f;

    [Header("Скорости (ходьба игрока ≈ 2.6, бег ≈ 4.8)")]
    [SerializeField] float patrolSpeed = 1.5f;
    [SerializeField] float investigateSpeed = 2.4f;
    [Tooltip("Погоня: быстрее ходьбы, чуть быстрее бега — спрятаться надёжнее, чем убежать.")]
    [SerializeField] float chaseSpeed = 5.4f;

    [Header("Патруль")]
    [Tooltip("Точки маршрута. Располагай так, чтобы между соседними была видимая дорожка (двери враг откроет сам).")]
    [SerializeField] Transform[] waypoints;
    [SerializeField] float waypointTolerance = 0.5f;
    [SerializeField] Vector2 waitAtWaypoint = new Vector2(1f, 3f);

    [Header("Поиск шума")]
    [Tooltip("Сколько секунд осматривается на месте, дойдя до шума.")]
    [SerializeField] float scanDuration = 4f;
    [SerializeField] float scanRotationSpeed = 80f;

    [Header("Укрытия")]
    [Tooltip("Проверять ли укрытия: да = если игрока 'вели', он найден.")]
    [SerializeField] bool checksHidingSpots = true;
    [Tooltip("Радиус, в котором спрятавшийся игрок считается найденным.")]
    [SerializeField] float hideSpotCatchRadius = 2f;

    [Header("Поимка")]
    [SerializeField] float catchDistance = 1.5f;

    [Header("Звук")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip[] chaseClips;

    // --- внутреннее состояние ---
    PlayerHiding _hiding;
    State _state = State.Patrol;
    float _awareness;
    int _waypointIndex;
    float _waitTimer;
    float _scanTimer;
    bool _scanning;
    bool _active;
    bool _hasDestination;
    Vector3 _setDestination;
    Vector3 _lastKnown;
    bool _hasLastKnown;

    // --- движение (без NavMesh) ---
    float _speed;
    float _stuckTimer;
    float _escapeTimer;
    float _escapeSide = 1f;

    /// <summary>Что считается твёрдым для обхода: стены, двери, мебель (слой Default).</summary>
    static readonly int BlockMask = 1 << 0;

    public State CurrentState => _state;
    public float Awareness01 => _awareness;
    public bool IsActive => _active;
    public Vector3 EyesPosition => eyes != null ? eyes.position : transform.position;

    /// <summary>Смена состояния — подписывайтесь для музыки/UI.</summary>
    public event Action<State> StateChanged;

    void Awake()
    {
        if (eyes == null) eyes = transform;
        _speed = patrolSpeed;
    }

    void Start()
    {
        if (player != null)
            _hiding = player.GetComponent<PlayerHiding>();

        _active = startsActive;

        if (_active && waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            SetDestinationIfNeeded(waypoints[0].position);
    }

    void OnEnable()
    {
        NoiseSystem.OnNoise += HandleNoise;
    }

    void OnDisable()
    {
        NoiseSystem.OnNoise -= HandleNoise;
    }

    void Update()
    {
        if (!_active) return;
        if (Time.timeScale <= 0f) return; // пауза

        // Замеченность растёт/тает в спокойных состояниях
        if (_state != State.Chase)
            UpdateAwareness();

        switch (_state)
        {
            case State.Patrol: TickPatrol(); break;
            case State.Investigate: TickSearchPoint(scanDuration); break;
            case State.Search: TickSearchPoint(scanDuration * 1.5f); break;
            case State.Chase: TickChase(); break;
        }

        TryCatch();
    }

    // ================================================================ зрение

    bool CanSeePlayer()
    {
        if (!_active || player == null) return false;
        if (_hiding != null && _hiding.IsHidden) return false; // в укрытии не видно

        Vector3 target = player.position + Vector3.up * 1.25f;
        Vector3 delta = target - eyes.position;
        float dist = delta.magnitude;
        if (dist > viewDistance || dist < 0.01f) return false;
        if (Vector3.Angle(eyes.forward, delta) > fieldOfView * 0.5f) return false;

        if (Physics.Raycast(eyes.position, delta.normalized, out RaycastHit hit, dist, sightMask))
            return hit.collider.transform == player || hit.collider.transform.IsChildOf(player);

        return false;
    }

    void UpdateAwareness()
    {
        if (CanSeePlayer())
        {
            float dist = Vector3.Distance(eyes.position, player.position);
            float distFactor = Mathf.Lerp(1.25f, 0.55f, Mathf.Clamp01(dist / viewDistance));
            _awareness += awarenessGainPerSecond * distFactor * Time.deltaTime;

            _lastKnown = player.position;
            _hasLastKnown = true;

            if (_awareness >= 1f)
            {
                _awareness = 1f;
                SetState(State.Chase);
            }
        }
        else
        {
            _awareness = Mathf.Max(0f, _awareness - awarenessDecayPerSecond * Time.deltaTime);
        }
    }

    // ================================================================ слух

    void HandleNoise(NoiseEvent noise)
    {
        if (!_active) return;

        float heardRadius = noise.Radius * hearingMultiplier;
        if ((noise.Position - transform.position).sqrMagnitude > heardRadius * heardRadius)
            return; // слишком далеко

        switch (_state)
        {
            case State.Patrol:
                _lastKnown = noise.Position;
                _hasLastKnown = true;
                SetState(State.Investigate);
                break;

            case State.Investigate:
            case State.Search:
                // Новый, близкий шум перебивает текущий поиск
                if ((noise.Position - _lastKnown).sqrMagnitude > 1f || _scanning)
                {
                    _lastKnown = noise.Position;
                    _hasLastKnown = true;
                    EndScan();
                    _hasDestination = false;
                }
                break;

            case State.Chase:
                if (!CanSeePlayer())
                {
                    // Потеряли из виду — шум подсказывает, куда бежать
                    _lastKnown = noise.Position;
                    _hasLastKnown = true;
                    _hasDestination = false;
                }
                break;
        }
    }

    // ================================================================ состояния

    void SetState(State next)
    {
        if (_state == next) return;
        _state = next;

        EndScan();
        _hasDestination = false;

        switch (_state)
        {
            case State.Patrol:
                _speed = patrolSpeed;
                _waitTimer = 0f;
                break;
            case State.Investigate:
            case State.Search:
                _speed = investigateSpeed;
                break;
            case State.Chase:
                _speed = chaseSpeed;
                PlayChaseSound();
                break;
        }

        StateChanged?.Invoke(_state);
    }

    void TickPatrol()
    {
        if (waypoints == null || waypoints.Length == 0) return; // стоим и слушаем
        if (waypoints[_waypointIndex] == null) return;

        if (!_hasDestination)
            SetDestinationIfNeeded(waypoints[_waypointIndex].position);

        if (DistanceXZ(transform.position, _setDestination) <= 0.35f + waypointTolerance)
        {
            if (_waitTimer <= 0f)
                _waitTimer = UnityEngine.Random.Range(waitAtWaypoint.x, waitAtWaypoint.y);

            _waitTimer -= Time.deltaTime;
            if (_waitTimer <= 0f)
            {
                _waypointIndex = (_waypointIndex + 1) % waypoints.Length;
                _hasDestination = false;
            }
        }
        else
        {
            MoveTowards(_setDestination, Time.deltaTime);
        }
    }

    void TickSearchPoint(float duration)
    {
        if (!_hasLastKnown)
        {
            SetState(State.Patrol);
            return;
        }

        if (!_scanning)
        {
            if (!_hasDestination)
                SetDestinationIfNeeded(_lastKnown);

            if (DistanceXZ(transform.position, _setDestination) <= 0.7f)
            {
                _scanning = true;
                _scanTimer = duration;
            }
            else
            {
                MoveTowards(_setDestination, Time.deltaTime);
            }
        }
        else
        {
            // Осматриваемся на месте
            transform.Rotate(0f, scanRotationSpeed * Time.deltaTime, 0f, Space.World);
            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                EndScan();
                SetState(State.Patrol);
            }
        }
    }

    void TickChase()
    {
        _speed = chaseSpeed;

        if (CanSeePlayer())
        {
            _awareness = 1f;
            _lastKnown = player.position;
            _hasLastKnown = true;
            SetDestinationIfNeeded(player.position);
        }
        else
        {
            _awareness -= chaseLoseRate * Time.deltaTime;

            if (_hasLastKnown)
                SetDestinationIfNeeded(_lastKnown);

            if (_awareness <= chaseLoseAwareness)
                SetState(State.Search);
        }

        if (_hasDestination)
            MoveTowards(_setDestination, Time.deltaTime);
    }

    void EndScan()
    {
        _scanning = false;
    }

    void SetDestinationIfNeeded(Vector3 pos)
    {
        if (_hasDestination && (pos - _setDestination).sqrMagnitude <= 0.09f) return;
        _setDestination = pos;
        _hasDestination = true;
    }

    // ================================================================ движение

    static float DistanceXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>
    /// Идёт к точке, обходя стены/мебель лучами, открывая закрытые двери.
    /// Двигает только X/Z — высота (y) не меняется.
    /// </summary>
    void MoveTowards(Vector3 dest, float dt)
    {
        Vector3 to = dest - transform.position;
        to.y = 0f;
        float dist = to.magnitude;
        if (dist < 0.01f || _speed <= 0f) return;

        Vector3 dir = to / dist;

        // Дверь впереди: открыть (если не заперта), затем идём прямо —
        // пока полотно не развернётся, CheckSphere не даст в него влезть.
        Door door = FindDoorAhead(dir);
        if (door != null && !door.IsOpen)
        {
            if (door.IsLocked)
            {
                dir = Steer(dir); // заперта — обходим как стену
            }
            else
            {
                door.Interact(gameObject); // анимация открытия; повторные вызовы Door гасит сам
                _stuckTimer = 0f;           // ожидание двери — не «застрял»
                _escapeTimer = 0f;
            }
        }
        else if (_escapeTimer > 0f)
        {
            // короткий объезд, если упёрлись
            dir = Quaternion.Euler(0f, _escapeSide * 80f, 0f) * dir;
            _escapeTimer -= dt;
        }
        else
        {
            dir = Steer(dir);
        }

        Vector3 step = dir * (_speed * dt);
        if (step.magnitude > dist) step = dir * dist;

        Vector3 oldPos = transform.position;
        Vector3 next = oldPos + step;

        // Не влезать в твёрдые предметы (слой Default): стены, двери, мебель
        if (!Physics.CheckSphere(next, 0.3f, BlockMask, QueryTriggerInteraction.Ignore))
            transform.position = next;

        // Плавный поворот в сторону движения
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-12f * dt));
        }

        // Анти-застревание: долго стоим на месте — пробуем объезд сбоку
        bool wantMove = (dest - transform.position).sqrMagnitude > 0.5f;
        float moved = DistanceXZ(oldPos, transform.position);
        if (wantMove && moved < 0.004f)
        {
            _stuckTimer += dt;
            if (_stuckTimer > 0.6f)
            {
                _stuckTimer = 0f;
                _escapeTimer = 0.8f;
                _escapeSide = -_escapeSide;
            }
        }
        else if (moved > 0.01f)
        {
            _stuckTimer = 0f;
        }
    }

    /// <summary>Первый свободный обходной вектор среди кандидатов.</summary>
    Vector3 Steer(Vector3 dir)
    {
        float lookAhead = Mathf.Clamp(_speed * 0.35f, 0.6f, 2.0f);

        if (!Blocked(dir, lookAhead)) return dir;

        float[] angles = { 30f, -30f, 60f, -60f, 90f, -90f, 130f, -130f };
        foreach (float a in angles)
        {
            Vector3 cand = Quaternion.Euler(0f, a, 0f) * dir;
            if (!Blocked(cand, lookAhead * 0.8f)) return cand;
        }

        return -dir; // совсем упёрлись — отходим
    }

    bool Blocked(Vector3 dir, float dist)
    {
        return Physics.SphereCast(transform.position, 0.28f, dir, out _, dist, BlockMask, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Закрытая дверь прямо перед врагом (полотно — дочерний объект Door).</summary>
    Door FindDoorAhead(Vector3 dir)
    {
        if (!Physics.Raycast(transform.position, dir, out RaycastHit hit, 1.0f, BlockMask, QueryTriggerInteraction.Ignore))
            return null;
        return hit.collider.GetComponentInParent<Door>();
    }

    // ================================================================ поимка

    void TryCatch()
    {
        if (player == null || GameManager.Instance == null) return;

        bool hidden = _hiding != null && _hiding.IsHidden;
        float sqrDist = DistanceXZ(transform.position, player.position);

        if (hidden)
        {
            if (!checksHidingSpots) return;
            if (_state != State.Chase && _state != State.Investigate && _state != State.Search) return;
            if (sqrDist > hideSpotCatchRadius) return;

            // В Investigate/Search находят только ДОЙДЯ до точки и осмотревшись
            if ((_state == State.Investigate || _state == State.Search) && !_scanning) return;

            GameManager.Instance.CatchPlayer();
        }
        else
        {
            if (_state == State.Chase && sqrDist <= catchDistance)
                GameManager.Instance.CatchPlayer();
        }
    }

    // ================================================================ сервис

    /// <summary>Остановить врага навсегда (поимка игрока).</summary>
    public void Halt()
    {
        _active = false;
        _speed = 0f;
        EndScan();
    }

    /// <summary>Запустить врага по событию (триггер, скрипт-сцена).</summary>
    public void Activate()
    {
        if (_active) return;
        _active = true;
        SetState(State.Patrol);
    }

    void PlayChaseSound()
    {
        if (chaseClips == null || chaseClips.Length == 0 || audioSource == null) return;
        AudioClip clip = chaseClips[UnityEngine.Random.Range(0, chaseClips.Length)];
        if (clip != null) audioSource.PlayOneShot(clip);
    }
}
