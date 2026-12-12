using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 自动演示 AI（仅 -capdir 演示模式启用）：简单避障 + 紧急 AEB。
    /// 作用是无人值守跑出完整流程并压测长时间运行，不参与正式玩法。
    /// </summary>
    public class DemoDriver : MonoBehaviour
    {
        float _think;

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || gm.State != GameState.Playing || !gm.Player) return;

            _think -= Time.deltaTime;
            if (_think > 0f) return;
            _think = 0.07f;

            var p = gm.Player;
            int cur = p.Lane;
            float myY = GameConfig.PlayerY;

            float[] near = { 99f, 99f, 99f };
            foreach (var o in gm.Obstacles)
            {
                if (!o) continue;
                int lane = LaneOfX(o.transform.position.x);
                if (lane < 0) continue;
                float dy = o.transform.position.y - myY;
                if (dy < -1.2f) continue;
                float d = Mathf.Max(0f, dy - o.HalfH - 1.2f);
                if (d < near[lane]) near[lane] = d;
            }

            if (near[cur] < 8f)
            {
                int best = cur;
                float bestScore = near[cur] - 0.25f;
                for (int i = 0; i < 3; i++)
                {
                    if (i == cur) continue;
                    if (Mathf.Abs(i - cur) > 1 && near[cur] > 4f) continue;
                    float score = near[i] - Mathf.Abs(i - cur) * 0.8f;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best != cur) p.DebugSetLane(best);
            }

            if (near[p.Lane] < 2.6f && p.Energy >= GameConfig.AebCost && p.CooldownLeft <= 0f)
                p.DebugTriggerAeb();
        }

        static int LaneOfX(float x)
        {
            int best = -1;
            float bd = 2.0f;
            for (int i = 0; i < GameConfig.LaneX.Length; i++)
            {
                float d = Mathf.Abs(x - GameConfig.LaneX[i]);
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
    }
}
