using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 총과 칼 바꿔 들기. 평소에는 총을 양손으로 들고 칼은 허리에 찬다. 칼을 뽑으면 총은 등에 걸고, 휠을 돌리면 다시 총을 꺼낸다.
    /// 총을 다 썼거나 오른팔을 잃으면 칼만 든다. 가속해서 부딪칠 때도 손에 든 것에 따라 다르다: 총이면 어깨로 들이받고, 칼이면 두 손으로 찌른다.
    /// </summary>
    public sealed partial class PlayerPilot
    {
        /// <summary>칼을 들었다. 총은 등에 걸려 있거나 이미 없다</summary>
        public bool Blade { get; private set; } /// <summary>총을 두 손으로 들어 바로 쏠 수 있다</summary>
        public bool GunUp => !Gone && !Blade && Mech.Pose.GunReady; /// <summary>바꿔 든 수</summary>
        public int Changes { get; private set; } public event Action<bool> OnChange; /// <summary>어깨 돌진과 두 손 찌르기를 한 수</summary>
        public int Rushes { get; private set; } public int Thrusts { get; private set; } /// <summary>어깨를 앞세워 달려드는 중</summary>
        public float NextAt => Mathf.Max(linkAt, saberAt); public bool Rushing => Time.time < rushUntil; float rushUntil, changeAt, usedAt = -9; bool pinned, pressed, releaseToFire;
        bool Gone => Thrown && throwAt <= 0 || Mech.Broken(Zone.ArmR); bool NoBlade => Mech.Broken(Zone.ArmL);

        /// <param name="keep">플레이어가 골랐다. 다시 바꾸기 전까지 그대로 둔다</param>
        void Change(bool blade, bool keep)
        {
            pinned = blade && keep; usedAt = Time.time; if (Blade == blade) return; Blade = blade; lateFire = 0; Changes++; Mech.Pose.Sword = blade; Sound.At("plug", Mech.Center, 0.55f, blade ? 1.15f : 0.85f); if (blade) Sound.At("saber_swing", Mech.Center, 0.3f, 1.5f); else Sound.At("servo_loop", Mech.Center, 0.3f, 1.3f); OnChange?.Invoke(blade);
        }
        /// <summary>장면이 시작한다. 칼을 허리에 차고 총을 쥔 채로 바로 놓는다</summary>
        public void Holster() { Quit(); Blade = pinned = false; Mech.Pose.Stow(); }
        // 무엇을 들지 정한다. 칼만 남았으면 쏘는 단추도 벤다
        void Hold(ref GameInput.State s, bool able)
        {
            bool fresh = s.PrimaryDown || s.Fire && !pressed;
            bool wasBlade = Blade;
            pressed = s.Fire;
            if (able && Time.time > changeAt)
            {
                bool turn = Mathf.Abs(s.Zoom) > 0.01f && !s.Aim && Sights < 0.05f, want = s.Blade || !s.Gun && turn && !Blade; // 휠은 정조준할 때 배율이고, 아니면 바꿔 들기다
                if (s.Gun || s.Blade || turn) { changeAt = Time.time + 0.25f; if (want == Blade) { if (want) pinned = true; } else if (want ? NoBlade : Gone) Sound.Ui("ui_move", 0.4f); else if (!Cutting) Change(want, true); }
            }
            if (NoBlade) { if (Blade) Change(false, false); } else if (Gone) { if (!Blade) Change(true, true); }
            else if ((GameInput.Bot || GameInput.UsingPad) && Blade && able && (s.Fire || s.Aim) && Time.time > linkAt + 0.08f && Time.time > wantUntil && !Cutting) Change(false, false); // 쏘려고 하면 총을 꺼낸다
            else if (Blade && !pinned && !Cutting && Time.time > usedAt + Balance.Of("Stance.Back")) Change(false, false); // 벤 뒤에 한동안 쓰지 않으면 칼을 차고 총을 든다
            if (Cutting) usedAt = Time.time;
            // 무기를 바꾸기 전부터 누르고 있던 버튼으로 새 무기를 발사하지 않는다.
            if (!s.Fire) releaseToFire = false;
            else if (!GameInput.Bot && wasBlade != Blade && !fresh) releaseToFire = true;
            if (releaseToFire) s.Fire = false;
            if (Blade && (Gone || !GameInput.Bot && !GameInput.UsingPad))
            {
                s.Saber |= fresh;
                s.SaberHeld |= s.Fire;
                s.Fire = s.Aim = false;
            }
            else if (!Blade && able && s.Shoulder && !s.Aim && !Gone && !Cutting &&
                     !Mech.Stunned && !Mech.Rolling && Mech.Grounded && Time.time >= ramAt &&
                     Time.time >= saberAt && Time.time >= linkAt && EN >= Balance.Of("Rush.Cost"))
            {
                Rush();
            }
            if (!able && Mech.Pose.Playing == "Rush") Mech.Pose.Cut(); Mech.Pose.Sword = Blade; if (able && s.Fire && !Blade && !Mech.Pose.GunReady && !Gone) lateFire = Mathf.Max(lateFire, Time.time + 0.5f); // 꺼내는 사이에 누른 것은 다 꺼낸 뒤에 쏜다
        }

        // ---------------------------------------------------------------- 가속 공격
        static Cut thrustCut;
        /// <summary>총을 든 채 달려들어 어깨로 받는다. 닿으면 들이받기(Ram)로 이어진다</summary>
        void Rush()
        {
            saberAt = Time.time + Balance.Ram("Cooldown"); ramAt = 0; Begin("Rush"); prey = Prey(Balance.Of("Rush.Reach")); float speed = Balance.Of("Rush.Speed"), time = prey ? Mathf.Clamp((Gap(prey) - 2) / (speed * 0.725f), 0.24f, 0.68f) : Balance.Of("Rush.Time"); /* 닿을 만큼 달린다 */ preyUntil = rushUntil = Time.time + time + (prey ? 0.14f : 0.06f); linkAt = rushUntil; Mech.Brace(rushUntil); Rushes++; Spend(Balance.Of("Rush.Cost"));
            var to = prey ? prey.transform.position - transform.position : Mech.Wish.sqrMagnitude > 0.05f ? Mech.Wish : transform.forward; to.y = 0; Mech.Facing = to; Mech.Lunge(to, speed, time, 0.04f); if (Mech.Pose.Playing != "Rush") Mech.Pose.Play("Rush"); Sound.At("dash", Mech.Center, 1, 0.82f); CameraRig.I?.DashKick(); CameraRig.I?.Push(-0.6f); CameraRig.Bump(0.24f); foreach (var f in feet) Fx.Ignite(f.position, -to.normalized);
        }
        Mech bumped; /// <summary>달리다가 어깨가 닿았다. 닿은 화면이 한 번 나온 다음 프레임에 받는다</summary>
        bool Landed(Mech m) { bool on = Bumps(m), hit = on && bumped == m; if (on) bumped = m; else if (bumped == m) bumped = null; return hit; }
        // 오른 어깨의 장갑이 그 기체에 닿았는지. 가운데 사이의 거리만 보면 어깨가 한 뼘 넘게 떨어진 채로 피해가 들어간다
        (Transform on, Vector3 at)[] plate;
        bool Bumps(Mech m)
        {
            if (plate == null)
            {
                var list = new List<(Transform, Vector3)>(); foreach (var n in new[] { "ShoulderR", "ArmR" }) { var j = Mech.Rig[n]; var f = j ? j.GetComponent<MeshFilter>() : null; if (!f || !f.sharedMesh) continue; if (f.sharedMesh.isReadable) { var v = f.sharedMesh.vertices; for (int i = 0; i < v.Length; i += Mathf.Max(1, v.Length / 90)) list.Add((j, v[i])); } else { var b = f.sharedMesh.bounds; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if (x > 0 || z > 0) list.Add((j, b.center + Vector3.Scale(b.extents * 0.8f, new Vector3(x, y, z)))); } } plate = list.ToArray(); // 장갑의 겉에서 고른 점
            }
            foreach (var a in m.Rig.Areas) { if (!a.Box || !a.Box.enabled || !a.Box.gameObject.activeInHierarchy) continue; foreach (var (on, at) in plate) { var q = on.TransformPoint(at); if ((a.Box.ClosestPoint(q) - q).sqrMagnitude < 0.0025f) return true; } } return false;
        }
        // 날이 그 기체에 닿았는지. 자루에서 날 끝까지의 점으로 본다
        float edge; bool Nicks(Mech m)
        {
            var s = Mech.Rig["WristL"] ? Mech.Rig["WristL"].Find("BeamSaber") ?? Mech.Rig["WristL"].Find("Blade") : null; if (!s) return false;
            if (edge <= 0) foreach (var f in s.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh) continue; var b = f.sharedMesh.bounds; for (int i = 0; i < 8; i++) edge = Mathf.Max(edge, s.InverseTransformPoint(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))).z); }
            foreach (var a in m.Rig.Areas) { if (!a.Box || !a.Box.enabled || !a.Box.gameObject.activeInHierarchy) continue; for (int i = 0; i <= 10; i++) { var q = s.TransformPoint(0, 0, edge * i / 10); if ((a.Box.ClosestPoint(q) - q).sqrMagnitude < 0.0144f) return true; } } return false;
        }
        // 어깨로 받은 적의 곁에 선 적도 밀려나 휘청인다. 받은 직후까지 어깨 장갑이 앞을 막는다
        void Plow(Mech hit, Vector3 at, Vector3 dir)
        {
            Mech.Brace(Time.time + Balance.Of("Rush.Guard")); float wide = Balance.Of("Rush.Wide");
            foreach (var o in Mech.All.ToArray())
            {
                if (Finisher.On) return; if (o == hit || o == Mech || o.Stopped || o.Fixed || !Mech.Foes(o, Mech)) continue; var e = o.GetComponent<EnemyPilot>(); var way = o.Center - at; if (!e || Frail(e) || way.magnitude > wide) continue; way.y = 0; way = (way.normalized + dir).normalized;
                o.Hurt(Zone.Core, new Damage { Amount = Balance.Ram("Damage") * Balance.Of("Rush.Side"), From = Mech, Point = Vector3.Lerp(at, o.Center, 0.7f), Dir = way, Heavy = true, Melee = true, Shake = Balance.Of("Rush.SideShake"), Blow = Blow, By = "충격" });
            }
        }
        /// <summary>칼을 두 손으로 쥐고 몸째로 찌른다</summary>
        void Thrust(Mech at = null)
        {
            // 칼끝이 닿는 순간에 피해가 들어가게 맞춘다. 가까우면 덜 서둘러 디디고, 멀면 칼을 당겨 쥔 채 더 달린 다음 내지른다
            var c = thrustCut; at = at ? at : Prey(Balance.Of("Combo.Reach")); float far = at ? Gap(at) : 0, all = far - 3, wait = 0; float Tip = B1 ? 4.9f : 5.15f; /* 빔 날이 더 길다 */
            if (at && far > Tip + 0.2f)
            {
                float part = (far - Tip) / all * 0.725f, u = (1.15f - Mathf.Sqrt(Mathf.Max(0, 1.15f * 1.15f - 4 * 0.425f * part))) / 0.85f; /* 돌진(Mech.Lunge)이 그만큼 나아갔을 때 */ float dash = Mathf.Max(all / (c.Speed * 0.725f), (c.Hit - 0.04f) / Mathf.Max(0.2f, u)); wait = 0.04f + u * dash - c.Hit; c.Dash = dash; c.Hit += wait; c.Link += wait;
            }
            Thrusts++; ramAt = Time.time + Balance.Ram("Cooldown"); combo = 0; Swing(c, at); if (wait > 0) Mech.Pose.Wait(0.13f, wait); comboUntil = 0; saberAt = Time.time + c.Link + 0.1f; Sound.At("dash", Mech.Center, 0.9f, 0.9f); CameraRig.I?.DashKick(); CameraRig.I?.Push(-0.7f); foreach (var f in feet) Fx.Ignite(f.position, -transform.forward);
        }
        // 어깨로 들이받으려고 달리는 길이면 닿기 전에 미리 어깨를 내민다. 쏘는 중이면 겨눈 채로 둔다
        void Lean(bool ahead)
        {
            bool on = Mech.Pose.Playing == "Rush", calm = holdFire <= 0 && Time.time > Fired + 0.5f && Sights < 0.1f; if (on && !Rushing && !(ahead && calm)) Mech.Pose.Cut(0.22f); else if (!on && ahead && calm && !Mech.Pose.Busy) Mech.Pose.Play("Rush");
        }
    }
}
