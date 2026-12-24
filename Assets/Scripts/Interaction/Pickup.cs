using UnityEngine;

/// <summary>
/// Подбираемый предмет (ключ, фонарик, записка...).
/// При взаимодействии кладёт свой itemId в Inventory игрока и исчезает.
/// </summary>
public class Pickup : MonoBehaviour, IInteractable
{
    [Header("Предмет")]
    [Tooltip("Уникальный ID, например: key_front_door, flashlight, note_1.")]
    [SerializeField] string itemId = "item";
    [Tooltip("Человекочитаемое имя для подсказки.")]
    [SerializeField] string displayName = "Предмет";
    [Tooltip("Дополнительная ID-задача, которую можно закрыть этим предметом (опционально).")]
    [SerializeField] string completesObjective = "";

    [Header("Звук и шум")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip pickupClip;
    [Tooltip("Шум при поднятии (обычно маленький).")]
    [SerializeField] float noiseRadius = 3f;

    [Header("Косметика (опционально)")]
    [SerializeField] bool gentleSpin = false;
    [SerializeField] float spinSpeed = 45f;

    public string GetPrompt(GameObject actor)
    {
        return "Взять: " + displayName;
    }

    public void Interact(GameObject actor)
    {
        Inventory inv = actor.GetComponent<Inventory>();
        if (inv == null || !inv.TryAdd(itemId))
        {
            // Уже есть — предмет просто убираем, чтобы не висел в воздухе
            Destroy(gameObject);
            return;
        }

        if (pickupClip != null && audioSource != null)
            audioSource.PlayOneShot(pickupClip);

        NoiseSystem.MakeNoise(transform.position, noiseRadius, NoiseType.Object);

        if (!string.IsNullOrEmpty(completesObjective) && ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.CompleteObjective(completesObjective);

        Destroy(gameObject);
    }

    void Update()
    {
        if (gentleSpin)
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
