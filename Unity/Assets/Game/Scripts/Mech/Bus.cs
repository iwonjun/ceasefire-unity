using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire
{
    /// <summary>주민이 탄 버스. 앞뒤 바퀴 축이 같은 길을 밟고 간다. 앞이 막히면 서고, 비키면 다시 간다.</summary>
    public sealed class Bus : Ward
    {
        public const float Size = 0.78f, HalfWidth = 1.88f, HalfLength = 6.3f, Axle = 3.6f, Gap = 5; // 전장 맵의 버스(16m)는 광장을 돌기에 길어서 실제 버스에 가까운 12.6m로 줄여 쓴다
        static readonly Road.Shape Body = new Road.Shape { HalfWidth = HalfWidth, HalfLength = HalfLength, Axle = Axle, Turn = 9 };
        const float Hurry = 0.7f, Brake = 1.5f; /// <summary>달리는 빠르기(m/s). 노인이 많이 타서 사람이 뛰는 정도로만 간다</summary>
        public float Cruise = 3.3f;
        public Track Track { get; private set; } public float At { get; private set; } /* 앞바퀴 축이 온 거리 */ public float Stop; public bool Go; public float Speed { get; private set; }
        public Bus Leader; /* 앞서가는 버스 */ public Mech InWay { get; private set; } public bool There => At >= Stop - 0.3f || Waited > 2 && Stop - At < 12; // 다 와서 누가 자리를 막고 있으면 거기서 선 것으로 친다
        /// <summary>정한 길에서 차체와 벽이 가장 가까워지는 거리</summary>
        public float Margin { get; private set; }
        /// <summary>멈춰 선 시간(초)</summary>
        public float Waited { get; private set; }
        /// <summary>안에서 몸싸움이 나 차체가 흔들리는 정도(0~1)</summary>
        public float Brawl; AudioSource engine; NavMeshObstacle block; float low, high, bounce, smokeAt, sway; /* 뒤축과 앞축의 높이 */
        public Vector3 Nose => transform.position + transform.forward * HalfLength;
        protected override float Stray => 0.35f; // 볼렌은 사람을 쏘지 말라는 명령을 받았다. 버스 쪽으로는 조심해서 쏜다
        public override Vector3 Aim => transform.position + Vector3.up * 1.9f;
        public override Vector3 Touch(Vector3 from) { var p = transform.InverseTransformPoint(from); return transform.TransformPoint(new Vector3(Mathf.Clamp(p.x, -HalfWidth, HalfWidth), Mathf.Clamp(p.y, 0.4f, 3.6f), Mathf.Clamp(p.z, -HalfLength, HalfLength))); }
        public override float SlashReach => 1.2f; public override float BlastReach => 1.5f;

        Vector3 ahead = Vector3.left;
        /// <summary>장면에 세워 둔 버스를 몰 수 있게 바꾼다</summary> <param name="heading">가는 쪽. 정하지 않으면 서쪽</param>
        public static Bus Take(string mover, string label, Vector3? heading = null)
        {
            var ahead = heading ?? Vector3.left;
            var look = GameObject.Find("Map").transform.Find("Movers/" + mover); var g = new GameObject(label); g.transform.SetPositionAndRotation(look.position, Quaternion.LookRotation(ahead)); look.SetParent(g.transform, true); look.localScale = Vector3.one * Size;
            var body = g.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.None; var b = g.AddComponent<Bus>(); b.Label = label; b.ahead = ahead; b.low = b.high = look.position.y; b.engine = Sound.Loop("bus_loop", g.transform, 0.5f);
            b.block = g.AddComponent<NavMeshObstacle>(); b.block.shape = NavMeshObstacleShape.Box; b.block.center = new Vector3(0, 2, 0); b.block.size = new Vector3(HalfWidth * 2, 4, HalfLength * 2); b.block.carving = true; b.block.carveOnlyStationary = true; b.block.carvingTimeToStationary = 0.4f; return b;
        }
        /// <summary>지금 자리에서 끝까지 갈 길을 정한다. 갈 수 없으면 false</summary>
        public bool Route(Road road, Vector3 goal)
        {
            var lead = new List<Vector3>(); if (Track == null) for (float d = -Axle - 6; d < Axle; d += 0.5f) lead.Add(transform.position + transform.forward * d); else lead = Track.Between(0, At); // 지나온 길은 그대로 두어 잰 거리가 바뀌지 않는다
            var line = road.Find(lead, goal, ahead, Body, out float margin); if (line == null || Track != null && margin <= 0) return false; Margin = margin; // 돌아가는 길이 벽에 닿으면 가던 길로 가서 민다
            if (Track == null) At = Stop = Vector3.Distance(lead[0], lead[lead.Count - 1]); Track = new Track(line); return true;
        }
        /// <summary>새로 생긴 장애물 때문에 남은 길로 갈 수 없게 되었는지</summary>
        public bool Blocked(Road road) => road.Margin(Track, Body, At) < 0.2f;
        /// <summary>차체의 가운데가 그 x에 서게 할 자리</summary>
        public float Until(float x) => Mathf.Min(Track.Length, Track.Reach(x, 0, ahead.x > 0) + Axle);
        /// <summary>체크포인트에서 이어 할 때 그 자리로 옮긴다</summary>
        public void Place(float x) { At = Stop = Until(x); Speed = 0; low = Ground(Track.Point(At - 2 * Axle), low); high = Ground(Track.Point(At), high); Follow(0); }
        /// <summary>길바닥의 높이. 자기 차체 안에서 재므로 차체는 맞지 않는다</summary>
        static float Ground(Vector3 p, float now) => Physics.Raycast(new Vector3(p.x, now + 1.4f, p.z), Vector3.down, out var h, 3, Layers.WorldMask) ? Mathf.Clamp(h.point.y, -0.1f, 0.5f) : now;
        /// <summary>앞축과 뒤축의 자리</summary>
        public static (Vector3 Front, Vector3 Rear) Axles(Track t, float at) => (t.Point(at), t.Point(at - 2 * Axle));
        void Follow(float dt)
        {
            var (f, r) = Axles(Track, At); f.y = high = Mathf.MoveTowards(high, Ground(f, high), dt * 0.5f); r.y = low = Mathf.MoveTowards(low, Ground(r, low), dt * 0.5f); var d = f - r; if (d.sqrMagnitude > 0.01f) transform.SetPositionAndRotation((f + r) / 2 + Vector3.up * bounce, Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, bounce * 18 + sway));
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Track == null) return; InWay = Ahead(out bool friend); float left = Stop - At, top = Destroyed || !Go || left <= 0 ? 0 : Mathf.Min(Cruise, Mathf.Sqrt(2 * Hurry * Mathf.Max(0, left)) + 0.15f);
            if (InWay || friend) top = 0; Speed = Mathf.MoveTowards(Speed, top, (top > Speed ? Hurry : InWay || friend ? 5 : Brake) * dt); At = Mathf.Min(Stop, At + Speed * dt); Waited = Speed < 0.05f && Go && left > 1 ? Waited + dt : 0;
            if (InWay && InWay.Stopped) Shift(InWay, dt); bounce = Mathf.Lerp(bounce, Speed > 0.2f ? (Mathf.PerlinNoise(At * 0.45f, 3) - 0.5f) * 0.07f : 0, 4 * dt); float lean = Brawl * ((Mathf.PerlinNoise(Time.time * 2.3f, 7) - 0.5f) * 3.4f + Mathf.Sin(Time.time * 9) * 0.35f); sway = Mathf.Lerp(sway, lean, 1 - Mathf.Exp(-9 * dt)); if (Speed > 0.001f || Mathf.Abs(sway) > 0.005f) Follow(dt);
            engine.pitch = Mathf.Lerp(engine.pitch, Destroyed ? 0.2f : 0.8f + 0.4f * Speed / Cruise, 2 * dt); engine.volume = Mathf.MoveTowards(engine.volume, (Destroyed ? 0 : 0.35f + 0.3f * Speed / Cruise) * Settings.Effects, dt);
            if (Ratio < 0.5f && Time.time > smokeAt) { smokeAt = Time.time + Mathf.Lerp(0.05f, 0.3f, Ratio * 2); Fx.Fume(transform.position + transform.forward * (HalfLength - 0.6f) + Vector3.up * 2.4f, Destroyed ? 1 : 0.5f); }
        }
        // 앞 범퍼에서 몇 미터 안에 무엇이 있는지
        Mech Ahead(out bool friend)
        {
            friend = false; if (Leader) { var d = transform.InverseTransformPoint(Leader.transform.position); friend = Leader.At < Leader.Track.Length - 0.5f ? d.z > 0 && d.magnitude < 2 * HalfLength + Gap : d.z > 0 && d.z < 2 * HalfLength + 2 && Track.Gap(Leader.transform.position, At) < 2 * HalfWidth + 0.8f; } // 앞 버스가 끝까지 갔으면 옆자리에 나란히 선다
            float reach = HalfLength + 1.6f + Speed * 0.8f; foreach (var m in Mech.All) { var p = transform.InverseTransformPoint(m.transform.position); if (p.y < 5 && p.z > HalfLength - 0.5f && p.z < reach + 1.2f && Mathf.Abs(p.x) < HalfWidth + 1.05f) return m; } return null;
        }
        // 돌아갈 길도 없이 쓰러진 기체가 막고 있으면 옆으로 민다
        void Shift(Mech m, float dt) { if (Waited < 3) return; float side = transform.InverseTransformPoint(m.transform.position).x >= 0 ? 1 : -1; m.Body.Move(transform.right * side * 1.1f * dt); if (Random.value < dt * 6) Fx.Dust(m.transform.position, 1); }
        protected override void Fall() { Sound.At("mech_stop", transform.position, 1); Sound.At("fall", Nose, 0.6f); for (int i = 0; i < 12; i++) Fx.Fume(Nose + Vector3.up * 2, 1); } // 사람이 탄 차다. 터지지 않고 멈춘다
    }
}
