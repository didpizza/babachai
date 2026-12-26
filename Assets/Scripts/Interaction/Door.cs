using System.Collections;
using UnityEngine;

/// <summary>
/// Дверь на петлях: плавно открывается/закрывается вокруг своего pivot.
/// ВАЖНО: pivot объекта должен стоять НА петле (у края двери), а не в центре.
/// Поддерживает замок с ключом из Inventory. Издаёт шум — враг может услышать.
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Header("Петля")]
    [Tooltip("Угол открытия вокруг оси Y (градусы).")]
    [SerializeField] float openAngle = 100f;
    [SerializeField] float animationDuration = 0.8f;
    [SerializeField] AnimationCurve animationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Замок")]
    [SerializeField] bool startsLocked = false;
    [Tooltip("ID ключа из Inventory. Пусто = замок без ключа (просто 'заперто').")]
    [SerializeField] string requiredKeyId = "";
    bool _isLocked;
    bool _isOpen;
    bool _isAnimating;

    [Header("Звук и шум")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip openClip;
    [SerializeField] AudioClip closeClip;
    [SerializeField] AudioClip lockedClip;
    [SerializeField] AudioClip unlockClip;
    [Tooltip("Как далеко слышно открытие двери врагом.")]
    [SerializeField] float noiseRadius = 8f;

    Quaternion _closedRotation;

    /// <summary>Открыта ли дверь сейчас (нужно врагу без NavMesh).</summary>
    public bool IsOpen => _isOpen;
    /// <summary>Заперта ли дверь.</summary>
    public bool IsLocked => _isLocked;
    /// <summary>Идёт ли анимация открытия/закрытия.</summary>
    public bool IsAnimating => _isAnimating;

    void Awake()
    {
        _closedRotation = transform.localRotation;
        _isLocked = startsLocked;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public string GetPrompt(GameObject actor)
    {
        if (_isAnimating) return null; // во время анимации не мешаем

        if (_isLocked)
        {
            if (string.IsNullOrEmpty(requiredKeyId)) return "Заперто";
            Inventory inv = actor.GetComponent<Inventory>();
            bool hasKey = inv != null && inv.Has(requiredKeyId);
            return hasKey ? "Отпереть" : "Заперто (нужен ключ)";
        }

        return _isOpen ? "Закрыть" : "Открыть";
    }

    public void Interact(GameObject actor)
    {
        if (_isAnimating) return;

        if (_isLocked)
        {
            Inventory inv = actor.GetComponent<Inventory>();
            bool hasKey = inv != null && !string.IsNullOrEmpty(requiredKeyId) && inv.Has(requiredKeyId);

            if (hasKey)
            {
                _isLocked = false;
                PlaySound(unlockClip);
                // Замок щёлкает — тихий, но реальный звук
                NoiseSystem.MakeNoise(transform.position, noiseRadius * 0.6f, NoiseType.Object);
            }
            else
            {
                PlaySound(lockedClip);
                NoiseSystem.MakeNoise(transform.position, 4f, NoiseType.Object);
            }
            return;
        }

        StartCoroutine(AnimateToggle());
    }

    IEnumerator AnimateToggle()
    {
        _isAnimating = true;

        bool opening = !_isOpen;
        PlaySound(opening ? openClip : closeClip);
        NoiseSystem.MakeNoise(transform.position, noiseRadius, NoiseType.Door);

        Quaternion from = transform.localRotation;
        Quaternion to = opening
            ? _closedRotation * Quaternion.Euler(0f, openAngle, 0f)
            : _closedRotation;

        float t = 0f;
        while (t < animationDuration)
        {
            t += Time.deltaTime;
            float k = animationCurve.Evaluate(Mathf.Clamp01(t / animationDuration));
            transform.localRotation = Quaternion.Slerp(from, to, k);
            yield return null;
        }

        transform.localRotation = to;
        _isOpen = opening;
        _isAnimating = false;
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }
}
