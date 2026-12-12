using System.Collections.Generic;
using UnityEngine;

namespace Autopilot
{
    /// <summary>按行驶距离生成车流，每波预留一条可从上一波抵达的车道。</summary>
    public class ObstacleSpawner : MonoBehaviour
    {
        const float LookAhead = 16.5f;
        float _nextEncounter;
        int _wave;
        int _freeLane;
        int _powerupIndex;

        public void ResetRun(int firstPowerup)
        {
            _powerupIndex = firstPowerup;
            _nextEncounter = 21f;
            _freeLane = 1;
            _wave = 0;
        }

        public void SpawnDueWaves(GameManager gm)
        {
            while (_nextEncounter <= gm.FinishDistance - 9f && _nextEncounter - gm.Distance <= LookAhead)
            {
                SpawnWave(gm);
                _nextEncounter += gm.Traffic.WaveGap + Random.Range(0f, 0.8f);
            }
        }

        void SpawnWave(GameManager gm)
        {
            _wave++;
            int lastLane = GameConfig.LaneX.Length - 1;
            _freeLane = Random.Range(Mathf.Max(0, _freeLane - 1), Mathf.Min(lastLane, _freeLane + 1) + 1);
            int first = (_freeLane + 1) % GameConfig.LaneX.Length;
            int second = (_freeLane + 2) % GameConfig.LaneX.Length;
            if (Random.value < 0.5f) (first, second) = (second, first);

            bool doubleWave = Random.value < gm.Traffic.DoubleChance;
            bool merge = Random.value < gm.Traffic.MergeChance;
            if (merge && Mathf.Abs(first - _freeLane) > 1) (first, second) = (second, first);

            SpawnCar(gm, merge ? _freeLane : first, first, _nextEncounter, merge);
            if (doubleWave)
                SpawnCar(gm, second, second, _nextEncounter, false);

            // 第二波先介绍道具，之后每四波出现一次，始终在该波的空车道。
            if (_wave % 4 == 2)
            {
                var kind = (PickupKind)(1 + _powerupIndex % 3);
                _powerupIndex++;
                SpawnPickup(gm, _freeLane, _nextEncounter, kind);
            }
            else
            {
                int count = Random.Range(2, 4);
                for (int i = 0; i < count; i++)
                    SpawnPickup(gm, _freeLane, _nextEncounter - i * 1.65f, PickupKind.Data);
            }
        }

        void SpawnCar(GameManager gm, int startLane, int endLane, float encounter, bool merge)
        {
            bool truck = !merge && Random.value < Mathf.Lerp(0.10f, 0.31f, (gm.TrafficTier - 1) / 9f);
            var kind = truck ? ObstacleKind.Truck : (ObstacleKind)Random.Range(0, 3);
            float scaleX = truck ? 1.12f : 1f;
            float scaleY = truck ? 1.46f : 1f;
            float approach = truck ? Random.Range(0.88f, 0.97f) : Random.Range(0.72f, 0.93f);

            var go = new GameObject("Obstacle_" + kind);
            go.transform.localScale = new Vector3(scaleX, scaleY, 1f);

            var shadow = new GameObject("shadow");
            shadow.transform.SetParent(go.transform, false);
            shadow.transform.localPosition = new Vector3(0.10f, -0.10f, 0f);
            var ssr = shadow.AddComponent<SpriteRenderer>();
            ssr.sprite = ArtFactory.Shadow;
            ssr.sortingOrder = 1;
            ssr.color = new Color(1f, 1f, 1f, 0.85f);
            shadow.transform.localScale = new Vector3(1f / scaleX, 1f / scaleY, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArtFactory.EnemyCar((int)kind);
            sr.sortingOrder = 2;

            var ob = go.AddComponent<Obstacle>();
            ob.Kind = kind;
            ob.HalfW = truck ? 0.74f : GameConfig.ObstacleHalfW;
            ob.HalfH = truck ? 2.00f : GameConfig.ObstacleHalfH;
            ob.Initialize(startLane, endLane, encounter, approach, gm.Distance);
            gm.Obstacles.Add(ob);
        }

        void SpawnPickup(GameManager gm, int lane, float encounter, PickupKind kind)
        {
            var go = new GameObject("Pickup_" + kind);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ArtFactory.Pickup(kind);
            sr.sortingOrder = kind == PickupKind.Data ? 1 : 4;

            var pickup = go.AddComponent<RoadPickup>();
            pickup.Initialize(kind, lane, encounter, gm.Distance);
            gm.Pickups.Add(pickup);
        }
    }

    /// <summary>
    /// 无限滚动背景：路面 + 两侧护栏地面。两张图首尾相接循环。
    /// </summary>
    public class RoadScroller : MonoBehaviour
    {
        const float TileH = 16f;
        readonly List<Transform> _tiles = new List<Transform>();

        void Awake()
        {
            Build();
        }

        void Build()
        {
            // 路面
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Road_" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(0f, i * TileH, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ArtFactory.Road;
                sr.sortingOrder = -20;
                _tiles.Add(go.transform);
            }

            // 两侧（每侧两张）：护栏要贴着路面边缘，所以左条不翻转、右条翻转
            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? 1f : -1f;
                float x = side == 0 ? -8.84f : 8.84f;
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject("Side_" + side + "_" + i);
                    go.transform.SetParent(transform, false);
                    go.transform.position = new Vector3(x, i * TileH, 0f);
                    go.transform.localScale = new Vector3(sign * 1.42f, 1f, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = ArtFactory.SideStrip;
                    sr.sortingOrder = -30;
                    _tiles.Add(go.transform);
                }
            }

            // 路缘发光细线（静态，衬托科技感）
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -5.98f : 5.98f;
                var go = new GameObject("EdgeGlow_" + side);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                go.transform.localScale = new Vector3(0.075f, 34f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ArtFactory.Pixel;
                sr.sortingOrder = -15;
                sr.color = new Color(0.32f, 0.86f, 0.94f, 0.30f);
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;
            if (gm.State == GameState.Paused) return;

            float dy = gm.WorldSpeed * Time.deltaTime;
            if (dy <= 0f) return;

            for (int i = 0; i < _tiles.Count; i++)
            {
                var t = _tiles[i];
                if (!t) continue;
                Vector3 p = t.position;
                p.y -= dy;
                if (p.y <= -TileH) p.y += TileH * 2f;
                t.position = p;
            }
        }
    }
}
