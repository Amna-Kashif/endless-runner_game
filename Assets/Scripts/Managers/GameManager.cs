using UnityEngine;

namespace SkylineEscape
{
    /// <summary>Owns run state: speed ramp, score, distance, objectives, win/lose.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] int startLevel = 1;
        [SerializeField] float scorePerMetre = 10f;

        public GameState State { get; private set; } = GameState.Boot;
        public LevelDefinition Level { get; private set; }
        public float Speed { get; private set; }
        public float Distance { get; private set; }
        public float RunTime { get; private set; }
        public int Score { get; private set; }
        public int RunCoins { get; private set; }
        public float SpeedMultiplier { get; set; } = 1f;   // SpeedBoost power-up
        public int ScoreMultiplier { get; set; } = 1;      // ScoreMultiplier power-up
        public int CoinMultiplier { get; set; } = 1;       // DoubleCoins power-up

        float scoreAccum;

        void Awake() => Instance = this;

        void OnEnable()
        {
            GameEvents.CoinsCollected += OnCoin;
            GameEvents.PlayerCrashed += OnCrash;
        }

        void OnDisable()
        {
            GameEvents.CoinsCollected -= OnCoin;
            GameEvents.PlayerCrashed -= OnCrash;
        }

        void Start() => StartLevel(PlayerPrefs.GetInt("selectedLevel", startLevel));

        public void StartLevel(int id)
        {
            Level = LevelDatabase.Get(id);
            if (Level == null) { Debug.LogError("No level data found (Resources/Data/levels.json)."); return; }
            Speed = Level.baseSpeed;
            Distance = RunTime = scoreAccum = 0f;
            Score = RunCoins = 0;
            SpeedMultiplier = 1f; ScoreMultiplier = 1; CoinMultiplier = 1;
            Time.timeScale = 1f;
            SetState(GameState.Running);
        }

        void Update()
        {
            if (State != GameState.Running) return;

            Speed = Mathf.Min(Speed + Level.acceleration * Time.deltaTime, Level.maxSpeed);
            float v = Speed * SpeedMultiplier;
            Distance += v * Time.deltaTime;
            RunTime += Time.deltaTime;

            scoreAccum += v * Time.deltaTime * scorePerMetre * 0.1f * ScoreMultiplier;
            int add = (int)scoreAccum;
            if (add > 0) { scoreAccum -= add; Score += add; GameEvents.RaiseScore(Score); }
            GameEvents.RaiseDistance(Distance);

            if (ObjectiveMet()) Complete();
        }

        /// <summary>Current forward speed in m/s including boosts.</summary>
        public float EffectiveSpeed => Speed * SpeedMultiplier;

        bool ObjectiveMet()
        {
            switch (Level.Objective)
            {
                case ObjectiveType.Distance: return Distance >= Level.target;
                case ObjectiveType.Coins: return RunCoins >= Level.target;
                case ObjectiveType.Time: return RunTime >= Level.target;
            }
            return false;
        }

        void OnCoin(int n)
        {
            RunCoins += n * CoinMultiplier;
            Score += 5 * n * ScoreMultiplier;
            GameEvents.RaiseScore(Score);
        }

        void OnCrash()
        {
            if (State != GameState.Running) return;
            SaveManager.Instance?.AddCurrency(RunCoins);
            SaveManager.Instance?.Flush();
            SetState(GameState.GameOver);
        }

        void Complete()
        {
            int stars = 0;
            foreach (int s in Level.starScores) if (Score >= s) stars++;
            stars = Mathf.Max(1, stars); // finishing always earns one star
            if (SaveManager.Instance)
            {
                SaveManager.Instance.AddCurrency(RunCoins);
                SaveManager.Instance.RecordLevel(Level.id, stars, Score);
            }
            SetState(GameState.LevelComplete);
        }

        public void Pause() { if (State == GameState.Running) { Time.timeScale = 0f; SetState(GameState.Paused); } }
        public void Resume() { if (State == GameState.Paused) { Time.timeScale = 1f; SetState(GameState.Running); } }
        public void Replay() => UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);

        public void NextLevel()
        {
            PlayerPrefs.SetInt("selectedLevel", Level.id + 1);
            Replay();
        }

        void SetState(GameState s) { State = s; GameEvents.RaiseState(s); }

        void OnApplicationPause(bool paused) { if (paused) Pause(); }
    }
}
