using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 파수가 스스로 겨누고 쏘는 B1. 안에 아군 조종사가 타고 있다. 세 발을 같은 간격으로 쏘고 나서야 조준을 고친다.
    /// 둥근 머리나 총 든 팔이 부서지면 멈춘다. 다리를 부수면 걷지 못할 뿐 앉아서도 쏜다. 조종석을 맞히면 안 된다.
    /// </summary>
    public sealed class PasuPilot : MonoBehaviour
    {
        public static readonly List<PasuPilot> All = new List<PasuPilot>(); const float Body = 100000; // 몸의 내구로는 멈추지 않는다
        public Mech Mech { get; private set; } public PasuWatch Watch { get; private set; }
        /// <summary>걸어가 설 곳</summary>
        public Vector3 Post; /// <summary>사람들 앞에 선 마지막 한 기. 쏘아도 멈추지 않는다</summary>
        public bool Last; /// <summary>아직 겨누기만 한다</summary>
        public bool Hold = true; /// <summary>아군을 알아보았다</summary>
        public bool Friend { get; private set; } /// <summary>지금 사람들을 겨눈다</summary>
        public bool OnPeople { get; private set; } /// <summary>조종석이 견딜 수 있는 정도(0~1)</summary>
        public float Pilot => core / coreMax; public int Bursts { get; private set; } public Vector3 Dome => Watch.Glow.transform.parent.position;
        /// <summary>겨눌 곳을 정한다. 사람들이면 true. 보이는 것이 없으면 null</summary>
        public Func<PasuPilot, (Vector3 At, bool People)?> Choose; public event Action OnPilotHurt, OnPilotLost, OnCrowd; public event Action<PasuPilot> OnEnd;
        float core, coreMax, progress, shotAt, restUntil; int left; Vector3 track, locked; readonly Telegraph tell = new Telegraph(); readonly PathFollower path = new PathFollower(); static float V(string key) => Balance.PasuOf(key);

        public static PasuPilot Begin(PasuWatch watch, Material red, Vector3 post, bool last)
        {
            var g = watch.gameObject; g.SetActive(true); g.GetComponent<CharacterController>().enabled = true; var p = g.AddComponent<PasuPilot>(); p.Watch = watch; watch.Driven = true; p.Post = post; p.Last = last; p.Mech = g.AddComponent<Mech>(); var m = p.Mech;
            m.Setup("파수", true, Body, new Dictionary<string, float> { ["Head"] = V("Dome") / Body, ["ArmL"] = V("Arm") / Body, ["ArmR"] = V("Arm") / Body, ["Legs"] = V("Legs") / Body }); m.WalkSpeed = V("Walk"); m.TurnRate = 75; m.TurnTime = 0.3f; if (last) { m.TakenScale = 0; m.Steady = true; } p.core = p.coreMax = (float)Balance.Pasu["Core"][Settings.DifficultyIndex]; p.track = m.Center + g.transform.forward * 30;
            m.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), g.transform.position, 0.8f); Fx.Step(m.Rig, 0.8f); };
            m.OnHurt += (d, z, a) => { if (z != Zone.Core || p.Friend || a <= 0 || !d.From || d.From.Hostile) return; p.core = Mathf.Max(0, p.core - a); p.OnPilotHurt?.Invoke(); if (p.core <= 0) p.OnPilotLost?.Invoke(); };
            m.OnBreak += (z, d) => { if (z == Zone.Head || z == Zone.ArmR) m.Stop(d); }; m.OnStop += d => { p.tell.Clear(); watch.Sleep(); p.OnPeople = false; p.OnEnd?.Invoke(p); };
            watch.Tint(red, new Color(1, 0.25f, 0.16f)); watch.StartCoroutine(watch.Wake(0.03f)); return p;
        }
        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); tell.Clear(); }
        /// <summary>명부가 들어왔다. 판이 희게 바뀌고 총이 내려간다</summary>
        public void Confirm(Material white) { if (Mech.Stopped || Friend) return; Friend = true; OnPeople = false; tell.Clear(); Watch.Tint(white, new Color(0.85f, 0.94f, 1)); Mech.Pose.Aiming = false; Mech.Wish = Vector3.zero; Mech.AimPoint = Mech.Center + transform.forward * 6 + Vector3.down * 5; }
        /// <summary>몸체가 보는 곳에서 그 자리까지 벽이 없는지</summary>
        public bool Sees(Vector3 at) => !Physics.Linecast(Mech.Center + Vector3.up, at, Layers.WorldMask);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Friend || Mech.Stopped) return; Mech.Wish = Vector3.zero; var player = PlayerPilot.I;
            if (Mech.Stunned) { progress = 0; left = 0; OnPeople = false; tell.HideLine(); Mech.Pose.Aiming = false; track = Mech.Center + transform.forward * 20; return; } // 들이받히면 조준을 처음부터 다시 한다
            if (left > 0) { Burst(); return; }
            var to = Post - transform.position; to.y = 0; bool far = to.magnitude > 1.5f && !Mech.Kneeling; if (far) Mech.Wish = path.Direction(transform.position, Post, out _);
            var pick = Choose?.Invoke(this);
            if (pick == null || far && to.magnitude > 9) { progress = 0; OnPeople = false; tell.HideLine(); Mech.Pose.Aiming = false; if (far && Mech.Wish.sqrMagnitude > 0.01f) { Mech.Facing = Mech.Wish; track = Mech.Center + Mech.Wish.normalized * 20; Mech.AimPoint = track; } return; }
            var (at, people) = pick.Value; if (people != OnPeople) { OnPeople = people; progress = 0; } Mech.Pose.Aiming = true; track = Vector3.MoveTowards(track, at, V("Track") * dt); var from = Mech.Rig.Muzzle.position; float time = people ? V("Doom") * (Last ? 1.6f : 1) : V(Last ? "LastAim" : "Aim") * Settings.Difficulty.EnemyRest;
            if (Hold) progress = 0.3f; else if (Time.time > restUntil && Vector3.Distance(track, at) < 2.5f && Mech.TurnLeft < 14) progress += dt / time;
            if (people || progress < 1 - V("Freeze") / time) locked = track; Mech.AimPoint = locked; Mech.Facing = locked - transform.position; Line(from, progress); if (!people && !Hold && progress > 0.4f && player) player.Warn(from);
            if (progress < 1) return; progress = 0; if (people) { OnCrowd?.Invoke(); return; } left = 3; shotAt = Time.time; Bursts++;
        }
        void Line(Vector3 from, float p) { var dir = (locked - from).normalized; tell.Aim(from, Physics.Raycast(from, dir, out var hit, 200, Layers.WorldMask) ? hit.point : from + dir * 200, p); }
        /// <summary>세 발의 간격은 6번 미션의 봉인 기록과 똑같다. 쏘는 동안에는 조준을 고치지 않는다</summary>
        void Burst()
        {
            var from = Mech.Rig.Muzzle.position; Mech.AimPoint = locked; Mech.Facing = locked - transform.position; Line(from, 0.5f); if (Time.time < shotAt) return; var dir = Shots.Scatter((locked - from).normalized, V("Spread"));
            Shots.Beam(Mech, from, dir, Balance.Weapons["Marksman"], V(Last ? "LastDamage" : "Damage"), Fx.Style.Enemy, false); Fx.Muzzle(from, dir, Fx.Style.Enemy); Sound.At("gun_fire", from, 1, 0.72f); Mech.Pose.Fire("Marksman"); CameraRig.Shake(from, 0.18f, 50);
            shotAt += Story.Record.Gap; if (--left == 0) { restUntil = Time.time + V("Rest"); tell.HideLine(); }
        }
    }
}
