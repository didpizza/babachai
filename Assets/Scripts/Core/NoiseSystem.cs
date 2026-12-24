using System;
using UnityEngine;

/// <summary>
/// Типы шума в игре. Враг "слышит" события через этот системный класс.
/// </summary>
public enum NoiseType
{
    Footstep,   // обычный шаг
    Run,        // бег
    Object,     // взаимодействие с предметом
    Door,       // дверь (открытие/закрытие)
    Distraction // отвлечение (дверной звонок, телефон и т.п.)
}

/// <summary>
/// Данные одного "звука", который может услышать враг.
/// </summary>
public readonly struct NoiseEvent
{
    public readonly Vector3 Position; // откуда исходит звук
    public readonly float Radius;     // как далеко его слышно
    public readonly NoiseType Type;

    public NoiseEvent(Vector3 position, float radius, NoiseType type)
    {
        Position = position;
        Radius = radius;
        Type = type;
    }
}

/// <summary>
/// Статическая шумовая шина событий.
/// Любая система (шаги, двери, телефон) вызывает MakeNoise(),
/// а враг подписывается на OnNoise и реагирует.
/// Статика здесь уместна: шумы не привязану к конкретному объекту.
/// </summary>
public static class NoiseSystem
{
    public static event Action<NoiseEvent> OnNoise;

    public static void MakeNoise(Vector3 position, float radius, NoiseType type = NoiseType.Object)
    {
        if (radius <= 0f) return; // радиус 0 = бесшумное действие (например, красться)
        OnNoise?.Invoke(new NoiseEvent(position, radius, type));
    }

    /// <summary>Полная очистка (вызывается при перезагрузке сцены, чтобы не было утечек).</summary>
    public static void Clear()
    {
        OnNoise = null;
    }
}
