using UnityEngine;

/// <summary>
/// Глазок входной двери. E у закрытой двери — взгляд прижимается к глазку:
/// игрок встаёт к двери, камера зумируется (узкое поле зрения), двигаться
/// нельзя, смотреть можно только прямо наружу. E ещё раз — отойти назад.
/// Скрипт висит на маленьком выступающем коллайдере у двери: луч
/// взаимодействия попадает в глазок, а не в полотно двери.
/// </summary>
public class Peephole : MonoBehaviour, IInteractable
{
    [Header("Точки (дети корня двери)")]
    [Tooltip("Где встаёт игрок, глядя в глазок: лицом НАРУЖУ, у самой двери.")]
    [SerializeField] Transform standPoint;
    [Tooltip("Где игрок оказывается после отхода: лицом К двери, чуть поодаль.")]
    [SerializeField] Transform exitPoint;

    [Header("Оптика")]
    [Tooltip("Поле зрения в глазке — узкое, как у настоящого дверного глазка.")]
    [SerializeField] float peepholeFov = 32f;

    bool _active;
    float _savedFov = 60f;
    Camera _cam;
    FirstPersonController _motor;
    PlayerLook _look;
    CharacterController _cc;

    /// <summary>Сейчас игрок смотрит в глазок.</summary>
    public bool IsLooking => _active;

    public string GetPrompt(GameObject actor)
    {
        if (_active) return "Отойти от двери";

        // В открытую щель глазком не смотрят
        Door door = GetComponentInParent<Door>();
        if (door != null && (door.IsOpen || door.IsAnimating)) return null;

        return "Заглянуть в глазок";
    }

    public void Interact(GameObject actor)
    {
        // Защита от нажатия E, когда дверь уже открыта (подсказки нет,
        // но PlayerInteractor всё равно вызывает Interact)
        Door door = GetComponentInParent<Door>();
        if (door != null && (door.IsOpen || door.IsAnimating)) return;

        if (_active) Exit(actor);
        else Enter(actor);
    }

    void Enter(GameObject actor)
    {
        if (_active || standPoint == null || actor == null) return;
        if (Time.timeScale <= 0f) return; // в паузе не лезем

        _motor = actor.GetComponent<FirstPersonController>();
        _look = actor.GetComponent<PlayerLook>();
        _cc = actor.GetComponent<CharacterController>();
        _cam = actor.GetComponentInChildren<Camera>();
        if (_motor == null || _look == null || _cc == null || _cam == null)
            return;

        // Отключаем управление ДО телепортации (иначе CharacterController
        // вытолкнет игрока из точки у двери) — как в PlayerHiding
        _motor.ControlsEnabled = false;
        _look.ControlsEnabled = false;
        _cc.enabled = false;

        actor.transform.position = standPoint.position;
        actor.transform.rotation = Quaternion.Euler(0f, standPoint.eulerAngles.y, 0f);
        _look.SnapTo(standPoint.eulerAngles.y, 0f);

        _savedFov = _cam.fieldOfView;
        _cam.fieldOfView = peepholeFov;

        _active = true;
    }

    void Exit(GameObject actor)
    {
        if (!_active || exitPoint == null) return;

        if (_cc != null) _cc.enabled = false;

        if (actor != null)
        {
            actor.transform.position = exitPoint.position;
            actor.transform.rotation = Quaternion.Euler(0f, exitPoint.eulerAngles.y, 0f);
        }
        if (_look != null) _look.SnapTo(exitPoint.eulerAngles.y, 0f);
        if (_cam != null) _cam.fieldOfView = _savedFov;

        if (_cc != null) _cc.enabled = true;
        if (_motor != null) _motor.ControlsEnabled = true;
        if (_look != null) _look.ControlsEnabled = true;

        _active = false;
    }
}
