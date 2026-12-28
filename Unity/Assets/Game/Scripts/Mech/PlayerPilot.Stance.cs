using System;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 총과 칼 바꿔 들기. 평소에는 총을 양손으로 들고 칼은 허리에 찬다. 칼을 뽑으면 총은 등에 걸고, 다시 쏘려고 하면 총을 꺼낸다.
    /// 총을 다 썼거나 오른팔을 잃으면 칼만 든다. 가속해서 부딪칠 때도 손에 든 것에 따라 다르다: 총이면 어깨로 들이받고, 칼이면 두 손으로 찌른다.
    /// </summary>
    public sealed partial class PlayerPilot
    {
        /// <summary>칼을 들었다. 총은 등에 걸려 있거나 이미 없다</summary>
        public bool Blade { get; private set; } /// <summary>총을 두 손으로 들어 바로 쏠 수 있다</summary>
        public bool GunUp => !Gone && !Blade && Mech.Pose.GunReady; /// <summary>바꿔 든 수</summary>
        public int Changes { get; private set; } public event Action<bool> OnChange; /// <summary>어깨 돌진과 두 손 찌르기를 한 수</summary>
        public int Rushes { get; private set; } public int Thrusts { get; private set; } /// <summary>어깨를 앞세워 달려드는 중</summary>
        public bool Rushing => Time.time < rushUntil; float rushUntil, changeAt, usedAt = -9; bool pinned, pressed;
        bool Gone => Thrown && throwAt <= 0 || Mech.Broken(Zone.ArmR); bool NoBlade => Mech.Broken(Zone.ArmL);

        /// <param name="keep">플레이어가 골랐다. 다시 바꾸거나 쏘기 전까지 그대로 둔다</param>
        void Change(bool blade, bool keep)
        {
            pinned = blade && keep; usedAt = Time.time; if (Blade == blade) return; Blade = blade; Changes++; Mech.Pose.Sword = blade; Sound.At("plug", Mech.Center, 0.55f, blade ? 1.15f : 0.85f); if (blade) Sound.At("saber_swing", Mech.Center, 0.3f, 1.5f); else Sound.At("servo_loop", Mech.Center, 0.3f, 1.3f); OnChange?.Invoke(blade);
        }
        /// <summary>장면이 시작한다. 칼을 허리에 차고 총을 쥔 채로 바로 놓는다</summary>
        public void Holster() { Quit(); Blade = pinned = false; Mech.Pose.Stow(); }
        // 무엇을 들지 정한다. 칼만 남았으면 쏘는 단추도 벤다
        void Hold(ref GameInput.State s, bool able)
        {
            bool fresh = s.Fire && !pressed; pressed = s.Fire;
            if (able && Time.time > changeAt)
            {
                bool turn = Mathf.Abs(s.Zoom) > 0.01f && !s.Aim && Sights < 0.05f, want = s.Blade || !s.Gun && turn && !Blade; // 휠은 정조준할 때 배율이고, 아니면 바꿔 들기다
                if (s.Gun || s.Blade || turn) { changeAt = Time.time + 0.25f; if (want == Blade) { if (want) pinned = true; } else if (want ? NoBlade : Gone) Sound.Ui("ui_move", 0.4f); else if (!Cutting) Change(want, true); }
            }
            if (NoBlade) { if (Blade) Change(false, false); } else if (Gone) { if (!Blade) Change(true, true); }
            else if (Blade && able && (s.Fire || s.Aim) && Time.time > linkAt + 0.08f && Time.time > wantUntil && !Cutting) Change(false, false); // 쏘려고 하면 총을 꺼낸다
            else if (Blade && !pinned && !Cutting && Time.time > usedAt + Balance.Of("Stance.Back")) Change(false, false); // 벤 뒤에 한동안 쓰지 않으면 칼을 차고 총을 든다
            if (Cutting) usedAt = Time.time; if (Blade && Gone) { s.Saber |= fresh; s.SaberHeld |= s.Fire; s.Fire = s.Aim = false; }
            if (!able && Mech.Pose.Playing == "Rush") Mech.Pose.Cut(); Mech.Pose.Sword = Blade; if (able && s.Fire && !Blade && !Mech.Pose.GunReady && !Gone) lateFire = Mathf.Max(lateFire, Time.time + 0.5f); // 꺼내는 사이에 누른 것은 다 꺼낸 뒤에 쏜다
        }

        // ---------------------------------------------------------------- 가속 공격
        static Cut thrustCut;
        /// <summary>총을 든 채 달려들어 어깨로 받는다. 닿으면 들이받기(Ram)로 이어진다</summary>
        void Rush()
        {
            saberAt = Time.time + Balance.Ram("Cooldown"); ramAt = 0; prey = Prey(Balance.Of("Rush.Reach")); float speed = Balance.Of("Rush.Speed"), time = prey ? Mathf.Clamp((Gap(prey) - 2.2f) / (speed * 0.725f), 0.24f, 0.68f) : Balance.Of("Rush.Time"); /* 닿을 만큼 달린다 */ preyUntil = rushUntil = Time.time + time + 0.06f; linkAt = rushUntil; Mech.Brace(rushUntil); Rushes++; Spend(Balance.Of("Rush.Cost"));
            var to = prey ? prey.transform.position - transform.position : Mech.Wish.sqrMagnitude > 0.05f ? Mech.Wish : transform.forward; to.y = 0; Mech.Facing = to; Mech.Lunge(to, speed, time, 0.04f); if (Mech.Pose.Playing != "Rush") Mech.Pose.Play("Rush"); Sound.At("dash", Mech.Center, 1, 0.82f); CameraRig.I?.DashKick(); CameraRig.I?.Push(-0.6f); CameraRig.Bump(0.24f); foreach (var f in feet) Fx.Ignite(f.position, -to.normalized);
        }
        // 어깨로 받은 적의 곁에 선 적도 밀려나 휘청인다. 받은 직후까지 어깨 장갑이 앞을 막는다
        void Plow(Mech hit, Vector3 at, Vector3 dir)
        {
            Mech.Brace(Time.time + Balance.Of("Rush.Guard")); float wide = Balance.Of("Rush.Wide");
            foreach (var o in Mech.All.ToArray())
            {
                if (Finisher.On) return; if (o == hit || o == Mech || o.Stopped || o.Fixed || !Mech.Foes(o, Mech)) continue; var e = o.GetComponent<EnemyPilot>(); var way = o.Center - at; if (!e || Frail(e) || way.magnitude > wide) continue; way.y = 0; way = (way.normalized + dir).normalized;
                o.Hurt(Zone.Core, new Damage { Amount = Balance.Ram("Damage") * Balance.Of("Rush.Side"), From = Mech, Point = Vector3.Lerp(at, o.Center, 0.7f), Dir = way, Heavy = true, Melee = true, Shake = Balance.Of("Rush.SideShake") });
            }
        }
        /// <summary>칼을 두 손으로 쥐고 몸째로 찌른다</summary>
        void Thrust(Mech at = null) { Thrusts++; ramAt = Time.time + Balance.Ram("Cooldown"); combo = 0; Swing(thrustCut, at); comboUntil = 0; saberAt = Time.time + thrustCut.Link + 0.1f; Sound.At("dash", Mech.Center, 0.9f, 0.9f); CameraRig.I?.DashKick(); CameraRig.I?.Push(-0.7f); foreach (var f in feet) Fx.Ignite(f.position, -transform.forward); }
        // 어깨로 들이받으려고 달리는 길이면 닿기 전에 미리 어깨를 내민다. 쏘는 중이면 겨눈 채로 둔다
        void Lean(bool ahead)
        {
            bool on = Mech.Pose.Playing == "Rush", calm = holdFire <= 0 && Time.time > Fired + 0.5f && Sights < 0.1f; if (on && !Rushing && !(ahead && calm)) Mech.Pose.Cut(0.22f); else if (!on && ahead && calm && !Mech.Pose.Busy) Mech.Pose.Play("Rush");
        }
    }
}
