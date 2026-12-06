using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    public enum GameState { Menu, Playing, LevelDone, Won, Lost }

    // Игровой цикл: стартовый экран -> города по очереди (Алматы, Караганда, Астана),
    // в каждом часы до полуночи -> город пройден -> следующий ... -> салют и итог.
    // Главное правило: время = здоровье. Всё плохое отнимает секунды до 00:00.
    public class AyazGame : MonoBehaviour
    {
        public static AyazGame Instance { get; private set; }

        [Header("Игрок")]
        public AyazPlayer player;

        [Header("Уровни по порядку")]
        public AyazLevel[] levels;

        [Header("Время")]
        [Tooltip("За сколько секунд до 00:00 часы краснеют и тикают.")]
        public float hurryTime = 15f;

        [Header("Урон (секунды)")]
        [Tooltip("Удар врага, когда в мешке есть подарок (подарок выпадает).")]
        public float hitPenalty = 5f;
        [Tooltip("Удар врага, когда мешок пуст.")]
        public float hitPenaltyNoGifts = 10f;
        [Tooltip("Падение в яму.")]
        public float pitPenalty = 10f;

        [Header("Итог уровня")]
        [Tooltip("Третья звезда: все подарки и не меньше стольких секунд в запасе.")]
        public float threeStarTime = 30f;
        public int pointsPerGift = 100;
        public int pointsPerSecond = 10;

        [Header("Эффекты")]
        public AyazCamera cameraFollow;
        public AyazFireworks fireworks;

        [Header("Экраны")]
        public GameObject startPanel;
        public GameObject hudPanel;
        public GameObject resultPanel;
        public TextMeshProUGUI clockText;
        public TextMeshProUGUI giftText;
        public TextMeshProUGUI snowText;
        public TextMeshProUGUI warnText;
        public TextMeshProUGUI resultText;
        public TextMeshProUGUI resultButtonText;
        public TextMeshProUGUI cityText;
        public GameObject pausePanel;
        [Tooltip("Экранные кнопки: видны только на сенсорном экране и только во время игры.")]
        public GameObject touchPanel;
        bool touchDevice;

        public bool Paused { get; private set; }

        public GameState State { get; private set; }

        const string BestKey = "ayaz_best_score";

        int current;
        float timeLeft;
        float warnUntil;
        int lastTickSecond = -1;
        Vector3 respawnPos;
        int requiredTotal;
        int bonusTotal;
        int totalScore;
        int scoreAtLevelStart;
        int totalStars;
        int starsAtLevelStart;

        // Подарки в мешке, по порядку сбора: при ударе выпадает последний.
        readonly List<AyazGift> carried = new List<AyazGift>();

        AyazLevel Level => levels[current];
        bool IsLastLevel => current >= levels.Length - 1;
        int RequiredCollected => CountCarried(false);
        int BonusCollected => CountCarried(true);
        bool RequiredDone => RequiredCollected >= requiredTotal;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            touchDevice = Application.isMobilePlatform || UnityEngine.InputSystem.Touchscreen.current != null;
            ShowLevel(0);
            ShowMenu();
        }

        void Update()
        {
            // Enter работает вместо кнопок «Играть», «Дальше» и «Ещё раз».
            var kb = Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (touchPanel != null)
            {
                bool show = touchDevice && State == GameState.Playing && !Paused;
                if (touchPanel.activeSelf != show) touchPanel.SetActive(show);
            }

            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            if (Paused)
            {
                if (esc || enter) Resume();
                return;
            }
            if (esc && State == GameState.Playing)
            {
                Pause();
                return;
            }

            if (enter && State == GameState.Menu)
                StartGame();
            else if (enter && (State == GameState.LevelDone || State == GameState.Won || State == GameState.Lost))
                Restart();

            if (State != GameState.Playing)
                return;

            timeLeft -= Time.deltaTime;
            // Последние секунды до полуночи — часы тикают каждую секунду.
            int second = Mathf.CeilToInt(timeLeft);
            if (timeLeft <= hurryTime && timeLeft > 0f && second != lastTickSecond)
            {
                lastTickSecond = second;
                AyazAudio.Play(AyazAudio.Instance?.tick);
            }
            UpdateClock();
            UpdateSnow();
            warnText.gameObject.SetActive(Time.time < warnUntil);
            if (timeLeft <= 0f)
                Lose("MIDNIGHT!\nNEW YEAR DID NOT COME TO " + Level.title);
        }

        void ShowMenu()
        {
            State = GameState.Menu;
            player.ControlsEnabled = false;
            startPanel.SetActive(true);
            hudPanel.SetActive(false);
            resultPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            cityText.gameObject.SetActive(false);
        }

        // Кнопка «Играть»: путь с первого города.
        public void StartGame()
        {
            totalScore = 0;
            totalStars = 0;
            StartLevel(0);
        }

        // ---------- Пауза (Esc) ----------

        // Esc или кнопка «||» на телефоне.
        public void Pause()
        {
            if (Paused || State != GameState.Playing)
                return;
            Paused = true;
            Time.timeScale = 0f;
            player.ControlsEnabled = false;
            pausePanel.SetActive(true);
        }

        // Кнопка «Продолжить» (или снова Esc / Enter).
        public void Resume()
        {
            Paused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            if (State == GameState.Playing)
                player.ControlsEnabled = true;
        }

        // Кнопка «Заново город»: счёт как на старте города.
        public void RestartCity()
        {
            Resume();
            totalScore = scoreAtLevelStart;
            totalStars = starsAtLevelStart;
            StartLevel(current);
        }

        // Кнопка «В меню».
        public void QuitToMenu()
        {
            Resume();
            ShowLevel(0);
            ShowMenu();
        }

        // Кнопка на экране результата: следующий город, повтор города или новая игра.
        public void Restart()
        {
            if (State == GameState.LevelDone)
                StartLevel(current + 1);
            else if (State == GameState.Lost)
                StartLevel(current);
            else
                StartGame();
        }

        // Включить только уровень index (его фон и объекты), остальные спрятать.
        void ShowLevel(int index)
        {
            current = index;
            for (int i = 0; i < levels.Length; i++)
                levels[i].gameObject.SetActive(i == index);
            player.ResetTo(Level.playerStart.position);
            if (cameraFollow != null) cameraFollow.Snap();
        }

        void StartLevel(int index)
        {
            ShowLevel(index);
            State = GameState.Playing;
            timeLeft = Level.timeLimit;
            warnUntil = 0f;
            lastTickSecond = -1;
            respawnPos = Level.playerStart.position;
            scoreAtLevelStart = totalScore;
            starsAtLevelStart = totalStars;

            carried.Clear();
            requiredTotal = bonusTotal = 0;
            foreach (var gift in Level.gifts)
            {
                gift.ResetGift();
                if (gift.isBonus) bonusTotal++;
                else requiredTotal++;
            }
            foreach (var snowman in Level.snowmen)
                snowman.ResetSnowman();
            foreach (var cp in Level.checkpoints)
                cp.SetLit(false);
            AyazSnowBlock.ClearAll();
            AyazSnowball.ClearAll();
            AyazEnemySnowball.ClearAll();
            if (fireworks != null) fireworks.Stop();
            AyazAudio.ResetMusic();

            player.RefillSnow();
            UpdateSnow();
            Level.goal.SetOpen(false);
            UpdateGifts();
            player.ControlsEnabled = true;
            startPanel.SetActive(false);
            resultPanel.SetActive(false);
            hudPanel.SetActive(true);
            UpdateClock();

            // Название города крупно на пару секунд.
            string city = (current + 1) + "/" + levels.Length + "  " + Level.title;
            if (!string.IsNullOrEmpty(Level.subtitle))
                city += "\n<size=60%>" + Level.subtitle + "</size>";
            cityText.text = city;
            cityText.gameObject.SetActive(true);
            cityUntil = Time.time + 3f;
        }

        float cityUntil;

        void LateUpdate()
        {
            if (cityText != null && cityText.gameObject.activeSelf && Time.time > cityUntil)
                cityText.gameObject.SetActive(false);
        }

        // ---------- События уровня ----------

        // Подарок вызывает, когда герой его коснулся. false — не засчитан (игра не идёт).
        public bool CollectGift(AyazGift gift)
        {
            if (State != GameState.Playing)
                return false;
            carried.Add(gift);
            UpdateGifts();
            AyazAudio.Play(AyazAudio.Instance?.gift);
            return true;
        }

        // Враг задел героя. side — куда отлетает герой (-1 влево, 1 вправо).
        public void HitPlayer(float side)
        {
            if (State != GameState.Playing || player.IsInvulnerable)
                return;

            player.Knockback(side);
            if (cameraFollow != null) cameraFollow.Shake(0.25f, 0.3f);
            AyazAudio.Play(AyazAudio.Instance?.hit);
            if (carried.Count > 0)
            {
                // Последний собранный подарок вылетает из мешка — его можно успеть подобрать.
                var gift = carried[carried.Count - 1];
                carried.RemoveAt(carried.Count - 1);
                gift.Drop(player.transform.position, side);
                AyazAudio.Play(AyazAudio.Instance?.giftDrop);
                UpdateGifts();
                Penalty(hitPenalty, "GIFT DROPPED!  -");
            }
            else
            {
                Penalty(hitPenaltyNoGifts, "-");
            }
        }

        // Герой упал в яму: обратно к последней ёлке, минус секунды.
        public void FallIntoPit()
        {
            if (State != GameState.Playing)
                return;
            player.ResetTo(respawnPos);
            if (cameraFollow != null) cameraFollow.Shake(0.35f, 0.4f);
            AyazAudio.Play(AyazAudio.Instance?.hit);
            Penalty(pitPenalty, "FELL!  -");
        }

        public void ReachCheckpoint(AyazCheckpoint cp)
        {
            if (State != GameState.Playing)
                return;
            if (respawnPos != cp.RespawnPoint)
                AyazAudio.Play(AyazAudio.Instance?.checkpoint);
            cp.SetLit(true);
            respawnPos = cp.RespawnPoint;
            ShowWarn("CHECKPOINT!", Color.white);
        }

        public void Win()
        {
            if (State != GameState.Playing)
                return;
            // Шанырак закрыт, пока не собраны все обычные подарки.
            if (!RequiredDone)
            {
                ShowWarn("COLLECT ALL GIFTS FIRST!", new Color(1f, 0.45f, 0.45f));
                return;
            }

            bool allGifts = BonusCollected >= bonusTotal;
            int stars = 1;
            if (allGifts) stars = 2;
            if (allGifts && timeLeft >= threeStarTime) stars = 3;

            int seconds = Mathf.CeilToInt(Mathf.Max(timeLeft, 0f));
            int levelScore = carried.Count * pointsPerGift + seconds * pointsPerSecond;
            totalScore += levelScore;
            totalStars += stars;

            string levelLine = "STARS " + stars + "/3     SCORE +" + levelScore + "  (" + seconds + " SEC LEFT)";
            AyazAudio.PlayFinal(true);

            if (!IsLastLevel)
            {
                string text = Level.title + " IS READY FOR NEW YEAR!\n\n" + levelLine
                            + "\n\nNEXT CITY: " + levels[current + 1].title;
                Finish(GameState.LevelDone, text, new Color(0.55f, 1f, 0.6f), "NEXT CITY");
                return;
            }

            // Последний город — салют и итог всего пути.
            if (fireworks != null)
                fireworks.Play(Level.goal.transform.position + new Vector3(-3f, 5f, 0f));

            int best = PlayerPrefs.GetInt(BestKey, 0);
            bool record = totalScore > best;
            if (record)
            {
                best = totalScore;
                PlayerPrefs.SetInt(BestKey, best);
                PlayerPrefs.Save();
            }

            string final = "HAPPY NEW YEAR!\nAYAZ ATA SAVED NEW YEAR IN ALL CITIES\n\n" + levelLine
                         + "\n\nTOTAL STARS " + totalStars + "/" + (levels.Length * 3)
                         + "     TOTAL SCORE " + totalScore
                         + (record ? "\nNEW RECORD!" : "\nBEST " + best);
            Finish(GameState.Won, final, new Color(0.55f, 1f, 0.6f), "PLAY AGAIN");
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing)
                return;
            AyazAudio.PlayFinal(false);
            // Повтор города: счёт и звёзды — как были на его старте.
            totalScore = scoreAtLevelStart;
            totalStars = starsAtLevelStart;
            Finish(GameState.Lost, reason, new Color(1f, 0.45f, 0.45f), "TRY AGAIN");
        }

        // ---------- Вспомогательное ----------

        void Penalty(float seconds, string prefix)
        {
            timeLeft -= seconds;
            ShowWarn(prefix + Mathf.RoundToInt(seconds) + " SEC", new Color(1f, 0.45f, 0.45f));
        }

        // Красная подсказка на 2 секунды (например, «нет снега»).
        public void ShowWarn(string text)
        {
            ShowWarn(text, new Color(1f, 0.45f, 0.45f));
        }

        void UpdateSnow()
        {
            int have = Mathf.FloorToInt(player.Snow);
            int max = Mathf.RoundToInt(player.maxSnow);
            snowText.text = "SNOW " + new string('#', have) + new string('.', Mathf.Max(0, max - have));
            snowText.color = have > 0 ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.45f, 0.45f);
        }

        void ShowWarn(string text, Color color)
        {
            warnText.text = text;
            warnText.color = color;
            warnUntil = Time.time + 2f;
        }

        void Finish(GameState state, string text, Color color, string button)
        {
            State = state;
            player.ControlsEnabled = false;
            warnText.gameObject.SetActive(false);
            cityText.gameObject.SetActive(false);
            resultText.text = text;
            resultText.color = color;
            if (resultButtonText != null) resultButtonText.text = button;
            resultPanel.SetActive(true);
        }

        int CountCarried(bool bonus)
        {
            int n = 0;
            foreach (var g in carried)
                if (g.isBonus == bonus) n++;
            return n;
        }

        void UpdateGifts()
        {
            string text = "GIFTS " + RequiredCollected + "/" + requiredTotal;
            if (bonusTotal > 0)
                text += "   BONUS " + BonusCollected + "/" + bonusTotal;
            giftText.text = text;
            giftText.color = RequiredDone ? new Color(0.55f, 1f, 0.6f) : Color.white;
            Level.goal.SetOpen(RequiredDone);
        }

        void UpdateClock()
        {
            clockText.text = MidnightClock(timeLeft);
            clockText.color = timeLeft <= hurryTime ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }

        // Сколько осталось секунд -> время на часах: 120 c -> "23:58:00", 0 -> "00:00:00".
        static string MidnightClock(float secondsLeft)
        {
            int left = Mathf.CeilToInt(Mathf.Max(secondsLeft, 0f));
            int clock = (24 * 3600 - left) % (24 * 3600);
            return string.Format("{0:00}:{1:00}:{2:00}", clock / 3600, clock / 60 % 60, clock % 60);
        }
    }
}
