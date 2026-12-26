using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 처형. 균형이 무너지거나 내구가 얼마 남지 않은 적에게 다가가 칼 단추를 누르면 시작한다.
    /// 여섯 가지 동작마다 카메라 자리가 따로 있고, 그동안 두 기체는 맞지 않는다. 같은 편의 기체는 총 든 팔만 자른다.
    /// </summary>
    public sealed class Finisher : MonoBehaviour
    {
        public static bool On => I && I.busy; static Finisher I; /// <summary>지금 처형할 수 있는 적</summary>
        public static Mech Target => I && !I.busy ? I.near : null; public static event Action<Mech, string> Done; public static int Count; /// <summary>시험할 때 동작을 고른다</summary>
        public static string Force; bool busy, camOwned; Mech near, victim; PlayerPilot pilot; string last = ""; readonly List<string> bag = new List<string>();
        struct Shot { public float At, Fov; public Vector3 From, To, Drift; public Shot(float at, float fx, float fy, float fz, float tx, float ty, float tz, float fov, float dx = 0, float dy = 0, float dz = 0) { At = at; From = new Vector3(fx, fy, fz); To = new Vector3(tx, ty, tz); Fov = fov; Drift = new Vector3(dx, dy, dz); } }
        // 자리는 당하는 쪽의 발밑이 가운데. X는 오른쪽, Z는 하는 쪽에서 당하는 쪽으로
        static readonly Dictionary<string, Shot[]> Shots_ = new Dictionary<string, Shot[]>
        {
            ["Pierce"] = new[] { new Shot(0, 4.2f, 2.6f, -5.6f, 0, 2.6f, -1.2f, 50, -0.6f, 0, 0.8f), new Shot(0.86f, 5.4f, 0.7f, -1.2f, 0, 3.4f, -1.2f, 50, 0, 0.3f, 0.5f), new Shot(1.52f, -3.4f, 2.4f, 5.4f, 0, 2.2f, -0.6f, 58, 0, 0, 1.6f) },
            ["Cross"] = new[] { new Shot(0, 5.2f, 2.8f, -3.2f, 0, 2.6f, -1, 48, -0.8f, 0, 0.6f), new Shot(0.94f, 3.6f, 1.2f, 8.6f, 0.4f, 2.4f, 1.4f, 44, -0.4f, 0, 0.6f) },
            ["Gun"] = new[] { new Shot(0, -3.6f, 3.4f, -7.0f, 0, 2.6f, -0.4f, 48, 0.3f, 0, 0.6f), new Shot(0.68f, 5.2f, 2.0f, -1.6f, 0, 2.8f, -1.3f, 42, -0.5f, 0, 0), new Shot(1.36f, 3.6f, 0.8f, 5.8f, 0, 2.6f, -0.4f, 56, 0, 0.3f, 1.4f) },
            ["Drop"] = new[] { new Shot(0, 5.6f, 0.9f, -4.8f, 0, 3.4f, -2, 54, 0, 0, 0.4f), new Shot(0.5f, 2.2f, 9.4f, -3.6f, 0, 2.4f, -0.6f, 52, 0, -1.6f, 0.4f), new Shot(0.96f, 4.6f, 1.2f, 3.6f, 0, 2, -1, 50, 0.5f, 0.2f, 0.4f) },
            ["Back"] = new[] { new Shot(0, 5.0f, 2.8f, -3.4f, 0, 2.6f, -1, 48, -0.5f, 0, 0.4f), new Shot(0.5f, 2.6f, 1.6f, 5.2f, 0, 3.0f, -0.6f, 44, 0, 0, -0.4f), new Shot(1.26f, 5.8f, 3.8f, -5.6f, 0, 1.8f, 0, 54, 0, 0, -0.5f) },
            ["Disarm"] = new[] { new Shot(0, 4.8f, 2.4f, -4.2f, 0, 2.8f, -1, 48, -0.4f, 0, 0.4f), new Shot(0.62f, -3.6f, 1.6f, 4.2f, 0, 2.4f, -0.8f, 50, 0, 0.2f, 0.6f) },
        };

        void Awake() { I = this; pilot = GetComponent<PlayerPilot>(); }
        void OnDestroy() { if (busy) Free(); if (I == this) I = null; }
        void OnDisable() { if (busy) Free(); }
        void Update() { if (!busy) near = Look(); }
        /// <summary>처형해도 되는 상대인지. 이야기에 쓰는 기체와 우두머리는 아니다</summary>
        public static bool Allowed(Mech m) { if (!m || !m.Hostile || m.Stopped || m.Fixed || m.Steady || m.Held || m.TakenScale <= 0) return false; var e = m.GetComponent<EnemyPilot>(); return e && e.Active && e.Leave == null && e.Spec.Kind != "R9" && (e.Own || e.Spec.Raw["Core"] == null); }
        public static bool Ripe(Mech m) => m.Stunned || !m.Gentle && (m.HP < m.MaxHP * Balance.Of("Finish.Low") || m.Kneeling && m.HP < m.MaxHP * 0.6f);
        Mech Look()
        {
            var me = pilot.Mech; if (me.Stopped || me.Kneeling || me.Down || me.Stunned || !pilot.CanFire || !pilot.Control || me.Broken(Zone.ArmL) && me.Broken(Zone.ArmR) || !CameraRig.I || !CameraRig.I.enabled) return null;
            Mech best = null; float least = Balance.Of("Finish.Reach"); var ahead = Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward;
            foreach (var m in Mech.All) { if (!Allowed(m) || !Ripe(m)) continue; if (m.Gentle && me.Broken(Zone.ArmL)) continue; var to = m.transform.position - transform.position; if (Mathf.Abs(to.y) > 2.2f) continue; to.y = 0; float d = to.magnitude; if (d > least || Vector3.Angle(ahead, to) > 80 || Physics.Linecast(me.Center, m.Center, Layers.WorldMask)) continue; least = d; best = m; } return best;
        }
        public static bool Begin(PlayerPilot p, Mech m)
        {
            if (!I || I.busy || I.pilot != p || !p.Mech.Grounded || !Allowed(m)) return false; I.victim = m; I.busy = true; I.near = null; I.StartCoroutine(I.Play()); return true;
        }
        string Pick(bool gentle, float behind)
        {
            if (Force != null) return Force; if (gentle) return "Disarm"; if (pilot.Mech.Broken(Zone.ArmL)) return "Gun"; if (behind > 115) return "Back"; if (bag.Count == 0) { bag.AddRange(new[] { "Pierce", "Cross", "Gun", "Drop" }); if (pilot.Mech.Broken(Zone.ArmR)) bag.Remove("Gun"); } // 한 번씩 다 나온 뒤에 다시 섞는다
            var pick = bag[UnityEngine.Random.Range(0, bag.Count)]; if (pick == last && bag.Count > 1) pick = bag[(bag.IndexOf(pick) + 1) % bag.Count]; bag.Remove(pick); return last = pick;
        }

        IEnumerator Play()
        {
            var me = pilot.Mech; var v = victim; var way = v.transform.position - me.transform.position; way.y = 0; way = way.sqrMagnitude > 0.01f ? way.normalized : me.transform.forward; string kind = Pick(v.Gentle, Vector3.Angle(v.transform.forward, -way)); bool back = kind == "Back"; var move = Move.Of("X_" + kind); float gap = (kind == "Back" ? 3.1f : kind == "Drop" ? 2.7f : 3.4f) + (v.Rig.Areas.Length > 0 && v.PoiseMax >= Balance.Of("Poise.R22") ? 0.3f : 0);
            me.Held = v.Held = true; me.Heat.Vent(false); me.Pose.Play("X_" + kind); v.Pose.Play("V_" + kind); Hud.I?.Film(true); Count++; Sound.At("servo_loop", me.Center, 0.5f, 1.2f); Sound.Ui("ready", 0.5f); CameraRig.I?.Push(-0.3f);
            var from = me.transform.position; var center = v.transform.position; var stand = center - way * gap; stand.y = from.y; var look0 = me.transform.rotation; var vlook0 = v.transform.rotation; var vlook = Quaternion.LookRotation(back ? way : -way); float t = 0; int cut = -1, beat = 0; Part(center, v); var beats = Beats(kind); float close = kind == "Drop" ? 1 : 0.24f; bool stopped = false; Vector3 passed = Vector3.zero;
            // 스쳐 지나갈 자리가 막혔으면 제자리에서 끝낸다
            var past = center + way * 3.4f + Vector3.Cross(Vector3.up, way) * 1.7f; past.y = from.y; bool pass = kind == "Cross" && !Physics.SphereCast(center + Vector3.up * 2, 1, (past - center).normalized, out _, 5, Layers.WorldMask) && Physics.Raycast(past + Vector3.up * 2, Vector3.down, out var floor, 3.2f, Layers.WorldMask) && Mathf.Abs(floor.point.y - from.y) < 0.6f;
            while (t < move.Length && v && me && !me.Stopped && CameraRig.I && CameraRig.I.enabled && !(Mission.I && Mission.I.Talking))
            {
                float dt = Time.deltaTime; t += dt; me.SafeUntil = Time.time + 0.8f; if (!stopped) v.SafeUntil = Time.time + 0.1f;
                // 자리 잡기
                float k = Mathf.SmoothStep(0, 1, t / 0.2f); me.transform.rotation = Quaternion.Slerp(look0, Quaternion.LookRotation(way), k); if (!stopped) v.transform.rotation = Quaternion.Slerp(vlook0, vlook, k); var at = Vector3.Lerp(from, stand, kind == "Drop" ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 1, t)) : Mathf.SmoothStep(0, 1, t / close)); if (kind == "Drop" && t > 0.3f && t < 1) { float u = Mathf.InverseLerp(0.3f, 1, t); at.y += 4 * 3.6f * u * (1 - u); }
                if (kind == "Cross" && t > 0.95f) { float u = pass ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.95f, 1.2f, t)) : 0; at = Vector3.Lerp(at, past, u); }
                Put(me, at); me.Facing = way;
                while (beat < beats.Length && t >= beats[beat].at) { var b = beats[beat++]; if (b.last) stopped = true; Hit(kind, b.last, b.shot, way, v); }
                if (stopped && v && kind != "Disarm" && kind != "Drop") { float drag = Mathf.Max(0, 1 - (t - beats[beats.Length - 1].at) / 0.35f); var slide = way * (kind == "Pierce" ? 6 : kind == "Gun" ? 7.5f : 3.5f) * drag * dt; if (drag > 0 && !Physics.Raycast(v.Center, slide.normalized, 2.4f, Layers.WorldMask)) v.transform.position += slide; }
                Film(kind, t, center, way, ref cut); yield return null;
            }
            if (v && !stopped) Hit(kind, true, false, way, v); if (me && !me.Stopped) CameraRig.I?.Face(way); Free();
        }
        static void Put(Mech m, Vector3 at) { m.Body.enabled = false; m.transform.position = at; m.Body.enabled = true; }
        // 장면 둘레의 다른 기체를 물러나게 한다
        static void Part(Vector3 center, Mech v) { foreach (var m in Mech.All) { if (m == v || m.Stopped || m.Fixed || m.Held || PlayerPilot.I && m == PlayerPilot.I.Mech) continue; var d = m.transform.position - center; d.y = 0; if (d.magnitude < 9 && d.sqrMagnitude > 0.01f) m.Shove(d.normalized * (11 - d.magnitude) * 2.2f); } }
        readonly Dictionary<Mech, Renderer[]> hidden = new Dictionary<Mech, Renderer[]>();
        /// <summary>카메라 바로 앞을 가린 다른 기체는 잠시 그리지 않는다</summary>
        void Reveal(Vector3 from, Vector3 to)
        {
            foreach (var m in Mech.All) { if (m == victim || m == pilot.Mech || m.Fixed) continue; var c = m.Stopped ? m.transform.position + Vector3.up : m.Center; var d = to - from; float k = Mathf.Clamp(Vector3.Dot(c - from, d) / Mathf.Max(0.01f, d.sqrMagnitude), 0, 0.85f); bool off = Vector3.Distance(from + d * k, c) < 2.9f; if (off == hidden.ContainsKey(m)) continue; if (off) { var all = m.GetComponentsInChildren<Renderer>(); foreach (var r in all) r.forceRenderingOff = true; hidden[m] = all; } else Show(m); }
        }
        void Show(Mech m) { if (hidden.TryGetValue(m, out var all)) foreach (var r in all) if (r) r.forceRenderingOff = false; hidden.Remove(m); }
        void Free()
        {
            foreach (var m in new List<Mech>(hidden.Keys)) Show(m); hidden.Clear();
            busy = false; if (pilot && pilot.Mech) { pilot.Mech.Held = false; pilot.Mech.SafeUntil = Time.time + 0.5f; } if (victim) victim.Held = false; victim = null; Hud.I?.Film(false); CameraRig.I?.Release();
        }
        static (float at, bool last, bool shot)[] Beats(string kind)
        {
            switch (kind) { case "Pierce": return new[] { (0.4f, false, false), (1.02f, false, false), (1.65f, true, false) }; case "Cross": return new[] { (0.31f, false, false), (0.65f, false, false), (1.1f, false, false), (2.0f, true, false) }; case "Gun": return new[] { (0.7f, false, true), (0.95f, false, true), (1.37f, true, true) }; case "Drop": return new[] { (0.98f, false, false), (1.84f, true, false) }; case "Back": return new[] { (0.36f, false, false), (0.92f, false, false), (1.34f, true, false) }; default: return new[] { (0.38f, true, false) }; }
        }
        void Hit(string kind, bool last, bool shot, Vector3 way, Mech v)
        {
            var me = pilot.Mech; var at = v.Center + Vector3.up * 0.3f; var right = me.transform.right; var d = new Damage { From = me, Point = at, Dir = way, Heavy = true, Melee = !shot };
            if (shot) { var m = me.Rig.Muzzle; var style = pilot.B1 ? Fx.Style.Bullet : Fx.Style.Player; Fx.Muzzle(m.position, way, style); Fx.Beam(m.position, at, style); if (last) Fx.Beam(at, at + way * 26, style); Fx.Light(at, new Color(1, 0.5f, 0.45f), 420, 18, 0.12f); Sound.At(pilot.B1 ? "gun_fire" : "beam_fire", m.position, 1, last ? 0.75f : 0.95f); Fx.Impact(at, -way, Fx.Style.Player); }
            else { Fx.Impact(at, -way, Fx.Style.Saber); Sound.At("saber_hit", at, 1, last ? 0.8f : 1); }
            Fx.Cleave(at, kind == "Drop" ? Vector3.up : right, last ? 1.6f : 1.1f); Sound.At("ram_hit", at, last ? 1 : 0.7f, last ? 0.8f : 1.1f); HitFlash.On(v, Zone.Core); CameraRig.Bump(last ? 0.85f : 0.5f); if (kind == "Drop" && !last) { Fx.Slam(v.transform.position, 2.2f); Sound.At("land", at, 1, 0.8f); HitStop.Do(Balance.Of("Feel.StopFinish")); }
            if (!last) { HitStop.Do(Balance.Of("Feel.StopCut")); return; }
            v.Held = false; if (kind == "Disarm") { v.SafeUntil = 0; v.Tear(Zone.ArmR, d); HitStop.Do(Balance.Of("Feel.StopFinish")); if (!v.Stopped) v.Stop(d); }
            else { v.Tear(UnityEngine.Random.value < 0.5f ? Zone.ArmL : Zone.ArmR, d); if (kind == "Cross") v.Tear(Zone.Head, d); v.Finish(d); Fx.Explosion(at, 1.1f); Sound.At("explosion", at, 0.8f); HitStop.Do(Balance.Of("Feel.StopFinish")); HitStop.Drag(0.35f, 0.6f); }
            me.Heal(me.MaxHP * Balance.Of("Finish.Heal"), Balance.Of("Finish.Part")); me.Heat.Cool(Balance.Of("Finish.Cool")); pilot.Reward(); Hud.I?.Struck(true, false); Sound.Ui("hit_down", 0.9f); Done?.Invoke(v, kind);
        }

        // ---------------------------------------------------------------- 카메라
        static Vector3 World_(Vector3 p, Vector3 center, Vector3 way) => center + Vector3.Cross(Vector3.up, way) * p.x + Vector3.up * p.y + way * p.z;
        static readonly float[] Turns = { 0, 20, -20, 45, -45, 75, -75, 110, -110, 145, -145, 180 }; float turned; bool mirrored; int flip = 1;
        /// <summary>벽에 막히지 않는 방향을 고른다. 정한 자리, 좌우를 뒤집은 자리, 조금씩 돌린 자리의 차례로 본다</summary>
        void Seat(Shot s, Vector3 center, Vector3 way)
        {
            float best = -1; foreach (float a in Turns) for (int i = 0; i < 2; i++)
            {
                bool m = (i == 1) != (flip < 0); Vector3 to = Place(s.To, m, center, way), from = to + Quaternion.Euler(0, a, 0) * (Place(s.From + s.Drift, m, center, way) - to), d = from - to; float k = Physics.SphereCast(to, 0.6f, d.normalized, out var h, d.magnitude, Layers.WorldMask) ? h.distance / d.magnitude : 1; if (k > best + 0.02f) { best = k; turned = a; mirrored = m; } if (k >= 1) return;
            }
        }
        static Vector3 Place(Vector3 p, bool mirror, Vector3 center, Vector3 way) => World_(mirror ? new Vector3(-p.x, p.y, p.z) : p, center, way);
        void Film(string kind, float t, Vector3 center, Vector3 way, ref int cut)
        {
            var list = Shots_[kind]; int n = 0; while (n + 1 < list.Length && t >= list[n + 1].At) n++; var s = list[n]; bool fresh = n != cut; if (fresh) { if (cut < 0) flip = UnityEngine.Random.value < 0.5f ? -1 : 1; Seat(s, center, way); } cut = n; float since = t - s.At; var to = Place(s.To, mirrored, center, way); var d = Quaternion.Euler(0, turned, 0) * (Place(s.From + s.Drift * Mathf.Min(since, 1.6f), mirrored, center, way) - to); var from = to + d; if (Physics.SphereCast(to, 0.35f, d.normalized, out var h, d.magnitude, Layers.WorldMask)) from = to + d.normalized * Mathf.Max(1.6f, h.distance - 0.2f);
            if (Physics.Raycast(from + Vector3.up * 0.8f, Vector3.down, out var g, 1.3f, Layers.WorldMask)) from.y = Mathf.Max(from.y, g.point.y + 0.5f); Reveal(from, to); CameraRig.I?.Film(from, to, s.Fov, fresh);
        }
    }
}
