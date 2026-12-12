using System.Collections.Generic;
using UnityEngine;

namespace Autopilot
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    /// <summary>所有可调数值集中在这里，方便调手感。</summary>
    public static class GameConfig
    {
        public static readonly float[] LaneX = { -4f, 0f, 4f };

        public const float PlayerY = -3.7f;
        public const float DespawnY = -8.6f;

        public const float MenuSpeed = 4.2f;

        // 碰撞盒（比视觉略小，手感更宽容）
        public const float PlayerHalfW = 0.60f;
        public const float PlayerHalfH = 1.32f;
        public const float ObstacleHalfW = 0.72f;
        public const float ObstacleHalfH = 1.34f;
        public const float PickupRadius = 0.97f;

        public const int OrbPoints = 25;
        public const int ComboMax = 5;
        public const float ComboWindow = 3.0f;

        public const float AebCost = 45f;
        public const float AebDuration = 1.5f;
        public const float AebCooldown = 2.2f;
        public const float AebSlow = 0.28f;
        public const float EnergyRegen = 11f;
        public const float EnergyPerOrb = 10f;
        public const float PickupSlow = 0.60f;
        public const float PickupSlowDuration = 3f;

        public const string PrefEndlessScore = "autopilot_endless_score";
        public const string PrefEndlessDistance = "autopilot_endless_distance";
        public const float EndlessTierLength = 150f;
        public const int StageColumns = 5;
    }

    /// <summary>
    /// 主控：状态机、难度、计分、碰撞、存档。
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;

        [Header("引用")]
        public PlayerCar Player;
        public RoadScroller Road;
        public ObstacleSpawner Spawner;
        public UIManager UI;
        public Camera Cam;
        public ScreenShake Shake;
        public AudioSource SfxSource;
        public AudioSource EngineSource;

        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<RoadPickup> Pickups = new List<RoadPickup>();

        public float Distance;
        public int OrbScore;
        public int Combo;
        public int MaxCombo;
        public float ComboTimer;
        public int BestScore { get; private set; }
        public bool NewRecord { get; private set; }

        public int Score => Mathf.FloorToInt(Distance) + OrbScore;
        public static int EndlessSelection => StageConfig.All.Length;
        public int MenuSelection { get; private set; }
        public bool IsEndless => _runSelection == EndlessSelection;
        public int StageNumber => IsEndless ? 0 : _runSelection + 1;
        public int TrafficTier { get; private set; } = 1;
        public StageConfig Traffic => StageConfig.All[TrafficTier - 1];
        public float FinishDistance => IsEndless ? float.PositiveInfinity : Traffic.Length;
        public bool HasNextStage => !IsEndless && StageNumber < StageConfig.All.Length;
        public int EndlessBestScore => PlayerPrefs.GetInt(GameConfig.PrefEndlessScore, 0);
        public int EndlessBestDistance => PlayerPrefs.GetInt(GameConfig.PrefEndlessDistance, 0);
        public float Speed { get; private set; }
        public float WorldSpeed => Speed * TimeMul;

        float TimeMul
        {
            get
            {
                if (State == GameState.GameOver || State == GameState.Victory) return 0f;
                return Player != null ? Player.TimeMul : 1f;
            }
        }

        float _deathTimer;
        bool _gameOverShown;
        float _inputLockUntil;
        int _runSelection;
        int _lastStageSelection;

        /// <summary>开局的短暂输入锁：避免"按 Space 开始"这一帧同时触发 AEB。</summary>
        public bool InputLocked => Time.unscaledTime < _inputLockUntil;

        void Awake()
        {
            I = this;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Start()
        {
            if (EngineSource && AudioFactory.Engine)
            {
                EngineSource.clip = AudioFactory.Engine;
                EngineSource.loop = true;
                EngineSource.volume = 0f;
                EngineSource.Play();
            }
            EnterMenu();
        }

        void Update()
        {
            float dt = Time.deltaTime;

            switch (State)
            {
                case GameState.Menu:
                    Speed = GameConfig.MenuSpeed;
                    HandleMenuInput();
                    break;

                case GameState.Playing:
                    TickPlaying(dt);
                    break;

                case GameState.Paused:
                    if (Input.GetKeyDown(KeyCode.Escape)) SetState(GameState.Playing);
                    else if (Input.GetKeyDown(KeyCode.R)) Restart();
                    else if (Input.GetKeyDown(KeyCode.Q)) EnterMenu();
                    break;

                case GameState.GameOver:
                    Speed = 0f;
                    if (!_gameOverShown)
                    {
                        _deathTimer += dt;
                        if (_deathTimer > 0.95f)
                        {
                            _gameOverShown = true;
                            if (UI) UI.ShowResult(false);
                        }
                    }
                    else
                    {
                        HandleResultInput();
                    }
                    break;
                case GameState.Victory:
                    if (Input.GetKeyDown(KeyCode.N) && HasNextStage) NextStage();
                    else HandleResultInput();
                    break;
            }

            UpdateEngineAudio(dt);
        }

        void HandleMenuInput()
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartEndless();
                return;
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow)) MoveSelection(-1, 0);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) MoveSelection(1, 0);
            else if (Input.GetKeyDown(KeyCode.UpArrow)) MoveSelection(0, -1);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) MoveSelection(0, 1);

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                StartGame();
        }

        void MoveSelection(int horizontal, int vertical)
        {
            int next = MenuSelection;
            if (next == EndlessSelection)
            {
                if (horizontal < 0) next = _lastStageSelection;
            }
            else if (horizontal > 0 && next % GameConfig.StageColumns == GameConfig.StageColumns - 1)
            {
                next = EndlessSelection;
            }
            else
            {
                int row = next / GameConfig.StageColumns;
                int col = next % GameConfig.StageColumns;
                row = Mathf.Clamp(row + vertical, 0, (EndlessSelection - 1) / GameConfig.StageColumns);
                col = Mathf.Clamp(col + horizontal, 0, GameConfig.StageColumns - 1);
                next = row * GameConfig.StageColumns + col;
            }

            if (next == MenuSelection) return;
            SelectMode(next);
            if (UI) UI.HighlightMenu(next);
        }

        void SelectMode(int selection)
        {
            MenuSelection = selection;
            if (selection < EndlessSelection) _lastStageSelection = selection;
        }

        void HandleResultInput()
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Restart();
            else if (Input.GetKeyDown(KeyCode.Escape)) EnterMenu();
        }

        void TickPlaying(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetState(GameState.Paused);
                return;
            }

            Distance = Mathf.Min(FinishDistance, Distance + WorldSpeed * dt);
            if (IsEndless)
            {
                int tier = Mathf.Min(StageConfig.All.Length, 1 + Mathf.FloorToInt(Distance / GameConfig.EndlessTierLength));
                if (tier != TrafficTier)
                {
                    TrafficTier = tier;
                    Speed = Traffic.Speed;
                    if (UI) UI.AnnounceEndlessTier(tier);
                    PlaySfx(AudioFactory.SpeedUp, 0.55f);
                }
            }
            if (Spawner) Spawner.SpawnDueWaves(this);

            // 连击计时
            if (Combo > 0)
            {
                ComboTimer -= dt;
                if (ComboTimer <= 0f)
                {
                    Combo = 0;
                    if (UI) UI.SetCombo(0);
                }
            }
        }

        // 玩家与道路对象都已更新到这一帧的位置，再检测碰撞与终点。
        void LateUpdate()
        {
            if (State != GameState.Playing) return;
            CheckCollisions();
            if (State != GameState.Playing || Distance < FinishDistance) return;

            SaveRecord(true);
            Speed = 0f;
            SetState(GameState.Victory);
            PlaySfx(AudioFactory.SpeedUp, 0.85f);
            if (UI) UI.ShowResult(true);
        }

        void CheckCollisions()
        {
            if (!Player) return;
            Vector2 pp = new Vector2(Player.X, GameConfig.PlayerY);
            float pw = GameConfig.PlayerHalfW, ph = GameConfig.PlayerHalfH;

            for (int i = Pickups.Count - 1; i >= 0; i--)
            {
                var pickup = Pickups[i];
                if (!pickup) continue;
                Vector2 position = pickup.transform.position;
                if ((position - pp).sqrMagnitude < GameConfig.PickupRadius * GameConfig.PickupRadius)
                    CollectPickup(i, pickup);
            }

            for (int i = Obstacles.Count - 1; i >= 0; i--)
            {
                var o = Obstacles[i];
                if (!o) continue;
                Vector2 op = o.transform.position;
                if (Mathf.Abs(op.x - pp.x) >= pw + o.HalfW ||
                    Mathf.Abs(op.y - pp.y) >= ph + o.HalfH)
                    continue;

                if (Player.ConsumeShield())
                {
                    Obstacles.RemoveAt(i);
                    Destroy(o.gameObject);
                    PlaySfx(AudioFactory.CollectHigh, 0.7f);
                    if (Shake) Shake.Shake(0.18f, 0.2f);
                    if (UI) UI.FloatText("护盾已抵挡碰撞", RoadPickup.Tint(PickupKind.Shield));
                    continue;
                }

                Crash(o.Kind);
                return;
            }
        }

        void CollectPickup(int index, RoadPickup pickup)
        {
            Pickups.RemoveAt(index);
            pickup.Consume();
            if (pickup.Kind == PickupKind.Data)
            {
                CollectDataOrb();
                return;
            }

            string message;
            switch (pickup.Kind)
            {
                case PickupKind.Shield:
                    Player.GrantShield();
                    message = "护盾  ·  抵挡一次碰撞";
                    break;
                case PickupKind.Battery:
                    Player.RechargeAeb();
                    message = "充能  ·  AEB 回满";
                    break;
                default:
                    Player.GrantSlow();
                    message = "缓速  ·  3 秒";
                    break;
            }

            PlaySfx(AudioFactory.CollectHigh, 0.65f);
            if (UI) UI.FloatText(message, RoadPickup.Tint(pickup.Kind));
        }

        void CollectDataOrb()
        {
            Combo = Mathf.Min(GameConfig.ComboMax, Combo + 1);
            ComboTimer = GameConfig.ComboWindow;

            int pts = GameConfig.OrbPoints * Combo;
            OrbScore += pts;
            MaxCombo = Mathf.Max(MaxCombo, Combo);

            if (Player) Player.Energy = Mathf.Min(100f, Player.Energy + GameConfig.EnergyPerOrb);

            PlaySfx(Combo >= 3 ? AudioFactory.CollectHigh : AudioFactory.Collect, 0.55f);
            if (Combo == 3) PlaySfx(AudioFactory.Combo, 0.4f);
            if (UI)
            {
                UI.SetCombo(Combo);
                UI.FloatText("+" + pts, pts >= 100 ? new Color(1f, 0.82f, 0.25f) : new Color(0.45f, 0.98f, 1f));
            }
        }

        static string StageRecordKey(int stage) => $"autopilot_stage_{stage}_score";
        static string StageClearKey(int stage) => $"autopilot_stage_{stage}_clear";
        public int StageBestScore(int stage) => PlayerPrefs.GetInt(StageRecordKey(stage), 0);
        public bool IsStageCleared(int stage) => PlayerPrefs.GetInt(StageClearKey(stage), 0) == 1;

        void SaveRecord(bool cleared)
        {
            NewRecord = Score > BestScore;
            if (NewRecord)
            {
                BestScore = Score;
                PlayerPrefs.SetInt(IsEndless ? GameConfig.PrefEndlessScore : StageRecordKey(StageNumber), BestScore);
            }
            if (IsEndless)
            {
                int distance = Mathf.FloorToInt(Distance);
                if (distance > EndlessBestDistance) PlayerPrefs.SetInt(GameConfig.PrefEndlessDistance, distance);
            }
            else if (cleared) PlayerPrefs.SetInt(StageClearKey(StageNumber), 1);
            PlayerPrefs.Save();
        }

        void Crash(ObstacleKind kind)
        {
            SaveRecord(false);
            _deathTimer = 0f;
            _gameOverShown = false;

            if (Player) Player.OnCrash();
            if (Shake) Shake.Shake(0.62f, 0.55f);
            PlaySfx(AudioFactory.Crash, 0.9f);
            if (EngineSource) EngineSource.Stop();

            ExplosionFX.Spawn(Player ? Player.transform.position : new Vector3(0f, GameConfig.PlayerY, 0f), PlayerColor(kind));

            SetState(GameState.GameOver);
            if (UI) UI.HideHud();
        }

        static Color PlayerColor(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.Car0: return new Color(1f, 0.36f, 0.4f);
                case ObstacleKind.Car1: return new Color(1f, 0.6f, 0.25f);
                case ObstacleKind.Car2: return new Color(0.66f, 0.45f, 0.95f);
                case ObstacleKind.Truck: return new Color(0.85f, 0.85f, 0.9f);
                default: return new Color(0.95f, 0.75f, 0.35f);
            }
        }

        // ---------------- 流程 ----------------
        public void StartGame() => StartRun(MenuSelection);

        public void StartStage(int stage)
        {
            if (stage >= 1 && stage <= StageConfig.All.Length) StartRun(stage - 1);
        }

        public void StartEndless() => StartRun(EndlessSelection);

        public void NextStage()
        {
            if (State == GameState.Victory && HasNextStage) StartStage(StageNumber + 1);
        }

        void StartRun(int selection)
        {
            ClearWorld();
            _runSelection = selection;
            SelectMode(selection);
            Distance = 0f;
            TrafficTier = IsEndless ? 1 : StageNumber;
            Speed = Traffic.Speed;
            BestScore = IsEndless ? EndlessBestScore : StageBestScore(StageNumber);
            OrbScore = 0;
            Combo = 0;
            MaxCombo = 0;
            ComboTimer = 0f;
            NewRecord = false;
            _deathTimer = 0f;
            _gameOverShown = false;
            _inputLockUntil = Time.unscaledTime + 0.22f;

            if (Player) Player.Respawn();
            if (UI) { UI.ShowHud(); UI.SetCombo(0); }
            if (EngineSource) { if (!EngineSource.isPlaying) EngineSource.Play(); }

            SetState(GameState.Playing);
            if (Spawner) Spawner.ResetRun(IsEndless ? 0 : selection);
            if (UI)
            {
                if (IsEndless) UI.AnnounceEndlessTier(TrafficTier);
                else UI.AnnounceStage(StageNumber, Traffic.Length);
            }
            PlaySfx(AudioFactory.Click, 0.6f);
        }

        public void Restart()
        {
            StartRun(_runSelection);
        }

        /// <summary>仅供自动演示/测试使用：立即触发一次撞击。</summary>
        public void DebugCrash()
        {
            if (State == GameState.Playing) Crash(ObstacleKind.Car0);
        }

        /// <summary>仅供自动演示/测试使用。</summary>
        public void DebugPause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
        }

        /// <summary>仅供自动演示/测试使用。</summary>
        public void DebugResume()
        {
            if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void EnterMenu()
        {
            ClearWorld();
            Distance = 0f;
            OrbScore = 0;
            Combo = 0;
            Speed = GameConfig.MenuSpeed;
            _gameOverShown = false;
            if (Player) Player.Respawn();
            if (UI) UI.ShowMenu();
            if (EngineSource) { if (!EngineSource.isPlaying) EngineSource.Play(); }
            SetState(GameState.Menu);
        }

        void SetState(GameState s)
        {
            State = s;
            if (UI) UI.SetState(s);
            if (s == GameState.Paused && UI) UI.ShowPause();
            if (s == GameState.Playing && UI) UI.HidePause();
        }

        void ClearWorld()
        {
            for (int i = 0; i < Obstacles.Count; i++) if (Obstacles[i]) Destroy(Obstacles[i].gameObject);
            Obstacles.Clear();
            for (int i = 0; i < Pickups.Count; i++) if (Pickups[i]) Destroy(Pickups[i].gameObject);
            Pickups.Clear();
        }

        // ---------------- 音频 ----------------
        public void PlaySfx(AudioClip clip, float vol = 0.7f)
        {
            if (!clip || !SfxSource) return;
            SfxSource.PlayOneShot(clip, vol);
        }

        void UpdateEngineAudio(float dt)
        {
            if (!EngineSource || !EngineSource.isPlaying) return;
            float target = 0f;
            float pitch = 1f;
            if (State == GameState.Playing)
            {
                var stages = StageConfig.All;
                float t = Mathf.InverseLerp(stages[0].Speed, stages[stages.Length - 1].Speed, Speed);
                target = Mathf.Lerp(0.11f, 0.26f, t);
                pitch = Mathf.Lerp(0.85f, 1.55f, t);
                if (Player && Player.TimeMul < 0.9f) { target *= 0.6f; pitch *= 0.8f; }
            }
            else if (State == GameState.Menu)
            {
                target = 0.06f;
                pitch = 0.8f;
            }
            EngineSource.volume = Mathf.MoveTowards(EngineSource.volume, target, dt * 0.6f);
            EngineSource.pitch = Mathf.MoveTowards(EngineSource.pitch, pitch, dt * 1.2f);
        }
    }
}
