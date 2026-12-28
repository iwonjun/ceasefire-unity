using System;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// B2의 오른손 무장. 출격 전에 빔 라이플과 기관단총 가운데 하나를 고른다.
    /// 빔 라이플은 버리지 않는 대신 열을 다스려야 하고, 기관단총은 열이 없는 대신 들고 나온 탄이 전부라서 다 쓰면 버리고 세이버로 싸운다.
    /// </summary>
    public sealed partial class PlayerPilot
    {
        /// <summary>기관단총을 들고 나왔다</summary>
        public bool Live { get; private set; } /// <summary>탄을 다 써서 총을 버렸다. 이번 출격에서는 다시 들지 못한다</summary>
        public bool Thrown { get; private set; } /// <summary>탄창에 든 것 말고 남은 탄. B1처럼 세지 않으면 -1</summary>
        public int Reserve { get; private set; } = -1; /// <summary>기관단총으로 쏜 탄</summary>
        public int Spent { get; private set; } public int Left => Rounds + Mathf.Max(0, Reserve); public event Action OnThrow; public Rigidbody Dropped { get; private set; } float throwAt;

        void TakeGun()
        {
            Live = !B1 && MissionSpec.Live; Mech.Rig.Hold(Live); rifle = Balance.Weapons[B1 ? "Marksman" : Live ? "SMG" : "BeamRifle"]; Rounds = rifle.Mag; if (Live) Reserve = rifle.Mag * rifle.Packs;
        }
        /// <summary>시험할 때만: 남은 탄을 정한다</summary>
        public void Load(int rounds, int reserve) { Rounds = rounds; Reserve = reserve; reloadAt = 0; }
        void Loaded_() { int more = rifle.Mag - Rounds; if (Reserve >= 0) { more = Mathf.Min(more, Reserve); Reserve -= more; } reloadAt = 0; Rounds += more; Sound.At(Live ? "smg_load" : "vent_close", Mech.Center, Live ? 0.9f : 0.6f, Live ? 1 : 1.3f); }
        void FireSmg()
        {
            rifleAt = Time.time + rifle.Interval; Rounds--; Spent++; var from = Mech.Rig.Muzzle.position; var dir = Shots.Scatter(Aim(from), Spread); float still = Recoil(0.24f);
            Shots.Beam(Mech, from, dir, rifle, rifle.Damage, Fx.Style.Bullet, false); Fx.Muzzle(from, dir, Fx.Style.Bullet); Sound.At("smg_fire", from, 0.75f, UnityEngine.Random.Range(0.96f, 1.05f)); Mech.Pose.Fire("SMG"); CameraRig.I?.Kick(0.2f * still); CameraRig.Bump(0.06f); if (Mech.Grounded && !Mech.Boosting) Mech.Shove(-new Vector3(dir.x, 0, dir.z) * Balance.Weight.Recoil * 0.1f);
            OnShot?.Invoke(0, 1); if (Rounds > 0) return; if (Reserve > 0) Reload(); else { Thrown = true; throwAt = Time.time + 0.4f; }
        }
        /// <summary>빈 총을 오른쪽 앞으로 던져 버린다. 총은 땅에 남는다</summary>
        void Toss()
        {
            throwAt = 0; HitFlash.Clear(Mech); var rig = Mech.Rig; var gun = rig.Smg; rig.Smg = null; rig.Muzzle = rig.HandR; Mech.Pose.Unarm(); if (gun && !Mech.Broken(Zone.ArmR))
            {
                gun.transform.SetParent(World.Debris, true); gun.layer = 2; var box = gun.AddComponent<BoxCollider>(); box.center = Rbx.Point(0, -0.45f, -0.75f); box.size = new Vector3(0.42f, 1.3f, 2.7f); Physics.IgnoreCollision(box, GetComponent<CharacterController>());
                Dropped = gun.AddComponent<Rigidbody>(); Dropped.mass = 500; Dropped.angularDamping = 1; Dropped.linearVelocity = Mech.Velocity * 0.6f + transform.right * 4.5f + transform.forward * 2.5f + Vector3.up * 3.2f; Dropped.angularVelocity = transform.forward * -3 + UnityEngine.Random.insideUnitSphere * 1.5f;
            }
            Mech.Pose.Impulse("ArmKick", 0.5f); Mech.Pose.Impulse("BodyR", 0.05f); Sound.At("smg_drop", Mech.Center, 0.9f); CameraRig.Bump(0.12f); OnThrow?.Invoke();
        }
    }
}
