using System;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 빌마의 R-9. 하나하나가 다 보인 뒤에 온다: 붉은 선 → 돌진 베기, 바닥 원 → 돌며 베기, 어깨 겹판이 벌어지면 → 산탄 두 번.
    /// 한 번 공격하고 나면 겹판이 2초 동안 열려 있고, 그동안만 무르다.
    /// </summary>
    public sealed partial class EnemyPilot
    {
        enum Duel { Circle, Dash, Spin, Scatter, Open }
        Duel duel; float duelAt, duelRest; bool cut, second; Vector3 line; WingPlates plates; float turnRate, turnTime, wheel; int lastDuel = -1; float S9(string k) => Spec[k];
        /// <summary>겹판이 열려 무른 때</summary>
        public bool Open => duel == Duel.Open || Mech.VentWeak > 0 && Mech.Heat.Venting;
        /// <summary>공격을 시작했다. 무전과 화면이 이름으로 받는다</summary>
        public static event Action<EnemyPilot, string> OnTell;
        public WingPlates Plates => plates; public bool Dueling => duel == Duel.Dash || duel == Duel.Spin || duel == Duel.Scatter;

        void DuelBegin() { plates = WingPlates.On(Mech.Rig); Mech.Shut = S9("Guard"); turnRate = Mech.TurnRate; turnTime = Mech.TurnTime; duelRest = Time.time + 2.2f; }
        void Turn9(bool fast) { Mech.TurnRate = fast ? 1400 : turnRate; Mech.TurnTime = fast ? 0.02f : turnTime; }
        void Go(Duel d) { duel = d; duelAt = Time.time; cut = second = false; if (d != Duel.Open && d != Duel.Circle) { lastDuel = (int)d; OnTell?.Invoke(this, d == Duel.Dash ? "dash" : d == Duel.Spin ? "spin" : "scatter"); } }
        void Expose()
        {
            tell.HideLine(); tell.HideRing(); Turn9(false); Go(Duel.Open); Mech.Shut = S9("Open"); Sound.At("vent_open", Mech.Center, 0.9f, 0.9f); OnOpen?.Invoke(this);
        }
        /// <summary>싸움을 멈추게 한다. 다시 움직이지 않는다</summary>
        public void Yield() { Active = false; tell.HideLine(); tell.HideRing(); Turn9(false); duel = Duel.Circle; glow.intensity = 0; Mech.Shut = S9("Guard"); if (plates) plates.Spread = 0; Mech.Wish = Vector3.zero; Mech.WantBoost = false; }
        void Hit9(Mech target, string damage, float reach)
        {
            if (!target || Flat(target.transform.position - transform.position).magnitude > reach || Mathf.Abs(target.transform.position.y - transform.position.y) > 3.4f || Physics.Linecast(Mech.Center, target.Center, Layers.WorldMask)) return; cut = true;
            var to = Flat(target.transform.position - transform.position).normalized; var at = Vector3.Lerp(Mech.Center, target.Center, 0.7f); target.Hurt(Zone.Core, new Damage { Amount = S9(damage), From = Mech, Point = at, Dir = to, Heavy = true, Melee = true, PartScale = 0.7f }); Fx.Impact(at, -to, Fx.Style.Saber); Sound.At("saber_hit", at, 1);
        }
        void DuelStep(Mech target, Vector3 aim, float distance)
        {
            float t = Time.time - duelAt; var to = Flat(aim - transform.position).normalized; var side = Vector3.Cross(Vector3.up, to); Vector3 wish = Vector3.zero; bool boost = false; plates.Spread = Mathf.MoveTowards(plates.Spread, duel == Duel.Open ? 0.75f : duel == Duel.Scatter ? 1 : 0, Time.deltaTime * (duel == Duel.Scatter ? 2.2f : 3.4f));
            switch (duel)
            {
                case Duel.Circle:
                    if (Time.time > strafeAt) { strafe = UnityEngine.Random.value < 0.5f ? -1 : 1; strafeAt = Time.time + UnityEngine.Random.Range(1.4f, 2.6f); }
                    if (!sees) { wish = path.Direction(transform.position, aim, out _); boost = distance > 16; } else { wish = side * strafe * 0.8f + to * Mathf.Clamp((distance - Spec.Keep) * 0.12f, -0.8f, 0.8f); boost = distance > Spec.Keep + 9; }
                    if (Physics.Raycast(Mech.Center, wish, 3.6f, Layers.WorldMask)) { strafe = -strafe; strafeAt = Time.time + 1.6f; wish = to * 0.6f; }
                    if (!target || Time.time < duelRest || !sees || Vector3.Angle(transform.forward, to) > 24) break; float r = UnityEngine.Random.value;
                    var pick = distance < 6.5f ? (r < 0.75f ? Duel.Spin : Duel.Scatter) : distance > 12 ? (r < 0.6f ? Duel.Dash : Duel.Scatter) : r < 0.42f ? Duel.Dash : r < 0.74f ? Duel.Scatter : Duel.Spin; if ((int)pick == lastDuel && UnityEngine.Random.value < 0.6f) pick = pick == Duel.Dash ? Duel.Scatter : Duel.Dash; Go(pick); break;
                case Duel.Dash:
                {
                    // 붉은 선이 멎고 한 박자 뒤, 선을 따라 끝까지 벤다
                    float tellTime = S9("DashTell"), p = t / tellTime; if (p < 0.72f) line = to; var from = transform.position + Vector3.up * 1.1f; float reach = S9("DashReach"); if (Physics.Raycast(from, line, out var wall, reach, Layers.WorldMask)) reach = wall.distance;
                    if (p < 1) { tell.Aim(from, from + line * reach, p); tell.Ring(transform.position + line * reach, 1.6f, p); Glow(Mech.Rig.HandL.position, p); track = transform.position + line * 20 + Vector3.up * 2.4f; if (target && Vector3.Angle(target.transform.position - transform.position, line) < 14) PlayerPilot.I.Warn(from, p); break; }
                    float run = S9("DashTime"); if (!second) { second = true; tell.HideLine(); Mech.Lunge(line, reach / run / 0.725f, run); Mech.Pose.Slash(); Sound.At("dash", Mech.Center, 1, 0.8f); Sound.At("saber_swing", Mech.Center, 1, 0.75f); Fx.Dash(Mech, line); }
                    track = transform.position + line * 20 + Vector3.up * 2.4f; if (!cut && t < tellTime + run + 0.1f) Hit9(target, "DashDamage", 3.4f); if (t > tellTime + run + 0.12f) Expose(); break;
                }
                case Duel.Spin:
                {
                    // 바닥 원 안에서 돌며 다가온다. 물러서 있으면 닿지 않는다
                    float tellTime = S9("SpinTell"), p = t / tellTime, spin = S9("SpinTime"), radius = S9("SpinRadius"); tell.Ring(transform.position, radius, Mathf.Min(1, p)); if (p < 1) { Glow(Mech.Center, p); if (target && distance < radius + 2) PlayerPilot.I.Warn(Mech.Center, p); break; }
                    Turn9(true); wheel += 560 * Time.deltaTime; Mech.Facing = Quaternion.Euler(0, wheel, 0) * Vector3.forward; Mech.AimPoint = Mech.Center + Mech.Facing * 12; wish = to * 0.75f; float turn = Mathf.Floor((t - tellTime) / 0.45f); if (turn != salvo) { salvo = (int)turn; cut = false; Mech.Pose.Slash(); Sound.At("saber_swing", Mech.Center, 0.9f, 0.7f); } if (!cut) Hit9(target, "SpinDamage", radius); if (t > tellTime + spin) { salvo = 0; Expose(); }
                    break;
                }
                case Duel.Scatter:
                {
                    // 어깨 겹판이 벌어진 뒤 산탄을 두 번 뿌린다. 상자 뒤에서는 맞지 않는다
                    float tellTime = S9("ScatterTell"), p = t / tellTime; var muzzle = Mech.Rig.PodMuzzles[0].position + transform.forward * 0.3f; Glow(muzzle, Mathf.Min(1.4f, p)); if (target && p < 1) PlayerPilot.I.Warn(muzzle, p); if (p < 1) break; if (!cut || !second && t > tellTime + 0.42f) { if (cut) second = true; cut = true; Pellets(muzzle); } if (second && t > tellTime + 0.75f) Expose(); break;
                }
                case Duel.Open:
                    wish = -to * 0.25f; Glow(Mech.Rig["ShoulderL"].position + Vector3.up * 0.5f, 1.6f); glow.color = new Color(1, 0.62f, 0.2f); Fx.Steam(Mech.Rig["ShoulderL"].position + Vector3.up * 0.3f, Vector3.up, Time.deltaTime * 40);
                    if (cutsTaken >= 4 && t > 0.7f && !Mech.Stunned && target && distance < 8) { cutsTaken = 0; var go = (-to + side * (UnityEngine.Random.value < 0.5f ? 0.6f : -0.6f)).normalized; if (!Physics.Raycast(Mech.Center, go, 8, Layers.WorldMask) && Mech.Roll(go, Balance.Of("Dodge.EnemySpeed") * 1.15f, 0.7f, 0)) { glow.intensity = 0; Mech.Shut = S9("Guard"); Go(Duel.Circle); duelRest = Time.time + 0.75f; Sound.At("vent_close", Mech.Center, 0.8f); break; } }
                    if (t > S9("OpenTime")) { glow.intensity = 0; Mech.Shut = S9("Guard"); Go(Duel.Circle); duelRest = Time.time + S9("Rest") * difficulty.EnemyRest; Sound.At("vent_close", Mech.Center, 0.8f); } break;
            }
            Mech.Wish = Vector3.ClampMagnitude(wish, 1); Mech.WantBoost = boost;
        }
        void Pellets(Vector3 from)
        {
            var w = Balance.Weapons["Shotgun"]; var dir = (track - from).normalized; int n = (int)S9("ScatterCount"); float wide = S9("ScatterWide"); for (int i = 0; i < n; i++) Shots.Beam(Mech, from, Quaternion.AngleAxis(Mathf.Lerp(-wide, wide, (i + UnityEngine.Random.value) / n), Vector3.up) * Shots.Scatter(dir, 2.2f), w, S9("ScatterDamage"), Fx.Style.Bullet, false, 0.7f);
            Fx.Muzzle(from, dir, Fx.Style.Bullet); Fx.Light(from, new Color(1, .7f, .35f), 420, 22, 0.12f); Sound.At("gun_fire", from, 1, 0.8f); Mech.Pose.Pod(false, true); CameraRig.Shake(from, 0.3f, 40);
        }
    }

    /// <summary>R-9의 왼 어깨에 겹친 긴 판. 산탄을 쏠 때와 공격한 뒤에 부채처럼 벌어진다. 부하를 두고 돌아온 날마다 하나씩 붙였다</summary>
    public sealed class WingPlates : MonoBehaviour
    {
        /// <summary>0이면 접혀 있고 1이면 다 벌어졌다</summary>
        public float Spread; Transform[] plates; Quaternion[] shut; int fallen;
        public static WingPlates On(MechRig rig)
        {
            var at = rig["ShoulderL"]; var w = at.gameObject.AddComponent<WingPlates>(); var own = new System.Collections.Generic.List<Transform>(); foreach (var t in at.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("WingPlate")) own.Add(t); w.plates = own.ToArray(); w.shut = new Quaternion[own.Count]; for (int i = 0; i < own.Count; i++) w.shut[i] = own[i].localRotation; return w;
        }
        void LateUpdate() { for (int i = 0; i < plates.Length; i++) if (plates[i]) plates[i].localRotation = Quaternion.Euler(-Spread * 16 * i, 0, -Spread * (12 + 17 * i)) * shut[i]; }
        /// <summary>맨 바깥 판이 떨어져 바닥에 구른다</summary>
        public void Drop()
        {
            int i = plates.Length - 1 - fallen; if (i < 0) return; fallen++; var t = plates[i]; plates[i] = null; t.SetParent(World.Debris, true); var b = t.gameObject.AddComponent<BoxCollider>(); t.gameObject.layer = 2; var r = t.gameObject.AddComponent<Rigidbody>(); r.mass = 300; r.linearVelocity = -transform.right * 3 + Vector3.up * 2; r.angularVelocity = UnityEngine.Random.insideUnitSphere * 3; Fx.PartBreak(t.position); Sound.At("part_break", t.position, 1, 0.85f);
        }
    }
}
