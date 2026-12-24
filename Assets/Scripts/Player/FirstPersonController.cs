using UnityEngine;

/// <summary>
/// Контроллер игрока от первого лица: ходьба, бег с выносливостью, приседание,
/// прыжок, покачивание камеры (head bob), шаги со звуком и шумом для врага.
/// Работает в паре с PlayerLook (повороты) и требует CharacterController.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Скорости")]
    [Tooltip("Спокойная ходьба — основной темп хоррора.")]
    [SerializeField] float walkSpeed = 2.6f;
    [SerializeField] float runSpeed = 4.8f;
    [SerializeField] float crouchSpeed = 1.3f;

    [Header("Прыжок и гравитация")]
    [SerializeField] float jumpHeight = 1f;
    [SerializeField] float gravity = -18f;

    [Header("Выносливость")]
    [SerializeField] float maxStamina = 100f;
    [SerializeField] float staminaDrainWhileRunning = 16f;
    [SerializeField] float staminaRegen = 12f;
    [Tooltip("Пауза перед восстановлением после бега.")]
    [SerializeField] float staminaRegenDelay = 1.2f;

    [Header("Камера: покачивание и присед")]
    [Tooltip("Пустышка между игроком и камерой (голова).")]
    [SerializeField] Transform cameraPivot;
    [SerializeField] float bobFrequency = 7.5f;
    [SerializeField] float bobAmount = 0.04f;
    [Tooltip("Высота головы при приседе (локальная Y cameraPivot), ≈1.0 при росте капсулы 1.0.")]
    [SerializeField] float crouchPivotHeight = 1.0f;
    [SerializeField] float heightLerpSpeed = 10f;

    [Header("Шаги: звук и шум")]
    [SerializeField] AudioSource footstepSource;
    [SerializeField] AudioClip[] footstepClips;
    [Tooltip("Дистанция (м) между шагами при ходьбе.")]
    [SerializeField] float strideLength = 2f;
    [Tooltip("Как далеко слышны обычные шаги.")]
    [SerializeField] float walkNoiseRadius = 5f;
    [Tooltip("Как далеко слышен бег.")]
    [SerializeField] float runNoiseRadius = 12f;
    [SerializeField] float footstepVolume = 0.7f;

    CharacterController _cc;
    Vector3 _velocity;            // вертикальная скорость (прыжок/гравитация)
    float _stamina;
    float _lastRunTime;
    float _stepDistance;
    float _bobTimer;
    float _standingPivotHeight;
    float _pivotY;                 // сглаженная высота головы (без покачивания)
    float _pivotX, _pivotZ;        // исходное смещение головы по X/Z
    bool _wasGrounded = true;

    public bool IsRunning { get; private set; }
    public bool IsCrouching { get; private set; }
    public float Stamina01 => maxStamina > 0f ? _stamina / maxStamina : 1f;

    /// <summary>Временно блокирует управление (прятки, скример, катсцены).</summary>
    public bool ControlsEnabled { get; set; } = true;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (footstepSource == null) footstepSource = GetComponent<AudioSource>();
    }

    void Start()
    {
        _stamina = maxStamina;
        if (cameraPivot != null)
        {
            _standingPivotHeight = cameraPivot.localPosition.y;
            _pivotY = _standingPivotHeight;
            _pivotX = cameraPivot.localPosition.x;
            _pivotZ = cameraPivot.localPosition.z;
        }
    }

    void Update()
    {
        if (!ControlsEnabled) return;
        if (Time.timeScale <= 0f) return; // пауза

        HandleCrouch();
        HandleStamina();
        HandleMovement();
        HandleLanding();
        HandleHeadBobAndFootsteps();
    }

    // ------------------------------------------------------------------ присед

    void HandleCrouch()
    {
        bool wantCrouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        IsCrouching = wantCrouch;

        float targetHeight = IsCrouching ? 1.0f : 1.8f;
        if (!Mathf.Approximately(_cc.height, targetHeight))
        {
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * heightLerpSpeed);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f); // держим низ капсулы на месте
        }
    }

    // ------------------------------------------------------------- выносливость

    void HandleStamina()
    {
        if (IsRunning)
        {
            _stamina = Mathf.Max(0f, _stamina - staminaDrainWhileRunning * Time.deltaTime);
            _lastRunTime = Time.time;
        }
        else if (Time.time - _lastRunTime >= staminaRegenDelay)
        {
            _stamina = Mathf.Min(maxStamina, _stamina + staminaRegen * Time.deltaTime);
        }
    }

    // ------------------------------------------------------------------ движение

    void HandleMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 input = transform.right * h + transform.forward * v;
        if (input.sqrMagnitude > 1f) input.Normalize();

        bool wantsRun = Input.GetKey(KeyCode.LeftShift) && v > 0.1f && !IsCrouching && _stamina > 1f;
        IsRunning = wantsRun && input.sqrMagnitude > 0.01f;

        float speed = IsCrouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed);
        Vector3 displacement = input * speed * Time.deltaTime;

        // Гравитация и прыжок
        if (_cc.isGrounded && _velocity.y < 0f)
            _velocity.y = -2f; // прижимаем к земле, чтобы не "плавать"

        if (_cc.isGrounded && Input.GetButtonDown("Jump") && !IsCrouching && ControlsEnabled)
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _velocity.y += gravity * Time.deltaTime;

        _cc.Move(displacement + _velocity * Time.deltaTime);

        // Накопленная дистанция для шагов
        _stepDistance += input.magnitude * speed * Time.deltaTime;
    }

    void HandleLanding()
    {
        bool grounded = _cc.isGrounded;
        if (grounded && !_wasGrounded)
        {
            // Приземление — слышный удар
            PlayFootstep(1f);
            NoiseSystem.MakeNoise(transform.position, IsCrouching ? 0f : runNoiseRadius * 0.7f, NoiseType.Run);
        }
        _wasGrounded = grounded;
    }

    // ------------------------------------------------------- покачивание и шаги

    void HandleHeadBobAndFootsteps()
    {
        float planarSpeed = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z).magnitude;
        bool moving = _cc.isGrounded && planarSpeed > 0.3f;

        // Высота головы: стоя/присед + синусоида покачивания (компенсируются отдельно,
        // поэтому нет "дрейфа" высоты от сложения)
        float targetY = IsCrouching ? crouchPivotHeight : _standingPivotHeight;
        _pivotY = Mathf.Lerp(_pivotY, targetY, Time.deltaTime * heightLerpSpeed);

        float bobOffset = 0f;
        if (moving && cameraPivot != null)
        {
            _bobTimer += Time.deltaTime * bobFrequency * Mathf.Clamp(planarSpeed / walkSpeed, 0.6f, 1.8f);
            bobOffset = Mathf.Sin(_bobTimer) * bobAmount;
        }

        if (cameraPivot != null)
            cameraPivot.localPosition = new Vector3(_pivotX, _pivotY + bobOffset, _pivotZ);

        // Шаги по накопленной дистанции
        if (moving)
        {
            float stride = strideLength * (IsRunning ? 1.3f : 1f) * (IsCrouching ? 0.8f : 1f);
            if (_stepDistance >= stride)
            {
                _stepDistance = 0f;
                PlayFootstep(IsRunning ? 1f : 0.75f);
                NoiseSystem.MakeNoise(
                    transform.position,
                    IsRunning ? runNoiseRadius : (IsCrouching ? 0f : walkNoiseRadius),
                    IsRunning ? NoiseType.Run : NoiseType.Footstep);
            }
        }
        else
        {
            _stepDistance = strideLength * 0.6f; // следующий шаг после старта — почти сразу
        }
    }

    void PlayFootstep(float volumeScale)
    {
        if (footstepClips == null || footstepClips.Length == 0 || footstepSource == null) return;
        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip != null)
            footstepSource.PlayOneShot(clip, footstepVolume * volumeScale);
    }
}
