using System.Collections;
using UnityEngine.UI;
using UnityEngine;

/// <summary>
/// Всплывающие сообщения на телефоне: панель, отправитель,
/// текст "печатается" по буквам и через несколько секунд исчезает.
/// </summary>
public class PhoneUI : MonoBehaviour
{
    public static PhoneUI Instance { get; private set; }

    [Header("Элементы UI")]
    [Tooltip("Корень панели уведомления (само уведомление).")]
    [SerializeField] GameObject panel;
    [SerializeField] Text senderLabel;
    [SerializeField] Text bodyLabel;

    [Header("Тайминги")]
    [Tooltip("Задержка между буквами (сек).")]
    [SerializeField] float typeDelay = 0.03f;
    [Tooltip("Сколько секунд сообщение висит после полного вывода.")]
    [SerializeField] float holdDuration = 5f;

    Coroutine _routine;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
    }

    public void Show(string sender, string body)
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = StartCoroutine(ShowRoutine(sender, body));
    }

    IEnumerator ShowRoutine(string sender, string body)
    {
        if (panel != null) panel.SetActive(true);
        if (senderLabel != null) senderLabel.text = sender;
        if (bodyLabel != null) bodyLabel.text = "";

        // Печать по буквам
        if (bodyLabel != null)
        {
            for (int i = 0; i <= body.Length; i++)
            {
                bodyLabel.text = body.Substring(0, i);
                yield return new WaitForSeconds(typeDelay);
            }
        }

        // Держим на экране
        yield return new WaitForSeconds(holdDuration);

        if (panel != null) panel.SetActive(false);
        _routine = null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
