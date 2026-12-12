using System.Collections.Generic;
using UnityEngine;

namespace Autopilot
{
    /// <summary>撞击爆炸：碎片 + 冲击波 + 火光，全部程序化 Sprite，纯手写积分。</summary>
    public class ExplosionFX : MonoBehaviour
    {
        struct Fragment
        {
            public Transform T;
            public SpriteRenderer Sr;
            public Vector3 Vel;
            public float Spin;
            public Vector3 Axis;
            public float Life;
            public float MaxLife;
            public float BaseAlpha;
        }

        readonly List<Fragment> _frags = new List<Fragment>();
        SpriteRenderer _shock;
        SpriteRenderer _flash;
        float _shockT;
        float _flashT;
        bool _done;
        const float ShockDur = 0.42f;
        const float FlashDur = 0.20f;

        public static ExplosionFX Spawn(Vector3 pos, Color tint)
        {
            var go = new GameObject("Explosion");
            go.transform.position = pos;
            var fx = go.AddComponent<ExplosionFX>();
            fx.Build(tint);
            return fx;
        }

        void Build(Color tint)
        {
            var rnd = new System.Random(GetHashCode() ^ 0x5eed);

            // 火光
            var flashGo = new GameObject("flash");
            flashGo.transform.SetParent(transform, false);
            _flash = flashGo.AddComponent<SpriteRenderer>();
            _flash.sprite = ArtFactory.OrbGlow;
            _flash.sortingOrder = 24;
            _flash.color = new Color(1f, 0.72f, 0.38f, 0.92f);
            flashGo.transform.localScale = Vector3.one * 0.8f;

            // 冲击波
            var shockGo = new GameObject("shock");
            shockGo.transform.SetParent(transform, false);
            _shock = shockGo.AddComponent<SpriteRenderer>();
            _shock.sprite = ArtFactory.Shockwave;
            _shock.sortingOrder = 23;
            _shock.color = new Color(1f, 0.95f, 0.85f, 0.85f);
            shockGo.transform.localScale = Vector3.one * 0.3f;

            // 碎片
            int n = 34;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("frag" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ArtFactory.Chip;
                sr.sortingOrder = 25 + (i % 3);

                Color c;
                float pick = (float)rnd.NextDouble();
                if (pick < 0.42f) c = tint;
                else if (pick < 0.72f) c = new Color(1f, 0.78f, 0.42f);
                else if (pick < 0.9f) c = new Color(0.24f, 0.86f, 0.94f);
                else c = new Color(1f, 1f, 1f);

                float ang = (float)(rnd.NextDouble() * Mathf.PI * 2f);
                float spd = 3.2f + (float)rnd.NextDouble() * 9.5f;
                var vel = new Vector3(Mathf.Cos(ang) * spd * 0.85f, Mathf.Abs(Mathf.Sin(ang)) * spd * 0.9f + 2.2f, 0f);

                float size = 0.42f + (float)rnd.NextDouble() * 0.85f;
                go.transform.localScale = new Vector3(size, size * (0.7f + (float)rnd.NextDouble() * 0.6f), 1f);
                go.transform.localPosition = Random.insideUnitCircle * 0.35f;

                _frags.Add(new Fragment
                {
                    T = go.transform,
                    Sr = sr,
                    Vel = vel,
                    Spin = (float)(rnd.NextDouble() * 2.0 - 1.0) * 900f,
                    Axis = Vector3.forward,
                    Life = 0.55f + (float)rnd.NextDouble() * 0.70f,
                    MaxLife = 0f,
                    BaseAlpha = 1f,
                });
                var f = _frags[_frags.Count - 1];
                f.MaxLife = f.Life;
                _frags[_frags.Count - 1] = f;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;

            // 碎片
            for (int i = 0; i < _frags.Count; i++)
            {
                var f = _frags[i];
                if (!f.T) continue;
                f.Vel.y -= 26f * dt;
                f.Vel.x *= 1f - 1.6f * dt;
                f.T.localPosition += f.Vel * dt;
                f.T.Rotate(0f, 0f, f.Spin * dt);

                // 落地回弹（屏幕底部视觉地板）
                Vector3 wp = f.T.position;
                if (wp.y < -6.1f && f.Vel.y < 0f)
                {
                    f.T.position = new Vector3(wp.x, -6.1f, 0f);
                    f.Vel.y *= -0.32f;
                    f.Vel.x *= 0.72f;
                    f.Spin *= 0.6f;
                }

                f.Life -= dt;
                float a = Mathf.Clamp01(f.Life / Mathf.Max(0.001f, f.MaxLife * 0.65f));
                if (f.Sr)
                {
                    var c = f.Sr.color;
                    c.a = a;
                    f.Sr.color = c;
                }
                _frags[i] = f;
            }

            // 火光
            if (_flash)
            {
                _flashT += dt;
                float k = Mathf.Clamp01(_flashT / FlashDur);
                float s = Mathf.Lerp(0.8f, 3.4f, Mathf.Sqrt(k));
                _flash.transform.localScale = new Vector3(s, s, 1f);
                var c = _flash.color;
                c.a = Mathf.Lerp(0.92f, 0f, k);
                _flash.color = c;
                if (k >= 1f) { Destroy(_flash.gameObject); _flash = null; }
            }

            // 冲击波
            if (_shock)
            {
                _shockT += dt;
                float k = Mathf.Clamp01(_shockT / ShockDur);
                float s = Mathf.Lerp(0.35f, 6.6f, 1f - Mathf.Pow(1f - k, 2.4f));
                _shock.transform.localScale = new Vector3(s, s * 1.15f, 1f);
                var c = _shock.color;
                c.a = Mathf.Lerp(0.85f, 0f, Mathf.Pow(k, 1.5f));
                _shock.color = c;
                if (k >= 1f) { Destroy(_shock.gameObject); _shock = null; }
            }

            // 全部结束则自毁
            bool alive = false;
            for (int i = 0; i < _frags.Count; i++)
            {
                if (_frags[i].T && _frags[i].Life > 0f) { alive = true; break; }
            }
            if (!alive && _flash == null && _shock == null && !_done)
            {
                _done = true;
                Destroy(gameObject, 0.2f);
            }
        }
    }

    /// <summary>摄像机震动（LateUpdate 里叠加偏移，避免与其它逻辑打架）。</summary>
    public class ScreenShake : MonoBehaviour
    {
        Vector3 _home;
        float _amp;
        float _decayPerSec;
        float _time;

        void Awake()
        {
            _home = transform.position;
        }

        public void Shake(float amp, float duration)
        {
            if (duration <= 0f) return;
            if (amp < _amp) return; // 不打断更强的一次
            _amp = amp;
            _decayPerSec = amp / duration;
            _time = 0f;
        }

        void LateUpdate()
        {
            if (_amp > 0f)
            {
                _time += Time.deltaTime;
                _amp = Mathf.Max(0f, _amp - _decayPerSec * Time.deltaTime);
                float t = Time.time * 38f;
                float x = (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f * _amp;
                float y = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 2f * _amp;
                transform.position = _home + new Vector3(x, y, 0f);
            }
            else
            {
                transform.position = _home;
            }
        }
    }
}
