using System;
using UnityEngine;

// Точка входа для всех эффектов. Любой скрипт вызывает Juice.Burst / Juice.Shake / Juice.Stop.
// Juice.On — выключатель для видео «до / после»: OFF = ни частиц, ни вспышки, ни тряски, ни hit stop, ни пост-обработки.
public static class Juice
{
    public static bool On { get; private set; } = true;
    public static event Action Changed;

    static JuiceSettings settings;
    public static JuiceSettings S
    {
        get
        {
            if (settings == null)
                settings = Resources.Load<JuiceSettings>("Juice");
            return settings;
        }
    }

    public static void Toggle()
    {
        On = !On;
        Changed?.Invoke();
    }

    // Короткий всплеск частиц. Префаб сам удалится (Looping off, Stop Action = Destroy).
    public static void Burst(ParticleSystem prefab, Vector3 position)
    {
        if (!On || prefab == null)
            return;
        UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
    }

    // Тряска камеры: x = длительность, y = сила (в юнитах мира).
    public static void Shake(Vector2 shake)
    {
        if (On && shake.x > 0f)
            CameraShake.Shake(shake.x, shake.y);
    }

    // Hit stop — короткая заморозка всей игры.
    public static void Stop(float seconds)
    {
        if (On && seconds > 0f)
            HitStop.Freeze(seconds);
    }
}
