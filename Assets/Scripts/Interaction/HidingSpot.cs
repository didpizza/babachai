using UnityEngine;

/// <summary>
/// Укрытие (кровать, шкаф, ванная). Игрок прячется внутри — враг его не видит,
/// но может НАЙТИ, если подойдёт к укрытию во время поиска.
/// Состоит из двух точек: hidePoint (где стоит спрятавшийся) и exitPoint (где встаёт при выходе).
/// </summary>
public class HidingSpot : MonoBehaviour, IInteractable
{
    [Header("Точки")]
    [Tooltip("Пустышка ВНУТРИ укрытия: сюда телепортируется игрок.")]
    public Transform hidePoint;
    [Tooltip("Пустышка ПЕРЕД укрытием: сюда игрок встаёт при выходе.")]
    public Transform exitPoint;

    [Header("Подсказки")]
    [SerializeField] string hidePrompt = "Спрятаться";
    [SerializeField] string exitPrompt = "Выйти";

    [Header("Звук")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip rustleClip;
    [Tooltip("Шум при нырянии в укрытие. Слишком большой = враг рядом услышит!")]
    [SerializeField] float noiseRadius = 4f;

    /// <summary>Кто сейчас спрятан в этом укрытии (null = свободно).</summary>
    public PlayerHiding Occupant { get; set; }

    public float NoiseRadius => noiseRadius;
    public AudioClip RustleClip => rustleClip;
    public AudioSource AudioSource => audioSource;

    public string GetPrompt(GameObject actor)
    {
        return Occupant != null ? exitPrompt : hidePrompt;
    }

    public void Interact(GameObject actor)
    {
        PlayerHiding hiding = actor.GetComponent<PlayerHiding>();
        if (hiding == null) return;

        if (Occupant == hiding)
        {
            hiding.ExitHiding();
        }
        else if (Occupant == null && hiding.CurrentSpot == null)
        {
            hiding.EnterHiding(this);
        }
        // Если занято другим (в кооп не бывает) — просто ничего
    }
}
