using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Autopilot
{
    /// <summary>
    /// 全部界面代码构建：HUD / 主菜单 / 暂停 / 结算 / 飘字。
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // ---------- 配色 ----------
        static readonly Color C_Cyan = new Color32(38, 217, 232, 255);
        static readonly Color C_CyanDim = new Color32(70, 150, 165, 255);
        static readonly Color C_White = new Color32(232, 245, 250, 255);
        static readonly Color C_Grey = new Color32(120, 136, 150, 255);
        static readonly Color C_Dark = new Color32(9, 13, 18, 255);
        static readonly Color C_Amber = new Color32(255, 190, 60, 255);
        static readonly Color C_Red = new Color32(255, 78, 92, 255);
        static readonly Color C_Card = new Color32(26, 40, 52, 255);
        static readonly Color C_EndlessCard = new Color32(49, 39, 31, 255);

        static Font _fontCache;

        public static Font UIFont
        {
            get
            {
                if (_fontCache) return _fontCache;
                string[] candidates = { "Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "SimHei", "Noto Sans CJK SC", "Segoe UI" };
                try { _fontCache = Font.CreateDynamicFontFromOSFont(candidates, 32); } catch { }
                if (!_fontCache) _fontCache = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (!_fontCache) _fontCache = Resources.GetBuiltinResource<Font>("Arial.ttf");
                return _fontCache;
            }
        }

        // ---------- 节点 ----------
        RectTransform _root;
        GameObject _hud, _menu, _pause, _over, _flashAeb;
        Text _scoreVal, _distVal, _bestVal, _speedVal, _comboText, _energyHint;
        Text _stageLabel, _stageDistance, _shieldStatus, _slowStatus;
        Text _warnText, _endlessBest, _goTitle, _goStage, _goScore, _goDist, _goCombo, _goBest, _goRecord;
        Image _energyFill, _energyBg, _flashImg, _stageFill;
        Image[] _menuAccents;
        Text[] _stageStatuses;
        Button _nextButton, _retryButton, _menuButton;
        RectTransform _floatLayer;
        CanvasGroup _comboGroup, _warnGroup;

        GameManager _gm;
        string _lastScore = "", _lastDist = "", _lastSpeed = "";
        int _lastRemaining;
        int _lastSlowTenth;
        float _warnT, _comboT, _flashT;

        // ==================================================================
        //  构建
        // ==================================================================
        public void Build(GameManager gm)
        {
            _gm = gm;

            var canvas = gameObject.GetComponent<Canvas>();
            if (!canvas) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            if (!gameObject.GetComponent<CanvasScaler>())
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            if (!gameObject.GetComponent<GraphicRaycaster>()) gameObject.AddComponent<GraphicRaycaster>();
            if (!EventSystem.current)
            {
                var events = new GameObject("Menu Input", typeof(EventSystem), typeof(StandaloneInputModule));
                events.GetComponent<EventSystem>().sendNavigationEvents = false;
            }

            _root = (RectTransform)transform;

            BuildVignette();
            BuildHud();
            BuildMenu();
            BuildPause();
            BuildGameOver();
            BuildFlash();
        }

        // ---------- 基础构件 ----------
        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Text NewText(Transform parent, string name, string content, int size, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UIFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.text = content;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        static void AddShadow(Graphic g, float alpha = 0.75f, float dist = 2.5f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            s.effectDistance = new Vector2(dist, -dist);
        }

        static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void PlaceFromTopLeft(Component element, float x, float y, float w, float h)
        {
            var topLeft = new Vector2(0f, 1f);
            Place((RectTransform)element.transform, topLeft, topLeft, topLeft, new Vector2(x, -y), new Vector2(w, h));
        }

        static Text CardText(Transform parent, string name, string content, int size, Color color, float x, float y,
            float w, float h, FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var text = NewText(parent, name, content, size, color, alignment, style);
            PlaceFromTopLeft(text, x, y, w, h);
            return text;
        }

        static Button NewButton(Transform parent, string name, Color background, UnityAction action)
        {
            var image = NewImage(parent, name, ArtFactory.Pixel, Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, C_White, 0.20f);
            colors.pressedColor = Color.Lerp(background, C_White, 0.32f);
            colors.selectedColor = background;
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        // ---------- 暗角 ----------
        void BuildVignette()
        {
            var v = NewImage(_root, "Vignette", ArtFactory.Vignette, new Color(1, 1, 1, 0.85f));
            Place((RectTransform)v.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            v.type = Image.Type.Simple;
        }

        // ---------- HUD ----------
        void BuildHud()
        {
            _hud = NewRect("HUD", _root).gameObject;
            Place((RectTransform)_hud.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // 分数
            var scoreBox = NewRect("ScoreBox", _hud.transform);
            Place(scoreBox, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -46), new Vector2(520, 220));

            var lbl = NewText(scoreBox, "lbl", "S C O R E", 22, C_Cyan, TextAnchor.UpperLeft, FontStyle.Bold);
            Place((RectTransform)lbl.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, 0), new Vector2(400, 30));

            _scoreVal = NewText(scoreBox, "val", "0", 88, C_White, TextAnchor.UpperLeft, FontStyle.Bold);
            Place((RectTransform)_scoreVal.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -26), new Vector2(520, 110));
            AddShadow(_scoreVal, 0.65f, 3f);

            _distVal = NewText(scoreBox, "dist", "0 m", 26, C_Grey, TextAnchor.UpperLeft);
            Place((RectTransform)_distVal.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -146), new Vector2(400, 34));

            _bestVal = NewText(scoreBox, "best", "BEST 0", 22, C_CyanDim, TextAnchor.UpperLeft, FontStyle.Bold);
            Place((RectTransform)_bestVal.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(2, -182), new Vector2(400, 30));

            // 速度
            var speedBox = NewRect("SpeedBox", _hud.transform);
            Place(speedBox, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -46), new Vector2(360, 160));

            _speedVal = NewText(speedBox, "val", "0", 72, C_White, TextAnchor.UpperRight, FontStyle.Bold);
            Place((RectTransform)_speedVal.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(360, 90));
            AddShadow(_speedVal, 0.6f, 3f);

            var kmh = NewText(speedBox, "unit", "K M / H", 20, C_Cyan, TextAnchor.UpperRight, FontStyle.Bold);
            Place((RectTransform)kmh.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -84), new Vector2(360, 26));

            var stageCard = NewImage(_hud.transform, "Stage", ArtFactory.Pixel, new Color(0.03f, 0.07f, 0.10f, 0.92f));
            var top = new Vector2(0.5f, 1);
            Place((RectTransform)stageCard.transform, top, top, top, new Vector2(0, -25), new Vector2(310, 100));
            _stageLabel = NewText(stageCard.transform, "Label", "", 30, C_White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_stageLabel.transform, top, top, top, new Vector2(0, -8), new Vector2(285, 40));
            _stageDistance = NewText(stageCard.transform, "Remaining", "", 19, C_White, TextAnchor.MiddleCenter);
            Place((RectTransform)_stageDistance.transform, top, top, top, new Vector2(0, -49), new Vector2(285, 26));
            var stageTrack = NewImage(stageCard.transform, "Track", ArtFactory.Pixel, new Color(0.22f, 0.38f, 0.43f, 1f));
            Place((RectTransform)stageTrack.transform, top, top, top, new Vector2(0, -85), new Vector2(280, 5));
            _stageFill = NewImage(stageTrack.transform, "Progress", ArtFactory.Pixel, C_Cyan);
            Place((RectTransform)_stageFill.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _stageFill.type = Image.Type.Filled;
            _stageFill.fillMethod = Image.FillMethod.Horizontal;

            var bottomRight = new Vector2(1, 0);
            _shieldStatus = NewText(_hud.transform, "Shield", "", 25, RoadPickup.Tint(PickupKind.Shield), TextAnchor.MiddleRight, FontStyle.Bold);
            Place((RectTransform)_shieldStatus.transform, bottomRight, bottomRight, bottomRight, new Vector2(-60, 83), new Vector2(390, 35));
            AddShadow(_shieldStatus);
            _slowStatus = NewText(_hud.transform, "Slow", "", 25, RoadPickup.Tint(PickupKind.Slow), TextAnchor.MiddleRight, FontStyle.Bold);
            Place((RectTransform)_slowStatus.transform, bottomRight, bottomRight, bottomRight, new Vector2(-60, 44), new Vector2(390, 35));
            AddShadow(_slowStatus);

            // 能量条
            var energyBox = NewRect("EnergyBox", _hud.transform);
            Place(energyBox, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 34), new Vector2(460, 120));

            var eLbl = NewText(energyBox, "lbl", "A E B", 24, C_Cyan, TextAnchor.LowerLeft, FontStyle.Bold);
            Place((RectTransform)eLbl.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(2, 88), new Vector2(240, 28));

            _energyHint = NewText(energyBox, "hint", "SPACE", 18, C_Grey, TextAnchor.LowerRight);
            Place((RectTransform)_energyHint.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(1, 1), new Vector2(456, 88), new Vector2(200, 24));

            var barFrame = NewImage(energyBox, "barFrame", ArtFactory.Pixel, new Color(0.16f, 0.86f, 0.92f, 0.35f));
            Place((RectTransform)barFrame.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 58), new Vector2(458, 24));

            _energyBg = NewImage(energyBox, "barBg", ArtFactory.Pixel, new Color(0.02f, 0.05f, 0.07f, 0.95f));
            Place((RectTransform)_energyBg.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(3, 54), new Vector2(452, 16));

            _energyFill = NewImage(energyBox, "barFill", ArtFactory.Pixel, C_Cyan);
            Place((RectTransform)_energyFill.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(3, 54), new Vector2(452, 16));
            _energyFill.type = Image.Type.Filled;
            _energyFill.fillMethod = Image.FillMethod.Horizontal;
            _energyFill.fillOrigin = 0;
            _energyFill.fillAmount = 1f;

            // 连击
            var comboRt = NewRect("Combo", _hud.transform);
            Place(comboRt, top, top, top, new Vector2(0, -137), new Vector2(420, 58));
            _comboGroup = comboRt.gameObject.AddComponent<CanvasGroup>();
            _comboGroup.alpha = 0f;
            _comboText = NewText(comboRt, "txt", "", 40, C_Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_comboText.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 70));
            AddShadow(_comboText, 0.7f, 3f);

            // 关卡切换提示
            var warnRt = NewRect("Warn", _hud.transform);
            Place(warnRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60, -272), new Vector2(310, 65));
            _warnGroup = warnRt.gameObject.AddComponent<CanvasGroup>();
            _warnGroup.alpha = 0f;
            _warnText = NewText(warnRt, "txt", "", 36, C_Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place((RectTransform)_warnText.transform, top, top, top, Vector2.zero, new Vector2(310, 65));
            AddShadow(_warnText, 0.8f, 4f);

            // 飘字层
            _floatLayer = NewRect("FloatLayer", _root);
            Place(_floatLayer, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            _hud.SetActive(false);
        }

        // ---------- 菜单 ----------
        void BuildMenu()
        {
            var m = NewRect("Menu", _root);
            Place(m, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _menu = m.gameObject;

            var shade = NewImage(m, "shade", ArtFactory.Pixel, new Color(0.02f, 0.03f, 0.05f, 0.62f));
            Place((RectTransform)shade.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var panel = NewImage(m, "panel", ArtFactory.Panel, Color.white);
            var center = new Vector2(0.5f, 0.5f);
            Place((RectTransform)panel.transform, center, center, center, Vector2.zero, new Vector2(1230, 712));
            panel.type = Image.Type.Sliced;
            var body = panel.transform;

            var title = CardText(body, "Title", "AUTOPILOT", 76, C_White, 48, 43, 780, 82, FontStyle.Bold);
            AddShadow(title, 0.85f, 4f);
            CardText(body, "Subtitle", "智驾测试场", 28, C_Cyan, 53, 126, 600, 38, FontStyle.Bold);
            CardText(body, "CourseLabel", "游戏设计课程结课作品", 22, C_Grey, 865, 125, 310, 38,
                alignment: TextAnchor.MiddleRight);
            var rule = NewImage(body, "Rule", ArtFactory.Pixel, new Color(0.22f, 0.38f, 0.43f, 1f));
            PlaceFromTopLeft(rule, 52, 183, 1126, 2);
            CardText(body, "ChooseLevel", "选择关卡", 31, C_White, 52, 204, 230, 44, FontStyle.Bold);
            CardText(body, "Difficulty", "难度从第 1 关逐步提高", 21, C_Grey, 267, 207, 450, 40);

            _menuAccents = new Image[StageConfig.All.Length + 1];
            _stageStatuses = new Text[StageConfig.All.Length];
            for (int i = 0; i < StageConfig.All.Length; i++)
            {
                int stage = i + 1;
                var option = NewButton(body, $"Stage{stage}", C_Card, () => _gm.StartStage(stage));
                PlaceFromTopLeft(option, 52 + i % GameConfig.StageColumns * 148, 264 + i / GameConfig.StageColumns * 137, 134, 121);
                var card = option.transform;
                int speed = Mathf.RoundToInt(StageConfig.All[i].Speed * 3.6f);
                CardText(card, "Number", stage.ToString("00"), 39, C_White, 13, 15, 108, 48, FontStyle.Bold);
                CardText(card, "Speed", $"{speed} km/h", 18, C_White, 15, 63, 109, 25);
                _stageStatuses[i] = CardText(card, "Status", "", 17, C_Cyan, 15, 89, 109, 23);
                _menuAccents[i] = NewImage(card, "Selection", ArtFactory.Pixel, C_Cyan);
                PlaceFromTopLeft(_menuAccents[i], 0, 0, 134, 4);
            }

            var endless = NewButton(body, "Endless", C_EndlessCard, _gm.StartEndless);
            PlaceFromTopLeft(endless, 816, 264, 362, 258);
            var endlessCard = endless.transform;
            CardText(endlessCard, "Mode", "无尽模式", 43, C_Amber, 23, 20, 315, 64, FontStyle.Bold);
            CardText(endlessCard, "Description", "没有终点，车流随里程变难", 21, C_White, 24, 90, 315, 31);
            _endlessBest = CardText(endlessCard, "Records", "", 23, C_White, 24, 137, 310, 70);
            CardText(endlessCard, "Shortcut", "E  开始无尽", 20, C_Amber, 24, 220, 310, 25);
            _menuAccents[GameManager.EndlessSelection] = NewImage(endlessCard, "Selection", ArtFactory.Pixel, C_Amber);
            PlaceFromTopLeft(_menuAccents[GameManager.EndlessSelection], 0, 0, 362, 4);

            CardText(body, "MenuControls", "点击开始   ·   方向键选择   ·   Enter / 空格确认", 23, C_White, 52, 548, 1126, 38);
            var footRule = NewImage(body, "FooterRule", ArtFactory.Pixel, new Color(0.22f, 0.38f, 0.43f, 1f));
            PlaceFromTopLeft(footRule, 52, 603, 1126, 1);
            CardText(body, "DriveControls", "A / D 或 ← / → 换道    空格紧急制动    Esc 暂停", 22, C_Grey, 52, 630, 650, 34);
            AddPickupLegend(body, PickupKind.Shield, 755, "护盾");
            AddPickupLegend(body, PickupKind.Battery, 895, "充能");
            AddPickupLegend(body, PickupKind.Slow, 1035, "缓速");
            _menu.SetActive(false);
        }

        void AddPickupLegend(Transform parent, PickupKind kind, float x, string label)
        {
            var icon = NewImage(parent, kind.ToString(), ArtFactory.Pickup(kind), Color.white);
            PlaceFromTopLeft(icon, x, 627, 42, 42);
            CardText(parent, "PickupLabel", label, 21, RoadPickup.Tint(kind), x + 46, 628, 66, 39);
        }

        // ---------- 暂停 ----------
        void BuildPause()
        {
            var m = NewRect("Pause", _root);
            Place(m, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _pause = m.gameObject;

            var shade = NewImage(m, "shade", ArtFactory.Pixel, new Color(0.02f, 0.03f, 0.05f, 0.7f));
            Place((RectTransform)shade.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var panel = NewImage(m, "panel", ArtFactory.Panel, Color.white);
            Place((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 420));
            panel.type = Image.Type.Sliced;

            var t = NewText(panel.transform, "t", "已 暂 停", 66, C_White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)t.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(760, 90));
            AddShadow(t, 0.7f, 3f);

            var line = NewImage(panel.transform, "line", ArtFactory.Pixel, new Color(0.15f, 0.85f, 0.91f, 0.8f));
            Place((RectTransform)line.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -178), new Vector2(300, 3));

            var hint = NewText(panel.transform, "h", "ESC  继续        R  重开        Q  返回菜单", 28, C_White, TextAnchor.MiddleCenter);
            Place((RectTransform)hint.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(760, 40));

            _pause.SetActive(false);
        }

        // ---------- 结算 ----------
        void BuildGameOver()
        {
            var m = NewRect("GameOver", _root);
            Place(m, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _over = m.gameObject;

            var shade = NewImage(m, "shade", ArtFactory.Pixel, new Color(0.03f, 0.01f, 0.02f, 0.62f));
            Place((RectTransform)shade.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            var panel = NewImage(m, "panel", ArtFactory.Panel, Color.white);
            Place((RectTransform)panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 700));
            panel.type = Image.Type.Sliced;

            _goTitle = NewText(panel.transform, "t", "", 68, C_Red, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_goTitle.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(880, 88));
            AddShadow(_goTitle, 0.8f, 4f);

            _goStage = NewText(panel.transform, "sub", "", 24, C_Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_goStage.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -172), new Vector2(880, 28));

            var label = NewText(panel.transform, "sl", "T O T A L   S C O R E", 22, C_Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)label.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -226), new Vector2(880, 30));

            _goScore = NewText(panel.transform, "score", "0", 124, C_White, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_goScore.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -256), new Vector2(880, 150));
            AddShadow(_goScore, 0.8f, 5f);

            _goDist = NewText(panel.transform, "dist", "行驶 0 m", 28, C_White, TextAnchor.MiddleCenter);
            Place((RectTransform)_goDist.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-180, -418), new Vector2(340, 40));

            _goCombo = NewText(panel.transform, "combo", "最高连击 ×0", 28, C_White, TextAnchor.MiddleCenter);
            Place((RectTransform)_goCombo.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(180, -418), new Vector2(340, 40));

            _goBest = NewText(panel.transform, "best", "最高分 0", 26, C_Grey, TextAnchor.MiddleCenter);
            Place((RectTransform)_goBest.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -468), new Vector2(880, 36));

            _goRecord = NewText(panel.transform, "record", "★  NEW  RECORD  ★", 36, C_Amber, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)_goRecord.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -516), new Vector2(880, 50));
            AddShadow(_goRecord, 0.8f, 3f);

            _retryButton = NewButton(panel.transform, "Retry", C_Card, _gm.Restart);
            CardText(_retryButton.transform, "Label", "R  重试", 24, C_White, 0, 0, 234, 54, alignment: TextAnchor.MiddleCenter);
            _menuButton = NewButton(panel.transform, "ReturnMenu", C_Card, _gm.EnterMenu);
            CardText(_menuButton.transform, "Label", "Esc  返回菜单", 24, C_White, 0, 0, 234, 54, alignment: TextAnchor.MiddleCenter);
            _nextButton = NewButton(panel.transform, "NextStage", C_EndlessCard, _gm.NextStage);
            PlaceFromTopLeft(_nextButton, 569, 591, 234, 54);
            CardText(_nextButton.transform, "Label", "N  下一关", 24, C_Amber, 0, 0, 234, 54, alignment: TextAnchor.MiddleCenter);

            _over.SetActive(false);
        }

        // ---------- 闪光层 ----------
        void BuildFlash()
        {
            var f = NewImage(_root, "Flash", ArtFactory.BorderGlow, new Color(0.2f, 1f, 1f, 0f));
            Place((RectTransform)f.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            f.type = Image.Type.Sliced;
            _flashImg = f;
            _flashAeb = f.gameObject;
            _flashAeb.SetActive(true);
        }

        // ==================================================================
        //  状态控制
        // ==================================================================
        public void SetState(GameState s)
        {
            if (_menu) _menu.SetActive(s == GameState.Menu);
            if (_pause) _pause.SetActive(s == GameState.Paused);
            if (s == GameState.Menu) { if (_over) _over.SetActive(false); if (_hud) _hud.SetActive(false); }
        }

        public void ShowMenu()
        {
            if (_menu) _menu.SetActive(true);
            if (_hud) _hud.SetActive(false);
            if (_pause) _pause.SetActive(false);
            if (_over) _over.SetActive(false);
            _endlessBest.text = $"最高分  {_gm.EndlessBestScore:N0}\n最远距离  {_gm.EndlessBestDistance:N0} m";
            for (int i = 0; i < _stageStatuses.Length; i++)
            {
                bool cleared = _gm.IsStageCleared(i + 1);
                _stageStatuses[i].text = cleared ? "已通关" : $"{StageConfig.All[i].Length} m";
                _stageStatuses[i].color = cleared ? C_Cyan : C_Grey;
            }
            HighlightMenu(_gm.MenuSelection);
        }

        public void HighlightMenu(int selection)
        {
            for (int i = 0; i < _menuAccents.Length; i++)
                _menuAccents[i].enabled = i == selection;
        }

        public void ShowHud()
        {
            if (_hud) _hud.SetActive(true);
            if (_menu) _menu.SetActive(false);
            if (_pause) _pause.SetActive(false);
            if (_over) _over.SetActive(false);
            _lastScore = _lastDist = _lastSpeed = "";
            _lastRemaining = _lastSlowTenth = -1;
            _comboT = _warnT = _flashT = 0f;
            if (_comboGroup) _comboGroup.alpha = 0f;
            if (_warnGroup) _warnGroup.alpha = 0f;
        }

        public void HideHud()
        {
            if (_hud) _hud.SetActive(false);
        }

        public void ShowPause()
        {
            if (_pause) _pause.SetActive(true);
        }

        public void HidePause()
        {
            if (_pause) _pause.SetActive(false);
        }

        public void ShowResult(bool victory)
        {
            if (_hud) _hud.SetActive(false);
            if (_over) _over.SetActive(true);
            _goTitle.text = victory ? "关 卡 通 过" : "驾 驶 终 止";
            _goTitle.color = victory ? C_Cyan : C_Red;
            _goStage.text = _gm.IsEndless ? $"无尽模式 · 车流强度 {_gm.TrafficTier} / {StageConfig.All.Length}" : $"第 {_gm.StageNumber} 关";
            if (_goScore) _goScore.text = _gm.Score.ToString("N0");
            if (_goDist) _goDist.text = "行驶 " + Mathf.FloorToInt(_gm.Distance) + " m";
            if (_goCombo) _goCombo.text = "最高连击 ×" + _gm.MaxCombo;
            if (_goBest) _goBest.text = "最高分 " + _gm.BestScore;
            if (_goRecord) _goRecord.gameObject.SetActive(_gm.NewRecord);
            if (_comboGroup) _comboGroup.alpha = 0f;

            bool canAdvance = victory && _gm.HasNextStage;
            _nextButton.gameObject.SetActive(canAdvance);
            PlaceFromTopLeft(_retryButton, canAdvance ? 77 : 192, 591, 234, 54);
            PlaceFromTopLeft(_menuButton, canAdvance ? 323 : 454, 591, 234, 54);
        }

        public void SetCombo(int combo)
        {
            if (!_comboText || !_comboGroup) return;
            if (combo <= 1)
            {
                _comboT = 0f;
                _comboGroup.alpha = 0f;
                return;
            }
            _comboText.text = "C O M B O   ×" + combo;
            _comboT = 1f;
        }

        public void AnnounceStage(int stage, int length)
        {
            _stageLabel.text = $"第 {stage} 关";
            UpdateStageDistance(length);
            _stageFill.fillAmount = 0f;
            _stageFill.color = C_Cyan;
            Announce($"第 {stage} 关开始");
        }

        public void AnnounceEndlessTier(int tier)
        {
            _stageLabel.text = "无尽模式";
            _stageDistance.text = $"车流强度 {tier} / {StageConfig.All.Length}";
            _stageFill.fillAmount = (float)tier / StageConfig.All.Length;
            _stageFill.color = C_Amber;
            Announce(tier == 1 ? "无尽模式开始" : $"车流强度升至 {tier}");
        }

        void Announce(string message)
        {
            _warnText.text = message;
            _warnT = 1.6f;
            if (_warnGroup) _warnGroup.alpha = 1f;
        }

        void UpdateStageDistance(int remaining)
        {
            if (remaining == _lastRemaining) return;
            _lastRemaining = remaining;
            _stageDistance.text = $"距本关终点 {remaining} m";
        }

        public void FlashAeb()
        {
            _flashT = 1f;
        }

        public void FloatText(string msg, Color color)
        {
            if (!_floatLayer) return;
            var t = NewText(_floatLayer, "float", msg, 46, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place((RectTransform)t.transform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.5f),
                new Vector2(Random.Range(-120f, 120f), 0f), new Vector2(400, 60));
            AddShadow(t, 0.8f, 3f);
            StartCoroutine(FloatRoutine(t));
        }

        IEnumerator FloatRoutine(Text t)
        {
            float k = 0f;
            const float dur = 0.9f;
            var rt = (RectTransform)t.transform;
            Vector2 p0 = rt.anchoredPosition;
            Color c = t.color;
            while (k < dur)
            {
                k += Time.deltaTime;
                float f = Mathf.Clamp01(k / dur);
                rt.anchoredPosition = p0 + new Vector2(0f, f * 120f);
                float s = 1f + (1f - f) * 0.35f;
                rt.localScale = new Vector3(s, s, 1f);
                c.a = 1f - Mathf.Pow(f, 2.2f);
                t.color = c;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ==================================================================
        //  每帧刷新
        // ==================================================================
        void Update()
        {
            float udt = Time.unscaledDeltaTime;

            // HUD 数值
            if (_gm && _gm.State == GameState.Playing && _hud && _hud.activeSelf)
            {
                if (!_gm.IsEndless)
                {
                    UpdateStageDistance(Mathf.CeilToInt(_gm.FinishDistance - _gm.Distance));
                    _stageFill.fillAmount = _gm.Distance / _gm.FinishDistance;
                }
                string sc = _gm.Score.ToString("N0");
                if (sc != _lastScore && _scoreVal) { _scoreVal.text = sc; _lastScore = sc; }

                string ds = Mathf.FloorToInt(_gm.Distance) + " m";
                if (ds != _lastDist && _distVal)
                {
                    _distVal.text = ds;
                    _lastDist = ds;
                    if (_bestVal) _bestVal.text = "BEST " + Mathf.Max(_gm.BestScore, _gm.Score).ToString("N0");
                }

                string sp = Mathf.RoundToInt(_gm.Speed * 3.6f).ToString();
                if (sp != _lastSpeed && _speedVal) { _speedVal.text = sp; _lastSpeed = sp; }

                // 能量条
                if (_gm.Player && _energyFill)
                {
                    _shieldStatus.text = _gm.Player.ShieldActive ? "护盾就绪 · 可抵挡一次碰撞" : "";
                    int slowTenth = Mathf.CeilToInt(_gm.Player.SlowTimeLeft * 10f);
                    if (slowTenth != _lastSlowTenth)
                    {
                        _lastSlowTenth = slowTenth;
                        _slowStatus.text = slowTenth > 0 ? $"缓速中 · {slowTenth / 10f:0.0} 秒" : "";
                    }
                    float e = _gm.Player.Energy / 100f;
                    _energyFill.fillAmount = Mathf.Clamp01(e);
                    bool ready = _gm.Player.Energy >= GameConfig.AebCost && _gm.Player.CooldownLeft <= 0f && !_gm.Player.AebActive;
                    _energyFill.color = ready ? C_Cyan : new Color(0.55f, 0.62f, 0.66f, 0.9f);
                    if (_gm.Player.AebActive) _energyFill.color = new Color(1f, 0.85f, 0.35f);
                    if (_energyHint)
                    {
                        if (_gm.Player.AebActive) { _energyHint.text = "AEB ACTIVE"; _energyHint.color = C_Amber; }
                        else if (_gm.Player.CooldownLeft > 0f) { _energyHint.text = "COOL " + _gm.Player.CooldownLeft.ToString("0.0") + "s"; _energyHint.color = C_Grey; }
                        else { _energyHint.text = "SPACE"; _energyHint.color = ready ? C_Cyan : C_Grey; }
                    }
                }
            }

            // 连击淡出
            if (_comboGroup)
            {
                if (_comboT > 0f)
                {
                    _comboT -= udt;
                    _comboGroup.alpha = 1f;
                    if (_comboText)
                    {
                        float pop = 1f + Mathf.Max(0f, _comboT - 0.85f) * 1.4f;
                        _comboText.transform.localScale = new Vector3(pop, pop, 1f);
                    }
                }
                else if (_comboGroup.alpha > 0f)
                {
                    _comboGroup.alpha = Mathf.MoveTowards(_comboGroup.alpha, 0f, udt * 2.2f);
                }
            }

            // 提速警告
            if (_warnGroup)
            {
                if (_warnT > 0f)
                {
                    _warnT -= udt;
                    _warnGroup.alpha = Mathf.Clamp01(_warnT / 0.45f);
                    if (_warnText)
                    {
                        float s = 1f + (1.6f - _warnT) * 0.08f;
                        _warnText.transform.localScale = new Vector3(s, s, 1f);
                    }
                }
                else if (_warnGroup.alpha > 0f)
                {
                    _warnGroup.alpha = Mathf.MoveTowards(_warnGroup.alpha, 0f, udt * 4f);
                }
            }

            // AEB 闪光
            if (_flashImg)
            {
                if (_flashT > 0f)
                {
                    _flashT -= udt * 2.4f;
                    float a = Mathf.Clamp01(_flashT) * 0.55f;
                    _flashImg.color = new Color(0.25f, 1f, 1f, a);
                }
                else if (_flashImg.color.a > 0f)
                {
                    var c = _flashImg.color;
                    c.a = 0f;
                    _flashImg.color = c;
                }
            }
        }
    }
}
