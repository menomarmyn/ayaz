using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    public enum GameState { Menu, Playing, Won, Lost }

    // Игровой цикл: стартовый экран -> игра с часами до полуночи -> победа или поражение -> заново.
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

        [Header("Подарки")]
        [Tooltip("Все подарки уровня. Шанырак откроется, когда собраны все.")]
        public AyazGift[] gifts;
        public AyazGoal goal;

        [Header("Враги")]
        public AyazSnowman[] snowmen;

        [Header("Экраны")]
        public GameObject startPanel;
        public GameObject hudPanel;
        public GameObject resultPanel;
        public TextMeshProUGUI clockText;
        public TextMeshProUGUI giftText;
        public TextMeshProUGUI warnText;
        public TextMeshProUGUI resultText;

        public GameState State { get; private set; }

        float timeLeft;
        int giftsCollected;
        float warnUntil;
        Vector3 playerStart;

        bool AllGiftsCollected => giftsCollected >= gifts.Length;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            playerStart = player.transform.position;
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
            warnText.gameObject.SetActive(Time.time < warnUntil);
            if (timeLeft <= 0f)
                Lose("MIDNIGHT!\nTOO LATE");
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
            giftsCollected = 0;
            warnUntil = 0f;
            foreach (var gift in gifts)
                gift.ResetGift();
            foreach (var snowman in snowmen)
                snowman.ResetSnowman();
            goal.SetOpen(false);
            UpdateGifts();
            warnText.gameObject.SetActive(false);
            player.ControlsEnabled = true;
            startPanel.SetActive(false);
            resultPanel.SetActive(false);
            hudPanel.SetActive(true);
            UpdateClock();
        }

        // Кнопка «Ещё раз»: герой на старт, время заново.
        public void Restart()
        {
            player.ResetTo(playerStart);
            StartGame();
        }

        // Подарок вызывает, когда герой его коснулся. false — подарок не засчитан (игра не идёт).
        public bool CollectGift()
        {
            if (State != GameState.Playing)
                return false;
            giftsCollected++;
            UpdateGifts();
            if (AllGiftsCollected)
                goal.SetOpen(true);
            return true;
        }

        public void Win()
        {
            if (State != GameState.Playing)
                return;
            // Шанырак закрыт, пока не собраны все подарки: подсказка на 2 секунды.
            if (!AllGiftsCollected)
            {
                ShowWarn("COLLECT ALL GIFTS FIRST!");
                return;
            }
            Finish(GameState.Won, "YOU MADE IT!\nNEW YEAR IS SAVED", new Color(0.55f, 1f, 0.6f));
        }

        // Враг задел героя: минус секунды до полуночи.
        public void Penalty(float seconds)
        {
            if (State != GameState.Playing)
                return;
            timeLeft -= seconds;
            ShowWarn("-" + Mathf.RoundToInt(seconds) + " SEC");
        }

        void ShowWarn(string text)
        {
            warnText.text = text;
            warnUntil = Time.time + 2f;
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing)
                return;
            Finish(GameState.Lost, reason, new Color(1f, 0.45f, 0.45f));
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

        void UpdateGifts()
        {
            giftText.text = "GIFTS " + giftsCollected + "/" + gifts.Length;
            giftText.color = AllGiftsCollected ? new Color(0.55f, 1f, 0.6f) : Color.white;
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
