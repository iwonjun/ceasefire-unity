using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>07소대의 정비 트럭. 정해 둔 길을 따라가고, 앞이 막히면 선다.</summary>
    public sealed class Truck : Ward
    {
        public const float HalfWidth = 1.7f, HalfLength = 5.6f, Axle = 3.1f; const float Hurry = 1.6f, Brake = 3.2f;
        public float Cruise = 4.2f; public bool Go; public float At { get; private set; } public float Stop; public float Speed { get; private set; } public Track Track { get; private set; } public Mech InWay { get; private set; }
        public bool There => At >= Stop - 0.3f; public Vector3 Nose => transform.position + transform.forward * HalfLength; AudioSource engine; float low, high, smokeAt;
        public override Vector3 Aim => transform.position + Vector3.up * 1.9f; public override float SlashReach => 1.2f; public override float BlastReach => 1.2f; protected override float Stray => 0.5f;
        public override Vector3 Touch(Vector3 from) { var p = transform.InverseTransformPoint(from); return transform.TransformPoint(new Vector3(Mathf.Clamp(p.x, -HalfWidth, HalfWidth), Mathf.Clamp(p.y, 0.4f, 3.4f), Mathf.Clamp(p.z, -HalfLength, HalfLength))); }

        /// <param name="points">지나갈 자리. 모퉁이는 둥글게 깎는다</param>
        public void Route(string label, params Vector3[] points)
        {
            Label = label; var line = new List<Vector3>(points); for (int n = 0; n < 3; n++) { var next = new List<Vector3> { line[0] }; for (int i = 0; i + 1 < line.Count; i++) { next.Add(Vector3.Lerp(line[i], line[i + 1], 0.25f)); next.Add(Vector3.Lerp(line[i], line[i + 1], 0.75f)); } next.Add(line[line.Count - 1]); line = next; }
            Track = new Track(line); if (!GetComponent<Collider>()) { var c = gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.9f, 0); c.size = new Vector3(HalfWidth * 2, 3.8f, HalfLength * 2); gameObject.layer = Layers.World; }
            if (!GetComponent<Rigidbody>()) gameObject.AddComponent<Rigidbody>().isKinematic = true; engine = Sound.Loop("bus_loop", transform, 0.3f); gameObject.SetActive(true); Place(2 * Axle + 0.1f);
        }
        /// <summary>서 있는 동안 기체들이 이 차를 돌아서 가게 한다</summary>
        public void Block() { var o = gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.shape = UnityEngine.AI.NavMeshObstacleShape.Box; o.center = new Vector3(0, 1.9f, 0); o.size = new Vector3(HalfWidth * 2, 5, HalfLength * 2); o.carving = true; o.carveOnlyStationary = true; o.carvingTimeToStationary = 0.4f; o.carvingMoveThreshold = 0.3f; }
        /// <summary>앞바퀴가 그 자리에 가장 가까워지는 거리</summary>
        public float Near(Vector3 p) { float best = 0, near = 1e9f; for (float s = 0; s < Track.Length; s += 0.5f) { var q = Track.Point(s); float d = new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude; if (d < near) { near = d; best = s; } } return best; }
        public void Place(float at) { At = Stop = at; Speed = 0; low = Ground(Track.Point(At - 2 * Axle), Track.Point(At).y); high = Ground(Track.Point(At), Track.Point(At).y); Follow(9); }
        float Ground(Vector3 p, float now) { foreach (var h in Physics.RaycastAll(new Vector3(p.x, now + 1.6f, p.z), Vector3.down, 4, Layers.WorldMask)) if (!h.collider.transform.IsChildOf(transform)) return h.point.y; return now; }
        void Follow(float dt)
        {
            Vector3 f = Track.Point(At), r = Track.Point(At - 2 * Axle); f.y = high = Mathf.MoveTowards(high, Ground(f, high), dt * 1.2f); r.y = low = Mathf.MoveTowards(low, Ground(r, low), dt * 1.2f); var d = f - r; if (d.sqrMagnitude > 0.01f) transform.SetPositionAndRotation((f + r) / 2 + Vector3.up * (Speed > 0.2f ? (Mathf.PerlinNoise(At * 0.6f, 3) - 0.5f) * 0.06f : 0), Quaternion.LookRotation(d));
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Track == null) return; InWay = null; foreach (var m in Mech.All) { var p = transform.InverseTransformPoint(m.transform.position); if (p.y < 5 && p.z > HalfLength - 1 && p.z < HalfLength + 3 + Speed && Mathf.Abs(p.x) < HalfWidth + 1.1f) { InWay = m; break; } }
            float left = Stop - At, top = Destroyed || !Go || left <= 0 || InWay ? 0 : Mathf.Min(Cruise, Mathf.Sqrt(2 * Hurry * Mathf.Max(0, left)) + 0.15f); Speed = Mathf.MoveTowards(Speed, top, (top > Speed ? Hurry : InWay ? 7 : Brake) * dt); At = Mathf.Min(Mathf.Max(Stop, At), At + Speed * dt); if (Speed > 0.001f) Follow(dt);
            if (InWay && InWay.Stopped && Go && left > 1) InWay.Body.Move(transform.right * (transform.InverseTransformPoint(InWay.transform.position).x >= 0 ? 1.4f : -1.4f) * dt); // 쓰러진 기체는 옆으로 민다
            engine.pitch = Mathf.Lerp(engine.pitch, Destroyed ? 0.2f : 0.7f + 0.5f * Speed / Cruise, 2 * dt); engine.volume = Mathf.MoveTowards(engine.volume, (Destroyed ? 0 : 0.25f + 0.3f * Speed / Cruise) * Settings.Effects, dt);
            if (Ratio < 0.5f && Time.time > smokeAt) { smokeAt = Time.time + Mathf.Lerp(0.05f, 0.3f, Ratio * 2); Fx.Fume(Nose + Vector3.up * 1.6f - transform.forward, Destroyed ? 1 : 0.5f); }
        }
        protected override void Fall() { Sound.At("mech_stop", transform.position, 1); Sound.At("fall", Nose, 0.6f); for (int i = 0; i < 12; i++) Fx.Fume(Nose + Vector3.up * 1.6f, 1); }
    }
}
