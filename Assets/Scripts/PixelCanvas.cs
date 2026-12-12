using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 极简像素画布：直接操作 Color32 数组，坐标 y 轴向上（与 Unity 纹理一致）。
    /// 所有游戏美术都在运行时用它程序化绘制，不依赖任何外部图片资源。
    /// </summary>
    public class PixelCanvas
    {
        public readonly int W;
        public readonly int H;
        public readonly Color32[] Px;

        public PixelCanvas(int w, int h)
        {
            W = w;
            H = h;
            Px = new Color32[w * h];
        }

        public void Clear(Color32 c)
        {
            for (int i = 0; i < Px.Length; i++) Px[i] = c;
        }

        public void Clear(Color c)
        {
            Clear((Color32)c);
        }

        public bool In(int x, int y)
        {
            return x >= 0 && y >= 0 && x < W && y < H;
        }

        /// <summary>直接写入（覆盖，含 alpha）。</summary>
        public void Set(int x, int y, Color32 c)
        {
            if (!In(x, y)) return;
            Px[y * W + x] = c;
        }

        /// <summary>按 alpha 混合覆盖。</summary>
        public void Blend(int x, int y, Color32 c)
        {
            if (!In(x, y)) return;
            int i = y * W + x;
            Color32 d = Px[i];
            float a = c.a / 255f;
            if (a <= 0f) return;
            if (a >= 1f) { Px[i] = c; return; }
            byte r = (byte)Mathf.RoundToInt(c.r * a + d.r * (1f - a) * (d.a / 255f) / Mathf.Max(0.0001f, (d.a / 255f)));
            // 简化：按目标 alpha 做常规混合（忽略目标 alpha 权重差异）
            r = (byte)Mathf.RoundToInt(c.r * a + d.r * (1f - a));
            byte g = (byte)Mathf.RoundToInt(c.g * a + d.g * (1f - a));
            byte b = (byte)Mathf.RoundToInt(c.b * a + d.b * (1f - a));
            byte oa = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * (a + (d.a / 255f) * (1f - a))), 0, 255);
            Px[i] = new Color32(r, g, b, oa);
        }

        /// <summary>半透明混合（给 c 额外乘以 alpha 系数）。</summary>
        public void BlendA(int x, int y, Color32 c, float mult)
        {
            if (!In(x, y)) return;
            var cc = c;
            cc.a = (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * mult), 0, 255);
            Blend(x, y, cc);
        }

        /// <summary>实心矩形，坐标包含两端。</summary>
        public void Rect(int x0, int y0, int x1, int y1, Color32 c)
        {
            if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
            if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
            x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0);
            x1 = Mathf.Min(W - 1, x1); y1 = Mathf.Min(H - 1, y1);
            for (int y = y0; y <= y1; y++)
            {
                int row = y * W;
                for (int x = x0; x <= x1; x++) Px[row + x] = c;
            }
        }

        public void RectBlend(int x0, int y0, int x1, int y1, Color32 c)
        {
            if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
            if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) Blend(x, y, c);
        }

        /// <summary>半透明叠加块：按 c.a（或给定强度）与已有像素混合，不会把像素变成透明。</summary>
        public void RectOverlay(int x0, int y0, int x1, int y1, Color32 c, float strength = -1f)
        {
            float s = strength < 0f ? c.a / 255f : strength;
            if (s <= 0f) return;
            if (x0 > x1) { int t = x0; x0 = x1; x1 = t; }
            if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) BlendA(x, y, c, s);
        }

        /// <summary>圆角矩形（r 为圆角半径）。</summary>
        public void RoundRect(int x0, int y0, int x1, int y1, int r, Color32 c)
        {
            Rect(x0 + r, y0, x1 - r, y1, c);
            Rect(x0, y0 + r, x1, y1 - r, c);
            CircleQuad(x0 + r, y0 + r, r, c);
            CircleQuad(x1 - r, y0 + r, r, c);
            CircleQuad(x0 + r, y1 - r, r, c);
            CircleQuad(x1 - r, y1 - r, r, c);
        }

        void CircleQuad(int cx, int cy, int r, Color32 c)
        {
            // 只填 1/4 圆（向外侧）
            for (int y = 0; y <= r; y++)
            {
                int dx = Mathf.RoundToInt(Mathf.Sqrt((float)(r * r - y * y)));
                for (int x = 0; x <= dx; x++) Set(cx - x, cy - y, c);
            }
        }

        public void Circle(float cx, float cy, float r, Color32 c)
        {
            int x0 = Mathf.FloorToInt(cx - r), x1 = Mathf.CeilToInt(cx + r);
            int y0 = Mathf.FloorToInt(cy - r), y1 = Mathf.CeilToInt(cy + r);
            float r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r2) Set(x, y, c);
                }
        }

        /// <summary>抗锯齿圆（边缘 1px 羽化）。</summary>
        public void CircleAA(float cx, float cy, float r, Color32 c, float feather = 1.0f)
        {
            int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
            int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((r - d) / feather + 0.5f);
                    if (a > 0f) BlendA(x, y, c, a);
                }
        }

        public void Ring(float cx, float cy, float r, float thick, Color32 c)
        {
            float inner = r - thick;
            int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
            int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= r && d >= inner)
                    {
                        float a = Mathf.Clamp01((r - d) / 1f);
                        float a2 = Mathf.Clamp01((d - inner) / 1f);
                        BlendA(x, y, c, Mathf.Min(a, a2));
                    }
                }
        }

        /// <summary>径向渐变光晕。</summary>
        public void Glow(float cx, float cy, float r, Color32 c, float power = 2f)
        {
            int x0 = Mathf.FloorToInt(cx - r), x1 = Mathf.CeilToInt(cx + r);
            int y0 = Mathf.FloorToInt(cy - r), y1 = Mathf.CeilToInt(cy + r);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - cy) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f) continue;
                    float a = Mathf.Pow(1f - d, power);
                    BlendA(x, y, c, a);
                }
        }

        /// <summary>水平渐变填充（左色→右色）。</summary>
        public void GradientH(int x0, int y0, int x1, int y1, Color32 left, Color32 right)
        {
            if (x1 == x0) { Rect(x0, y0, x1, y1, left); return; }
            for (int x = x0; x <= x1; x++)
            {
                float t = (float)(x - x0) / (x1 - x0);
                var c = Color32.Lerp(left, right, t);
                for (int y = y0; y <= y1; y++) Set(x, y, c);
            }
        }

        public void GradientV(int x0, int y0, int x1, int y1, Color32 bottom, Color32 top)
        {
            if (y1 == y0) { Rect(x0, y0, x1, y1, bottom); return; }
            for (int y = y0; y <= y1; y++)
            {
                float t = (float)(y - y0) / (y1 - y0);
                var c = Color32.Lerp(bottom, top, t);
                for (int x = x0; x <= x1; x++) Set(x, y, c);
            }
        }

        public void Line(int x0, int y0, int x1, int y1, int thick, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            int guard = 0;
            while (guard++ < 100000)
            {
                for (int oy = -thick / 2; oy <= thick / 2; oy++)
                    for (int ox = -thick / 2; ox <= thick / 2; ox++)
                        Set(x0 + ox, y0 + oy, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        public Texture2D ToTexture(FilterMode fm = FilterMode.Bilinear, TextureWrapMode wrap = TextureWrapMode.Clamp, bool mips = false)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, mips);
            t.filterMode = fm;
            t.wrapMode = wrap;
            t.SetPixels32(Px);
            t.Apply(false, false);
            return t;
        }

        public Sprite ToSprite(float ppu, Vector2? pivot = null, FilterMode fm = FilterMode.Bilinear, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = ToTexture(fm, wrap);
            var p = pivot ?? new Vector2(0.5f, 0.5f);
            var s = Sprite.Create(t, new Rect(0, 0, W, H), p, ppu, 0, SpriteMeshType.FullRect);
            s.name = "procedural";
            return s;
        }
    }
}
