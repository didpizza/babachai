using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Простой инвентарь игрока: набор строковых ID предметов
/// ("key_front_door", "flashlight"...). Вешается на объект игрока.
/// Хранит только факты "что есть", без отображения — UI подписан на OnChanged.
/// </summary>
public class Inventory : MonoBehaviour
{
    readonly HashSet<string> _items = new HashSet<string>();

    /// <summary>Срабатывает при добавлении предмета (для UI/задач).</summary>
    public event Action OnChanged;

    public bool Has(string itemId)
    {
        return !string.IsNullOrEmpty(itemId) && _items.Contains(itemId);
    }

    /// <summary>Возвращает true, если предмет был добавлен (повторно не добавляется).</summary>
    public bool TryAdd(string itemId)
    {
        if (string.IsNullOrEmpty(itemId) || _items.Contains(itemId)) return false;
        _items.Add(itemId);
        OnChanged?.Invoke();
        return true;
    }
}
