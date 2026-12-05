using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    public enum GameState { Menu, Playing, Won, Lost }

    // Игровой цикл: стартовый экран -> игра с часами до полуночи -> победа или поражение -> заново.
    // Главное правило: время = здоровье. Всё плохое отнимает секунды до 00:00.
    public class AyazGame : MonoBehaviour
    {
        public static AyazGame Instance { get; private set; }

        [Header("Игрок")]
        public AyazPlayer player;

        [Header("Время")]
        [Tooltip("Сколько секунд до полуночи даётся на уровень.")]
        public float timeLimit = 120f;
        [Tooltip("За сколько секунд до 00:00 часы краснеют.")]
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

        [Header("Уровень")]
        [Tooltip("Все подарки уровня. Шанырак откроется, когда собраны все обычные (не бонусные).")]
        public AyazGift[] gifts;
        public AyazGoal goal;
        public AyazSnowman[] snowmen;
        public AyazCheckpoint[] checkpoints;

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

        public GameState State { get; private set; }

        float timeLeft;
        float warnUntil;
        Vector3 playerStart;
        Vector3 respawnPos;
        int requiredTotal;
        int bonusTotal;

        // Подарки в мешке, по порядку сбора: при ударе выпадает последний.
        readonly List<AyazGift> carried = new List<AyazGift>();

        int RequiredCollected => CountCarried(false);
        int BonusCollected => CountCarried(true);
        bool RequiredDone => RequiredCollected >= requiredTotal;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            playerStart = player.transform.position;
            foreach (var gift in gifts)
            {
                if (gift.isBonus) bonusTotal++;
                else requiredTotal++;
            }
            ShowMenu();
        }

        void Update()
        {
            // Enter работает вместо кнопок «Играть» и «Ещё раз».
            var kb = Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (enter && State == GameState.Menu)
                StartGame();
            else if (enter && (State == GameState.Won || State == GameState.Lost))
                Restart();

            if (State != GameState.Playing)
                return;

            timeLeft -= Time.deltaTime;
            UpdateClock();
            UpdateSnow();
            warnText.gameObject.SetActive(Time.time < warnUntil);
            if (timeLeft <= 0f)
                Lose("MIDNIGHT!\nNEW YEAR DID NOT COME");
        }

        void ShowMenu()
        {
            State = GameState.Menu;
            player.ControlsEnabled = false;
            startPanel.SetActive(true);
            hudPanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        // Кнопка «Играть».
        public void StartGame()
        {
            State = GameState.Playing;
            timeLeft = timeLimit;
            warnUntil = 0f;
            respawnPos = playerStart;
            carried.Clear();
            foreach (var gift in gifts)
                gift.ResetGift();
            foreach (var snowman in snowmen)
                snowman.ResetSnowman();
            foreach (var cp in checkpoints)
                cp.SetLit(false);
            AyazSnowBlock.ClearAll();
            AyazSnowball.ClearAll();
            if (fireworks != null) fireworks.Stop();
            player.RefillSnow();
            UpdateSnow();
            goal.SetOpen(false);
            UpdateGifts();
            warnText.gameObject.SetActive(false);
            player.ControlsEnabled = true;
            startPanel.SetActive(false);
            resultPanel.SetActive(false);
            hudPanel.SetActive(true);
            UpdateClock();
        }

        // Кнопка «Ещё раз»: герой на старт, всё заново.
        public void Restart()
        {
            player.ResetTo(playerStart);
            StartGame();
        }

        // ---------- События уровня ----------

        // Подарок вызывает, когда герой его коснулся. false — не засчитан (игра не идёт).
        public bool CollectGift(AyazGift gift)
        {
            if (State != GameState.Playing)
                return false;
            carried.Add(gift);
            UpdateGifts();
            return true;
        }

        // Враг задел героя. side — куда отлетает герой (-1 влево, 1 вправо).
        public void HitPlayer(float side)
        {
            if (State != GameState.Playing || player.IsInvulnerable)
                return;

            player.Knockback(side);
            if (cameraFollow != null) cameraFollow.Shake(0.25f, 0.3f);
            if (carried.Count > 0)
            {
                // Последний собранный подарок вылетает из мешка — его можно успеть подобрать.
                var gift = carried[carried.Count - 1];
                carried.RemoveAt(carried.Count - 1);
                gift.Drop(player.transform.position, side);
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
            Penalty(pitPenalty, "FELL!  -");
        }

        public void ReachCheckpoint(AyazCheckpoint cp)
        {
            if (State != GameState.Playing)
                return;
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

            bool allGifts = RequiredDone && BonusCollected >= bonusTotal;
            int stars = 1;
            if (allGifts) stars = 2;
            if (allGifts && timeLeft >= threeStarTime) stars = 3;

            int seconds = Mathf.CeilToInt(Mathf.Max(timeLeft, 0f));
            int score = carried.Count * pointsPerGift + seconds * pointsPerSecond;

            if (fireworks != null)
                fireworks.Play(goal.transform.position + new Vector3(-3f, 5f, 0f));

            string text = "HAPPY NEW YEAR!\nAYAZ ATA MADE IT IN TIME\n\n"
                        + "STARS " + stars + "/3\n"
                        + "SCORE " + score + "  (" + seconds + " SEC LEFT)";
            Finish(GameState.Won, text, new Color(0.55f, 1f, 0.6f));
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing)
                return;
            Finish(GameState.Lost, reason, new Color(1f, 0.45f, 0.45f));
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

        void Finish(GameState state, string text, Color color)
        {
            State = state;
            player.ControlsEnabled = false;
            warnText.gameObject.SetActive(false);
            resultText.text = text;
            resultText.color = color;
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
            goal.SetOpen(RequiredDone);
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
