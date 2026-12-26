using UnityEngine;

/// <summary>
/// Обзор мышью: yaw — на всём игроке, pitch — только на cameraPivot
/// с ограничением, чтобы не перекинуть голову набок.
/// </summary>
public class PlayerLook : MonoBehaviour
{
    [Header("Камера")]
    [Tooltip("Пустышка-голова между игроком и камерой.")]
    [SerializeField] Transform cameraPivot;

    [Header("Чувствительность")]
    [Tooltip("С градусами в секунду, чтобы не зависеть от FPS.")]
    [SerializeField] float sensitivity = 2f;
    [SerializeField] float minPitch = -85f;
    [SerializeField] float maxPitch = 85f;

    float _pitch;

    /// <summary>Блокировка обзора (скример/катсцена).</summary>
    public bool ControlsEnabled { get; set; } = true;

    void Update()
    {
        if (!ControlsEnabled) return;
        if (Time.timeScale <= 0f) return; // пауза

        float mx = Input.GetAxisRaw("Mouse X") * sensitivity * 60f * Time.deltaTime;
        float my = Input.GetAxisRaw("Mouse Y") * sensitivity * 60f * Time.deltaTime;

        transform.Rotate(Vector3.up * mx, Space.Self);

        _pitch = Mathf.Clamp(_pitch - my, minPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    /// <summary>
    /// Мгновенно ставит взгляд (используется при входе/выходе из укрытия):
    /// playerYaw — ориентация тела, pitch — наклон камеры.
    /// </summary>
    public void SnapTo(float playerYaw, float pitch)
    {
        transform.rotation = Quaternion.Euler(0f, playerYaw, 0f);
        _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }
}
