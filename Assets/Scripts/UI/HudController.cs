using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SkylineEscape
{
    /// <summary>Gameplay HUD + end-of-run panels. Subscribes to events; never polls gameplay objects.</summary>
    public class HudController : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text coinText;
        [SerializeField] TMP_Text distanceText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] Button pauseButton;

        [Header("Power-up icons (one Image per type, set fillAmount = remaining/duration)")]
        [SerializeField] List<PowerUpIcon> powerUpIcons;

        [Header("Panels")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] GameObject levelCompletePanel;
        [SerializeField] TMP_Text gameOverScoreText;
        [SerializeField] TMP_Text completeScoreText;
        [SerializeField] Button resumeButton, replayButtonPause, replayButtonOver, replayButtonWin, nextButton;

        [System.Serializable]
        public class PowerUpIcon { public PowerUpType type; public Image fill; }

        readonly Dictionary<PowerUpType, float> durations = new Dictionary<PowerUpType, float>();

        void OnEnable()
        {
            GameEvents.ScoreChanged += OnScore;
            GameEvents.DistanceChanged += OnDistance;
            GameEvents.CoinsCollected += OnCoin;
            GameEvents.StateChanged += OnState;
            GameEvents.PowerUpStarted += OnPowerStart;
            GameEvents.PowerUpEnded += OnPowerEnd;
        }

        void OnDisable()
        {
            GameEvents.ScoreChanged -= OnScore;
            GameEvents.DistanceChanged -= OnDistance;
            GameEvents.CoinsCollected -= OnCoin;
            GameEvents.StateChanged -= OnState;
            GameEvents.PowerUpStarted -= OnPowerStart;
            GameEvents.PowerUpEnded -= OnPowerEnd;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            if (pauseButton) pauseButton.onClick.AddListener(gm.Pause);
            if (resumeButton) resumeButton.onClick.AddListener(gm.Resume);
            foreach (var b in new[] { replayButtonPause, replayButtonOver, replayButtonWin })
                if (b) b.onClick.AddListener(gm.Replay);
            if (nextButton) nextButton.onClick.AddListener(gm.NextLevel);
            foreach (var i in powerUpIcons) if (i.fill) i.fill.gameObject.SetActive(false);
            ShowPanels(GameState.Running);
        }

        void Update()
        {
            var pu = PowerUpManager.Instance;
            if (pu == null) return;
            foreach (var i in powerUpIcons)
            {
                if (!i.fill || !i.fill.gameObject.activeSelf) continue;
                float d = durations.TryGetValue(i.type, out var v) ? v : 1f;
                i.fill.fillAmount = pu.Remaining(i.type) / d;
            }

            var gm = GameManager.Instance;
            if (objectiveText && gm.Level != null && gm.State == GameState.Running)
                objectiveText.text = ObjectiveLabel(gm);
        }

        static string ObjectiveLabel(GameManager gm)
        {
            var l = gm.Level;
            switch (l.Objective)
            {
                case ObjectiveType.Coins: return $"Coins {gm.RunCoins}/{l.target:0}";
                case ObjectiveType.Time: return $"Survive {Mathf.Max(0, l.target - gm.RunTime):0}s";
                default: return $"{gm.Distance:0}/{l.target:0} m";
            }
        }

        void OnScore(int s) { if (scoreText) scoreText.text = s.ToString("N0"); }
        void OnDistance(float d) { if (distanceText) distanceText.text = $"{d:0} m"; }
        void OnCoin(int _) { if (coinText) coinText.text = GameManager.Instance.RunCoins.ToString(); }

        void OnPowerStart(PowerUpType t, float dur)
        {
            durations[t] = dur;
            foreach (var i in powerUpIcons) if (i.type == t && i.fill) i.fill.gameObject.SetActive(true);
        }

        void OnPowerEnd(PowerUpType t)
        {
            foreach (var i in powerUpIcons) if (i.type == t && i.fill) i.fill.gameObject.SetActive(false);
        }

        void OnState(GameState s) => ShowPanels(s);

        void ShowPanels(GameState s)
        {
            if (pausePanel) pausePanel.SetActive(s == GameState.Paused);
            if (gameOverPanel) gameOverPanel.SetActive(s == GameState.GameOver);
            if (levelCompletePanel) levelCompletePanel.SetActive(s == GameState.LevelComplete);
            var gm = GameManager.Instance;
            if (s == GameState.GameOver && gameOverScoreText) gameOverScoreText.text = $"Score {gm.Score:N0}";
            if (s == GameState.LevelComplete && completeScoreText) completeScoreText.text = $"Score {gm.Score:N0}";
        }
    }
}
