using TMPro;
using UnityEngine;

// Счётчик FPS на экране — доказательство «30+ FPS на телефоне» для скриншота.
public class FpsCounter : MonoBehaviour
{
    public TextMeshProUGUI label;

    float timer;
    int frames;

    void Awake()
    {
        Application.targetFrameRate = 60; // Телефоны по умолчанию держат 30.
    }

    void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime;   // Реальное время: верно и во время hit stop и паузы.
        if (timer < 0.5f)
            return;                        // Обновляем текст два раза в секунду.
        int fps = Mathf.RoundToInt(frames / timer);
        label.text = fps + " FPS";
        label.color = fps >= 30 ? new Color(0.6f, 1f, 0.5f) : new Color(1f, 0.45f, 0.45f);
        frames = 0;
        timer = 0f;
    }
}
