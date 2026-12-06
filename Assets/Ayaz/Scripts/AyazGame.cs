using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AyazAta
{
    public enum GameState { Menu, Playing, LevelDone, Won, Lost }

    public class AyazGame : MonoBehaviour
    {
        public static AyazGame Instance { get; private set; }

        [Header("Игрок")]
        public AyazPlayer player;

        [Header("Уровни по порядку")]
        public AyazLevel[] levels;

        [Header("Время")]
        public float hurryTime = 15f;

        [Header("Урон (секунды)")]
        public float hitPenalty = 5f;
        public float hitPenaltyNoGifts = 7f;
        public float pitPenalty = 8f;

        [Header("Итог уровня")]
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
        public GameObject touchPanel;
        public AyazLocText[] soundLabels;
        public UnityEngine.UI.Image[] snowCells;
        public TextMeshProUGUI menuBestText;
        public AyazIntro intro;
        public TextMeshProUGUI cityBadge;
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

        readonly List<AyazGift> carried = new List<AyazGift>();

        AyazLevel Level => levels[current];
        bool IsLastLevel => current >= levels.Length - 1;
        int RequiredCollected => CountCarried(false);
        int BonusCollected => CountCarried(true);
        bool BossAlive => Level.boss != null && !Level.boss.Defeated;
        bool RequiredDone => RequiredCollected >= requiredTotal && !BossAlive;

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
            var kb = Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (touchPanel != null)
            {
                bool show = touchDevice && State == GameState.Playing && !Paused;
                if (touchPanel.activeSelf != show) touchPanel.SetActive(show);
            }

            if (kb != null && kb.mKey.wasPressedThisFrame)
                ToggleSound();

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

            if (kb != null && State == GameState.Playing)
            {
                if (kb.f9Key.wasPressedThisFrame && current + 1 < levels.Length)
                {
                    StartLevel(current + 1);
                    return;
                }
                if (kb.f10Key.wasPressedThisFrame)
                {
                    StartLevel(levels.Length - 1);
                    return;
                }
            }

            if (enter && State == GameState.Menu)
                StartGame();
            else if (enter && (State == GameState.LevelDone || State == GameState.Won || State == GameState.Lost))
                Restart();

            if (State != GameState.Playing)
                return;

            timeLeft -= Time.deltaTime;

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
                Lose(AyazLoc.F("MIDNIGHT!\nNEW YEAR DID NOT COME TO {0}", L(Level.title)));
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
            RefreshMenuBest();
        }

        public void RefreshMenuBest()
        {
            if (menuBestText == null)
                return;
            int best = PlayerPrefs.GetInt(BestKey, 0);
            menuBestText.text = best > 0 ? AyazLoc.F("BEST {0}", best) : "";
        }

        public void StartGame()
        {
            if (intro != null && !AyazIntro.Seen)
            {
                startPanel.SetActive(false);
                intro.Show(BeginGame);
                return;
            }
            BeginGame();
        }

        public void ShowIntro()
        {
            startPanel.SetActive(false);
            intro.Show(ShowMenu);
        }

        void BeginGame()
        {
            totalScore = 0;
            totalStars = 0;
            StartLevel(0);
        }

        public void Pause()
        {
            if (Paused || State != GameState.Playing)
                return;
            Paused = true;
            Time.timeScale = 0f;
            player.ControlsEnabled = false;
            pausePanel.SetActive(true);
        }

        public void Resume()
        {
            Paused = false;
            Time.timeScale = 1f;
            pausePanel.SetActive(false);
            if (State == GameState.Playing)
                player.ControlsEnabled = true;
        }

        public void RestartCity()
        {
            Resume();
            totalScore = scoreAtLevelStart;
            totalStars = starsAtLevelStart;
            StartLevel(current);
        }

        public void QuitToMenu()
        {
            Resume();
            ShowLevel(0);
            ShowMenu();
        }

        public void Restart()
        {
            if (State == GameState.LevelDone)
                StartLevel(current + 1);
            else if (State == GameState.Lost)
                StartLevel(current);
            else
                StartGame();
        }

        void ShowLevel(int index)
        {
            current = index;
            for (int i = 0; i < levels.Length; i++)
                levels[i].gameObject.SetActive(i == index);
            player.ResetTo(Level.playerStart.position);
            if (cameraFollow != null)
            {
                cameraFollow.Snap();
                var cam = cameraFollow.GetComponent<Camera>();
                if (cam != null) cam.backgroundColor = Level.sky;
            }
            if (cityBadge != null) cityBadge.text = L(Level.title);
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
            if (Level.boss != null)
                Level.boss.ResetBoss();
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

            string city = (current + 1) + "/" + levels.Length + "  " + L(Level.title);
            if (!string.IsNullOrEmpty(Level.subtitle))
                city += "\n<size=60%>" + L(Level.subtitle) + "</size>";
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

        public bool CollectGift(AyazGift gift)
        {
            if (State != GameState.Playing)
                return false;
            carried.Add(gift);
            UpdateGifts();
            AyazAudio.Play(AyazAudio.Instance?.gift);
            AyazFX.Popup(gift.transform.position + Vector3.up * 0.6f, "+" + pointsPerGift + (gift.isBonus ? " " + AyazLoc.T("   BONUS ").Trim() : ""), new Color(1f, 0.85f, 0.3f));
            AyazFX.Punch(giftText.transform.parent);
            AyazFX.HitStop(0.03f);
            return true;
        }

        public void HitPlayer(float side)
        {
            if (State != GameState.Playing || player.IsInvulnerable)
                return;

            player.Knockback(side);
            if (cameraFollow != null) cameraFollow.Shake(0.25f, 0.3f);
            AyazFX.Flash(player.Renderers);
            AyazFX.HurtSpark(player.transform.position);
            AyazFX.HitStop(AyazFX.Instance != null ? AyazFX.Instance.hitStopHurt : 0.07f);
            AyazAudio.Play(AyazAudio.Instance?.hit);
            if (carried.Count > 0)
            {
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
            ShowWarn(L("CHECKPOINT!"), Color.white);
        }

        public void Win()
        {
            if (State != GameState.Playing)
                return;

            if (!RequiredDone)
            {
                ShowWarn(L(BossAlive ? "DEFEAT ZHALMAUYZ KEMPIR FIRST!" : "COLLECT ALL GIFTS FIRST!"), new Color(1f, 0.45f, 0.45f));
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

            string levelLine = AyazLoc.F("STARS {0}/3     SCORE +{1}  ({2} SEC LEFT)", stars, levelScore, seconds);
            AyazAudio.PlayFinal(true);

            if (!IsLastLevel)
            {
                string text = AyazLoc.F("{0} IS READY FOR NEW YEAR!", L(Level.title)) + "\n\n" + levelLine
                            + "\n\n" + AyazLoc.F("NEXT CITY: {0}", L(levels[current + 1].title));
                Finish(GameState.LevelDone, text, new Color(0.55f, 1f, 0.6f), L("NEXT CITY"));
                return;
            }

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

            string final = L("HAPPY NEW YEAR!\nAYAZ ATA SAVED NEW YEAR IN ALL CITIES") + "\n\n" + levelLine
                         + "\n\n" + AyazLoc.F("TOTAL STARS {0}/{1}     TOTAL SCORE {2}", totalStars, levels.Length * 3, totalScore)
                         + "\n" + (record ? L("NEW RECORD!") : AyazLoc.F("BEST {0}", best));
            Finish(GameState.Won, final, new Color(0.55f, 1f, 0.6f), L("PLAY AGAIN"));
        }

        public void Lose(string reason)
        {
            if (State != GameState.Playing)
                return;
            AyazAudio.PlayFinal(false);

            totalScore = scoreAtLevelStart;
            totalStars = starsAtLevelStart;
            Finish(GameState.Lost, reason, new Color(1f, 0.45f, 0.45f), L("TRY AGAIN"));
        }

        static string L(string en) => AyazLoc.T(en);

        public void SetLanguage(int index)
        {
            AyazLoc.Lang = index;
            RefreshMenuBest();
        }

        public void ToggleSound()
        {
            bool muted = AudioListener.volume > 0f;
            AudioListener.volume = muted ? 0f : 1f;
            if (soundLabels == null)
                return;
            foreach (var label in soundLabels)
                if (label != null)
                    label.Set(muted ? "SOUND: OFF (M)" : "SOUND: ON (M)");
        }

        void Penalty(float seconds, string prefix)
        {
            timeLeft -= seconds;
            ShowWarn(L(prefix) + Mathf.RoundToInt(seconds) + L(" SEC"), new Color(1f, 0.45f, 0.45f));
        }

        public void ShowWarn(string text)
        {
            ShowWarn(L(text), new Color(1f, 0.45f, 0.45f));
        }

        void UpdateSnow()
        {
            float snow = player.Snow;
            bool empty = snow < 1f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            if (snowCells == null || snowCells.Length == 0)
            {
                int have = Mathf.FloorToInt(snow);
                int max = Mathf.RoundToInt(player.maxSnow);
                snowText.text = L("SNOW ") + new string('#', have) + new string('.', Mathf.Max(0, max - have));
            }
            else
            {
                for (int i = 0; i < snowCells.Length; i++)
                {
                    float fill = Mathf.Clamp01(snow - i);
                    var cell = snowCells[i];
                    cell.fillAmount = fill;
                    cell.color = fill >= 1f ? new Color(0.85f, 0.95f, 1f) : new Color(0.5f, 0.7f, 0.95f, 0.85f);
                    var back = cell.transform.parent.GetComponent<UnityEngine.UI.Image>();
                    if (back != null)
                        back.color = empty ? Color.Lerp(new Color(0.45f, 0.1f, 0.12f, 0.9f), new Color(0.9f, 0.25f, 0.25f, 0.9f), pulse) : new Color(0.08f, 0.12f, 0.25f, 0.85f);
                }
            }
            snowText.color = empty ? Color.Lerp(new Color(1f, 0.45f, 0.45f), Color.white, pulse * 0.4f) : new Color(0.75f, 0.9f, 1f);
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

        public void OnBossChanged()
        {
            UpdateGifts();
            if (Level.boss != null && Level.boss.Defeated)
                ShowWarn(L("ZHALMAUYZ KEMPIR IS DEFEATED! RUN TO THE SHANYRAK!"), new Color(0.55f, 1f, 0.6f));
        }

        void UpdateGifts()
        {
            string text = L("GIFTS ") + RequiredCollected + "/" + requiredTotal;
            if (bonusTotal > 0)
                text += L("   BONUS ") + BonusCollected + "/" + bonusTotal;
            if (Level.boss != null)
                text = Level.boss.Defeated
                    ? L("KEMPIR DEFEATED!  ") + text
                    : L("KEMPIR ") + new string('#', Level.boss.Health) + new string('-', Level.boss.maxHealth - Level.boss.Health) + "  " + text;
            giftText.text = text;
            giftText.color = RequiredDone ? new Color(0.55f, 1f, 0.6f) : Color.white;
            Level.goal.SetOpen(RequiredDone);
        }

        void UpdateClock()
        {
            clockText.text = MidnightClock(timeLeft);
            clockText.color = timeLeft <= hurryTime ? new Color(1f, 0.45f, 0.45f) : Color.white;
            float pulse = timeLeft <= hurryTime && State == GameState.Playing ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f;
            clockText.transform.parent.localScale = new Vector3(pulse, pulse, 1f);
        }

        static string MidnightClock(float secondsLeft)
        {
            int left = Mathf.CeilToInt(Mathf.Max(secondsLeft, 0f));
            int clock = (24 * 3600 - left) % (24 * 3600);
            return string.Format("{0:00}:{1:00}:{2:00}", clock / 3600, clock / 60 % 60, clock % 60);
        }
    }
}
