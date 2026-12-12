using System.IO;
using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 自动演示 / 截图 / 压测。
    ///   -capdir &lt;目录&gt;   依次截菜单、游戏中、AEB、结算后退出
    ///   -capdir &lt;目录&gt; -soak   让演示 AI 连续跑 75 秒，定期截图并记录对象数与内存
    /// </summary>
    public class AutoCapture : MonoBehaviour
    {
        string _dir;
        float _t;
        int _step;
        bool _quitScheduled;
        bool _soak;
        float _nextLog;

        public static void TryCreate()
        {
            var args = System.Environment.GetCommandLineArgs();
            string dir = null;
            bool soak = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-capdir" && i + 1 < args.Length) { dir = args[i + 1]; }
                if (args[i] == "-soak") soak = true;
            }
            if (string.IsNullOrEmpty(dir)) return;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var go = new GameObject("AutoCapture");
            var ac = go.AddComponent<AutoCapture>();
            ac._dir = dir;
            ac._soak = soak;
            var demo = new GameObject("DemoDriver");
            demo.AddComponent<DemoDriver>();
            Debug.Log("[AutoCapture] enabled -> " + dir + (soak ? "  (SOAK)" : ""));
        }

        void Shot(string name)
        {
            string p = Path.Combine(_dir, name + ".png");
            ScreenCapture.CaptureScreenshot(p);
            Debug.Log("[AutoCapture] shot " + p + "  screen=" + Screen.width + "x" + Screen.height);
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            var gm = GameManager.I;
            if (!gm) return;

            if (_soak) { SoakTick(gm); return; }

            if (_step == 0 && _t > 1.6f) { Shot("01-menu"); _step = 1; }
            else if (_step == 1 && _t > 2.3f) { gm.StartEndless(); _step = 2; }
            else if (_step == 2 && _t > 7.0f)
            {
                Shot("02-play-a");
                var cv = FindObjectOfType<Canvas>();
                if (cv) cv.enabled = false;
                _step = 3;
            }
            else if (_step == 3 && _t > 7.35f)
            {
                Shot("02b-nohud");
                var cv = FindObjectOfType<Canvas>();
                if (cv) cv.enabled = true;
                _step = 4;
            }
            else if (_step == 4 && _t > 8.0f)
            {
                if (gm.Player) gm.Player.DebugTriggerAeb();
                _step = 5;
            }
            else if (_step == 5 && _t > 8.7f) { Shot("03-play-aeb"); _step = 6; }
            else if (_step == 6 && _t > 13.0f) { Shot("04-play-b"); _step = 7; }
            else if (_step == 7 && _t > 13.3f) { gm.DebugCrash(); _step = 8; }
            else if (_step == 8 && _t > 15.8f) { Shot("05-gameover"); _step = 9; }
            // 验证撞车后按 R 重开 -> 应该回到 HUD + 正常游戏
            else if (_step == 9 && _t > 16.2f) { gm.Restart(); _step = 10; }
            else if (_step == 10 && _t > 17.4f) { Shot("06-after-restart"); gm.DebugPause(); _step = 11; }
            // 验证暂停面板
            else if (_step == 11 && _t > 17.9f) { Shot("07-pause"); gm.DebugResume(); _step = 12; }
            else if (_step == 12 && _t > 18.9f && !_quitScheduled)
            {
                _quitScheduled = true;
                Debug.Log("[AutoCapture] done, quitting.");
                Application.Quit();
            }
        }

        void SoakTick(GameManager gm)
        {
            if (_step == 0 && _t > 2.2f) { gm.StartEndless(); _step = 1; }

            if (_t > _nextLog)
            {
                _nextLog = _t + 5f;
                float mem = System.GC.GetTotalMemory(false) / 1048576f;
                int totalObjs = FindObjectsOfType<GameObject>().Length;
                int sprites = FindObjectsOfType<SpriteRenderer>().Length;
                Debug.Log($"[SOAK] t={_t:F1}s state={gm.State} score={gm.Score} dist={Mathf.FloorToInt(gm.Distance)}m " +
                          $"tier={gm.TrafficTier} speed={gm.Speed:F2} combo={gm.MaxCombo} obs={gm.Obstacles.Count} pickups={gm.Pickups.Count} " +
                          $"gos={totalObjs} srs={sprites} mem={mem:F1}MB");
            }

            if (_step == 1 && _t > 20f) { Shot("soak-20s"); _step = 2; }
            else if (_step == 2 && _t > 40f) { Shot("soak-40s"); _step = 3; }
            else if (_step == 3 && _t > 60f) { Shot("soak-60s"); _step = 4; }
            else if (_step == 4 && _t > 72f)
            {
                Shot("soak-72s");
                gm.DebugCrash();
                _step = 5;
            }
            else if (_step == 5 && _t > 75f && !_quitScheduled)
            {
                _quitScheduled = true;
                Debug.Log("[SOAK] finished, quitting. finalScore=" + gm.Score + " best=" + gm.BestScore);
                Application.Quit();
            }
        }
    }
}
