using System.Collections;
using UnityEngine;

// Hit stop: Time.timeScale = 0 на несколько сотых секунды. Ждём WaitForSecondsRealtime —
// обычный WaitForSeconds при timeScale = 0 никогда не закончится, и игра останется замороженной.
// Время ВСЕГДА возвращается: в конце заморозки, при выключении объекта и при смене сцены.
public class HitStop : MonoBehaviour
{
    static HitStop instance;
    bool frozen;

    public static void Freeze(float seconds)
    {
        if (instance == null)
            instance = new GameObject("HitStop").AddComponent<HitStop>(); // Живёт в текущей сцене.
        instance.Begin(seconds);
    }

    void Begin(float seconds)
    {
        if (frozen || Time.timeScale == 0f || PauseMenu.IsPaused)
            return; // Уже заморожено или открыта пауза.
        StartCoroutine(FreezeRoutine(seconds));
    }

    IEnumerator FreezeRoutine(float seconds)
    {
        frozen = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(seconds); // Реальное время не зависит от timeScale.
        Time.timeScale = PauseMenu.IsPaused ? 0f : 1f;    // Нажали паузу во время заморозки — остаёмся на паузе.
        frozen = false;
    }

    // Сцену выгрузили посреди заморозки — не оставляем игру замороженной.
    void OnDisable()
    {
        if (frozen)
        {
            Time.timeScale = PauseMenu.IsPaused ? 0f : 1f;
            frozen = false;
        }
        if (instance == this)
            instance = null;
    }
}
