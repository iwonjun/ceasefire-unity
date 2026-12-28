using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 두 기체의 기본 무장: 왼 어깨의 유도 다연장 미사일과 오른 어깨의 채프·플레어. 수치는 enemies.json의 Weapons에 있다(Swarm, SwarmB1, Flare).
    /// 미사일은 누르고 있는 동안 조준점 둘레의 적을 하나씩 잡고, 놓으면 잡은 적에게 나누어 쏜다.
    /// 채프·플레어는 쫓아오는 유도탄을 끌어가고, 퍼져 있는 동안 적의 유도탄 조준을 풀고 총포의 조준을 흩뜨린다.
    /// </summary>
    public sealed partial class PlayerPilot
    {
        public struct LockOn { public Mech Mech; public Collider Part; public Vector3 Point => Part ? Part.bounds.center : Mech.Center; }
        /// <summary>지금 잡은 적. 놓으면 이 적들에게 나누어 쏜다</summary>
        public readonly List<LockOn> Locks = new List<LockOn>(); /// <summary>누르고 있어 적을 찾는 중</summary>
        public bool Seeking { get; private set; } public WeaponSpec Swarm { get; private set; } public float SwarmReady => Ready(swarmAt, Swarm.Id); public int Salvos { get; private set; } public int Rockets { get; private set; }
        public int Flares { get; private set; } public int FlareMax => flare.Count; /// <summary>다음 한 번이 채워진 정도(0~1)</summary>
        public float FlareFill { get; private set; } public int Fooled { get; private set; } /// <summary>채프가 퍼져 있어 적이 나를 제대로 겨누지 못한다</summary>
        public bool Masked => Time.time < maskUntil; public Vector3 Lure => Decoy.Near(transform.position, out var d) ? d.transform.position : transform.position;
        /// <summary>뿌렸다(남은 수), 유도탄을 끌어갔다(수), 빈 채로 눌렀다, 다시 쏠 수 있다, 한 번분이 채워졌다</summary>
        public event Action<int> OnFlare, OnDecoy; public event Action OnNoFlare, OnSwarmReady, OnFlareFill;
        WeaponSpec flare; float swarmAt, seekAt, salvoAt, flareAt, maskUntil, letGo, denyAt; bool missileHeld, swarmWait; readonly Queue<LockOn> salvo = new Queue<LockOn>(); int tube; AudioSource seekLoop;

        void Arm()
        {
            Swarm = Balance.Weapons[B1 ? "SwarmB1" : "Swarm"]; flare = Balance.Weapons["Flare"]; Flares = flare.Count; seekLoop = Sound.Loop("tone_seek", transform, 0, true);
        }
        void Rearm() { swarmAt = 0; swarmWait = false; salvo.Clear(); Locks.Clear(); Seeking = false; Flares = flare.Count; FlareFill = 0; }
        static void Tone(string name, float volume) { if (Settings.Alarm > 0) Sound.Ping(name, volume); }
        void Deny() { if (Time.time < denyAt) return; denyAt = Time.time + 0.35f; Tone("tone_deny", 0.6f); }

        /// <param name="able">무기를 쓸 수 있는 때인지</param> <param name="armed">구르거나 베는 중이 아닌지</param>
        void Missiles(GameInput.State s, CameraRig cam, bool able, bool armed, float dt)
        {
            bool press = s.Missile && !missileHeld; if (!s.Missile && missileHeld) letGo = Time.time; missileHeld = s.Missile;
            if (swarmWait && SwarmReady >= 1) { swarmWait = false; OnSwarmReady?.Invoke(); }
            if (!able || !cam || !cam.enabled) { salvo.Clear(); Locks.Clear(); Seeking = false; Fade(seekLoop, 0, dt); return; }
            if (salvo.Count > 0 && Time.time >= salvoAt) Launch();
            if (press) { if (SwarmReady < 1 || salvo.Count > 0 || !Mech.Heat.CanFire) Deny(); else { Seeking = true; seekAt = 0; Locks.Clear(); } }
            if (Seeking)
            {
                Locks.RemoveAll(l => !l.Mech || l.Mech.Stopped || !Holds(cam, l.Mech));
                if (s.Missile && armed && Time.time >= seekAt && Locks.Count < Swarm.Locks && Find(cam, out var next)) { Locks.Add(next); seekAt = Time.time + Swarm.LockTime; Tone(Locks.Count >= Swarm.Locks || !Find(cam, out _) ? "tone_locked" : "tone_lock", 0.55f); }
                if (!s.Missile && armed) { Seeking = false; if (Locks.Count == 0 || !Mech.Heat.CanFire) Deny(); else FireSwarm(); } else if (!s.Missile && Time.time - letGo > 0.9f) { Seeking = false; Locks.Clear(); } // 구르면서 놓았으면 일어나며 쏜다
            }
            Fade(seekLoop, Seeking && Settings.Alarm > 0 ? Locks.Count > 0 ? 0.2f : 0.13f : 0, dt * 2); seekLoop.pitch = Locks.Count > 0 ? 1.35f : 1;
        }
        // 한번 잡은 적은 조준점에서 조금 더 벗어나도 놓치지 않는다. 벽 뒤로 오래 숨으면 유도탄이 벽에 막힌다
        bool Holds(CameraRig cam, Mech m) => Vector3.Distance(m.Center, Mech.Center) < Swarm.LockRange * 1.1f && Vector3.Angle(cam.transform.forward, m.Center - cam.transform.position) < Swarm.LockAngle * 1.8f;
        bool Find(CameraRig cam, out LockOn found)
        {
            found = default; var eye = cam.transform; var a = cam.AimAt; bool Taken(Mech m) { foreach (var l in Locks) if (l.Mech == m) return true; return false; }
            // 바로 겨눈 적이 먼저다. 요새기와 파수는 겨눈 부위로만 간다. 파수의 조종석을 겨누면 잡지 않는다
            if (a && a.Owner.Hostile && !a.Owner.Stopped && !Taken(a.Owner) && Vector3.Distance(a.Owner.Center, Mech.Center) < Swarm.LockRange && !(a.Owner.GetComponent<PasuPilot>() is PasuPilot pasu && (pasu.Friend || a.Zone == Zone.Core)))
            {
                var e = a.Owner.GetComponent<EnemyPilot>(); if (!e || e.Active) { found = new LockOn { Mech = a.Owner, Part = e && Frail(e) && a.Zone == Zone.Core ? Limb(e.Mech) : a.GetComponent<Collider>() }; return true; }
            }
            float best = Swarm.LockAngle; foreach (var e in EnemyPilot.All)
            {
                if (!e.Active || e.Mech.Stopped || Taken(e.Mech)) continue; float d = Vector3.Distance(e.Mech.Center, Mech.Center); if (d > Swarm.LockRange || e.Silent > 0 && d > e.Silent) continue;
                float off = Vector3.Angle(eye.forward, e.Mech.Center - eye.position); if (off < best && !Physics.Linecast(Mech.Center + Vector3.up, e.Mech.Center, Layers.WorldMask)) { best = off; found = new LockOn { Mech = e.Mech, Part = Frail(e) ? Limb(e.Mech) : null }; }
            }
            return found.Mech;
        }
        /// <summary>안에 있는 사람이나 코어를 다치게 하면 안 되는 상대. 팔다리로만 보낸다</summary>
        static bool Frail(EnemyPilot e) => e.Own || e.Spec.Raw["Core"] != null; /// <summary>조종실에 닿은 미사일이 피해를 주면 안 되는 상대</summary>
        public static bool Frail(Mech m) => m && (m.TryGetComponent<EnemyPilot>(out var e) && Frail(e) || m.GetComponent<PasuPilot>());
        static Collider Limb(Mech m)
        {
            foreach (var z in new[] { Zone.Legs, Zone.ArmR, Zone.ArmL }) if (z != m.Tough && !m.Broken(z)) foreach (var a in m.Rig.Areas) if (a.Zone == z) return a.Box; return Legs(m);
        }
        void FireSwarm()
        {
            swarmAt = Time.time + Swarm.Cooldown; swarmWait = true; Salvos++; if (Swarm.Heat > 0) Mech.Heat.Fire(Swarm.Heat); salvo.Clear(); for (int i = 0; i < Swarm.Count; i++) salvo.Enqueue(Locks[i % Locks.Count]); Locks.Clear(); tube = 0; salvoAt = Time.time;
            CameraRig.I?.Kick(0.7f); CameraRig.I?.Push(0.5f); CameraRig.Bump(0.25f); if (Mech.Grounded && !Mech.Boosting) Mech.Shove(-transform.forward * Balance.Weight.Recoil * 0.6f); OnShot?.Invoke(Mech.Heat.Percent, 1);
        }
        // 왼 어깨 발사관의 칸마다 한 발씩, 부채꼴로 솟았다가 저마다 휘어 들어간다. 칸 사이는 Weapons_Shoulder의 shoulder.py와 같다
        void Launch()
        {
            var to = salvo.Dequeue(); salvoAt = Time.time + Swarm.Interval; int n = tube++; var tubes = Mech.Rig.PodMuzzles; int wide = Mathf.Max(1, Swarm.Count / 2); var from = tubes.Length == 0 ? Mech.Center + Vector3.up * 1.2f : tubes[0].TransformPoint(Rbx.Point((n % wide - (wide - 1) / 2f) * 0.37f, (n < wide ? 0.5f : -0.5f) * 0.42f, 0)); if (to.Mech && to.Mech.Stopped) foreach (var l in salvo) if (l.Mech && !l.Mech.Stopped) { to = l; break; } // 먼저 쓰러졌으면 다른 적에게 보낸다
            float side = Mathf.Lerp(-34, 34, Swarm.Count > 1 ? (n * 3 % Swarm.Count) / (Swarm.Count - 1f) : 0.5f), up = -30 - 14 * (n % 3) / 2f; Vector3 dir = default; var aim = to.Mech ? Quaternion.LookRotation(Vector3.ProjectOnPlane(to.Point - from, Vector3.up)) : Quaternion.Euler(0, transform.eulerAngles.y, 0);
            foreach (float k in new[] { 1, -1, 0.2f }) { dir = aim * Quaternion.Euler(k == 0.2f ? up * 1.4f : up, side * k, 0) * Vector3.forward; if (!Physics.SphereCast(from, 0.4f, dir, out _, 16, Layers.WorldMask)) break; } // 옆이 벽이나 상자로 막혔으면 반대쪽으로, 그래도 막히면 위로 넘긴다
            bool frail = Frail(to.Mech);
            Projectile.Launch(GameAssets.Prefab("Rocket"), Mech, from, dir, Swarm, Swarm.Damage, frail ? 0 : Swarm.Splash, to.Mech, false).Weave(to.Part); Rockets++; Fx.Muzzle(from, dir, Fx.Style.Bullet); for (int i = 0; i < 3; i++) Fx.Steam(from - dir * 0.6f, -dir, 1); Sound.At("swarm_fire", from, 0.8f); Mech.Pose.Pod(false, false); CameraRig.Bump(0.07f);
        }

        // ---------------------------------------------------------------- 채프·플레어
        void Countermeasure(GameInput.State s, float dt)
        {
            if (Flares < flare.Count) { FlareFill += dt / flare.Cooldown * (InRepair ? 4 : 1); if (FlareFill >= 1) { FlareFill = 0; Flares++; OnFlareFill?.Invoke(); } }
            if (s.Flare && !Mech.Stopped) { if (Flares <= 0) { Deny(); OnNoFlare?.Invoke(); } else if (Time.time >= flareAt) Drop(); }
            if (!Masked) return; int n = Projectile.Divert(Mech, flare.Radius, flare.Range); if (n > 0) { Fooled += n; OnDecoy?.Invoke(n); }
        }
        void Drop()
        {
            Flares--; flareAt = Time.time + flare.Interval; maskUntil = Time.time + flare.Life; var pods = Mech.Rig.PodMuzzles; var from = pods.Length > 1 ? pods[1].position : Mech.Center + Vector3.up; Decoy.Drop(Mech, from, flare.Life); Fx.Chaff(from); Sound.At("flare_fire", from, 1); Mech.Pose.Pod(true, false); CameraRig.Bump(0.12f); OnFlare?.Invoke(Flares);
        }
    }

    /// <summary>떨어지며 타는 플레어 한 개. 쫓아오던 유도탄이 이리로 간다</summary>
    public sealed class Decoy : MonoBehaviour
    {
        static readonly List<Decoy> all = new List<Decoy>(); void OnEnable() => all.Add(this); void OnDisable() => all.Remove(this);
        Vector3 v; float left, life, puff; Light glow;
        /// <summary>오른 어깨 발사기에서 오른쪽, 뒤, 왼쪽으로 여섯 개를 높이 쏘아 올린다</summary>
        public static void Drop(Mech m, Vector3 from, float life)
        {
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0, m.transform.eulerAngles.y + 70 + 36 * i, 0) * Vector3.forward; var d = new GameObject("Flare").AddComponent<Decoy>(); d.transform.position = from + Vector3.up * 0.25f; d.v = dir * UnityEngine.Random.Range(13f, 17f) + Vector3.up * UnityEngine.Random.Range(7f, 10f); d.left = d.life = life + UnityEngine.Random.Range(0, 0.5f);
                if (i < 2) { d.glow = d.gameObject.AddComponent<Light>(); d.glow.type = LightType.Point; d.glow.range = 15; d.glow.color = new Color(1, 0.72f, 0.42f); d.glow.shadows = LightShadows.None; }
            }
        }
        public static bool Near(Vector3 at, out Decoy best) { best = null; float least = float.MaxValue; foreach (var d in all) { float k = (d.transform.position - at).sqrMagnitude; if (k < least) { least = k; best = d; } } return best; }
        /// <summary>유도탄마다 다른 플레어로 흩어진다</summary>
        public static Decoy Any() => all.Count == 0 ? null : all[UnityEngine.Random.Range(0, all.Count)];
        void Update()
        {
            float dt = Time.deltaTime; if ((left -= dt) <= 0) { Destroy(gameObject); return; }
            v = Vector3.MoveTowards(v, Vector3.down * 5, 13 * dt); var step = v * dt; if (Physics.Raycast(transform.position, step.normalized, out var hit, step.magnitude + 0.25f, Layers.WorldMask)) v = Vector3.Reflect(v, hit.normal) * 0.25f; else transform.position += step;
            if ((puff -= dt) <= 0) { puff = 0.035f; Fx.Flare(transform.position, Mathf.Clamp01(left / 0.6f)); } if (glow) glow.intensity = 55 * Mathf.Clamp01(left / 0.6f) * UnityEngine.Random.Range(0.75f, 1);
        }
    }
}
