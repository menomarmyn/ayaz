using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Здоровье героя, временная защита (мигание) и перезапуск уровня.
public class Health : MonoBehaviour
{
    public PlayerStats stats;   // maxHp и время неуязвимости — из ассета Player.

    public int Hp { get; private set; }
    public int MaxHp => stats.maxHp;
    public AudioClip hurtClip;
    public AudioClip healClip;
    public AudioClip loseClip;   // Звук поражения (герой погиб).
    public GameObject deathFx;

    private bool invincible;
    private bool dead;
    private SpriteRenderer sr;
    private Player2D player;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        player = GetComponent<Player2D>();
    }

    void Start()
    {
        Hp = stats.maxHp;
        ShowHp();
    }

    // Старый вариант (камни из Spawner вызывают его без точки удара).
    public void TakeDamage(int dmg)
    {
        TakeDamage(dmg, transform.position + Vector3.down);
    }

    public void TakeDamage(int dmg, Vector2 from)
    {
        if (invincible || dead)
            return; // Во время защиты урон не проходит.

        Hp -= dmg;
        Debug.Log("Damage " + dmg + " from " + from + ", HP: " + Hp);
        ShowHp();
        GameAudio.Play(hurtClip);
        // Неделя 13: героя ранили — красные искры, тряска и короткая заморозка.
        Juice.Burst(Juice.S.playerHurt, transform.position + Vector3.up * 0.6f);
        Juice.Shake(Juice.S.shakeHurt);
        Juice.Stop(Juice.S.hitStopHurt);

        if (Hp <= 0)
        {
            GameOver();
            return;
        }

        if (player != null)
            player.Knockback(from);
        StartCoroutine(Invincibility());
    }

    public void Heal(int amount)
    {
        Hp = Mathf.Min(Hp + amount, MaxHp);
        ShowHp();
        GameAudio.Play(healClip);
    }

    // Корутина ждёт, не останавливая игру.
    IEnumerator Invincibility()
    {
        invincible = true;
        float end = Time.time + stats.invincibleTime;
        while (Time.time < end)
        {
            sr.enabled = !sr.enabled; // Включаем и выключаем спрайт для мигания.
            yield return new WaitForSeconds(0.1f);
        }
        sr.enabled = true;
        invincible = false;
    }

    public void GameOver()
    {
        if (dead)
            return;
        dead = true;
        Hp = 0;
        ShowHp();
        StartCoroutine(DieAndRestart());
    }

    IEnumerator DieAndRestart()
    {
        if (player != null)
            player.Freeze();
        if (deathFx != null)
            Instantiate(deathFx, transform.position + Vector3.up * 0.6f, Quaternion.identity);
        sr.enabled = false;
        GameAudio.Play(loseClip, 1f, false);
        SaveSystem.ReportScore(GameScore.Score); // Рекорд считается и для неудачной попытки.
        GameScore.ResetToLevelStart(); // Очки за неудачную попытку не сохраняются.
        yield return new WaitForSeconds(0.8f);
        // Загружаем текущую сцену заново.
        SceneFader.Load(SceneManager.GetActiveScene().name);
    }

    void ShowHp()
    {
        if (HUD.Instance != null)
            HUD.Instance.SetHearts(Hp, MaxHp);
    }
}
