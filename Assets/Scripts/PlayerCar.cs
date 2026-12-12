using UnityEngine;

namespace Autopilot
{
    /// <summary>
    /// 玩家车：三车道换道（带惯性倾斜）、AEB 自动紧急制动（世界减速）、能量槽。
    /// </summary>
    public class PlayerCar : MonoBehaviour
    {
        public int Lane { get; private set; } = 1;
        public float X { get; private set; }
        public float TimeMul { get; private set; } = 1f;
        public float Energy { get; set; } = 100f;
        public bool AebActive { get; private set; }
        public float CooldownLeft { get; private set; }
        public float AebRemain { get; private set; }
        public float SlowTimeLeft { get; private set; }
        public bool ShieldActive { get; private set; }

        SpriteRenderer _sr;
        SpriteRenderer _brake;
        SpriteRenderer _shield;
        Transform _shadow;
        float _xv;
        float _aebTimer;
        float _coolTimer;
        float _bob;
        bool _dead;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _shadow = transform.Find("shadow");
            _brake = transform.Find("brake") ? transform.Find("brake").GetComponent<SpriteRenderer>() : null;
            if (_brake) _brake.enabled = false;

            var shield = new GameObject("shield");
            shield.transform.SetParent(transform, false);
            shield.transform.localScale = new Vector3(1.30f, 2.04f, 1f);
            _shield = shield.AddComponent<SpriteRenderer>();
            _shield.sprite = ArtFactory.Shockwave;
            _shield.sortingOrder = 11;
            _shield.enabled = false;
        }

        public void Respawn()
        {
            _dead = false;
            Lane = 1;
            X = 0f;
            _xv = 0f;
            TimeMul = 1f;
            Energy = 100f;
            AebActive = false;
            AebRemain = 0f;
            _aebTimer = 0f;
            _coolTimer = 0f;
            CooldownLeft = 0f;
            SlowTimeLeft = 0f;
            ShieldActive = false;
            _shield.enabled = false;
            _bob = 0f;
            transform.position = new Vector3(0f, GameConfig.PlayerY, 0f);
            transform.rotation = Quaternion.identity;
            if (_sr) { _sr.enabled = true; _sr.color = Color.white; }
            if (_brake) _brake.enabled = false;
            if (_shadow) _shadow.localPosition = new Vector3(0.06f, -0.14f, 0f);
        }

        public void OnCrash()
        {
            _dead = true;
            TimeMul = 1f;
            if (_sr) _sr.enabled = false;
            if (_brake) _brake.enabled = false;
            _shield.enabled = false;
        }

        public void GrantShield()
        {
            ShieldActive = true;
            _shield.enabled = true;
        }

        public bool ConsumeShield()
        {
            if (!ShieldActive) return false;
            ShieldActive = false;
            _shield.enabled = false;
            return true;
        }

        public void RechargeAeb()
        {
            Energy = 100f;
            _coolTimer = 0f;
            CooldownLeft = 0f;
        }

        public void GrantSlow()
        {
            SlowTimeLeft = GameConfig.PickupSlowDuration;
        }

        /// <summary>仅供自动演示/测试使用。</summary>
        public void DebugSetLane(int lane)
        {
            Lane = Mathf.Clamp(lane, 0, GameConfig.LaneX.Length - 1);
        }

