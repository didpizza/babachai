using UnityEngine;

/// <summary>
/// Выключатель света: переключает назначенный Light.
/// Даёт небольшой щелчок-шум — мелочь, которая оживляет квартиру.
/// </summary>
public class LightSwitch : MonoBehaviour, IInteractable
{
    [Header("Свет")]
    [Tooltip("Свет, который переключает выключатель.")]
    [SerializeField] Light targetLight;
    [Tooltip("Свет включён при старте сцены?")]
    [SerializeField] bool startOn = true;

    [Header("Звук и шум")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip clickClip;
    [SerializeField] float noiseRadius = 4f;

    bool _isOn;

    void Awake()
    {
        _isOn = startOn;
        if (targetLight != null) targetLight.enabled = _isOn;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public string GetPrompt(GameObject actor)
    {
        return _isOn ? "Выключить свет" : "Включить свет";
    }

    public void Interact(GameObject actor)
    {
        _isOn = !_isOn;
        if (targetLight != null) targetLight.enabled = _isOn;

        if (clickClip != null && audioSource != null)
            audioSource.PlayOneShot(clickClip);

        NoiseSystem.MakeNoise(transform.position, noiseRadius, NoiseType.Object);
    }
}
