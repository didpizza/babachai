using UnityEngine;

/// <summary>
/// Фонарик: переключение на F, батарейка, мерцание на низком заряде.
/// Может требовать предмет "flashlight" в инвентаре — тогда включится только после подбора.
/// </summary>
public class Flashlight : MonoBehaviour
{
    [Header("Свет")]
    [Tooltip("Компонент Spot Light фонарика (можно взять с дочернего объекта).")]
    [SerializeField] Light spotLight;
    [Tooltip("Включать ли фонарик сразу (если не требуется предмет).")]
    [SerializeField] bool startOn = false;

    [Header("Требуемый предмет")]
    [SerializeField] bool requiresItem = true;
    [SerializeField] string flashlightItemId = "flashlight";

    [Header("Батарейка")]
    [SerializeField] float maxBattery = 100f;
    [SerializeField] float drainPerSecond = 1.5f;
    [Tooltip("Ниже этого заряда свет начинает мерцать.")]
    [SerializeField] float flickerThreshold = 20f;

    [Header("Звук")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip toggleClip;

    [Header("Клавиша")]
    [SerializeField] KeyCode toggleKey = KeyCode.F;

    Inventory _inventory;
    float _battery;
    bool _isOn;
    float _baseIntensity;

    public float Battery01 => maxBattery > 0f ? _battery / maxBattery : 0f;
    public bool IsOn => _isOn;

    void Awake()
    {
        _inventory = GetComponent<Inventory>();
        _battery = maxBattery;
        if (spotLight == null) spotLight = GetComponentInChildren<Light>();

        if (spotLight != null)
        {
            _baseIntensity = spotLight.intensity;
            _isOn = startOn;
            spotLight.enabled = _isOn;
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return; // пауза

        if (Input.GetKeyDown(toggleKey))
            Toggle();

        if (!_isOn) return;

        // Разврядка
        _battery = Mathf.Max(0f, _battery - drainPerSecond * Time.deltaTime);
        if (_battery <= 0f)
        {
            SetOn(false);
            return;
        }

        // Мерцание на низком заряде — классика хоррора
        if (spotLight != null)
        {
            if (_battery <= flickerThreshold && Random.value < 0.1f)
                spotLight.intensity = _baseIntensity * Random.Range(0.3f, 1f);
            else
                spotLight.intensity = _baseIntensity;
        }
    }

    public void Toggle()
    {
        if (!_isOn && requiresItem)
        {
            if (_inventory == null || !_inventory.Has(flashlightItemId))
                return; // фонарика ещё нет — молча игнорируем
        }
        SetOn(!_isOn);
    }

    void SetOn(bool value)
    {
        _isOn = value;
        if (spotLight != null)
        {
            spotLight.enabled = _isOn;
            spotLight.intensity = _baseIntensity;
        }

        if (toggleClip != null && audioSource != null)
            audioSource.PlayOneShot(toggleClip);
    }
}
