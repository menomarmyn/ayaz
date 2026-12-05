using UnityEngine;

// Сила эффектов «сочности» (game feel): одно место для всех чисел и ссылок на частицы.
// Ассет: Assets/Midterm/Resources/Juice.asset. Меняй силу тряски и длину hit stop в Inspector.
[CreateAssetMenu(menuName = "Dungeon Knight/Juice Settings", fileName = "Juice")]
public class JuiceSettings : ScriptableObject
{
    [Header("Particles (prefabs, Stop Action = Destroy)")]
    public ParticleSystem hitSparks;      // пуля попала во врага
    public ParticleSystem enemyDeath;     // враг побеждён
    public ParticleSystem pickup;         // кристалл / сердце
    public ParticleSystem landDust;       // приземление героя
    public ParticleSystem playerHurt;     // героя ранили
    public ParticleSystem portalOpen;     // портал открылся / уровень пройден

    [Header("Hit flash (Shader Graph _FlashAmount)")]
    public float flashHold;               // сколько держится белый
    public float flashFade;               // за сколько гаснет

    [Header("Hit stop (Time.timeScale = 0, real seconds)")]
    public float hitStopKill;
    public float hitStopHurt;

    [Header("Screen shake (seconds, strength in units)")]
    public Vector2 shakeKill;
    public Vector2 shakeHurt;
    public Vector2 shakeBossHit;
    public Vector2 shakeBossRoar;
    public Vector2 shakeBossDeath;

    [Header("Landing dust")]
    [Tooltip("Пыль, только если герой падал быстрее этой скорости.")]
    public float landMinFallSpeed;
}
