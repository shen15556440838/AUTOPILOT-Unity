using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 全部游戏美术：运行时用 PixelCanvas 程序化绘制，无任何外部图片资源。
    /// 所有 Sprite 首次请求时生成并缓存。
    /// </summary>
    public static class ArtFactory
    {
        // ---------- 调色板 ----------
        public static readonly Color32 Asphalt     = new Color32(35, 39, 47, 255);
        public static readonly Color32 AsphaltLit  = new Color32(47, 52, 62, 255);
        public static readonly Color32 AsphaltDark = new Color32(26, 29, 36, 255);
        public static readonly Color32 LaneLine    = new Color32(228, 232, 240, 255);
        public static readonly Color32 LaneLineDim = new Color32(190, 196, 208, 210);
        public static readonly Color32 Trimm       = new Color32(6, 8, 11, 255);
        public static readonly Color32 Glass       = new Color32(16, 23, 32, 255);
        public static readonly Color32 GlassShine  = new Color32(58, 86, 112, 255);
        public static readonly Color32 Cyan        = new Color32(38, 217, 232, 255);
        public static readonly Color32 CyanDeep    = new Color32(12, 120, 140, 255);
        public static readonly Color32 Amber       = new Color32(255, 190, 60, 255);

        static Sprite _pixel, _carPlayer, _shadow, _orb, _orbGlow, _road, _sideStrip, _vignette, _railGlow, _chip;
        static Sprite[] _carEnemy;

        static readonly Color32[] EnemyBodies =
        {
            new Color32(214, 66, 78, 255),   // 红
            new Color32(232, 138, 44, 255),  // 橙
            new Color32(148, 96, 214, 255),  // 紫
            new Color32(196, 202, 214, 255), // 银
        };

        static readonly Color32[] EnemyLightBodies =
        {
            new Color32(240, 104, 114, 255),
            new Color32(250, 164, 74, 255),
            new Color32(172, 126, 232, 255),
            new Color32(220, 226, 236, 255),
        };

        /// <summary>1x1 纯白像素，PNG-free 万能画刷。</summary>
        public static Sprite Pixel
        {
            get
            {
                if (!_pixel)
                {
                    var c = new PixelCanvas(4, 4);
                    c.Clear(Color.white);
                    _pixel = c.ToSprite(4f, null, FilterMode.Point);
                    _pixel.name = "px";
                }
                return _pixel;
            }
        }

        // ---------- 道路 ----------
        /// <summary>768x1024 → PPU 64 → 12 x 16 units，垂直无缝平铺。</summary>
        public static Sprite Road
        {
            get
            {
                if (!_road) _road = BuildRoad();
                return _road;
            }
        }

        static Sprite BuildRoad()
        {
            const int W = 768, H = 1024;
            var c = new PixelCanvas(W, H);
            c.Clear(Asphalt);

            var rnd = new System.Random(20261);
            // 沥青颗粒噪点
            for (int i = 0; i < 26000; i++)
            {
                int x = rnd.Next(W), y = rnd.Next(H);
                byte v = (byte)(rnd.Next(2) == 0 ? 22 : 46);
                c.Blend(x, y, new Color32(v, (byte)(v + 3), (byte)(v + 6), (byte)rnd.Next(30, 90)));
            }
            // 纵向轮胎磨痕（两条车道内较暗）
            for (int lane = 0; lane < 3; lane++)
            {
                int cx = lane * 256 + 128;
                for (int x = cx - 46; x <= cx + 46; x++)
                {
                    float f = 1f - Mathf.Abs(x - cx) / 46f;
                    for (int y = 0; y < H; y++)
                    {
                        float wob = Mathf.Sin(y * 0.021f + lane * 1.7f) * 6f;
                        if (Mathf.Abs(x - cx - wob) < 30)
                            c.BlendA(x, y, AsphaltDark, 0.16f * f);
                    }
                }
            }
            // 混凝土修补痕
            for (int i = 0; i < 26; i++)
            {
                int x0 = rnd.Next(W), y0 = rnd.Next(H);
                int w = rnd.Next(10, 40), h = rnd.Next(24, 90);
                for (int y = y0; y < y0 + h && y < H; y++)
                    for (int x = x0; x < x0 + w && x < W; x++)
                        if (rnd.Next(0, 100) < 42)
                            c.BlendA(x, y, AsphaltLit, 0.10f);
            }

            // 路边实线（左右各一条）
            c.Rect(26, 0, 34, H - 1, LaneLineDim);
            c.Rect(W - 35, 0, W - 27, H - 1, LaneLineDim);
            c.Rect(29, 0, 31, H - 1, new Color32(255, 255, 255, 255));

            // 车道分隔虚线：两条，周期 4 units = 256px，画 128 实 / 128 空（上下首尾对齐）
            for (int k = 0; k < 2; k++)
            {
                int cx = 256 * (k + 1);
                for (int seg = 0; seg < 4; seg++)
                {
                    int y0 = seg * 256;
                    c.Rect(cx - 3, y0, cx + 3, y0 + 127, LaneLine);
                    // 虚线两端轻微磨损
                    for (int x = cx - 4; x <= cx + 4; x++)
                    {
                        c.BlendA(x, y0, Asphalt, 0.55f);
                        c.BlendA(x, y0 + 127, Asphalt, 0.55f);
                    }
                }
            }

            // 车道内暗色反光带（让纵深更强）：必须用混合，否则会把路面刷成半透明黑
            for (int y = 0; y < 110; y++)
            {
                float a = (1f - y / 110f);
                a = a * a * 0.20f;
                for (int x = 0; x < W; x++)
                    if (a > 0.001f) c.BlendA(x, y, new Color32(0, 0, 0, 255), a);
            }
            for (int y = 0; y < 110; y++)
            {
                float a = (1f - y / 110f);
                a = a * a * 0.20f;
                for (int x = 0; x < W; x++)
                    if (a > 0.001f) c.BlendA(x, H - 1 - y, new Color32(0, 0, 0, 255), a);
            }

            return c.ToSprite(64f, null, FilterMode.Bilinear, TextureWrapMode.Repeat);
        }

        /// <summary>256x1024 → 4 x 16 units：路外侧的深色地面 + 霓虹护栏，垂直无缝。</summary>
        public static Sprite SideStrip
        {
            get
            {
                if (!_sideStrip) _sideStrip = BuildSideStrip();
                return _sideStrip;
            }
        }

        static Sprite BuildSideStrip()
        {
            const int W = 256, H = 1024;
            var c = new PixelCanvas(W, H);
            c.GradientH(0, 0, W - 1, H - 1, new Color32(11, 14, 19, 255), new Color32(24, 29, 38, 255));

            // 靠路一侧的路肩（浅灰，贴着路面边缘）
            for (int y = 0; y < H; y++)
            {
                for (int x = 232; x < W; x++)
                {
                    float t = (x - 232) / 24f;
                    c.BlendA(x, y, new Color32(120, 130, 148, 255), 0.10f + 0.22f * t);
                }
            }

            // 护栏：立柱 + 反光条
            int railX = 248;
            c.GradientH(railX - 7, 0, W - 1, H - 1, new Color32(96, 108, 128, 255), new Color32(40, 46, 58, 255));
            for (int y = 0; y < H; y++)
            {
                c.Set(railX - 3, y, new Color32(150, 164, 186, 255));
                c.Set(railX - 2, y, new Color32(190, 202, 224, 255));
            }
            // 立柱（周期 3 units = 192px）
            for (int k = 0; k < 6; k++)
            {
                int y0 = k * 192;
                c.Rect(railX - 12, y0, railX - 5, y0 + 30, new Color32(88, 98, 116, 255));
                c.Rect(railX - 12, y0, railX - 11, y0 + 30, new Color32(150, 162, 184, 255));
                c.Circle(railX - 8f, y0 + 36f, 3.4f, Amber);
                c.Glow(railX - 8f, y0 + 36f, 11f, new Color32(255, 190, 60, 255), 2.2f);
            }
            // 地面冷色反光
            for (int i = 0; i < 220; i++)
            {
                int x = 6 + (i * 37) % 220, y = (i * 71) % H;
                c.BlendA(x, y, Cyan, 0.06f);
            }
            return c.ToSprite(64f, null, FilterMode.Bilinear, TextureWrapMode.Repeat);
        }

        /// <summary>侧边霓虹光带（微发光），用于衬托速度感。</summary>
        public static Sprite RailGlow
        {
            get
            {
                if (!_railGlow)
                {
                    var c = new PixelCanvas(64, 256);
                    c.Glow(32, 128, 40, new Color32(38, 217, 232, 255), 2.4f);
                    _railGlow = c.ToSprite(32f, null, FilterMode.Bilinear, TextureWrapMode.Repeat);
                    _railGlow.name = "railGlow";
                }
                return _railGlow;
            }
        }

        // ---------- 车辆 ----------
        public static Sprite PlayerCar
        {
            get
            {
                if (!_carPlayer)
                {
                    var pal = new CarPalette
                    {
                        Body = new Color32(30, 196, 214, 255),
                        BodyDark = new Color32(14, 122, 140, 255),
                        BodyLight = new Color32(88, 232, 244, 255),
                        Accent = Cyan,
                        IsPlayer = true,
                    };
                    _carPlayer = DrawCar(pal);
                    _carPlayer.name = "car_player";
                }
                return _carPlayer;
            }
        }

        public static Sprite EnemyCar(int index)
        {
            if (_carEnemy == null) _carEnemy = new Sprite[EnemyBodies.Length];
            int i = Mathf.Abs(index) % EnemyBodies.Length;
            if (!_carEnemy[i])
            {
                var body = EnemyBodies[i];
                var light = EnemyLightBodies[i];
                var pal = new CarPalette
                {
                    Body = body,
                    BodyDark = new Color32((byte)(body.r * 0.58f), (byte)(body.g * 0.58f), (byte)(body.b * 0.58f), 255),
                    BodyLight = light,
                    Accent = new Color32(255, 92, 92, 255),
                    IsPlayer = false,
                };
                _carEnemy[i] = DrawCar(pal);
                _carEnemy[i].name = "car_enemy_" + i;
            }
            return _carEnemy[i];
        }

        public struct CarPalette
        {
            public Color32 Body, BodyDark, BodyLight, Accent;
            public bool IsPlayer;
        }

        /// <summary>俯视视角像素车：64x128 px，PPU 40 → 1.6 x 3.2 units。车头朝上。</summary>
        static Sprite DrawCar(CarPalette p)
        {
            const int W = 64, H = 128;
            var c = new PixelCanvas(W, H);
            c.Clear(new Color32(0, 0, 0, 0));

            var outline = new Color32(4, 6, 9, 255);
            var tire = new Color32(9, 11, 14, 255);

            // 车体双色描边（外黑内亮）
            c.RoundRect(6, 5, 57, 122, 11, outline);
            c.RoundRect(7, 6, 56, 121, 10, p.BodyDark);
            c.RoundRect(9, 8, 54, 119, 8, p.Body);

            // 两侧轮胎（俯视略微外露）
            for (int side = 0; side < 2; side++)
            {
                int x0 = side == 0 ? 2 : 52;
                int w = side == 0 ? 8 : 8;
                c.RoundRect(x0, 74, x0 + w, 104, 3, tire);
                c.RoundRect(x0, 20, x0 + w, 48, 3, tire);
                c.Rect(x0 + 1, 84, x0 + 3, 96, new Color32(28, 32, 38, 255));
                c.Rect(x0 + 1, 30, x0 + 3, 40, new Color32(28, 32, 38, 255));
            }

            // 后视镜
            c.RoundRect(1, 96, 8, 108, 2, outline);
            c.RoundRect(2, 97, 7, 107, 1, p.BodyDark);
            c.RoundRect(55, 96, 62, 108, 2, outline);
            c.RoundRect(56, 97, 61, 107, 1, p.BodyDark);

            // 前保险杠 + 头灯
            c.Rect(11, 112, 52, 119, p.BodyDark);
            c.RectOverlay(11, 112, 52, 113, new Color32(0, 0, 0, 255), 0.24f);
            c.RoundRect(12, 113, 25, 121, 2, new Color32(255, 246, 214, 255));
            c.RoundRect(38, 113, 51, 121, 2, new Color32(255, 246, 214, 255));
            c.Glow(18, 117, 12, new Color32(255, 240, 190, 255), 2.2f);
            c.Glow(45, 117, 12, new Color32(255, 240, 190, 255), 2.2f);
            // 进气格栅
            c.Rect(24, 113, 40, 118, new Color32(20, 22, 26, 255));
            c.Rect(26, 114, 38, 115, new Color32(50, 54, 62, 255));

            // 引擎盖 + 中央脊线
            c.RoundRect(12, 86, 51, 112, 4, p.BodyLight);
            c.GradientV(12, 86, 51, 112, p.Body, p.BodyLight);
            c.RectOverlay(31, 90, 32, 111, new Color32(0, 0, 0, 255), 0.18f);
            // 引擎盖散热口
            for (int i = 0; i < 3; i++)
                c.RectOverlay(20, 96 + i * 5, 26, 97 + i * 5, new Color32(0, 0, 0, 255), 0.22f);
            for (int i = 0; i < 3; i++)
                c.RectOverlay(37, 96 + i * 5, 43, 97 + i * 5, new Color32(0, 0, 0, 255), 0.22f);

            // 前挡风玻璃
            c.RoundRect(13, 66, 50, 88, 4, outline);
            c.RoundRect(14, 67, 49, 87, 3, Glass);
            // 玻璃反光斜条
            for (int i = 0; i < 16; i++)
                c.BlendA(17 + i, 84 - i, GlassShine, 0.55f);
            for (int i = 0; i < 10; i++)
                c.BlendA(32 + i, 84 - i, GlassShine, 0.32f);

            // 车顶
            c.RoundRect(13, 34, 50, 66, 4, p.BodyDark);
            // 车顶左侧压暗（混合，不覆盖）
            for (int x = 13; x <= 50; x++)
            {
                float a = Mathf.Clamp01((50 - x) / 22f) * 0.28f;
                if (a <= 0.001f) continue;
                for (int y = 34; y <= 66; y++) c.BlendA(x, y, new Color32(0, 0, 0, 255), a);
            }
            c.BlendA(14, 64, new Color32(255, 255, 255, 255), 0.07f);
            for (int x = 14; x <= 49; x++) c.BlendA(x, 65, new Color32(255, 255, 255, 255), 0.07f);

            if (p.IsPlayer)
            {
                // 激光雷达塔：黑盘 + 青环 + 中心亮点
                c.Circle(32f, 50f, 11f, new Color32(10, 12, 16, 255));
                c.Circle(32f, 50f, 9f, new Color32(22, 26, 32, 255));
                c.Ring(32f, 50f, 8f, 1.6f, Cyan);
                c.CircleAA(32f, 50f, 3f, new Color32(180, 250, 255, 255));
                c.Glow(32, 50, 14, new Color32(38, 217, 232, 200), 2.6f);
                // 车顶灯条
                c.Rect(18, 38, 46, 40, new Color32(12, 14, 18, 255));
                c.Rect(19, 39, 45, 39, Cyan);
                // 车顶天线
                c.Rect(44, 58, 45, 66, new Color32(120, 128, 140, 255));
            }
            else
            {
                // 车顶行李架
                c.Rect(16, 54, 47, 56, new Color32(16, 18, 22, 255));
                c.Rect(16, 42, 47, 44, new Color32(16, 18, 22, 255));
                c.Rect(18, 44, 20, 54, new Color32(16, 18, 22, 255));
                c.Rect(43, 44, 45, 54, new Color32(16, 18, 22, 255));
            }

            // 后窗
            c.RoundRect(14, 18, 49, 34, 3, outline);
            c.RoundRect(15, 19, 48, 33, 2, Glass);
            for (int i = 0; i < 8; i++)
                c.BlendA(18 + i, 30 - i, GlassShine, 0.30f);

            // 后备箱
            c.RoundRect(12, 10, 51, 20, 3, p.Body);
            c.RectOverlay(12, 19, 51, 20, new Color32(0, 0, 0, 255), 0.17f);

            // 尾灯（贯穿式）
            c.Rect(11, 9, 52, 14, new Color32(28, 10, 12, 255));
            c.Rect(12, 10, 25, 13, new Color32(255, 64, 64, 255));
            c.Rect(38, 10, 51, 13, new Color32(255, 64, 64, 255));
            c.Rect(26, 11, 37, 12, new Color32(200, 40, 44, 255));
            c.Glow(18, 11, 9, new Color32(255, 60, 60, 190), 2.2f);
            c.Glow(45, 11, 9, new Color32(255, 60, 60, 190), 2.2f);

            // 车身左侧高光
            for (int y = 24; y < 108; y++)
            {
                c.BlendA(10, y, new Color32(255, 255, 255, 255), 0.16f);
                c.BlendA(11, y, new Color32(255, 255, 255, 255), 0.08f);
            }
            // 车友侧阴影
            for (int y = 24; y < 108; y++)
            {
                c.BlendA(53, y, new Color32(0, 0, 0, 255), 0.18f);
                c.BlendA(52, y, new Color32(0, 0, 0, 255), 0.08f);
            }

            return c.ToSprite(40f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
        }

        /// <summary>车底柔和投影（64x128, PPU 32 → 2 x 4 units）。</summary>
        public static Sprite Shadow
        {
            get
            {
                if (!_shadow) _shadow = BuildShadow();
                return _shadow;
            }
        }

        static Sprite BuildShadow()
        {
            const int W = 64, H = 128;
            var c = new PixelCanvas(W, H);
            c.Clear(new Color32(0, 0, 0, 0));
            // 两层模糊圆角矩形近似柔和阴影
            for (int pass = 0; pass < 3; pass++)
            {
                float inset = pass * 2f;
                float alpha = 0.11f;
                for (int y = 6; y < H - 6; y++)
                    for (int x = 6; x < W - 6; x++)
                    {
                        float dx = Mathf.Min(x - 6, W - 6 - x);
                        float dy = Mathf.Min(y - 6, H - 6 - y);
                        float d = Mathf.Min(dx, dy) - inset;
                        if (d < 0) continue;
                        float a = Mathf.Clamp01(d / 7f) * alpha;
                        c.BlendA(x, y, new Color32(0, 0, 0, 255), a);
                    }
            }
            _shadow = c.ToSprite(32f, new Vector2(0.5f, 0.5f), FilterMode.Bilinear);
            _shadow.name = "shadow";
            return _shadow;
        }

        // ---------- 道具 ----------
        static readonly Sprite[] Powerups = new Sprite[3];
        static Sprite _turnSignal;

        public static Sprite Pickup(PickupKind kind)
        {
            if (kind == PickupKind.Data) return Orb;
            int index = (int)kind - 1;
            if (Powerups[index]) return Powerups[index];

            Color32 tint = RoadPickup.Tint(kind);
            Color32 white = new Color32(231, 245, 252, 255);
            var c = new PixelCanvas(96, 96);
            c.Glow(48f, 48f, 47f, tint, 2f);
            c.CircleAA(48f, 48f, 32f, tint);
            c.CircleAA(48f, 48f, 28f, new Color32(13, 22, 35, 255));
            switch (kind)
            {
                case PickupKind.Shield:
                    c.Line(29, 61, 48, 68, 4, white);
                    c.Line(48, 68, 67, 61, 4, white);
                    c.Line(29, 61, 32, 43, 4, white);
                    c.Line(67, 61, 64, 43, 4, white);
                    c.Line(32, 43, 48, 30, 4, white);
                    c.Line(64, 43, 48, 30, 4, white);
                    c.Line(39, 48, 46, 41, 4, tint);
                    c.Line(46, 41, 57, 55, 4, tint);
                    break;
                case PickupKind.Battery:
                    c.Rect(29, 36, 64, 60, white);
                    c.Rect(65, 43, 69, 53, white);
                    c.Rect(33, 40, 60, 56, new Color32(13, 22, 35, 255));
                    c.Rect(36, 43, 41, 53, tint);
                    c.Rect(44, 43, 49, 53, tint);
                    c.Rect(52, 43, 57, 53, tint);
                    break;
                case PickupKind.Slow:
                    c.Ring(48, 48, 19, 3, white);
                    c.Line(48, 58, 48, 48, 4, tint);
                    c.Line(48, 48, 56, 43, 4, tint);
                    break;
            }
            return Powerups[index] = c.ToSprite(64f);
        }

        public static Sprite TurnSignal
        {
            get
            {
                if (_turnSignal) return _turnSignal;
                var c = new PixelCanvas(56, 56);
                c.Glow(28, 28, 27, Amber, 2f);
                c.CircleAA(28, 28, 19, new Color32(30, 23, 18, 248));
                c.Ring(28, 28, 19, 2, Amber);
                c.Line(17, 28, 38, 28, 3, Amber);
                c.Line(30, 36, 38, 28, 3, Amber);
                c.Line(30, 20, 38, 28, 3, Amber);
                return _turnSignal = c.ToSprite(64f);
            }
        }

        /// <summary>数据球：64x64 → PPU 64 → 1x1 unit。</summary>
        public static Sprite Orb
        {
            get
            {
                if (!_orb) _orb = BuildOrb();
                return _orb;
            }
        }

        static Sprite BuildOrb()
        {
            const int S = 72;
            var c = new PixelCanvas(S, S);
            c.Clear(new Color32(0, 0, 0, 0));
            float cx = 36f, cy = 36f;
            // 外发光
            c.Glow(cx, cy, 35f, new Color32(38, 217, 232, 255), 1.9f);
            // 同心靶：暗底 → 亮青外环 → 暗环 → 亮芯 → 白热
            c.CircleAA(cx, cy, 23f, new Color32(6, 46, 56, 235));
            c.CircleAA(cx, cy, 22f, new Color32(32, 206, 224, 255));
            c.CircleAA(cx, cy, 17.5f, new Color32(8, 24, 32, 245));
            c.CircleAA(cx, cy, 13.5f, new Color32(52, 232, 246, 255));
            c.CircleAA(cx, cy, 8.5f, new Color32(10, 30, 38, 255));
            c.CircleAA(cx, cy, 5.5f, new Color32(190, 252, 255, 255));
            // 四个方向的刻度
            var tick = new Color32(140, 240, 250, 220);
            c.Rect((int)cx - 1, 26, (int)cx, 30, tick);
            c.Rect((int)cx - 1, 42, (int)cx, 46, tick);
            c.Rect(26, (int)cy - 1, 30, (int)cy, tick);
            c.Rect(42, (int)cy - 1, 46, (int)cy, tick);
            // 高光
            c.CircleAA(cx - 4f, cy + 5f, 3.2f, new Color32(235, 255, 255, 210));
            _orb = c.ToSprite(60f, null, FilterMode.Bilinear);
            _orb.name = "orb";
            return _orb;
        }

        /// <summary>数据球外发光（128x128 → 2x2 units）。</summary>
        public static Sprite OrbGlow
        {
            get
            {
                if (!_orbGlow)
                {
                    const int S = 128;
                    var c = new PixelCanvas(S, S);
                    c.Clear(new Color32(0, 0, 0, 0));
                    c.Glow(64, 64, 62, new Color32(38, 217, 232, 255), 2.6f);
                    _orbGlow = c.ToSprite(64f, null, FilterMode.Bilinear);
                    _orbGlow.name = "orbGlow";
                }
                return _orbGlow;
            }
        }

        /// <summary>全屏暗角（UI 用 Image，256x256 Stretch）。</summary>
        public static Sprite Vignette
        {
            get
            {
                if (!_vignette)
                {
                    const int S = 256;
                    var c = new PixelCanvas(S, S);
                    c.Clear(new Color32(0, 0, 0, 0));
                    for (int y = 0; y < S; y++)
                        for (int x = 0; x < S; x++)
                        {
                            float nx = (x - S / 2f) / (S / 2f);
                            float ny = (y - S / 2f) / (S / 2f);
                            float d = Mathf.Sqrt(nx * nx + ny * ny) / 1.414f;
                            float a = Mathf.Pow(Mathf.Clamp01((d - 0.52f) / 0.48f), 1.7f);
                            if (a > 0.002f)
                                c.Set(x, y, new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a * 175f)));
                        }
                    _vignette = c.ToSprite(100f, null, FilterMode.Bilinear);
                    _vignette.name = "vignette";
                }
                return _vignette;
            }
        }

        /// <summary>小方块粒子（撞击碎片）。</summary>
        public static Sprite Chip
        {
            get
            {
                if (!_chip)
                {
                    var c = new PixelCanvas(8, 8);
                    c.Clear(new Color32(255, 255, 255, 255));
                    c.Rect(1, 1, 6, 6, new Color32(255, 255, 255, 255));
                    _chip = c.ToSprite(32f, null, FilterMode.Point);
                    _chip.name = "chip";
                }
                return _chip;
            }
        }

        /// <summary>撞击冲击波环（128x128 → 2x2 units）。</summary>
        public static Sprite Shockwave
        {
            get
            {
                if (_shock) return _shock;
                const int S = 128;
                var c = new PixelCanvas(S, S);
                c.Clear(new Color32(0, 0, 0, 0));
                c.Glow(64, 64, 60, new Color32(255, 220, 170, 255), 3.0f);
                c.Ring(64, 64, 52f, 3.5f, new Color32(255, 255, 255, 255));
                c.Ring(64, 64, 46f, 1.5f, new Color32(255, 228, 190, 190));
                _shock = c.ToSprite(64f, null, FilterMode.Bilinear);
                _shock.name = "shock";
                return _shock;
            }
        }
        static Sprite _shock;

        /// <summary>UI 圆角面板 9-slice 贴图。</summary>
        public static Sprite Panel
        {
            get
            {
                if (!_panel) _panel = BuildPanel();
                return _panel;
            }
        }
        static Sprite _panel, _panelBorder;

        static Sprite BuildPanel()
        {
            const int S = 64;
            var c = new PixelCanvas(S, S);
            c.Clear(new Color32(0, 0, 0, 0));
            c.RoundRect(0, 0, S - 1, S - 1, 14, new Color32(10, 14, 20, 236));
            c.RoundRect(1, 1, S - 2, S - 2, 13, new Color32(18, 24, 33, 244));
            // 顶部描边高光
            for (int x = 12; x < S - 12; x++) c.Set(x, S - 2, new Color32(38, 217, 232, 120));
            for (int x = 12; x < S - 12; x++) c.Set(x, 1, new Color32(255, 255, 255, 16));
            var s = Sprite.Create(c.ToTexture(FilterMode.Bilinear), new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect,
                new Vector4(16, 16, 16, 16));
            s.name = "panel";
            _panel = s;
            return s;
        }

        /// <summary>发光边框（用于按钮/焦点）。</summary>
        public static Sprite BorderGlow
        {
            get
            {
                if (!_panelBorder) _panelBorder = BuildBorder();
                return _panelBorder;
            }
        }

        static Sprite BuildBorder()
        {
            const int S = 64;
            var c = new PixelCanvas(S, S);
            var clear = new Color32(0, 0, 0, 0);
            c.Clear(clear);
            // 外发光（很淡的青色晕）
            c.RoundRect(0, 0, S - 1, S - 1, 16, new Color32(38, 217, 232, 46));
            c.RoundRect(1, 1, S - 2, S - 2, 15, new Color32(38, 217, 232, 64));
            // 实色描边环：先填满，再把内部盖成透明
            c.RoundRect(2, 2, S - 3, S - 3, 14, new Color32(120, 240, 255, 235));
            c.RoundRect(4, 4, S - 5, S - 5, 12, clear);
            c.RoundRect(5, 5, S - 6, S - 6, 12, clear);
            var tex = c.ToTexture(FilterMode.Bilinear);
            var s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect,
                new Vector4(14, 14, 14, 14));
            s.name = "border";
            _panelBorder = s;
            return s;
        }

        /// <summary>清空所有缓存（编辑器里改画法后重进 Play 生效）。</summary>
        public static void ClearCache()
        {
            _pixel = null; _carPlayer = null; _shadow = null; _orb = null; _orbGlow = null;
            _road = null; _sideStrip = null; _vignette = null; _railGlow = null; _chip = null;
            _carEnemy = null; _panel = null; _panelBorder = null; _shock = null;
            _turnSignal = null;
            System.Array.Clear(Powerups, 0, Powerups.Length);
        }
    }
}
