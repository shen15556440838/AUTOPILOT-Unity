using UnityEngine;

namespace Autopilot
{
    public enum ObstacleKind
    {
        Car0 = 0,
        Car1 = 1,
        Car2 = 2,
        Truck = 3
    }

    /// <summary>随车流前行，可在抵达玩家前先打灯再并线。</summary>
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind Kind;
        public float HalfW = GameConfig.ObstacleHalfW;
        public float HalfH = GameConfig.ObstacleHalfH;

        float _startX, _endX, _encounter, _approach;
        SpriteRenderer _signal;
        float _blink;

        public void Initialize(int startLane, int endLane, float encounter, float approach, float distance)
        {
            _startX = GameConfig.LaneX[startLane];
            _endX = GameConfig.LaneX[endLane];
            _encounter = encounter;
            _approach = approach;

            if (startLane != endLane)
            {
                var signal = new GameObject("TurnSignal");
                signal.transform.SetParent(transform, false);
                float direction = Mathf.Sign(_endX - _startX);
                signal.transform.localPosition = new Vector3(direction * 1.08f, -0.72f, 0f);
                _signal = signal.AddComponent<SpriteRenderer>();
                _signal.sprite = ArtFactory.TurnSignal;
                _signal.flipX = direction < 0f;
                _signal.sortingOrder = 5;
            }
            Move(distance);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || gm.State != GameState.Playing) return;

            _blink += Time.deltaTime;
            Move(gm.Distance);

            if (transform.position.y < GameConfig.DespawnY)
            {
                gm.Obstacles.Remove(this);
                if (gameObject) Destroy(gameObject);
            }
        }

        void Move(float distance)
        {
            float untilEncounter = _encounter - distance;
            float merge = Mathf.InverseLerp(8.4f, 5.5f, untilEncounter);
            float x = Mathf.SmoothStep(_startX, _endX, merge);
            float y = GameConfig.PlayerY + untilEncounter * _approach;
            transform.position = new Vector3(x, y, 0f);

            if (_signal)
            {
                _signal.enabled = merge < 1f;
                _signal.color = new Color(1f, 1f, 1f, Mathf.Sin(_blink * 20f) >= 0f ? 1f : 0.30f);
                float tilt = Mathf.Sin(merge * Mathf.PI) * Mathf.Sign(_startX - _endX) * 13f;
                transform.rotation = Quaternion.Euler(0f, 0f, tilt);
            }
        }
    }

    public enum PickupKind
    {
        Data,
        Shield,
        Battery,
        Slow
    }

    /// <summary>随道路滚动的数据球或增益道具。</summary>
    public class RoadPickup : MonoBehaviour
    {
        public PickupKind Kind { get; private set; }
        float _t;
        float _baseX;
        float _encounter;
        bool _consumed;

        public static Color32 Tint(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.Shield: return new Color32(139, 183, 255, 255);
                case PickupKind.Battery: return new Color32(140, 244, 133, 255);
                case PickupKind.Slow: return new Color32(255, 199, 98, 255);
                default: return ArtFactory.Cyan;
            }
        }

        public void Initialize(PickupKind kind, int lane, float encounter, float distance)
        {
            Kind = kind;
            _baseX = GameConfig.LaneX[lane];
            _encounter = encounter;
            _t = Random.Range(0f, 6.28f);
            Move(distance);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || gm.State != GameState.Playing) return;
            if (_consumed) return;

            _t += Time.deltaTime;
            Move(gm.Distance);
            if (Kind == PickupKind.Data)
                transform.Rotate(0f, 0f, 90f * Time.deltaTime);

            float pulse = 1f + Mathf.Sin(_t * 5f) * 0.07f;
            transform.localScale = new Vector3(pulse, pulse, 1f);

            if (transform.position.y < GameConfig.DespawnY)
            {
                gm.Pickups.Remove(this);
                Destroy(gameObject);
            }
        }

        void Move(float distance)
        {
            float x = _baseX + Mathf.Sin(_t * 2.2f) * 0.10f;
            float y = GameConfig.PlayerY + _encounter - distance;
            transform.position = new Vector3(x, y, 0f);
        }

        /// <summary>拾取动画：放大淡出后销毁。</summary>
        public void Consume()
        {
            _consumed = true;
            StartCoroutine(ConsumeRoutine());
        }

        System.Collections.IEnumerator ConsumeRoutine()
        {
            var sr = GetComponent<SpriteRenderer>();
            float t = 0f;
            const float dur = 0.26f;
            Vector3 s0 = transform.localScale;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                transform.localScale = s0 * (1f + k * 1.6f);
                transform.Rotate(0f, 0f, 420f * Time.deltaTime);
                if (sr) { var c = sr.color; c.a = 1f - k; sr.color = c; }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
