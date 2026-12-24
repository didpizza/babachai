using UnityEngine;

/// <summary>
/// Взаимодействие с миром: луч из центра камеры, поиск IInteractable,
/// подсказка в UI и нажатие E. Пока игрок спрятан — вместо луча сразу
/// предлагается выйти из укрытия (луч внутри мебели ничего бы не нашёл).
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [Header("Камера и луч")]
    [Tooltip("Камера, из центра которой летит луч взаимодействия.")]
    [SerializeField] Camera viewCamera;
    [SerializeField] float range = 2.5f;
    [Tooltip("Слои интерактивных объектов (обычно Everything).")]
    [SerializeField] LayerMask mask = ~0;

    IInteractable _target;

    /// <summary>Блокировка (скример, катсцена).</summary>
    public bool ControlsEnabled { get; set; } = true;

    void Update()
    {
        if (!ControlsEnabled || Time.timeScale <= 0f)
        {
            ClearPrompt();
            return;
        }

        PlayerHiding hiding = GetComponent<PlayerHiding>();
        bool hidden = hiding != null && hiding.IsHidden;

        // 1. Выбор цели
        if (hidden)
            _target = hiding.CurrentSpot; // в укрытии единственное действие — выйти
        else
            FindTargetByRay();

        // 2. Подсказка
        UpdatePrompt();

        // 3. Действие
        if (_target != null && Input.GetKeyDown(KeyCode.E))
            _target.Interact(gameObject);
    }

    void FindTargetByRay()
    {
        _target = null;
        if (viewCamera == null) return;

        Ray ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, range, mask))
        {
            // Не реагируем на собственные коллайдеры
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                return;

            _target = hit.collider.GetComponentInParent<IInteractable>();
        }
    }

    void UpdatePrompt()
    {
        InteractionPromptUI ui = InteractionPromptUI.Instance;
        if (ui == null) return;

        if (_target != null)
        {
            string prompt = _target.GetPrompt(gameObject);
            if (!string.IsNullOrEmpty(prompt))
            {
                ui.Show(prompt);
                return;
            }
        }
        ui.Hide();
    }

    void ClearPrompt()
    {
        _target = null;
        if (InteractionPromptUI.Instance != null)
            InteractionPromptUI.Instance.Hide();
    }

    void OnDisable()
    {
        ClearPrompt();
    }
}
