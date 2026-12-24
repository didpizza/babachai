using UnityEngine;

/// <summary>
/// Управление прятками: вход в укрытие (транспортировка на hidePoint,
/// отключение движения) и выход (транспортировка на exitPoint).
/// Враг через свой Intruder проверяет IsHidden и не видит игрока,
/// но может найти укрытие, если подойдёт к нему вовремя.
/// </summary>
public class PlayerHiding : MonoBehaviour
{
    [Header("Ссылки (подтянутся сами)")]
    [SerializeField] FirstPersonController motor;
    [SerializeField] PlayerLook look;
    [SerializeField] CharacterController characterController;

    /// <summary>Укрытие, в котором сейчас игрок. null = не спрятан.</summary>
    public HidingSpot CurrentSpot { get; private set; }

    public bool IsHidden => CurrentSpot != null;

    void Awake()
    {
        if (motor == null) motor = GetComponent<FirstPersonController>();
        if (look == null) look = GetComponent<PlayerLook>();
        if (characterController == null) characterController = GetComponent<CharacterController>();
    }

    public void EnterHiding(HidingSpot spot)
    {
        if (spot == null || spot.hidePoint == null || CurrentSpot != null) return;

        // Отключаем контроллер ДО телепортации, иначе он будет выталкивать игрока из мебели
        motor.ControlsEnabled = false;
        characterController.enabled = false;

        transform.position = spot.hidePoint.position;
        transform.rotation = Quaternion.Euler(0f, spot.hidePoint.eulerAngles.y, 0f);

        // Глядим туда, куда смотрит hidePoint (обычно — в щель шкафа/из-под кровати)
        look.SnapTo(spot.hidePoint.eulerAngles.y, spot.hidePoint.eulerAngles.x);

        CurrentSpot = spot;
        spot.Occupant = this;

        // Звук ныряния: шорох ткани. Если враг рядом — услышит!
        if (spot.RustleClip != null && spot.AudioSource != null)
            spot.AudioSource.PlayOneShot(spot.RustleClip);
        NoiseSystem.MakeNoise(transform.position, spot.NoiseRadius, NoiseType.Object);

        // Обзор остаётся включённым: внутри укрытия можно осматриваться
        look.ControlsEnabled = true;
    }

    public void ExitHiding()
    {
        HidingSpot spot = CurrentSpot;
        if (spot == null || spot.exitPoint == null) return;

        characterController.enabled = false;

        transform.position = spot.exitPoint.position;
        transform.rotation = Quaternion.Euler(0f, spot.exitPoint.eulerAngles.y, 0f);
        look.SnapTo(spot.exitPoint.eulerAngles.y, 0f);

        characterController.enabled = true;
        motor.ControlsEnabled = true;

        CurrentSpot = null;
        spot.Occupant = null;

        if (spot.RustleClip != null && spot.AudioSource != null)
            spot.AudioSource.PlayOneShot(spot.RustleClip);
        NoiseSystem.MakeNoise(transform.position, spot.NoiseRadius, NoiseType.Object);
    }
}
