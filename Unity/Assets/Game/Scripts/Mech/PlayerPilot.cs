using System;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>카야가 모는 기체. B2는 빔을 쓰고 열을 식힌다. B1은 실탄을 쓰고 탄창을 간다. 움직이는 법은 같다.</summary>
    public sealed partial class PlayerPilot : MonoBehaviour
    {
        public static PlayerPilot I { get; private set; }
        public Mech Mech { get; private set; }
        public float EN { get; private set; }
        public bool Drained { get; private set; }
        public bool Control = true, CanFire = true;
        public float RifleReady => Ready(rifleAt); public float SaberReady => Ready(saberAt, B1 ? "Blade" : "BeamSaber"); public float PodReady => Ready(podAt, "Bazooka"); public float CoolantReady => Tanks == 0 ? 0 : Ready(coolAt, "Coolant");
        /// <summary>B1을 몬다. 탄창에 남은 탄과 갈아 끼운 정도(0~1)</summary>
        public bool B1 { get; private set; } public int Rounds { get; private set; } public int Mag => rifle.Mag; public bool Reloading => reloadAt > 0; public float Loaded => Reloading ? 1 - (reloadAt - Time.time) / rifle.Reload : 1; public event Action OnEmpty, OnReload; float reloadAt;
        /// <summary>바주카가 쫓아갈 적과 부위. 부위를 바로 겨누지 않았으면 몸 가운데로 간다</summary>
        public Mech PodTarget { get; private set; } public Collider PodPart { get; private set; } public Vector3 PodPoint => PodPart ? PodPart.bounds.center : PodTarget.Center;
        public bool InRepair { get; private set; } /// <summary>남은 냉각 탱크. 음수면 세지 않는다</summary>
        public int Tanks = -1; public event Action OnNoTank;
        public bool LockWarning => Time.time < warnUntil; public Vector3 WarnFrom { get; private set; }
        /// <summary>지금 나를 겨눈 조준이 찬 정도(0~1). 1이면 쏜다. 유도탄은 따로 본다</summary>
        public float Threat => LockWarning && Time.frameCount - threatFrame < 2 ? threat : 0; public bool MissileWarning => Time.time < missileUntil; float threat, missileUntil; int threatFrame;

        /// <summary>정조준한 정도(0~1)</summary>
        public float Sights { get; private set; } float bloom;
        /// <summary>지금 쏘면 탄이 퍼지는 각(도). 조준점이 이만큼 벌어진다</summary>
        public float Spread
        {
            get
            {
                bool air = !Mech.Grounded, wild = Mech.Boosting || Mech.DashLeft > 0 || air || Mech.Broken(Zone.Head); float walk = Mathf.Clamp01(new Vector2(Mech.Velocity.x, Mech.Velocity.z).magnitude / Mathf.Max(1, Mech.WalkSpeed));
                return ((wild ? rifle.BoostSpread : rifle.Spread + walk * Balance.Gun("Walk")) + bloom) * Mathf.Lerp(1, Balance.Gun(air ? "SightsAir" : "Sights"), Sights);
            }
        }
        /// <summary>들이받았다: 상대, 멈추게 했는지</summary>
        public event Action<Mech, bool> OnRam; public int Rams { get; private set; } public int Stuns { get; private set; } float ramAt;
        public event Action<int, float> OnShot;      // 쏜 뒤의 열(%), 위력 배율
        public event Action OnDash; public event Action<Mech> OnFocus;
        WeaponSpec rifle, saber, pod, coolant; float rifleAt, saberAt, podAt, coolAt, idleEn, warnUntil, slashAt = -1, holdFire, regenHold; bool slashed;
        AudioSource boostLoop, ventLoop, hotLoop, repairLoop, skidLoop, servoLoop; float lastYaw; Light ventGlow; Transform[] feet;

        static float Ready(float until, string id = null) { float left = until - Time.time; return left <= 0 ? 1 : id == null ? 0 : 1 - left / Balance.Weapons[id].Cooldown; }

        void Awake()
        {
            I = this; Mech = GetComponent<Mech>(); B1 = !Mech.Rig.IsB2; if (B1) Knife(); rifle = Balance.Weapons[B1 ? "Marksman" : "BeamRifle"]; Rounds = rifle.Mag; saber = Balance.Weapons[B1 ? "Blade" : "BeamSaber"]; pod = Balance.Weapons["Bazooka"]; coolant = Balance.Weapons["Coolant"];
            Mech.Nimble = true; Mech.Setup("RX-02", false, Balance.PlayerHP, Balance.PlayerParts); Mech.Armor = Balance.Armor; Mech.WalkSpeed = Balance.Walk; Mech.BoostSpeed = Balance.Boost; Mech.TurnRate = Balance.Weight.TurnSpeed; Mech.TurnTime = Balance.Weight.TurnTime; EN = Balance.EnMax;
            if (B1) { Mech.Setup("B1", false, Balance.B1HP, Balance.PlayerParts); Mech.Armor = 1; Mech.WalkSpeed = Balance.B1Walk; Mech.BoostSpeed = Balance.B1Boost; }
            Mech.TakenScale = Settings.Difficulty.Taken; Mech.OnEvade += Evade; gameObject.AddComponent<Finisher>();
            Mech.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), transform.position, 0.95f); CameraRig.I?.Dip(0.075f); CameraRig.Bump(0.09f); Fx.Step(Mech.Rig, 1); };
            Mech.Pose.OnLand = k => { Sound.At("land", transform.position, 0.65f + k * 0.5f); CameraRig.I?.Dip(0.25f + k * 0.6f); CameraRig.Bump(0.28f + k * 0.5f); Fx.Slam(transform.position, 0.8f + 1.2f * k); };
            Mech.OnBurst += d => { CameraRig.I?.DashKick(); CameraRig.I?.Push(-0.7f); CameraRig.Bump(0.34f); }; Mech.OnBoost += () => { Sound.At("boost_start", Mech.Center, 0.75f); CameraRig.I?.Push(-0.35f); CameraRig.Bump(0.16f); foreach (var f in feet) Fx.Ignite(f.position, -Mech.Wish); };
            Mech.OnHurt += (d, z, a) => { Sound.At("hurt", Mech.Center, Mathf.Clamp01(0.35f + a / 120)); CameraRig.Bump(Mathf.Clamp(a / 130, 0.08f, 0.65f)); if (d.Heavy) CameraRig.I?.Dip(0.22f); regenHold = Balance.RegenDelay; };
            Mech.Heat.OnOverheat += () => { Sound.At("vent_open", Mech.Center, 0.8f); CameraRig.Bump(0.2f); };
            Mech.Heat.OnVentStart += () => Sound.At("vent_open", Mech.Center, 1); Mech.Heat.OnVentEnd += () => Sound.At("vent_close", Mech.Center, 0.8f); Mech.Heat.OnRecovered += () => Sound.Ui("ready");
            boostLoop = Sound.Loop("boost_loop", transform, 0, true); ventLoop = Sound.Loop("vent_loop", transform, 0, true); hotLoop = Sound.Loop("overheat", transform, 0, true); repairLoop = Sound.Loop("repair_loop", transform, 0, true); skidLoop = Sound.Loop("skid_loop", transform, 0, true); servoLoop = Sound.Loop("servo_loop", transform, 0, true);
            feet = new[] { Mech.Rig["AnkleL"], Mech.Rig["AnkleR"] };
            ventGlow = new GameObject("VentGlow").AddComponent<Light>(); ventGlow.transform.SetParent(Mech.Rig["Back"], false); ventGlow.transform.localPosition = new Vector3(0, 0.2f, -1.1f); ventGlow.type = LightType.Point; ventGlow.range = 9; ventGlow.color = new Color(1, 0.35f, 0.2f); ventGlow.intensity = 0; Arm(); gameObject.AddComponent<Alarms>();
        }
        void OnDestroy() { if (I == this) I = null; }
        /// <summary>B1의 왼손에 R-21과 같은 규격의 칼을 쥐여 준다</summary>
        void Knife()
        {
            var to = Mech.Rig["WristL"]; var from = GameAssets.Prefab("R21").GetComponent<MechRig>()["WristL"].Find("Blade"); if (!to || !from || to.Find("Blade")) return; var k = Instantiate(from.gameObject, to); k.name = "Blade"; k.transform.localPosition = Mech.Rig.HandL ? Mech.Rig.HandL.localPosition : from.localPosition; k.transform.localRotation = from.localRotation; Mech.Pose.Grip();
        }
        void Reload() { if (Reloading || Rounds >= rifle.Mag) return; reloadAt = Time.time + rifle.Reload; Sound.At("vent_open", Mech.Center, 0.55f, 1.35f); OnReload?.Invoke(); }
        /// <param name="progress">조준이 찬 정도. 모르면 0</param>
        public void Warn(Vector3 from, float progress = 0, bool missile = false)
        {
            if (Time.time > warnUntil && Settings.Alarm == 0) Sound.Ui("lock", 0.8f); warnUntil = Time.time + 0.25f; WarnFrom = from; if (missile) { missileUntil = warnUntil; return; }
            if (Time.frameCount != threatFrame) { threatFrame = Time.frameCount; threat = 0; } threat = Mathf.Max(threat, progress); // 여럿이 겨누면 가장 급한 것
        }
        public void Refill() { EN = Balance.EnMax; Drained = false; Mech.Heat.Reset(); rifleAt = saberAt = podAt = coolAt = reloadAt = 0; Rounds = rifle.Mag; Rearm(); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            var cam = CameraRig.I; var heat = Mech.Heat; bool play = Finisher.On; var s = Control && !Mech.Stopped && !play ? GameInput.Now : default; if (Mech.Down) { bool up = s.Roll; s = new GameInput.State { Move = s.Move, Roll = up }; } // 넘어져 있는 동안은 구르기로만 일어난다
            float yaw = cam ? cam.Yaw : 0; var basis = Quaternion.Euler(0, yaw, 0);
            Mech.Wish = basis * new Vector3(s.Move.x, 0, s.Move.y); if (cam) { Mech.AimPoint = cam.enabled ? cam.AimPoint : Mech.Center + transform.forward * 30; if (!play) Mech.Facing = basis * Vector3.forward; }

            // EN: 부스트, 호버, 점프, 대시가 함께 쓴다
            // 정조준: 부스트를 멈추고 천천히 걸으며 겨눈다. 대시와 방열은 조준을 푼다
            Roll(s, basis); bool sight = s.Aim && CanFire && !Mech.Rolling && !Mech.Down && !Cutting && !Mech.Stopped && !Mech.Broken(Zone.ArmR) && Mech.DashLeft <= 0 && !Mech.Heat.Venting && cam && cam.enabled; Sights = Mathf.MoveTowards(Sights, sight ? 1 : 0, dt / Balance.Gun("SightsTime")); Mech.MoveScale = Mathf.Lerp(1, Balance.Gun("SightsMove"), Sights); Mech.TurnRate = Mathf.Lerp(Balance.Weight.TurnSpeed, Balance.Gun("SightsTurn"), Sights); bloom = Mathf.MoveTowards(bloom, 0, Balance.Gun("Settle") * dt); if (sight && Sights < 0.1f) Sound.Ui("ui_move", 0.5f);
            bool boost = s.Boost && !sight && !Charging && s.Move.sqrMagnitude > 0.05f && !Drained, hover = s.Hover && !Mech.Grounded && !Drained && Mech.Velocity.y < Balance.HoverRise;
            float drain = (boost ? Balance.EnBoost : 0) + (hover ? Balance.EnHover : 0);
            if (s.Dash && !Drained && EN >= Balance.DashCost && Time.time > dashAt)
            {
                var dir = s.Move.sqrMagnitude > 0.05f ? Mech.Wish : -(basis * Vector3.forward);
                if (Mech.Dash(dir, Balance.DashSpeed)) { Spend(Balance.DashCost); dashAt = Time.time + Balance.DashCooldown; OnDash?.Invoke(); }
            }
            if (s.Jump && EN >= Balance.EnJump && !Drained && Mech.Jump(Balance.Jump)) { Spend(Balance.EnJump); Sound.At("boost_start", transform.position, 0.7f); }
            Mech.WantBoost = boost; Mech.WantHover = hover;
            if (drain > 0) Spend(drain * dt); else { idleEn += dt; if (idleEn > Balance.EnDelay) EN = Mathf.Min(Balance.EnMax, EN + Balance.EnRegen * dt); }
            if (Drained && EN >= Balance.EnReuse) Drained = false;

            // 무기
            bool able = CanFire && !Mech.Stopped && !play && !Mech.Down, armed = able; if (armed && !Mech.Rolling && !Cutting) Charge(); Melee(s, CanFire && !Mech.Stopped && !play); if (Mech.Rolling || Cutting) armed = false; // 구르거나 베는 동안은 쏘지 않는다
            holdFire = s.Fire ? holdFire + dt : 0;
            if (Reloading && Time.time >= reloadAt) { reloadAt = 0; Rounds = rifle.Mag; Sound.At("vent_close", Mech.Center, 0.6f, 1.3f); }
            if (B1 && armed && (s.Vent || Rounds == 0)) Reload();
            if (s.Vent && armed && !B1) heat.Vent(!heat.Venting);
            if (s.Fire && armed && heat.Venting && holdFire < dt * 1.5f) heat.Vent(false); // 쏘려고 누르면 방열판을 닫는다
            bool turned = Mech.TurnLeft <= Balance.Weight.FireAngle; if (s.Fire && !turned) lateFire = Time.time + 0.5f; // 몸이 덜 돌았으면 돌 때까지 기다렸다가 쏜다
            if ((s.Fire || Time.time < lateFire) && turned && armed && heat.CanFire && Time.time >= rifleAt && !Mech.Broken(Zone.ArmR)) { if (!B1) { lateFire = 0; FireRifle(); } else if (Rounds > 0 && !Reloading) { lateFire = 0; FireMarksman(); } }
            if (slashAt >= 0 && !slashed && Time.time >= slashAt) { slashed = true; Shots.Slash(Mech, saber.Range, saber.Arc, saber.Damage * (B1 ? 1 : Balance.BeamPower * slashPower)); }
            Lock(cam, armed); if (s.Pod && !B1 && armed && heat.CanFire && Time.time >= podAt) FirePod();
            Missiles(s, cam, able, armed, dt); Countermeasure(s, dt);
            if (s.Coolant && !B1 && armed && Tanks == 0) OnNoTank?.Invoke(); else if (s.Coolant && !B1 && armed && Time.time >= coolAt && heat.Value > 5) { if (Tanks > 0) Tanks--; coolAt = Time.time + coolant.Cooldown; heat.Cool(coolant.Cooling); Sound.At("coolant", Mech.Center, 0.9f); for (int i = 0; i < 14; i++) Fx.Steam(Mech.Center + Vector3.up, UnityEngine.Random.onUnitSphere, 1); }
            if (s.Focus && cam && cam.AimAt && cam.AimAt.Owner.Hostile && !cam.AimAt.Owner.Stopped) OnFocus?.Invoke(cam.AimAt.Owner); else if (s.Focus) OnFocus?.Invoke(null);
            Mech.Pose.Aiming = !Mech.Broken(Zone.ArmR) && !Mech.Stopped && (CanFire || Control);

            // 회복: 자동 회복은 느리고 35%까지만. 나머지는 수리 구역에서 한다
            regenHold -= dt;
            if (regenHold <= 0 && Mech.HP < Mech.MaxHP * Balance.FieldRegenLimit) Mech.Heal(Balance.RegenRate * 0.16f * dt, 0);
            InRepair = RepairZone.I && RepairZone.I.Contains(transform.position) && !Mech.Stopped;
            if (InRepair) Mech.Heal(Balance.RepairRate * dt, Balance.PartRepairRate * dt);

            // 소리와 효과
            Fade(boostLoop, Mech.Boosting || hover || Mech.DashLeft > 0 ? 0.55f : 0, dt); Fade(skidLoop, Mech.Skidding ? Mathf.Clamp01(new Vector2(Mech.Velocity.x, Mech.Velocity.z).magnitude / 24) * 0.6f : 0, dt * 2);
            float turnNow = Mathf.Abs(Mathf.DeltaAngle(lastYaw, transform.eulerAngles.y)) / dt; lastYaw = transform.eulerAngles.y; Fade(servoLoop, Mech.Stopped ? 0 : Mathf.Clamp01((turnNow - 14) / 150) * 0.32f, dt); servoLoop.pitch = Mathf.Lerp(servoLoop.pitch, 0.8f + Mathf.Clamp01(turnNow / 215) * 0.5f, 6 * dt);
            Fade(ventLoop, heat.Venting ? 0.5f : 0, dt); Fade(hotLoop, heat.Overheated && !heat.Venting ? 0.22f : 0, dt); Fade(repairLoop, InRepair && Mech.HP < Mech.MaxHP ? 0.4f : 0, dt);
            float open = heat.Venting ? 1 : heat.Overheated ? 0.45f : 0; ventGlow.intensity = Mathf.MoveTowards(ventGlow.intensity, open * 60 + heat.Ratio * 8, 220 * dt);
            if (open > 0) foreach (var v in new[] { Mech.Rig["VentL"], Mech.Rig["VentR"] }) if (v) Fx.Steam(v.position + v.up * 0.5f, -transform.forward + Vector3.up * 0.8f, open * dt * 60);
            if (Mech.Boosting || hover || Mech.DashLeft > 0) foreach (var f in feet) { Fx.Jet(f.position + Vector3.down * 0.25f, Vector3.down - Mech.Velocity.normalized * 0.6f, dt * 40); if (Mech.Grounded && UnityEngine.Random.value < dt * 9) Fx.Dust(f.position + Vector3.down * 0.3f, 1); }
        }
        // 부스트나 대시로 빠르게 나아가다 적에게 닿으면 들이받는다. 적은 잠깐 멈추고 하던 공격이 끊긴다
        void Charge()
        {
            var go = new Vector3(Mech.Velocity.x, 0, Mech.Velocity.z); if (Time.time < ramAt || !(Mech.Boosting || Mech.DashLeft > 0) || go.magnitude < Mech.BoostSpeed * Balance.Ram("Speed")) return; float reach = Balance.Ram("Reach"), wide = Balance.Ram("Angle");
            foreach (var m in Mech.All.ToArray())
            {
                if (!m.Hostile || m.Stopped || m.Fixed) continue; var to = m.transform.position - transform.position; float up = Mathf.Abs(to.y); to.y = 0; if (to.magnitude > reach || up > 2.8f || Vector3.Angle(go, to) > wide) continue;
                var e = m.GetComponent<EnemyPilot>(); var pasu = m.GetComponent<PasuPilot>(); if (e && (!e.Active || e.Leave != null) || pasu && pasu.Friend || Physics.Linecast(Mech.Center, m.Center, Layers.WorldMask)) continue;
                Ram(m, to.normalized, pasu || e && (e.Own || e.Spec.Raw["Core"] != null)); return;
            }
        }
        /// <param name="gentle">안에 다치면 안 되는 사람이 타고 있다. 멈추게만 한다</param>
        void Ram(Mech m, Vector3 dir, bool gentle)
        {
            ramAt = Time.time + Balance.Ram("Cooldown"); Rams++; Spend(Balance.Ram("Cost")); var at = Vector3.Lerp(Mech.Center, m.Center, 0.5f);
            if (gentle) { m.Shove(dir * Balance.Weight.HitMelee); HitStop.Do(Balance.Weight.StopSaber); } else m.Hurt(Zone.Core, new Damage { Amount = Balance.Ram("Damage"), From = Mech, Point = at, Dir = dir, Heavy = true, Melee = true, Shake = 1 }); if (Finisher.On) { Fx.Ram(at, dir); Sound.At("ram_hit", at, 1); OnRam?.Invoke(m, false); return; } Mech.Pose.Play("Shoulder");
            bool held = m.Stun(Balance.Ram("Stun"), !gentle); if (held) Stuns++; Mech.Rebound(-dir * Balance.Ram("Rebound")); Mech.Pose.Impulse("BodyP", 0.3f); Mech.Pose.Impulse("Land", 0.6f);
            Fx.Ram(at, dir); Sound.At("ram_hit", at, 1); CameraRig.I?.Push(1.3f); CameraRig.I?.Dip(0.25f); CameraRig.Bump(0.5f); OnRam?.Invoke(m, held);
        }
        /// <summary>내가 준 피해가 들어갔다. 맞은 곳에 따라 소리와 표시가 다르다</summary>
        public void Struck(Mech m, Zone zone, Damage d)
        {
            bool down = m.Stopped, head = zone == Zone.Head && !d.Melee; Sound.Ui(down ? "hit_down" : head ? "hit_head" : "hit_tick", down ? 0.9f : head ? 0.8f : 0.6f); Hud.I?.Struck(down, head); if (d.Melee) Hud.I?.Chain(); if (d.Melee || d.Heavy) Sound.At(d.Melee ? "ram_hit" : "beam_hit", d.Point, d.Melee ? 0.55f : 0.5f, d.Melee ? 1.25f : 0.8f); if (!d.Melee) { CameraRig.Bump(d.Heavy ? 0.16f : 0.06f); CameraRig.I?.Push(d.Heavy ? 0.2f : 0.08f); }
        }
        float dashAt, slashPower = 1, lateFire;
        void Spend(float en) { EN = Mathf.Max(0, EN - en); idleEn = 0; if (EN <= 0.01f) Drained = true; }
        static void Fade(AudioSource a, float to, float dt) => a.volume = Mathf.MoveTowards(a.volume, to * Settings.Effects, dt * 3);

        void FireRifle()
        {
            rifleAt = Time.time + rifle.Interval; var m = Mech.Rig.Muzzle; var from = m.position;
            float power = Mech.Heat.Fire(rifle.Heat); var dir = Aim(from); dir = Shots.Scatter(dir, Spread); float still = Recoil(power > 1 ? 1.3f : 1);
            Shots.Beam(Mech, from, dir, rifle, rifle.Damage * Balance.BeamPower * power, Fx.Style.Player, true); Fx.Muzzle(from, dir, Fx.Style.Player);
            Sound.At("beam_fire", from, power > 1 ? 1 : 0.82f, power > 1 ? 0.86f : 1); Mech.Pose.Fire("BeamRifle"); CameraRig.I?.Kick((power > 1 ? 1.4f : 0.9f) * still); CameraRig.I?.Push(power > 1 ? 0.6f : 0.4f); CameraRig.Bump(power > 1 ? 0.32f : 0.22f); if (Mech.Grounded && !Mech.Boosting) Mech.Shove(-new Vector3(dir.x, 0, dir.z) * Balance.Weight.Recoil * (power > 1 ? 1 : 0.65f) * still);
            foreach (var v in new[] { Mech.Rig["VentL"], Mech.Rig["VentR"] }) if (v) for (int i = 0; i < 3; i++) Fx.Steam(v.position + v.up * 0.4f, Vector3.up * 0.6f - transform.forward, 1); // 쏠 때마다 열이 샌다
            OnShot?.Invoke(Mech.Heat.Percent, power);
        }
        /// <summary>조준점이 벌어지고 총구가 들린다. 정조준이면 덜하다. 반동에 곱할 배율을 돌려준다</summary>
        float Recoil(float k)
        {
            float still = Mathf.Lerp(1, 0.55f, Sights); bloom = Mathf.Min(Balance.Gun("BloomMax"), bloom + Balance.Gun("Bloom") * k); CameraRig.I?.Climb(Balance.Gun("Climb") * k * still, UnityEngine.Random.Range(-1f, 1f) * Balance.Gun("Sway") * k * still); return still;
        }
        void FireMarksman()
        {
            rifleAt = Time.time + rifle.Interval; Rounds--; var from = Mech.Rig.Muzzle.position; var dir = Shots.Scatter(Aim(from), Spread); float still = Recoil(0.85f);
            Shots.Beam(Mech, from, dir, rifle, rifle.Damage, Fx.Style.Bullet, false); Fx.Muzzle(from, dir, Fx.Style.Bullet); Sound.At("gun_fire", from, 0.9f, 0.8f); Mech.Pose.Fire("Marksman"); CameraRig.I?.Kick(0.6f * still); CameraRig.I?.Push(0.25f); CameraRig.Bump(0.14f); if (Mech.Grounded && !Mech.Boosting) Mech.Shove(-new Vector3(dir.x, 0, dir.z) * Balance.Weight.Recoil * 0.35f);
            OnShot?.Invoke(0, 1); if (Rounds == 0) { OnEmpty?.Invoke(); Reload(); }
        }
        Vector3 Aim(Vector3 from)
        {
            var d = Mech.AimPoint - from; // 총구가 조준점을 지나칠 만큼 가까우면 몸이 보는 쪽으로 쏜다
            return d.magnitude < 2 || Vector3.Dot(d, transform.forward) < 0.5f ? (CameraRig.I ? CameraRig.I.transform.forward : transform.forward) : d.normalized;
        }
        void StartSlash()
        {
            saberAt = Time.time + saber.Cooldown; slashPower = B1 ? 1 : Mech.Heat.Fire(saber.Heat); slashAt = Time.time + MechPose.SwingWind + 0.07f; slashed = false;
            var to = transform.forward; var a = CameraRig.I ? CameraRig.I.AimAt : null; if (a && Vector3.Distance(a.Owner.transform.position, transform.position) < 22) to = a.Owner.transform.position - transform.position;
            Mech.Lunge(to, saber.LungeSpeed, saber.LungeTime, 0.1f); Mech.Pose.Slash(); Sound.At("saber_swing", Mech.Center, 1); CameraRig.I?.Push(-0.4f); CameraRig.Bump(0.16f); OnShot?.Invoke(Mech.Heat.Percent, slashPower);
        }
        // 조준점에 걸린 적을 먼저, 없으면 조준점 가까이에 보이는 적을 잡는다. 파수는 조종석을 맞히면 안 되므로 바로 겨눈 부위로만 간다
        void Lock(CameraRig cam, bool armed)
        {
            PodTarget = null; PodPart = null; if (B1 || !armed || !cam || !cam.enabled) return; var a = cam.AimAt; var eye = cam.transform;
            if (a && a.Owner.Hostile && !a.Owner.Stopped && Vector3.Distance(a.Owner.Center, Mech.Center) < pod.LockRange && !(a.Owner.GetComponent<PasuPilot>() is PasuPilot pasu && pasu.Friend)) { PodTarget = a.Owner; PodPart = a.GetComponent<Collider>(); return; }
            float best = pod.LockAngle; foreach (var e in EnemyPilot.All)
            {
                if (!e.Active || e.Mech.Stopped || Vector3.Distance(e.Mech.Center, Mech.Center) > pod.LockRange) continue; float off = Vector3.Angle(eye.forward, e.Mech.Center - eye.position);
                if (off < best && !Physics.Linecast(Mech.Center + Vector3.up, e.Mech.Center, Layers.WorldMask)) { best = off; PodTarget = e.Mech; PodPart = e.Own ? Legs(e.Mech) : null; } // 같은 편의 기체는 다리로 보낸다
            }
        }
        static Collider Legs(Mech m) { foreach (var a in m.Rig.Areas) if (a.Zone == Zone.Legs) return a.Box; return null; }
        // 큰 탄 한 발. 잡은 적을 쫓아가고, 잡은 적이 없으면 조준점으로 곧게 난다. 화약이라 열로 세지지 않는다
        void FirePod()
        {
            podAt = Time.time + pod.Cooldown; float power = Mech.Heat.Fire(pod.Heat); var from = Mech.Rig.PodMuzzles.Length > 0 ? Mech.Rig.PodMuzzles[0].position : Mech.Center + Vector3.up; var dir = Aim(from);
            Projectile.Launch(GameAssets.Prefab("Rocket"), Mech, from, dir, pod, pod.Damage, pod.Splash, PodTarget, true).Big(2.3f, PodPart);
            Fx.Muzzle(from, dir, Fx.Style.Enemy); Fx.Light(from, new Color(1, .6f, .3f), 420, 24, 0.16f); for (int i = 0; i < 10; i++) Fx.Steam(from - dir * 1.4f, -dir, 1); // 뒤로 뿜는 연기
            Sound.At("pod_fire", from, 1); Mech.Pose.Pod(false, true); CameraRig.I?.Kick(1.2f); CameraRig.I?.Push(0.8f); CameraRig.Bump(0.45f); if (Mech.Grounded && !Mech.Boosting) Mech.Shove(-new Vector3(dir.x, 0, dir.z) * Balance.Weight.Recoil * 1.4f); OnShot?.Invoke(Mech.Heat.Percent, power);
        }
    }
}
