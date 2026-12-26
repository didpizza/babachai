using UnityEngine;

/// <summary>
/// Единый интерфейс для ВСЕХ интерактивных объектов (двери, предметы,
/// выключатели, укрытия). Благодаря ему PlayerInteractor работает
/// с любым объектом одинаково и не знает конкретных классов.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Текст подсказки в центре экрана. Вернуть null/пустую строку — подсказка скроется.
    /// actor — игрок, чтобы объект мог проверить инвентарь (например, есть ли ключ).
    /// </summary>
    string GetPrompt(GameObject actor);

    /// <summary>Вызывается по нажатию E.</summary>
    void Interact(GameObject actor);
}
