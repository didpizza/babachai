using UnityEngine;

/// <summary>
/// Атмосфера квартиры: редкие случайные звуки (скрип, стук в соседней комнате)
/// и сердцебиение, которое включается во время погони.
/// </summary>
public class AmbientSoundPlayer : MonoBehaviour
{
    [Header("Случайные звуки")]
    [SerializeField] AudioSource ambientSource;
    [Tooltip("Одиночные атмосферные звуки (скрипы, стуки).")]
    [SerializeField] AudioClip[] ambientClips;
    [Tooltip("Диапазон пауз между звуками (сек).")]
    [SerializeField] Vector2 intervalRange = new Vector2(12f, 30f);
    [SerializeField] Vector2 volumeRange = new Vector2(0.35f, 0.8f);

    [Header("Сердцебиение (погоня)")]
    [SerializeField] AudioSource heartbeatSource;
    [SerializeField] AudioClip heartbeatClip;
    [Tooltip("Как быстро нарастает громкость при погоне.")]
    [SerializeField] float heartbeatFadeSpeed = 1.5f;

    float _timer;
    float _heartbeatTarget;

    void Start()
    {
        _timer = Random.Range(intervalRange.x, intervalRange.y);

        if (GameManager.Instance != null && GameManager.Instance.IntruderInstance != null)
            GameManager.Instance.IntruderInstance.StateChanged += OnIntruderStateChanged;

        if (heartbeatSource != null && heartbeatClip != null)
        {
            heartbeatSource.clip = heartbeatClip;
            heartbeatSource.loop = true;
            heartbeatSource.volume = 0f;
            heartbeatSource.Play();
        }
    }

    void Update()
    {
        // Случайные звуки обстановки
        if (ambientClips != null && ambientClips.Length > 0 && ambientSource != null)
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                AudioClip clip = ambientClips[Random.Range(0, ambientClips.Length)];
                if (clip != null)
                    ambientSource.PlayOneShot(clip, Random.Range(volumeRange.x, volumeRange.y));

                _timer = Random.Range(intervalRange.x, intervalRange.y);
            }
        }

        // Сердцебиение: громкость плавно едет к целевому значению
        if (heartbeatSource != null)
        {
            float target = _heartbeatTarget;
            heartbeatSource.volume = Mathf.MoveTowards(
                heartbeatSource.volume, target, heartbeatFadeSpeed * Time.deltaTime);

            // Глушим полностью, чтобы не жужжал втихую
            if (heartbeatSource.volume <= 0.001f && target <= 0f && heartbeatSource.isPlaying)
                heartbeatSource.Pause();
            else if (target > 0f && !heartbeatSource.isPlaying)
                heartbeatSource.UnPause();
        }
    }

    void OnIntruderStateChanged(Intruder.State state)
    {
        _heartbeatTarget = state == Intruder.State.Chase ? 0.85f : 0f;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null && GameManager.Instance.IntruderInstance != null)
            GameManager.Instance.IntruderInstance.StateChanged -= OnIntruderStateChanged;
    }
}