        /// <summary>仅供自动演示/测试使用。</summary>
        public void DebugTriggerAeb()
        {
            if (CooldownLeft > 0f || Energy < GameConfig.AebCost) return;
            AebActive = true;
            AebRemain = GameConfig.AebDuration;
            _aebTimer = 0f;
            _coolTimer = GameConfig.AebCooldown;
            CooldownLeft = _coolTimer;
            Energy = Mathf.Max(0f, Energy - GameConfig.AebCost);
            var gm = GameManager.I;
            if (gm) { gm.PlaySfx(AudioFactory.Aeb, 0.75f); if (gm.UI) gm.UI.FlashAeb(); }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;

            if (_dead) return;

            if (gm.State == GameState.Menu)
            {
                // 菜单待机：轻微浮动，回中
                _bob += Time.deltaTime;
                Lane = 1;
                X = Mathf.Lerp(X, 0f, Time.deltaTime * 4f);
                float y = GameConfig.PlayerY + Mathf.Sin(_bob * 2.1f) * 0.06f;
                transform.position = new Vector3(X, y, 0f);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_bob * 1.4f) * 1.6f);
                TimeMul = 1f;
                Energy = Mathf.MoveTowards(Energy, 100f, Time.deltaTime * 30f);
                return;
            }

            if (gm.State != GameState.Playing) return;

            float dt = Time.deltaTime;

            // ---- 换道输入 ----
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                Lane = Mathf.Max(0, Lane - 1);
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                Lane = Mathf.Min(GameConfig.LaneX.Length - 1, Lane + 1);

            float targetX = GameConfig.LaneX[Lane];
            X = Mathf.SmoothDamp(X, targetX, ref _xv, 0.095f, 40f, dt);

            // ---- AEB ----
            _coolTimer = Mathf.Max(0f, _coolTimer - dt);
            CooldownLeft = _coolTimer;
            if (_coolTimer <= 0f && Energy >= GameConfig.AebCost && !AebActive && !gm.InputLocked &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.K)))
            {
                AebActive = true;
                AebRemain = GameConfig.AebDuration;
                _aebTimer = 0f;
                _coolTimer = GameConfig.AebCooldown;
                CooldownLeft = _coolTimer;
                Energy = Mathf.Max(0f, Energy - GameConfig.AebCost);
                gm.PlaySfx(AudioFactory.Aeb, 0.75f);
                if (gm.Shake) gm.Shake.Shake(0.10f, 0.28f);
                if (gm.UI) gm.UI.FlashAeb();
            }

            if (AebActive)
            {
                _aebTimer += dt;
                AebRemain = Mathf.Max(0f, GameConfig.AebDuration - _aebTimer);
                if (_aebTimer >= GameConfig.AebDuration) AebActive = false;
            }

            // ---- 能量回复 ----
            Energy = Mathf.Min(100f, Energy + GameConfig.EnergyRegen * dt);

            // ---- 时间缩放（AEB 减速 / 恢复）----
            SlowTimeLeft = Mathf.Max(0f, SlowTimeLeft - dt);
            float targetMul = 1f;
            if (SlowTimeLeft > 0f) targetMul = GameConfig.PickupSlow;
            if (AebActive) targetMul = GameConfig.AebSlow;
            float rate = targetMul < 1f ? 15f : 5f;
            TimeMul = Mathf.Lerp(TimeMul, targetMul, Mathf.Clamp01(dt * rate));

            // ---- 视觉 ----
            float y2 = GameConfig.PlayerY + Mathf.Sin(Time.time * 9f) * 0.012f;
            transform.position = new Vector3(X, y2, 0f);

            float tilt = Mathf.Clamp(-_xv * 1.15f, -13f, 13f);
            if (AebActive) tilt += Mathf.Sin(Time.time * 46f) * 0.9f; // 制动的轻微抖动
            transform.rotation = Quaternion.Euler(0f, 0f, tilt);

            if (_shadow)
            {
                _shadow.localPosition = new Vector3(0.10f, -0.12f, 0f);
                _shadow.rotation = Quaternion.identity;
            }

            if (_brake) _brake.enabled = AebActive;
            if (ShieldActive)
            {
                Color tint = RoadPickup.Tint(PickupKind.Shield);
                tint.a = 0.69f + Mathf.Sin(Time.time * 5f) * 0.14f;
                _shield.color = tint;
            }
            if (_sr)
            {
                // AEB 时车身偏青色发光，撞击后由 OnCrash 处理
                _sr.color = AebActive ? Color.Lerp(Color.white, new Color(0.7f, 1f, 1f), 0.45f) : Color.white;
            }
        }
    }
}
