using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Сценарий сообщений на телефон (как в Fears to Fathom: мама пишет,
/// присылает фото, звонит дверной звонок). Сообщения идут по расписанию,
/// каждое может: показать текст в UI, создать шум (дверной звонок!)
/// и поставить новую цель.
/// </summary>
[Serializable]
public class PhoneMessage
{
    [Tooltip("Пауза перед этим сообщением (сек) от предыдущего.")]
    public float delayFromPrevious = 5f;
    public string sender = "Мама";
    [TextArea(2, 5)] public string text = "...";
    [Tooltip("Радиус шума в момент сообщения. 0 = тихо. Дверной звонок ≈ 12.")]
    public float noiseRadius = 0f;
    [Tooltip("ID новой цели после сообщения. Пусто = не менять.")]
    public string objectiveId = "";
    [Tooltip("Текст цели после сообщения.")]
    public string objectiveText = "";
}

public class PhoneMessenger : MonoBehaviour
{
    [Header("Сценарий")]
    [SerializeField] PhoneMessage[] messages;

    [Header("Ссылки")]
    [Tooltip("Откуда 'звучит' шум (обычно дверь входная).")]
    [SerializeField] Transform noiseOrigin;

    int _index;
    float _timer;

    void Start()
    {
        if (messages.Length > 0)
            _timer = messages[0].delayFromPrevious;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameManager.GameState.Playing)
            return; // не тикаем на паузе/после поимки

        if (_index >= messages.Length) return;

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        PhoneMessage message = messages[_index];
        _index++;

        // Показать на телефоне
        if (PhoneUI.Instance != null)
            PhoneUI.Instance.Show(message.sender, message.text);

        // Шум (дверной звонок, стук в окно...)
        if (message.noiseRadius > 0f)
        {
            Vector3 pos = noiseOrigin != null ? noiseOrigin.position : transform.position;
            NoiseSystem.MakeNoise(pos, message.noiseRadius, NoiseType.Distraction);
        }

        // Новая цель
        if (!string.IsNullOrEmpty(message.objectiveId) && ObjectiveManager.Instance != null)
            ObjectiveManager.Instance.SetObjective(message.objectiveId, message.objectiveText);

        // Пауза перед следующим
        if (_index < messages.Length)
            _timer = messages[_index].delayFromPrevious;
    }
}
