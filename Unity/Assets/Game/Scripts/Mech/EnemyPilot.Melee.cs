using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 적의 근접 행동. 모두 먼저 보여 준다: 칼 빛 → 연속 베기, 바닥 원 → 뛰어 내려찍기와 발 구르기, 붉은 선 → 어깨 돌진, 몸을 젖히면 → 발차기.
    /// 구르기로 피할 수 있고, 크게 휘두른 뒤에는 한동안 빈틈이 있다.
    /// </summary>
    public sealed partial class EnemyPilot
    {
        float bigAt, kickAt, dodgeAt, stepAt, flinchUntil; int steps, stepsMax, cutsTaken; bool landed, warnedOf; Vector3 spot; static readonly string[] Cuts = { "Slash1", "Slash2", "Slash3" };
        static bool Close(Act a) => a == Act.Blade || a == Act.Combo || a == Act.Leap || a == Act.Tackle || a == Act.Stomp || a == Act.Kick;
        static int Brawlers { get { int n = 0; foreach (var o in All) if (!o.Mech.Stopped && Close(o.act)) n++; return n; } }
        float Bash => Spec.Or("BladeDamage") > 0 ? Spec["BladeDamage"] : 80;
        void BrawlBegin()
        {
            bigAt = Time.time + UnityEngine.Random.Range(1.5f, 4); Mech.PoiseMax = Balance.Of("Poise." + (Spec.Kind == "R21" || Spec.Kind == "R22" || Spec.Kind == "R24" || Spec.Kind == "Gun" || Spec.Kind == "Sniper" || Spec.Kind == "R9" ? Spec.Kind : "R21")) * (Spec.Or("Weak") > 0 ? 0.6f : 1); Mech.Gentle = Own || Spec.Raw["Core"] != null; Mech.Pose.OneHand = Spec.Raw["Core"] != null;
            Mech.OnHurt += (d, z, a) => { if (!d.Melee || Mech.Stunned || Mech.Down) return; cutsTaken++; if (Spec.Kind == "R22" || Spec.Kind == "R9") return; if (act != Act.Move && act != Act.Leap && act != Act.Tackle) End(0.45f); flinchUntil = Time.time + 0.34f; };
        }
        // 가까우면 근접 공격을 고른다. 골랐으면 true
        bool Brawl(Mech target, float distance)
        {
            if (!target || Mech.Kneeling || Time.time < flinchUntil || Mathf.Abs(target.transform.position.y - transform.position.y) > 2.6f || Brawlers >= 2) return false; float now = Time.time, r = UnityEngine.Random.value; bool arm = !Mech.Broken(Zone.ArmL);
            if (Spec.Kind == "R21")
            {
                if (arm && distance < 9.5f && now > bladeAt) { Do(Act.Combo); steps = 0; stepsMax = r < 0.35f ? 2 : 3; stepAt = 0; return true; }
                if (distance > 8 && distance < 21 && now > bigAt) { bigAt = now + UnityEngine.Random.Range(6f, 9.5f) * difficulty.EnemyRest; if (arm && r < 0.55f) Strike(Act.Leap, "Leap"); else Strike(Act.Tackle, "Tackle"); return true; }
                if (!arm && distance < 5.8f && now > kickAt) { Strike(Act.Kick, "Kick", 0.8f); return true; }
            }
            else if (Spec.Kind == "R22") { if (distance < 7.5f && now > kickAt) { Strike(Act.Stomp, "Stomp", 0.68f); spot = transform.position; return true; } }
            else if (distance < 5.8f && now > kickAt && !anchored) { Strike(Act.Kick, "Kick", 0.8f); return true; }
            return false;
        }
        void Strike(Act a, string move, float speed = 1) { Do(a); landed = false; second = false; Mech.Pose.Play(move, speed); }
        // 두세 번 이어 벤다. 매번 다시 겨누지만 몸이 무거워 크게 돌면 따라오지 못한다
        void Combo(Mech target)
        {
            float t = Time.time - actStart, tellTime = Spec["BladeTell"]; if (t < tellTime) { Glow(Mech.Rig.HandL.position, t / tellTime); return; } glow.intensity = 0; var w = Balance.Weapons["Blade"];
            if (stepAt > 0 && !struck && Time.time >= stepAt) { struck = true; bool big = steps == 3; Fx.Sweep(Mech, steps == 1 ? "right" : steps == 2 ? "left" : "down", w.Range, new Color(2.2f, 1.1f, 0.5f)); Shots.Slash(Mech, w.Range, big ? 45 : 65, Bash * (big ? 0.95f : 0.5f)); if (big) Fx.Slam(transform.position + transform.forward * 3, 1); }
            if (stepAt > 0 && Time.time < stepAt + (steps == 3 ? 0.6f : 0.24f)) return;
            if (steps >= stepsMax || !target || Flat(target.transform.position - transform.position).magnitude > 13) { End(0.5f); bladeAt = Time.time + Spec["BladeRest"] * 0.85f * difficulty.EnemyRest; return; }
            string cut = Cuts[steps]; steps++; struck = false; stepAt = Time.time + (steps == 3 ? 0.44f : 0.28f); var to = Flat(track - transform.position); Mech.Lunge(to, Mathf.Min(w.LungeSpeed, Mathf.Max(3, to.magnitude - 2.6f) / 0.2f), 0.24f, steps == 3 ? 0.12f : 0.04f); Mech.Pose.Play(cut, steps == 3 ? 0.9f : 0.95f); Sound.At("saber_swing", Mech.Center, 0.85f, steps == 3 ? 0.66f : 0.82f);
        }
        // 웅크렸다가 뛰어올라 바닥 원으로 내려찍는다
        void Leap(Mech target)
        {
            const float Crouch = 0.58f, Air = 0.72f; float t = Time.time - actStart; if (t < Crouch) { if (target && t < Crouch * 0.85f) { var to = Flat(target.transform.position + Flat(target.Velocity) * 0.3f - transform.position); spot = transform.position + Vector3.ClampMagnitude(to, 19); spot.y = Ground(spot + Vector3.up * 2); } } if (!landed) tell.Ring(spot, 4.4f, Mathf.Clamp01(t / (Crouch + Air)));
            Glow(Mech.Rig.HandL.position, Mathf.Min(1, t / Crouch)); if (t < Crouch) return;
            if (!second) { second = true; Mech.Hop(Flat(spot - transform.position) / Air, Balance.Weight.Gravity * Air / 2); Sound.At("boost_start", Mech.Center, 1, 0.8f); Fx.Slam(transform.position, 1.2f); Fx.Dash(Mech, Vector3.up); return; }
            if (!landed && (Mech.Grounded && t > Crouch + 0.2f || t > Crouch + 2)) { landed = true; actStart = Time.time - Crouch; tell.HideRing(); glow.intensity = 0; Mech.Pose.Play("Plunge", 0.8f); Fx.Slam(transform.position, 2); Sound.At("ram_hit", transform.position, 0.9f, 0.75f); Sound.At("saber_swing", Mech.Center, 1, 0.7f); CameraRig.Shake(transform.position, 0.7f, 40); Pound(target, 4.6f, Bash * 1.05f); return; }
            if (landed && t > Crouch + 1.15f) End(0.5f);
        }
        // 붉은 선을 따라 어깨로 들이받는다. 벽을 받으면 제풀에 무릎을 꿇는다
        void Tackle(Mech target)
        {
            const float Tell_ = 0.62f, Run = 0.95f, Speed = 21; float t = Time.time - actStart; var from = transform.position + Vector3.up * 1.1f; if (t < Tell_ * 0.8f) line = Flat(track - transform.position).normalized;
            float reach = Physics.Raycast(from, line, out var wall, Speed * Run, Layers.WorldMask) ? wall.distance : Speed * Run; if (t < Tell_) { tell.Aim(from, from + line * reach, t / Tell_); Glow(Mech.Center, t / Tell_); return; }
            if (!second) { second = true; tell.HideLine(); glow.intensity = 0; Mech.Lunge(line, Speed / 0.725f, Run); Fx.Dash(Mech, line); Sound.At("dash", Mech.Center, 1, 0.75f); } track = transform.position + line * 20 + Vector3.up * 2.4f;
            if (!landed && target) { var to = target.transform.position - transform.position; if (target.Rolling && target.Safe && Flat(to).magnitude < 5) { landed = true; target.Evaded(new Damage { From = Mech, Melee = true }); } else if (Flat(to).magnitude < 3.3f && Mathf.Abs(to.y) < 3 && Vector3.Angle(line, Flat(to)) < 75) { landed = true; var at = Vector3.Lerp(Mech.Center, target.Center, 0.5f); target.Hurt(Zone.Core, new Damage { Amount = Bash * 0.7f, From = Mech, Point = at, Dir = line, Heavy = true, Melee = true, PartScale = 0.6f, Knock = true }); Fx.Ram(at, line); Sound.At("ram_hit", at, 1, 0.9f); Mech.Rebound(-line * 4); Mech.Pose.Cut(0.3f); End(1); return; } }
            if (!landed && t > Tell_ + 0.12f && Physics.Raycast(from, line, 2.6f, Layers.WorldMask)) { Mech.Rebound(-line * 5); Mech.Pose.Cut(0.2f); End(1); Fx.Ram(from + line * 2, -line); Sound.At("ram_hit", from, 1, 0.8f); CameraRig.Shake(from, 0.5f, 40); Mech.Stun(1.6f, !Mech.Gentle, true); return; }
            if (t > Tell_ + Run) { Mech.Pose.Cut(0.35f); End(0.9f); }
        }
        // 무거운 발을 들었다가 찍는다. 원 밖으로 구르거나 떠 있으면 맞지 않는다
        void Stomp(Mech target)
        {
            const float Hit = 0.62f / 0.68f, Radius = 6.8f; float t = Time.time - actStart; if (!landed) { tell.Ring(transform.position, Radius, Mathf.Clamp01(t / Hit)); Glow(Mech.Rig["AnkleR"].position, Mathf.Min(1, t / Hit)); }
            if (!landed && t >= Hit) { landed = true; tell.HideRing(); glow.intensity = 0; Fx.Slam(transform.position, 2.6f); Fx.Ram(transform.position + transform.forward * 2, Vector3.up); Sound.At("explosion", transform.position, 0.7f, 0.8f); Sound.At("land", transform.position, 1, 0.7f); CameraRig.Shake(transform.position, 0.8f, 45); if (target && target.transform.position.y - transform.position.y < 1.1f) Pound(target, Radius, 85); }
            if (t > Hit + 0.95f) { End(0.6f); kickAt = Time.time + 4 * difficulty.EnemyRest; }
        }
        void Kick(Mech target)
        {
            const float Hit = 0.42f / 0.8f; float t = Time.time - actStart; if (!landed) Glow(Mech.Rig["AnkleR"].position, Mathf.Min(1, t / Hit));
            if (!landed && t >= Hit) { landed = true; glow.intensity = 0; Sound.At("saber_swing", Mech.Center, 0.6f, 0.6f); if (target) { var to = Flat(target.transform.position - transform.position); if (target.Rolling && target.Safe && to.magnitude < 7) target.Evaded(new Damage { From = Mech, Melee = true }); else if (to.magnitude < 5.2f && Vector3.Angle(transform.forward, to) < 50) { var at = Vector3.Lerp(Mech.Center, target.Center, 0.6f); target.Hurt(Zone.Core, new Damage { Amount = 55, From = Mech, Point = at, Dir = to.normalized, Heavy = true, Melee = true, PartScale = 0.6f }); target.Shove(to.normalized * 9); Fx.Ram(at, to.normalized); Sound.At("ram_hit", at, 0.9f); } } }
            if (t > 1.05f / 0.8f) { End(0.4f); kickAt = Time.time + 3.5f * difficulty.EnemyRest; }
        }
        void Pound(Mech target, float radius, float damage)
        {
            if (!target) return; var to = target.transform.position - transform.position; float up = Mathf.Abs(to.y); to.y = 0; if (up > 3.4f) return; if (target.Rolling && target.Safe && to.magnitude < radius + 3) { target.Evaded(new Damage { From = Mech, Melee = true }); return; } if (to.magnitude > radius || Physics.Linecast(Mech.Center, target.Center, Layers.WorldMask)) return;
            target.Hurt(Zone.Core, new Damage { Amount = damage, From = Mech, Point = target.Center, Dir = to.sqrMagnitude > 0.1f ? to.normalized : transform.forward, Heavy = true, Melee = true, PartScale = 0.6f, Knock = true });
        }
        // 거듭 베이거나 붙어 있으면 굴러서 빠진다. 구르는 적도 맞는다
        void Slip9(Vector3 side, float distance)
        {
            if (Spec.Kind == "R22" || anchored || Mech.Kneeling || Mech.Rolling || act != Act.Move || Time.time < dodgeAt || Mech.Heat.Venting) return; bool cut = cutsTaken >= 3 && Time.time - Mech.LastHurt < 0.3f, shot = Time.time - Mech.LastHurt < 0.25f, crowd = distance < 8 && Spec.Kind != "R21"; if (!cut && !shot && !crowd) return;
            dodgeAt = Time.time + UnityEngine.Random.Range(3.2f, 5.5f); cutsTaken = 0; if (UnityEngine.Random.value > (cut ? 0.75f : crowd ? 0.6f : 0.5f)) return; var away = -transform.forward; var go = cut || crowd ? (away + side * strafe * 0.7f).normalized : side * (strafe == 0 ? 1 : strafe); if (Physics.Raycast(Mech.Center, go, 6, Layers.WorldMask)) go = -go; if (Physics.Raycast(Mech.Center, go, 6, Layers.WorldMask)) return; Mech.Roll(go, Balance.Of("Dodge.EnemySpeed"), 0.72f, 0);
        }
    }
}
