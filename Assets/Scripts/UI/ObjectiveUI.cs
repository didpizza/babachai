using UnityEngine.UI;
using UnityEngine;

/// <summary>
/// Отображение текущей цели ("Цель: разогрей ласанью").
/// Подписывается на ObjectiveManager, показывает/прячет текст.
/// </summary>
public class ObjectiveUI : MonoBehaviour
{
    [Header("Элементы UI")]
    [Tooltip("Текст цели (обычно сверху экрана).")]
    [SerializeField] Text label;
    [Tooltip("Префикс, например 'Цель: '.")]
    [SerializeField] string prefix = "Цель: ";

    bool _subscribed;

    void Start()
    {
        // На всякий случай: Start вызывается уже после Awake всех объектов,
        // поэтому менеджер гарантированно существует
        TrySubscribe();
    }

    void OnEnable()
    {
        TrySubscribe();
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void TrySubscribe()
    {
        if (_subscribed) return;
        if (ObjectiveManager.Instance == null) return;

        ObjectiveManager.Instance.ObjectiveChanged += OnObjectiveChanged;
        _subscribed = true;
        OnObjectiveChanged(ObjectiveManager.Instance.CurrentId, ObjectiveManager.Instance.CurrentText);
    }

    void Unsubscribe()
    {
        if (!_subscribed) return;
        if (ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.ObjectiveChanged -= OnObjectiveChanged;
        _subscribed = false;
    }

    void OnObjectiveChanged(string id, string text)
    {
        if (label == null) return;

        bool hasText = !string.IsNullOrEmpty(text);
        label.gameObject.SetActive(hasText);
        if (hasText)
            label.text = prefix + text;
    }
}
