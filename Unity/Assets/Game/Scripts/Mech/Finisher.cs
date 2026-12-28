using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 처형. 따로 누르는 키가 없다. 칼이나 돌진이 닿은 적의 내구가 얼마 남지 않았거나 균형이 무너져 있으면 그대로 이어진다.
    /// 화면은 고정하지 않는다. 동작 동안에도 마우스로 둘러보며, 끝난 뒤 보는 쪽을 바꾸지 않는다. 여느 적은 짧게, 큰 적과 마지막 적은 길게 끝낸다.
    /// 총으로는 이어지지 않는다. 총에 맞아 멈추는 모습은 Mech.Die가 맡는다. 같은 편의 기체는 총 든 팔만 자른다.
    /// </summary>
    public sealed class Finisher : MonoBehaviour
    {
        public static bool On => I && I.busy; /// <summary>지금 처형되는 적</summary>
        public static bool Is(Mech m) => On && I.victim == m; static Finisher I; /// <summary>지금 칼을 대면 처형으로 이어질 가까운 적</summary>
        public static Mech Target => I && !I.busy ? I.near : null; public static event Action<Mech, string> Done; public static int Count; /// <summary>시험할 때 동작을 고른다</summary>
        public static string Force; bool busy, longOne; Mech near, victim; PlayerPilot pilot; string last = ""; readonly List<string> bag = new List<string>();

        void Awake() { I = this; pilot = GetComponent<PlayerPilot>(); }
        void OnDestroy() { if (busy) Free(); if (I == this) I = null; }
        void OnDisable() { if (busy) Free(); }
        void Update() { if (!busy) near = Look(); }
        /// <summary>처형해도 되는 상대인지. 이야기에 쓰는 기체와 우두머리는 아니다</summary>
        public static bool Allowed(Mech m) { if (!m || !m.Hostile || m.Stopped || m.Fixed || m.Steady || m.Held || m.Hopping || m.TakenScale <= 0) return false; var e = m.GetComponent<EnemyPilot>(); return e && e.Active && e.Leave == null && e.Spec.Kind != "R9" && (e.Own || e.Spec.Raw["Core"] == null); }
        public static bool Ripe(Mech m) => Ripe(m, m.HP);
        /// <param name="hp">이번 공격까지 맞고 남을 내구</param>
        static bool Ripe(Mech m, float hp) => m.Gentle ? m.Stunned : m.Groggy || hp < m.MaxHP * Balance.Of("Finish.Low") || (m.Kneeling || m.Stunned) && hp < m.MaxHP * 0.6f;
        bool Able() { var me = pilot.Mech; return !me.Stopped && !me.Kneeling && !me.Down && !me.Stunned && me.Grounded && pilot.CanFire && pilot.Control && !me.Broken(Zone.ArmL) && CameraRig.I && CameraRig.I.enabled && !(Mission.I && Mission.I.Talking); }
        Mech Look()
        {
            if (!Able()) return null; var me = pilot.Mech; Mech best = null; float least = Balance.Of("Finish.Reach"); var ahead = Quaternion.Euler(0, CameraRig.I.Yaw, 0) * Vector3.forward;
            foreach (var m in Mech.All) { if (!Allowed(m) || !Ripe(m)) continue; var to = m.transform.position - transform.position; if (Mathf.Abs(to.y) > 2.2f) continue; to.y = 0; float d = to.magnitude; if (d > least || Vector3.Angle(ahead, to) > 80 || Physics.Linecast(me.Center, m.Center, Layers.WorldMask)) continue; least = d; best = m; } return best;
        }
        /// <summary>근접 공격이 닿은 순간. 이번 한 번으로 끝낼 만하면 처형으로 잇는다</summary>
        public static bool Take(Mech m, float hp)
        {
            if (!I || I.busy || !Allowed(m) || !Ripe(m, hp) || !I.Able()) return false; var to = m.transform.position - I.transform.position; if (Mathf.Abs(to.y) > 2.2f) return false; to.y = 0; return to.magnitude < Balance.Of("Finish.Reach") && Begin(I.pilot, m);
        }
        public static bool Begin(PlayerPilot p, Mech m)
        {
            if (!I || I.busy || I.pilot != p || !I.Able() || !Allowed(m)) return false; p.Quit(); p.Mech.Settle(); I.victim = m; I.busy = true; I.near = null; I.StartCoroutine(I.Play()); return true;
        }
        string Pick(Mech v, float behind)
        {
            if (Force != null) return Force; if (v.Gentle) return "Disarm"; if (v.Down) return "Drop"; if (behind > 115) return "Back"; if (bag.Count == 0) bag.AddRange(new[] { "Pierce", "Cross", "Drop" }); // 한 번씩 다 나온 뒤에 다시 섞는다
            var pick = bag[UnityEngine.Random.Range(0, bag.Count)]; if (pick == last && bag.Count > 1) pick = bag[(bag.IndexOf(pick) + 1) % bag.Count]; bag.Remove(pick); return last = pick;
        }
        /// <summary>짧게 끝낼 때 쓰는 토막과 빠르기. 길게 끝낼 때는 처음부터 끝까지 쓴다</summary>
        static (float from, float to, float rate) Span(string kind, bool whole)
        {
            if (whole) return (0, Move.Of("X_" + kind).Length, 1.25f); switch (kind) { case "Pierce": return (0.16f, 1.95f, 2.1f); case "Cross": return (0.14f, 2.2f, 2.3f); case "Drop": return (0.22f, 2.05f, 2); case "Back": return (0.14f, 1.62f, 1.9f); default: return (0.1f, 1.05f, 1.4f); }
        }
        static bool Last(Mech v) { foreach (var e in EnemyPilot.All) if (e.Mech != v && !e.Mech.Stopped && e.Leave == null) return false; return true; }

        IEnumerator Play()
        {
            var me = pilot.Mech; var v = victim; var way = v.transform.position - me.transform.position; way.y = 0; way = way.sqrMagnitude > 0.01f ? way.normalized : me.transform.forward; string kind = Pick(v, Vector3.Angle(v.transform.forward, -way)); bool back = kind == "Back", huge = v.PoiseMax >= Balance.Of("Poise.R22"); longOne = !v.Gentle && (huge || Last(v)); var (begin, end, rate) = Span(kind, longOne); float gap = (back ? 3.1f : kind == "Drop" ? 2.7f : 3.4f) + (huge ? 0.3f : 0);
            me.Held = v.Held = true; me.Heat.Vent(false); me.Pose.Play("X_" + kind, rate, null, 1, begin); v.Pose.Play("V_" + kind, rate, null, 1, begin); Count++; Sound.At("saber_swing", me.Center, 1, 0.8f); if (longOne) Sound.Ui("ready", 0.5f); CameraRig.I?.Push(0.35f);
            var from = me.transform.position; var center = v.transform.position; var stand = center - way * gap; stand.y = from.y; var look0 = me.transform.rotation; var vlook0 = v.transform.rotation; var vlook = Quaternion.LookRotation(back ? way : -way); calm = !longOne && Time.time - doneAt < 6 ? 0.5f : 1; float t = begin; int beat = 0; Part(center, v); var beats = Beats(kind); while (beat < beats.Length - 1 && beats[beat].at < begin) beat++; float close = kind == "Drop" ? 1 : 0.24f; bool stopped = false;
            // 스쳐 지나갈 자리가 막혔으면 제자리에서 끝낸다
            var past = center + way * 3.4f + Vector3.Cross(Vector3.up, way) * 1.7f; past.y = from.y; bool pass = kind == "Cross" && !Physics.SphereCast(center + Vector3.up * 2, 1, (past - center).normalized, out _, 5, Layers.WorldMask) && Physics.Raycast(past + Vector3.up * 2, Vector3.down, out var floor, 3.2f, Layers.WorldMask) && Mathf.Abs(floor.point.y - from.y) < 0.6f;
            while (t < end && v && me && !me.Stopped && CameraRig.I && CameraRig.I.enabled && !(Mission.I && Mission.I.Talking))
            {
                float dt = Time.deltaTime; t += dt * rate; me.SafeUntil = Time.time + 0.6f; if (!stopped) v.SafeUntil = Time.time + 0.1f;
                // 자리 잡기
                float since = t - begin, k = Mathf.SmoothStep(0, 1, since / 0.2f); me.transform.rotation = Quaternion.Slerp(look0, Quaternion.LookRotation(way), k); if (!stopped) v.transform.rotation = Quaternion.Slerp(vlook0, vlook, k); var at = Vector3.Lerp(from, stand, kind == "Drop" ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 1, t)) : Mathf.SmoothStep(0, 1, since / close)); if (kind == "Drop" && t > 0.3f && t < 1) { float u = Mathf.InverseLerp(0.3f, 1, t); at.y += 4 * (longOne ? 3.6f : 2.4f) * u * (1 - u); }
                if (kind == "Cross" && t > 0.95f) { float u = pass ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.95f, 1.2f, t)) : 0; at = Vector3.Lerp(at, past, u); }
                Put(me, at); me.Facing = way;
                while (beat < beats.Length && t >= beats[beat].at) { var b = beats[beat++]; if (b.last) stopped = true; Hit(kind, b.last, way, v); }
                if (stopped && v && kind != "Disarm" && kind != "Drop") { float drag = Mathf.Max(0, 1 - (t - beats[beats.Length - 1].at) / rate / 0.35f); var slide = way * (kind == "Pierce" ? 9 : 5) * drag * dt; if (drag > 0 && !Physics.Raycast(v.Center, slide.normalized, 2.4f, Layers.WorldMask)) v.transform.position += slide; }
                if (stopped && t > beats[beats.Length - 1].at + 0.12f * rate && Moves(GameInput.Now)) break; // 끝낸 뒤에는 바로 다음으로 움직일 수 있다
                yield return null;
            }
            if (v && !stopped) Hit(kind, true, way, v); if (me) me.Pose.Cut(0.2f); Free();
        }
        static bool Moves(GameInput.State s) => s.Move.sqrMagnitude > 0.2f || s.Roll || s.Dash || s.Fire || s.Jump || s.Saber || s.Aim || s.Missile;
        static void Put(Mech m, Vector3 at) { m.Body.enabled = false; m.transform.position = at; m.Body.enabled = true; }
        // 둘레의 다른 기체를 물러나게 한다
        static void Part(Vector3 center, Mech v) { foreach (var m in Mech.All) { if (m == v || m.Stopped || m.Fixed || m.Held || PlayerPilot.I && m == PlayerPilot.I.Mech) continue; var d = m.transform.position - center; d.y = 0; if (d.magnitude < 7 && d.sqrMagnitude > 0.01f) m.Shove(d.normalized * (9 - d.magnitude) * 2); } }
        void Free() { busy = false; if (pilot && pilot.Mech) { pilot.Mech.Held = false; pilot.Mech.SafeUntil = Time.time + 0.5f; } if (victim) victim.Held = false; victim = null; }
        static (float at, bool last)[] Beats(string kind)
        {
            switch (kind) { case "Pierce": return new[] { (0.4f, false), (1.02f, false), (1.65f, true) }; case "Cross": return new[] { (0.31f, false), (0.65f, false), (1.1f, false), (2.0f, true) }; case "Drop": return new[] { (0.98f, false), (1.84f, true) }; case "Back": return new[] { (0.36f, false), (0.92f, false), (1.34f, true) }; default: return new[] { (0.38f, true) }; }
        }
        float doneAt = -99; float calm = 1;
        /// <summary>몇 초 안에 이어지는 두 번째 마무리부터 흔들림과 번쩍임을 절반으로 줄인다. 겨누는 쪽은 건드리지 않는다</summary>
        public static float Calm => I && I.busy ? I.calm : 1;
        void Hit(string kind, bool last, Vector3 way, Mech v)
        {
            var me = pilot.Mech; var at = v.Center + Vector3.up * 0.3f; var right = me.transform.right; var d = new Damage { From = me, Point = at, Dir = way, Heavy = true, Melee = true }; Fx.Impact(at, -way, Fx.Style.Saber); Sound.At("saber_hit", at, 1, last ? 0.8f : 1);
            Fx.Cleave(at, kind == "Drop" ? Vector3.up : right, last ? 1.7f : 1.2f); Sound.At("ram_hit", at, last ? 1 : 0.7f, last ? 0.8f : 1.1f); HitFlash.On(v, Zone.Core, calm); CameraRig.Bump((last ? 0.7f : 0.38f) * calm); CameraRig.I?.Push((last ? 0.8f : 0.3f) * calm); CameraRig.I?.Tilt(last ? 0 : (UnityEngine.Random.value < 0.5f ? 1.6f : -1.6f) * calm); if (last) doneAt = Time.time; if (kind == "Drop" && !last) { Fx.Slam(v.transform.position, 2.2f); Sound.At("land", at, 1, 0.8f); HitStop.Do(Balance.Of("Feel.StopLast")); }
            if (!last) { HitStop.Do(Balance.Of("Feel.StopCut") * (longOne ? 1 : 0.7f)); return; }
            v.Held = false; if (kind == "Disarm") { v.SafeUntil = 0; v.Tear(Zone.ArmR, d); HitStop.Do(Balance.Of("Feel.StopFinish")); if (!v.Stopped) v.Stop(d); }
            else { v.Tear(UnityEngine.Random.value < 0.5f ? Zone.ArmL : Zone.ArmR, d); if (kind == "Cross") v.Tear(Zone.Head, d); v.Finish(d); Fx.Explosion(at, longOne ? 1.2f : 0.8f); Sound.At("explosion", at, longOne ? 0.9f : 0.65f); HitStop.Do(Balance.Of("Feel.StopFinish")); if (longOne) HitStop.Drag(Balance.Of("Feel.LastSlow"), Balance.Of("Feel.LastTime")); else HitStop.Drag(Balance.Of("Feel.KillSlow"), Balance.Of("Feel.KillTime")); }
            float gain = longOne ? 1 : Balance.Of("Finish.Short"); me.Heal(me.MaxHP * Balance.Of("Finish.Heal") * gain, Balance.Of("Finish.Part") * gain); me.Heat.Cool(Balance.Of("Finish.Cool") * gain); pilot.Reward(); Hud.I?.Struck(true, false); Sound.Ui("hit_down", 0.9f); Done?.Invoke(v, kind);
        }
    }
}
