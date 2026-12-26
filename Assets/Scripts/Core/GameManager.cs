using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Центральный менеджер: состояние игры (Playing/Paused/Caught),
/// пауза по Esc, поимка игрока со скримером и Game Over,
/// перезапуск сцены. Ссылки назначаются в инспекторе.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Playing, Paused, Caught }
    public GameState State { get; private set; } = GameState.Playing;

    [Header("Игрок (назначить в инспекторе)")]
    [SerializeField] Transform player;
    [Tooltip("CameraPivot — пустышка-голова игрока.")]
    [SerializeField] Transform playerCameraPivot;
    [SerializeField] FirstPersonController playerMotor;
    [SerializeField] PlayerLook playerLook;
    [SerializeField] PlayerInteractor playerInteractor;

    [Header("Враг")]
    [SerializeField] Intruder intruder;

    [Header("UI")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;

    [Header("Скример поимки")]
    [Tooltip("Громкий крик в момент поимки.")]
    [SerializeField] AudioClip screamClip;
    [Tooltip("Сколько секунд камера плавно доворачивается к лицу врага.")]
    [SerializeField] float lookAtIntruderTime = 0.45f;
    [Tooltip("Пауза между криком и экраном Game Over.")]
    [SerializeField] float delayBeforeGameOver = 1.2f;

    public Intruder IntruderInstance => intruder;
    public Transform PlayerTransform => player;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        Time.timeScale = 1f; // страховка после перезагрузки сцены
        LockCursor(true);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }
    }

    // ================================================================ пауза

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(true);
        LockCursor(false);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        LockCursor(true);
    }

    /// <summary>Кнопка "Продолжить" в меню паузы.</summary>
    public void ResumeButton() => Resume();

    // ================================================================ поимка

    /// <summary>Вызывается Intruder при касании (или находке в укрытии).</summary>
    public void CatchPlayer()
    {
        if (State != GameState.Playing) return;
        State = GameState.Caught;

        // Полностью обездвиживаем игрока
        if (playerMotor != null) playerMotor.ControlsEnabled = false;
        if (playerLook != null) playerLook.ControlsEnabled = false;
        if (playerInteractor != null) playerInteractor.ControlsEnabled = false;

        // Враг останавливается у лица игрока
        if (intruder != null)
            intruder.Halt();

        LockCursor(false);
        StartCoroutine(CaughtRoutine());
    }

    IEnumerator CaughtRoutine()
    {
        // 1) Громкий крик
        if (screamClip != null && player != null)
            AudioSource.PlayClipAtPoint(screamClip, player.position, 1f);

        // 2) Камера плавно доворачивается к лицу врага
        if (playerCameraPivot != null && intruder != null)
        {
            Vector3 toEnemy = intruder.EyesPosition - playerCameraPivot.position;
            if (toEnemy.sqrMagnitude > 0.001f)
            {
                Quaternion from = playerCameraPivot.rotation;
                Quaternion to = Quaternion.LookRotation(toEnemy.normalized, Vector3.up);
                float t = 0f;
                while (t < lookAtIntruderTime)
                {
                    t += Time.deltaTime;
                    playerCameraPivot.rotation = Quaternion.Slerp(from, to, t / lookAtIntruderTime);
                    yield return null;
                }
            }
        }

        // 3) Экран Game Over
        yield return new WaitForSeconds(delayBeforeGameOver);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    // ================================================================ кнопки UI

    /// <summary>Кнопка "Начать заново" на экране Game Over.</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        NoiseSystem.Clear(); // снять подписки врага со статического события
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Кнопка "Выйти".</summary>
    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
