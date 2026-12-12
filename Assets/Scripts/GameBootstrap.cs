using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 自举入口：整个场景（摄像机、路面、玩家、生成器、UI、音频）全部由代码搭建，
    /// 场景文件里只需要这一个组件。即使场景为空也能正常运行。
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (GameManager.I != null) return;
            if (FindObjectOfType<GameBootstrap>() != null) return;
            var go = new GameObject("AUTOPILOT");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (GameManager.I != null) return;
            BuildAll();
        }

        void BuildAll()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;

            // ---------- 摄像机 ----------
            Camera cam = Camera.main;
            if (!cam)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(6, 9, 13, 255);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;

            var shake = cam.gameObject.GetComponent<ScreenShake>();
            if (!shake) shake = cam.gameObject.AddComponent<ScreenShake>();

            // ---------- 路面 ----------
            var roadGo = new GameObject("World_Road");
            var road = roadGo.AddComponent<RoadScroller>();

            // ---------- 玩家 ----------
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, GameConfig.PlayerY, 0f);

            var shadowGo = new GameObject("shadow");
            shadowGo.transform.SetParent(playerGo.transform, false);
            var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = ArtFactory.Shadow;
            shadowSr.sortingOrder = 8;
            shadowSr.color = new Color(1f, 1f, 1f, 0.95f);

            var brakeGo = new GameObject("brake");
            brakeGo.transform.SetParent(playerGo.transform, false);
            brakeGo.transform.localPosition = new Vector3(0f, -1.25f, 0f);
            brakeGo.transform.localScale = new Vector3(1.7f, 0.9f, 1f);
            var brakeSr = brakeGo.AddComponent<SpriteRenderer>();
            brakeSr.sprite = ArtFactory.OrbGlow;
            brakeSr.sortingOrder = 9;
            brakeSr.color = new Color(1f, 0.18f, 0.18f, 0.85f);

            var carSr = playerGo.AddComponent<SpriteRenderer>();
            carSr.sprite = ArtFactory.PlayerCar;
            carSr.sortingOrder = 10;

            var player = playerGo.AddComponent<PlayerCar>();

            // ---------- 生成器 ----------
            var spawnGo = new GameObject("Spawner");
            var spawner = spawnGo.AddComponent<ObstacleSpawner>();

            // ---------- 音频 ----------
            var audioGo = new GameObject("Audio");
            var sfx = audioGo.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.volume = 1f;

            var engine = audioGo.AddComponent<AudioSource>();
            engine.playOnAwake = false;
            engine.spatialBlend = 0f;
            engine.loop = true;
            engine.volume = 0f;

            // ---------- 主控 ----------
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();

            // ---------- UI ----------
            var uiGo = new GameObject("UI Canvas");
            var ui = uiGo.AddComponent<UIManager>();
            ui.Build(gm);

            // ---------- 接线 ----------
            gm.Player = player;
            gm.Road = road;
            gm.Spawner = spawner;
            gm.UI = ui;
            gm.Cam = cam;
            gm.Shake = shake;
            gm.SfxSource = sfx;
            gm.EngineSource = engine;

            // 自动截图模式（仅命令行带 -capdir 时启用）
            AutoCapture.TryCreate();
        }
    }
}
