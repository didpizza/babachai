using System;
using UnityEngine;

/// <summary>
/// Текущая цель игрока ("разогрей ласанью", "закрой все двери"...).
/// Цели ставятся скриптами (PhoneMessenger, Pickup, триггеры) по ID,
/// UI подписан на событие. Один менеджер — один активная цель.
/// </summary>
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    /// <summary>ID текущей цели (пусто = целей нет).</summary>
    public string CurrentId { get; private set; } = "";

    /// <summary>Текст для UI (пусто = скрыть).</summary>
    public string CurrentText { get; private set; } = "";

    /// <summary>Срабатывает при смене цели. Параметры: id, text.</summary>
    public event Action<string, string> ObjectiveChanged;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>Поставить новую цель.</summary>
    public void SetObjective(string id, string text)
    {
        CurrentId = id ?? "";
        CurrentText = text ?? "";
        ObjectiveChanged?.Invoke(CurrentId, CurrentText);
    }

    /// <summary>Закрыть цель по ID. Если закрывается не текущая — игнорируем.</summary>
    public void CompleteObjective(string id)
    {
        if (string.IsNullOrEmpty(id) || CurrentId != id) return;
        CurrentId = "";
        CurrentText = "";
        ObjectiveChanged?.Invoke("", "");
    }

    /// <summary>Закрыть текущую цель (кнопка/скрипт).</summary>
    public void ClearObjective()
    {
        CompleteObjective(CurrentId);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
