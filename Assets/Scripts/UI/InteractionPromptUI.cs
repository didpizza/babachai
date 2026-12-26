using UnityEngine.UI;
using UnityEngine;

/// <summary>
/// Подсказка взаимодействия в центре экрана ("Открыть", "Взять: ключ").
/// Синглтон: PlayerInteractor дергает Show/Hide. Создайте панель с TextMeshPro.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    [Header("Элементы UI")]
    [Tooltip("Корень подсказки (панель-фон).")]
    [SerializeField] GameObject panel;
    [Tooltip("Текст подсказки.")]
    [SerializeField] Text label;

    string _lastShown = "";

    void Awake()
    {
        Instance = this;
        _lastShown = "";
        if (panel != null) panel.SetActive(false);
    }

    public void Show(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            Hide();
            return;
        }

        if (text == _lastShown) return; // не перерисовываем без нужды
        _lastShown = text;

        if (label != null) label.text = text;
        if (panel != null) panel.SetActive(true);
    }

    public void Hide()
    {
        if (_lastShown == "") return;
        _lastShown = "";
        if (panel != null) panel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
