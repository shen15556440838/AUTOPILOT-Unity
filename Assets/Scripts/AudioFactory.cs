using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 全部音效在运行时用数学合成，不加载任何音频文件。
    /// </summary>
    public static class AudioFactory
    {
        public const int Rate = 44100;

        static AudioClip _collect, _collect2, _combo, _crash, _aeb, _click, _speedup, _engine, _over;

        static AudioClip Make(string name, float seconds, System.Func<float, float> gen)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen((float)i / Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeLoop(string name, float seconds, System.Func<float, float> gen)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen((float)i / Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float attack, float decay)
        {
            if (t < attack) return t / Mathf.Max(0.0001f, attack);
            return Mathf.Exp(-(t - attack) / Mathf.Max(0.0001f, decay));
        }

        /// <summary>拾取数据球：清脆上扬双音。</summary>
        public static AudioClip Collect
        {
            get
            {
                if (_collect) return _collect;
                _collect = Make("sfx_collect", 0.16f, t =>
                {
                    float f = Mathf.Lerp(880f, 1568f, Mathf.Clamp01(t / 0.09f));
                    float ph = 2f * Mathf.PI * f * t;
                    float s = Mathf.Sin(ph) * 0.55f
                            + Mathf.Sin(ph * 2f) * 0.18f
                            + Mathf.Sin(ph * 3f) * 0.07f;
                    return s * Env(t, 0.004f, 0.055f);
                });
                return _collect;
            }
        }

        /// <summary>连击加成的更高音。</summary>
        public static AudioClip CollectHigh
        {
            get
            {
                if (_collect2) return _collect2;
                _collect2 = Make("sfx_collect_hi", 0.14f, t =>
                {
                    float f = Mathf.Lerp(1320f, 2093f, Mathf.Clamp01(t / 0.06f));
                    float ph = 2f * Mathf.PI * f * t;
                    return (Mathf.Sin(ph) * 0.5f + Mathf.Sin(ph * 2f) * 0.14f) * Env(t, 0.003f, 0.045f);
                });
                return _collect2;
            }
        }

        /// <summary>连击达标奖励：三连音。</summary>
        public static AudioClip Combo
        {
            get
            {
                if (_combo) return _combo;
                float[] notes = { 784f, 988f, 1175f, 1568f };
                _combo = Make("sfx_combo", 0.34f, t =>
                {
                    int idx = Mathf.Clamp((int)(t / 0.075f), 0, notes.Length - 1);
                    float local = t - idx * 0.075f;
                    if (local < 0f) return 0f;
                    float ph = 2f * Mathf.PI * notes[idx] * t;
                    return (Mathf.Sin(ph) * 0.36f + Mathf.Sin(ph * 2f) * 0.1f) * Mathf.Exp(-local / 0.05f);
                });
                return _combo;
            }
        }

        /// <summary>撞车：噪声冲击 + 低频轰响。</summary>
        public static AudioClip Crash
        {
            get
            {
                if (_crash) return _crash;
                var rnd = new System.Random(777);
                float last = 0f;
                _crash = Make("sfx_crash", 0.85f, t =>
                {
                    float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                    // 一阶低通，让噪声变闷
                    last = Mathf.Lerp(last, noise, 0.35f);
                    float body = last * Env(t, 0.002f, 0.10f) * 0.85f;
                    float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 42f, Mathf.Clamp01(t / 0.55f)) * t)
                                 * Mathf.Exp(-t / 0.22f) * 0.75f;
                    float metal = Mathf.Sin(2f * Mathf.PI * 1870f * t) * Mathf.Exp(-t / 0.035f) * 0.12f;
                    return body + boom + metal;
                });
                return _crash;
            }
        }

        /// <summary>AEB 制动：下扫频 + 气流噪声。</summary>
        public static AudioClip Aeb
        {
            get
            {
                if (_aeb) return _aeb;
                var rnd = new System.Random(313);
                float last = 0f;
                _aeb = Make("sfx_aeb", 0.55f, t =>
                {
                    float f = Mathf.Lerp(880f, 150f, Mathf.Clamp01(t / 0.42f));
                    float ph = 2f * Mathf.PI * f * t;
                    float tone = Mathf.Sin(ph) * 0.42f + Mathf.Sin(ph * 0.5f) * 0.14f;
                    float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                    last = Mathf.Lerp(last, noise, 0.12f);
                    float air = last * 0.28f * Env(t, 0.02f, 0.18f);
                    return (tone * Env(t, 0.005f, 0.16f)) + air;
                });
                return _aeb;
            }
        }

        /// <summary>UI 点击：短促方波。</summary>
        public static AudioClip Click
        {
            get
            {
                if (_click) return _click;
                _click = Make("sfx_click", 0.07f, t =>
                {
                    float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1050f * t)) * 0.18f;
                    float sq2 = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1580f * t)) * 0.08f;
                    return (sq + sq2) * Env(t, 0.002f, 0.022f);
                });
                return _click;
            }
        }

        /// <summary>提速提示：双音上行。</summary>
        public static AudioClip SpeedUp
        {
            get
            {
                if (_speedup) return _speedup;
                _speedup = Make("sfx_speedup", 0.30f, t =>
                {
                    float f = Mathf.Lerp(520f, 880f, Mathf.Clamp01(t / 0.22f));
                    float ph = 2f * Mathf.PI * f * t;
                    float amp = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.3f));
                    return (Mathf.Sin(ph) * 0.30f + Mathf.Sin(ph * 1.5f) * 0.10f) * amp;
                });
                return _speedup;
            }
        }

        /// <summary>游戏结束：下行三音。</summary>
        public static AudioClip GameOver
        {
            get
            {
                if (_over) return _over;
                float[] notes = { 523f, 415f, 311f };
                _over = Make("sfx_over", 0.90f, t =>
                {
                    int idx = Mathf.Clamp((int)(t / 0.18f), 0, notes.Length - 1);
                    float local = t - idx * 0.18f;
                    float ph = 2f * Mathf.PI * notes[idx] * t;
                    return (Mathf.Sin(ph) * 0.30f + Mathf.Sin(ph * 0.5f) * 0.12f) * Mathf.Exp(-local / 0.13f);
                });
                return _over;
            }
        }

        /// <summary>引擎低鸣循环（2 秒，52 个 42Hz 周期对齐，可无缝循环）。</summary>
        public static AudioClip Engine
        {
            get
            {
                if (_engine) return _engine;
                const float sec = 2f;
                var rnd = new System.Random(99);
                float phase = 0f;
                float lp = 0f;
                _engine = Make("amb_engine", sec, t =>
                {
                    float f0 = 42f;
                    phase += 2f * Mathf.PI * f0 / Rate;
                    if (phase > 2f * Mathf.PI * 1000f) phase -= 2f * Mathf.PI * 1000f;
                    // 锯齿感 + 齿音
                    float saw = Mathf.PingPong(t * f0 * 2f, 1f) * 2f - 1f;
                    float sub = Mathf.Sin(2f * Mathf.PI * f0 * t);
                    float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                    lp = Mathf.Lerp(lp, noise, 0.015f);
                    float hum = (saw * 0.16f + sub * 0.34f + lp * 1.6f) * 0.5f;
                    // 慢速起伏
                    float lfo = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                    return hum * lfo;
                });
                return _engine;
            }
        }

        public static void ClearCache()
        {
            _collect = null; _collect2 = null; _combo = null; _crash = null;
            _aeb = null; _click = null; _speedup = null; _engine = null; _over = null;
        }
    }
}
