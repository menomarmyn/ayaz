using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Пауза: кнопка «II» в HUD (или Esc / P на клавиатуре) открывает панель и останавливает время.
// Time.timeScale = 0 — физика, анимации и движение в Update (через deltaTime) замирают.
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public GameObject settingsPanel;   // Громкость во время уровня (шестерёнка в окне паузы).
    public string menuScene = "MainMenu";
    public AudioClip clickClip;

    public static bool IsPaused { get; private set; }

    void Start()
    {
        SetPaused(false);
    }

    void Update()
    {
        // Клавиатура для отладки на компьютере.
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        pausePanel.SetActive(paused);
        if (!paused && settingsPanel != null)
            settingsPanel.SetActive(false); // Esc во время настроек — закрываем и их.
        Time.timeScale = paused ? 0f : 1f;
        MusicManager.SetPaused(paused); // Snapshot: в паузе музыка тише и глуше.
    }

    // Кнопки (подключены к Button.onClick).
    public void Pause()
    {
        GameAudio.PlayUI(clickClip);
        SetPaused(true);
    }

    public void Resume()
    {
        GameAudio.PlayUI(clickClip);
        SetPaused(false);
    }

    public void OpenSettings()
    {
        GameAudio.PlayUI(clickClip);
        pausePanel.SetActive(false);        // окно паузы не просвечивает под настройками
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        GameAudio.PlayUI(clickClip);
        settingsPanel.SetActive(false); // VolumeSlider.OnDisable -> save.json.
        pausePanel.SetActive(true);         // назад в меню паузы
    }

    public void Restart()
    {
        GameAudio.PlayUI(clickClip);
        pausePanel.SetActive(false);
        GameScore.ResetToLevelStart();
        SceneFader.Load(SceneManager.GetActiveScene().name); // Время вернётся в 1 перед загрузкой.
    }

    public void ToMenu()
    {
        GameAudio.PlayUI(clickClip);
        pausePanel.SetActive(false);
        SceneFader.Load(menuScene);
    }

    void OnDestroy()
    {
        // Если сцена выгружается во время паузы — не оставляем игру замороженной.
        IsPaused = false;
        Time.timeScale = 1f;
        if (MusicManager.Instance != null)
            MusicManager.SetPaused(false, 0.5f); // Новая сцена — снова обычный звук.
    }
}
