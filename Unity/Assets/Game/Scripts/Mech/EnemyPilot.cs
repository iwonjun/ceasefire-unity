using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire
{
    /// <summary>볼렌 기체의 조종. 큰 공격은 반드시 먼저 보여 준다(조준선, 바닥 원, 빛).</summary>
    public sealed partial class EnemyPilot : MonoBehaviour
    {
        public static readonly List<EnemyPilot> All = new List<EnemyPilot>();
        public Mech Mech { get; private set; } public EnemySpec Spec { get; private set; }
        public Vector3 Post; /// <summary>지켜야 하는 것(발전기, 버스)부터 노린다</summary>
        public bool Hunts; public bool Active = true; /// <summary>소리가 없고 멀리서는 화면에 표시되지 않는다. 이 거리(m)부터 보인다</summary>
        public float Silent => Spec.Or("Silent"); /// <summary>같은 하르벤 기체. 팔과 다리만 부순다</summary>
        public bool Own => Spec.Or("Own") > 0; public Ward Prey => ward; float drip; /// <summary>싸움을 그만두고 이리로 물러난다</summary>
        public Vector3? Leave; Mech rival; float rivalAt;
        /// <summary>포나 빔의 조준선을 처음 켤 때, 빔 기체가 쏘고 방열판을 열 때</summary>
        public static event Action<EnemyPilot> OnAim, OnOpen;

        enum Act { Move, Shot, Blade, Cannon, Missile, Beam, Burst, Combo, Leap, Tackle, Stomp, Kick }
        Act act; float actStart, shotAt, bladeAt, cannonAt, missileAt, beamAt, strafeAt, slideUntil, dashAt, seeAt; int strafe = 1; int salvo; float salvoAt; bool struck;
        Vector3 track, locked; readonly PathFollower path = new PathFollower(); readonly Telegraph tell = new Telegraph(); DifficultySpec difficulty; Ward ward; Light glow; bool sees, anchored; float lostSight;

        /// <param name="stay">한동안 자리를 지키다가, 상대가 보이지 않으면 내려온다</param>
        public static EnemyPilot Spawn(string id, Vector3 at, Quaternion look, Vector3 post, bool hunts, bool stay = false)
        {
            var go = Instantiate(GameAssets.Prefab(Balance.Enemies[id].Body), at, look); go.name = id; go.SetActive(true);
            var p = go.AddComponent<EnemyPilot>(); p.anchored = stay; p.Begin(Balance.Enemies[id], post, hunts); return p;
        }
        void Begin(EnemySpec spec, Vector3 post, bool hunts)
        {
            Spec = spec; Post = post; Hunts = hunts; difficulty = Settings.Difficulty; Mech = GetComponent<Mech>(); if (!Mech) Mech = gameObject.AddComponent<Mech>();
            Mech.Setup(spec.Name, true, spec.HP * difficulty.EnemyHP * (Mission.I && MissionSpec.Of(Game.Mission).B1 ? Balance.EarlyOf("EnemyHP") : 1), spec.Parts); Mech.Side = (int)spec.Or("Side"); Mech.WalkSpeed = spec.Walk; Mech.BoostSpeed = spec.Boost; Mech.TurnRate = Balance.Weight.EnemyTurnSpeed; Mech.TurnTime = Balance.Weight.EnemyTurnTime;
            if (spec.Kind == "R24") { Mech.VentWeak = spec["VentWeak"]; Mech.Shut = spec["Guard"]; Mech.Heat.Quick = Balance.HeatMax / (Balance.VentHotRate * spec["VentTime"]); beamAt = Time.time + UnityEngine.Random.Range(1.8f, 3.2f); Mech.OnBreak += (z, d) => { if (z == Zone.ArmR && Spec.Or("Stubborn") <= 0) Mech.Stop(d); }; } // 빔 라이플을 잃으면 싸움을 멈춘다
            if (spec.Kind == "R9") DuelBegin(); if (spec.Or("Yield") > 0) Mech.OnBreak += (z, d) => { if (z != Zone.Head) Mech.Stop(d); }; if (spec.Kind == "Sniper") beamAt = Time.time + UnityEngine.Random.Range(1.6f, 3);
            track = transform.position + transform.forward * 20; shotAt = Time.time + 1.2f; cannonAt = Time.time + 2.5f; missileAt = Time.time + 4.5f; bladeAt = Time.time + 1; lostSight = Time.time;
            Mech.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), transform.position, Silent > 0 ? 0.16f : 0.8f, Spec.Kind == "R22" ? 0.82f : 0); CameraRig.Shake(transform.position, 0.16f, 26); Fx.Step(Mech.Rig, 0.8f); }; Mech.Pose.OnLand = k => { Sound.At("land", transform.position, 0.8f); Fx.Slam(transform.position, 0.8f + k); CameraRig.Shake(transform.position, 0.3f, 35); }; Mech.OnBoost += () => { if (Silent <= 0) Sound.At("boost_start", Mech.Center, 0.6f); };
            Mech.OnHurt += (d, z, a) => { if (d.From && d.From.GetComponent<PlayerPilot>()) seeAt = Time.time; }; Mech.OnBreak += (z, d) => { if (act != Act.Move) End(0.7f); }; Mech.OnStop += _ => { tell.Clear(); if (glow) glow.enabled = false; };
            if (spec.Kind == "R9") Mech.StunScale = Balance.Ram("Boss"); Mech.OnStun += Knocked;
            BrawlBegin(); glow = new GameObject("Tell").AddComponent<Light>(); glow.type = LightType.Point; glow.range = Balance.Of("Lamp.TellRange"); glow.intensity = 0; Glare.Give(glow); glow.transform.SetParent(transform, false);
        }
        // 들이받히면 하던 공격이 끊긴다. R-9는 공격하던 중이었으면 겹판이 바로 열린다
        void Knocked() { salvo = 0; End(0.5f); if (Spec.Kind == "R9" && Dueling) { salvo = 0; Expose(); } }
        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); tell.Clear(); if (bar) Destroy(bar); }

        Vector3 slipFrom, jam, barAt; float slipAt, asideUntil, asideTurn; int jams; NavMeshObstacle bar;
        /// <summary>물러나는 길에 기체나 차에 걸려 나아가지 못하면 앞을 막은 기체를 밀어내고, 그 기체를 피해 다른 길로 돌아 나온다. 막히지 않으면 가던 방향 그대로다</summary>
        Vector3 Slip(Vector3 way)
        {
            const float Look = 0.8f; float now = Time.time; var at = transform.position; if (bar && Flat(bar.transform.position - barAt).magnitude > 4) Destroy(bar); // 비켰으면 다시 그 길로 간다
            if (way == Vector3.zero || Mech.Kneeling || now - slipAt > Look * 2) { slipAt = now; slipFrom = at; return way; } // 막 걷기 시작했다
            if (now < asideUntil) { slipAt = now; slipFrom = at; return Quaternion.Euler(0, asideTurn, 0) * way; }
            if (now - slipAt < Look) return way;
            bool held = Flat(at - slipFrom).magnitude < 0.8f; slipAt = now; slipFrom = at; if (!held) return way;
            if (Flat(at - jam).magnitude > 6) jams = 0; jam = at; jams++; // 같은 곳에서 거듭 걸리면 더 크게 돈다
            asideTurn = (jams % 2 == 0 ? -1 : 1) * (jams % 4 == 1 || jams % 4 == 2 ? 80 : 140); asideUntil = now + 0.7f; if (jams > 2) Mech.Jump(Balance.Jump * 0.7f);
            foreach (var m in FindObjectsByType<Mech>(FindObjectsSortMode.None)) { var d = Flat(m.transform.position - at); if (m != Mech && !m.Fixed && d.magnitude < 5 && Vector3.Dot(d, way) > 0) { m.Shove(d.normalized * 7); Bar(m); } }
            return Quaternion.Euler(0, asideTurn, 0) * way;
        }
        // 길을 막고 선 기체를 잠시 벽으로 친다
        void Bar(Mech m)
        {
            if (m.GetComponent<NavMeshObstacle>()) return; if (bar) Destroy(bar); // 이미 벽이면 그대로 둔다
            barAt = m.transform.position; bar = m.gameObject.AddComponent<NavMeshObstacle>(); bar.shape = NavMeshObstacleShape.Capsule; bar.center = Vector3.up * 2; bar.radius = 0.8f; bar.height = 4; bar.carving = true; bar.carveOnlyStationary = false; Destroy(bar, 15);
        }
        Vector3 TargetPoint(out Mech mech)
        {
            var player = PlayerPilot.I ? PlayerPilot.I.Mech : null; mech = player && !player.Stopped ? player : null;
            ward = Ward.Closest(transform.position); float dp = mech ? Vector3.Distance(mech.transform.position, transform.position) : 999, dg = ward ? Vector3.Distance(ward.Touch(transform.position), transform.position) : 999;
            bool provoked = Time.time - seeAt < 5; // 카야가 쏘면 카야를 본다
            if (Mech.Side > 0 && !provoked) // 다른 편의 적이 더 가까우면 그쪽과 싸운다
            {
                if (Time.time > rivalAt || rival && rival.Stopped) { rivalAt = Time.time + 1; rival = null; float near = Mathf.Min(38, dp * 0.8f); foreach (var o in All) if (o != this && !o.Mech.Stopped && o.Leave == null && Mech.Foes(o.Mech, Mech)) { float d = Vector3.Distance(o.transform.position, transform.position); if (d < near) { near = d; rival = o.Mech; } } }
                if (rival) { mech = rival; return rival.Center; }
            }
            if (ward && Spec.Or("Spare") <= 0 && !provoked && (mech == null || (Hunts ? dp > 16 : dg < 34 && dp > 40))) { mech = null; return ward.Aim; }
            return mech ? mech.Center : ward && Spec.Or("Spare") <= 0 ? ward.Aim : transform.position + transform.forward * 10;
        }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || Mech.Stopped) return;
            if (Silent > 0 && Rain.On && (drip -= dt) < 0) { drip = 0.05f; Fx.Splash(Mech.Center + new Vector3(UnityEngine.Random.Range(-1.3f, 1.3f), UnityEngine.Random.Range(0.6f, 2.1f), UnityEngine.Random.Range(-0.9f, 0.9f)), 2); } // 소리 대신 빗물이 튄다
            if (!Active) { Mech.Wish = Vector3.zero; Mech.WantBoost = false; return; }
            if (Mech.Held || Mech.Down) { if (act != Act.Move) End(0.6f); Mech.Wish = Vector3.zero; Mech.WantBoost = false; Mech.Pose.Aiming = false; glow.intensity = 0; return; }
            if (Mech.Stunned) { Mech.Wish = Vector3.zero; Mech.WantBoost = false; Mech.Pose.Aiming = false; track = Mech.Center + transform.forward * 20; Mech.AimPoint = Mech.Center + transform.forward * 6 + Vector3.down * 4; if (glow.intensity > 0) glow.intensity = 0; return; }
            if (Leave is Vector3 home) { if (act != Act.Move) End(0); Mech.Pose.Aiming = false; Mech.WantBoost = false; Mech.Wish = Flat(home - transform.position).magnitude > 3 ? Slip(path.Direction(transform.position, home, out _)) : Vector3.zero; if (Mech.Wish.sqrMagnitude > 0.01f) { Mech.Facing = Mech.Wish; Mech.AimPoint = Mech.Center + Mech.Wish * 30; } return; }
            var aim = TargetPoint(out var target); var to = (target || !ward ? aim : ward.Touch(Mech.Center)) - Mech.Center; float distance = new Vector2(to.x, to.z).magnitude;
            sees = !Physics.Linecast(Mech.Center + Vector3.up * 0.8f, aim, out var block, Layers.WorldMask); if (!sees) { var w = block.collider.GetComponentInParent<Ward>(); sees = w && (!target || w is Generator); } if (sees) lostSight = Time.time; // 사람이 탄 버스 너머로는 쏘지 않는다
            // 조준점은 표적의 조금 앞을 쫓되 정해진 빠르기로만 따라간다. 방향을 바꾸거나 대시하면 빗나간다
            var lead = target ? aim + Flat(target.Velocity) * Balance.AimLead : aim; bool freeze = act == Act.Cannon && Progress > 0.62f || act == Act.Beam && Progress > 0.72f;
            if (target && Spec.Kind != "R9" && PlayerPilot.I && target == PlayerPilot.I.Mech && PlayerPilot.I.Masked) lead += new Vector3(Mathf.PerlinNoise(Time.time * 1.6f, actStart) - 0.5f, 0.15f, Mathf.PerlinNoise(actStart, Time.time * 1.6f) - 0.5f) * 15; // 채프가 퍼져 있으면 겨눔이 흩어진다
            if (!freeze) track = Vector3.MoveTowards(track, lead, (Vector3.Distance(track, lead) * 2.4f + Balance.AimTrack * 0.8f) * dt);
            Mech.AimPoint = track; Mech.Facing = track - transform.position; if (Spec.Kind == "R9") { DuelStep(target, aim, distance); return; }
            Mech.Pose.Aiming = !Mech.Broken(Zone.ArmR) && (Spec.Kind == "R21" && distance < 60 || Spec.Kind == "R24" || Spec.Kind == "Gun" || Spec.Kind == "Sniper");
            if (Mech.Heat.Venting) { Glow(transform.position + Vector3.up * 3.6f - transform.forward * 1.2f, 1.3f); foreach (var v in new[] { Mech.Rig["VentL"], Mech.Rig["VentR"] }) if (v) Fx.Steam(v.position + v.up * 0.5f, -transform.forward + Vector3.up * 0.9f, dt * 70); } else if (act == Act.Move && glow.intensity > 0) glow.intensity = 0;

            Move(target, aim, distance);
            switch (act) { case Act.Move: Choose(target, distance); break; case Act.Shot: Shotgun(target); break; case Act.Blade: Blade(distance); break; case Act.Cannon: Cannon(); break; case Act.Missile: Missile(target); break; case Act.Beam: Beam(); break; case Act.Burst: Burst(); break; case Act.Combo: Combo(target); break; case Act.Leap: Leap(target); break; case Act.Tackle: Tackle(target); break; case Act.Stomp: Stomp(target); break; case Act.Kick: Kick(target); break; }
        }
        /// <summary>칼을 들어 올려 곧 벤다</summary>
        public bool Slashing => act == Act.Blade && !struck || act == Act.Combo && (steps == 0 || !struck) || (act == Act.Leap || act == Act.Tackle || act == Act.Stomp || act == Act.Kick) && !landed || duel == Duel.Dash && !cut;
        float Progress => Mathf.Clamp01((Time.time - actStart) / Tell());
        float Tell() => act == Act.Shot ? Spec["ShotTell"] : act == Act.Blade ? Spec["BladeTell"] : act == Act.Cannon ? Spec["CannonTell"] : act == Act.Beam ? Spec["BeamTell"] : act == Act.Burst ? Spec["BurstTell"] : act == Act.Missile ? Spec["MissileTell"] : 0.6f;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Do(Act a) { act = a; actStart = lastAttack = Time.time; struck = false; }
        // 한꺼번에 몰아치지 않고 번갈아 공격한다. 동시에 공격하는 수는 난이도가 정한다
        static float lastAttack; bool Crowded() { if (Time.time < lastAttack) lastAttack = 0; if (Finisher.On || Time.time - lastAttack < 0.3f) return true; int busy = 0; foreach (var o in All) if (o != this && !o.Mech.Stopped && o.act != Act.Move) busy++; return busy >= difficulty.Attackers; }
        void End(float rest)
        {
            tell.HideLine(); tell.HideRing(); glow.intensity = 0; if (Close(act) && !Mech.Stunned && !Mech.Down && !Mech.Held && (Mech.Pose.Playing == "Leap" || Mech.Pose.Playing == "Tackle")) Mech.Pose.Cut(0.2f); act = Act.Move; float until = Time.time + rest * difficulty.EnemyRest;
            shotAt = Mathf.Max(shotAt, until); bladeAt = Mathf.Max(bladeAt, until); cannonAt = Mathf.Max(cannonAt, until); missileAt = Mathf.Max(missileAt, until); beamAt = Mathf.Max(beamAt, until);
        }

        void Move(Mech target, Vector3 aim, float distance)
        {
            if (Mech.Kneeling) { Mech.Wish = Vector3.zero; Mech.WantBoost = false; return; }
            Vector3 wish; bool boost = false; var side = Vector3.Cross(Vector3.up, Flat(aim - transform.position)).normalized;
            if (Time.time > strafeAt) { float r = UnityEngine.Random.value; strafe = r < 0.3f ? 0 : r < 0.65f ? -1 : 1; strafeAt = Time.time + (strafe == 0 ? UnityEngine.Random.Range(0.9f, 1.7f) : UnityEngine.Random.Range(2.2f, 4f)); if (strafe != 0 && UnityEngine.Random.value < 0.4f) slideUntil = Time.time + UnityEngine.Random.Range(0.7f, 1.1f); } // 서서 겨누다가 크게 한 번 옮긴다
            if (Spec.Kind == "R21" || Spec.Kind == "Gun")
            {
                bool noGun = Mech.Broken(Zone.ArmR) && Spec.Kind != "Gun"; float keep = noGun ? 4 : target ? Spec.Keep : 13;
                if (distance > keep + 5 || !sees) { wish = path.Direction(transform.position, aim, out _); boost = distance > keep + 14 || noGun; }
                else if (distance < keep - 5 && !noGun) wish = (-Flat(aim - transform.position).normalized + side * strafe).normalized;
                else { wish = side * strafe * 0.85f; boost = Time.time < slideUntil; }
                if (act == Act.Blade) wish = Vector3.zero; else if (act == Act.Shot || act == Act.Burst) wish *= 0.45f;
            }
            else if (Spec.Kind == "R24" || Spec.Kind == "Sniper")
            {
                // 멀리서 한 발씩 쏘고 옮긴다. 가까이 붙으면 물러난다
                if (anchored && Time.time - lostSight > 6) anchored = false; float off = Flat(Post - transform.position).magnitude;
                if (anchored) wish = off > 7 ? Flat(Post - transform.position).normalized : side * strafe * 0.4f;
                else if (distance > Spec.Keep || !sees) { wish = path.Direction(transform.position, aim, out _); boost = distance > Spec.Keep + 16 || Time.time - lostSight > 5; }
                else if (distance < Spec.Keep * 0.6f) { wish = (-Flat(aim - transform.position).normalized + side * strafe * 0.8f).normalized; boost = distance < 17; }
                else { wish = side * strafe * 0.8f; boost = Time.time < slideUntil; }
                if (act == Act.Beam) wish *= 0.12f;
            }
            else
            {
                float off = Flat(Post - transform.position).magnitude; bool crowd = target && distance < 17;
                if (off > 9) { wish = path.Direction(transform.position, Post, out _); boost = off > 26; }
                else if (!sees && Time.time - seeAt > 3) wish = path.Direction(transform.position, aim, out _) * 0.8f;
                else if (crowd) { wish = (-Flat(aim - transform.position).normalized + side * strafe * 0.6f).normalized; boost = true; }
                else wish = side * strafe * 0.35f;
                if (act == Act.Cannon) wish *= 0.12f;
            }
            if (Close(act) || Time.time < flinchUntil) { Mech.Wish = Vector3.zero; Mech.WantBoost = false; return; }
            if (path.Stuck > 0.8f && !anchored) { wish = Quaternion.Euler(0, 70 * strafe, 0) * wish; if (path.Stuck > 1.6f) Mech.Jump(Balance.Jump * 0.7f); }
            // 서로 겹치지 않게 벌린다
            foreach (var o in All) { if (o == this) continue; var d = Flat(transform.position - o.transform.position); if (d.sqrMagnitude < 16 && d.sqrMagnitude > 0.01f) wish += d.normalized * 0.7f; }
            wish = Vector3.ClampMagnitude(wish, 1); // 벽 쪽으로 걷지 않게 앞을 살핀다
            if (wish.sqrMagnitude > 0.01f && act == Act.Move && Physics.Raycast(Mech.Center, wish, boost ? 9 : 4.5f, Layers.WorldMask)) { strafe = -strafe; strafeAt = Time.time + 1.8f; slideUntil = 0; }
            Mech.Wish = wish; Mech.WantBoost = boost;
            // 돌격기와 빔 기체는 맞은 직후 가끔 옆으로 대시한다. 방열판이 열려 있을 때는 하지 않는다
            Slip9(side, distance); if (Spec.Kind != "R22" && !anchored && !Mech.Heat.Venting && act == Act.Move && !Mech.Rolling && Time.time > dashAt && Time.time - Mech.LastHurt < 0.25f) { dashAt = Time.time + 4.5f; if (UnityEngine.Random.value < 0.4f) Mech.Dash(side * (strafe == 0 ? 1 : strafe), Balance.DashSpeed * 0.75f); }
        }
        void Choose(Mech target, float distance)
        {
            if (!sees || Crowded()) return; float now = Time.time, facing = Vector3.Angle(transform.forward, Flat(track - transform.position)); if (Mech.Rolling || facing > 32) return; if (Brawl(target, distance) || facing > 20) return;
            if (Spec.Kind == "Gun") { if (distance < 48 && now > shotAt) Do(Act.Burst); }
            else if (Spec.Kind == "R21")
            {
                if (!target && !Mech.Broken(Zone.ArmL) && !Mech.Kneeling && distance < 9.5f && now > bladeAt) Do(Act.Blade); // 발전기나 버스는 한 번씩 벤다
                else if (!Mech.Broken(Zone.ArmR) && distance < 33 && now > shotAt) Do(Act.Shot);
            }
            else if (Spec.Kind == "R24" || Spec.Kind == "Sniper")
            {
                if (now < beamAt || Mech.Heat.Venting || Mech.Broken(Zone.ArmR)) return; foreach (var o in All) if (o != this && !o.Mech.Stopped && o.act == Act.Beam) return; // 둘이면 번갈아 쏜다
                Do(Act.Beam); OnAim?.Invoke(this);
            }
            else if (!Mech.Broken(Zone.ArmR) && now > cannonAt) { Do(Act.Cannon); OnAim?.Invoke(this); }
            else if (!Mech.Broken(Zone.ArmL) && now > missileAt && target) Do(Act.Missile);
        }
        /// <summary>공격 예고. 쏘거나 벨 자리 하나만 달아오른다. 기체 전체를 물들이지 않는다</summary>
        void Glow(Vector3 at, float k) { glow.transform.position = at; glow.color = Settings.BlueEnemies ? new Color(0.55f, 0.82f, 1) : new Color(1, 0.7f, 0.4f); glow.intensity = Balance.Of("Lamp.Tell") * k; }

        void Shotgun(Mech target)
        {
            var m = Mech.Rig.Muzzle; Glow(m.position, Progress); if (Progress < 1) return;
            var w = Balance.Weapons["Shotgun"]; float hurt = w.Damage * Spec["ShotDamage"]; var dir = (track - m.position).normalized;
            for (int i = 0; i < w.Count; i++) Shots.Beam(Mech, m.position, Shots.Scatter(dir, w.Spread * 1.15f * (Mech.Broken(Zone.Head) ? 2.2f : 1)), w, hurt, Fx.Style.Bullet, false, 0.8f);
            Fx.Muzzle(m.position, dir, Fx.Style.Bullet); Sound.At("gun_fire", m.position, 0.95f); Mech.Pose.Fire("Shotgun"); End(0.25f); shotAt = Time.time + Spec["ShotRest"] * difficulty.EnemyRest;
        }
        void Blade(float distance)
        {
            float t = Time.time - actStart, tellTime = Spec["BladeTell"]; Glow(Mech.Rig.HandL.position, Mathf.Min(1, t / tellTime));
            if (t < tellTime) return;
            var w = Balance.Weapons["Blade"];
            if (!struck) { struck = true; Mech.Lunge(track - transform.position, w.LungeSpeed * 1.15f, w.LungeTime, 0.08f); Mech.Pose.Slash(); Sound.At("saber_swing", Mech.Center, 0.85f, 0.8f); salvo = 0; }
            if (t > tellTime + MechPose.SwingWind + 0.07f && salvo == 0) { salvo = 1; Shots.Slash(Mech, w.Range, w.Arc, Spec["BladeDamage"]); }
            if (t > tellTime + 0.85f) { End(0.5f); bladeAt = Time.time + Spec["BladeRest"] * difficulty.EnemyRest; }
        }
        void Cannon()
        {
            var from = Mech.Rig.PodMuzzles[1].position; float p = Progress; var dir = (track - from).normalized; if (p < 0.62f) locked = dir; else dir = locked;
            var end = Physics.Raycast(from, dir, out var hit, 200, Layers.WorldMask) ? hit.point : from + dir * 200; tell.Aim(from, end, p); Glow(from, p);
            var player = PlayerPilot.I; if (player && Vector3.Angle(player.Mech.Center - from, dir) < 4) player.Warn(from, p);
            if (p < 1) return;
            var w = Balance.Weapons["Cannon"]; dir = Shots.Scatter(dir, Mech.Broken(Zone.Head) ? 3.5f : 0.15f); Projectile.Launch(GameAssets.Prefab("Shell"), Mech, from, dir, w, Spec["CannonDamage"], w.Splash, null, true);
            Fx.Muzzle(from, dir, Fx.Style.Enemy); Fx.Light(from, new Color(1, .6f, .3f), 500, 26, 0.15f); Sound.At("cannon_fire", from, 1); Mech.Pose.Pod(true, true); CameraRig.Shake(from, 0.35f, 50); End(1.1f); cannonAt = Time.time + Spec["CannonRest"] * difficulty.EnemyRest;
        }
        // 붉은 선이 멈춘 자리로 굵은 빔이 나간다. 쏘고 나면 방열판이 열려 한동안 무르다
        void Beam()
        {
            var from = Mech.Rig.Muzzle.position; float p = Progress; var dir = (track - from).normalized; if (p < 0.72f) locked = dir; else dir = locked;
            var end = Physics.Raycast(from, dir, out var hit, 200, Layers.WorldMask) ? hit.point : from + dir * 200; tell.Aim(from, end, p); Glow(from, p);
            var player = PlayerPilot.I; if (player && Vector3.Angle(player.Mech.Center - from, dir) < 4 && Vector3.Distance(from, player.Mech.Center) < Vector3.Distance(from, end) + 3) player.Warn(from, p);
            if (p < 1) return;
            dir = Shots.Scatter(dir, Mech.Broken(Zone.Head) ? 3 : 0.1f); if (Spec.Kind == "Sniper") { Snipe(from, dir); return; } Shots.Beam(Mech, from, dir, Balance.Weapons["BeamRifle"], Spec["BeamDamage"], Fx.Style.Volen, true); Fx.Muzzle(from, dir, Fx.Style.Enemy); Fx.Light(from, new Color(1, .55f, .2f), 620, 30, 0.2f);
            Sound.At("beam_fire", from, 1, 0.66f); Mech.Pose.Fire("BeamRifle"); CameraRig.Shake(from, 0.4f, 70); Mech.Heat.Fire(Balance.HeatMax); Mech.Heat.Vent(true); Sound.At("vent_open", Mech.Center, 0.9f, 0.85f); End(0.4f); beamAt = Time.time + Mathf.Max(Spec["VentTime"] + 0.6f, Spec["BeamRest"] * difficulty.EnemyRest); OnOpen?.Invoke(this);
        }
        // 확인반의 저격. 방열판이 없으니 쏘고 나면 자리를 옮긴다
        void Snipe(Vector3 from, Vector3 dir)
        {
            Shots.Beam(Mech, from, dir, Balance.Weapons["Marksman"], Spec["BeamDamage"], Fx.Style.Bullet, true); Fx.Muzzle(from, dir, Fx.Style.Bullet); Sound.At("gun_fire", from, 0.75f, 0.52f); Mech.Pose.Fire("Marksman"); End(0.4f); beamAt = Time.time + Spec["BeamRest"] * difficulty.EnemyRest; strafe = UnityEngine.Random.value < 0.5f ? -1 : 1; strafeAt = Time.time + 2.4f; slideUntil = Time.time + 1.2f;
        }
        // 기관총을 짧게 끊어 쏜다. 총구가 먼저 빛난다
        void Burst()
        {
            var m = Mech.Rig.Muzzle; Glow(m.position, Progress); if (Progress < 1) { salvo = 0; salvoAt = 0; return; } if (Time.time < salvoAt) return; salvoAt = Time.time + Spec["BurstGap"];
            var dir = Shots.Scatter((track - m.position).normalized, Mech.Broken(Zone.Head) ? 4 : 1.7f); Shots.Beam(Mech, m.position, dir, Balance.Weapons["Marksman"], Spec["BurstDamage"], Fx.Style.Bullet, false, 0.8f); Fx.Muzzle(m.position, dir, Fx.Style.Bullet); Sound.At("gun_fire", m.position, 0.6f, 1.15f); Mech.Pose.Fire("Marksman");
            if (++salvo >= Spec["BurstCount"]) { End(0.3f); shotAt = Time.time + Spec["BurstRest"] * difficulty.EnemyRest; }
        }
        void Missile(Mech target)
        {
            var from = Mech.Rig.PodMuzzles[0].position; Glow(from, Progress); var player = PlayerPilot.I;
            if (target && player && target == player.Mech && player.Masked && Progress < 1) { End(0.5f); missileAt = Time.time + Spec["MissileRest"] * 0.6f * difficulty.EnemyRest; return; } // 채프에 조준이 풀렸다
            if (target) { tell.Ring(new Vector3(target.transform.position.x, Ground(target.transform.position), target.transform.position.z), 3.4f, Progress); if (player) player.Warn(from, Progress, true); }
            if (Progress < 1) { salvo = 0; salvoAt = 0; return; }
            if (Time.time < salvoAt) return;
            var w = Balance.Weapons["Missile"]; float side = (salvo - 1.5f) * 16; var dir = Quaternion.Euler(-34, side, 0) * Vector3.forward; dir = transform.rotation * dir;
            Projectile.Launch(GameAssets.Prefab("Rocket"), Mech, from, dir, w, Spec["MissileDamage"] * 1.5f, Spec["MissileDamage"], target, false); Sound.At("missile_fire", from, 0.7f); Mech.Pose.Pod(false, false); salvoAt = Time.time + 0.13f;
            if (++salvo >= w.Count) { End(0.9f); missileAt = Time.time + Spec["MissileRest"] * difficulty.EnemyRest; }
        }
        static float Ground(Vector3 p) => Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 30, Layers.WorldMask) ? h.point.y : 0;
    }

    /// <summary>세아의 B1. 고가 발판이나 버스 뒤에서 저격으로 돕고, 집중 공격 지시를 받는다.</summary>
    public sealed class AllyPilot : MonoBehaviour
    {
        public static AllyPilot I { get; private set; }
        public Mech Mech { get; private set; } public Mech FocusOn { get; private set; }
        public float FocusReady => Mathf.Clamp01(1 - (focusCool - Time.time) / Balance.AllyFocusCooldown); public bool Active;
        /// <summary>따라다닐 자리. 없으면 한곳에 서 있는다</summary>
        public Func<Vector3> Follow; readonly PathFollower path = new PathFollower(); bool walking;
        public event Action<Mech> OnOrder; float shotAt, focusUntil, focusCool; Vector3 aim; Mech target; float lookAt;

        void Awake() { I = this; Mech = GetComponent<Mech>(); if (!Mech) Mech = gameObject.AddComponent<Mech>(); Mech.Setup("2번기", false, 900, new Dictionary<string, float>()); Mech.TurnRate = 150; Mech.WalkSpeed = Balance.Walk * 0.8f; aim = transform.position + transform.forward * 50; Mech.Pose.Aiming = true; }
        void OnDestroy() { if (I == this) I = null; }
        public bool Order(Mech m)
        {
            if (!m || Time.time < focusCool) return false;
            FocusOn = m; focusUntil = Time.time + Balance.AllyFocusTime; focusCool = Time.time + Balance.AllyFocusCooldown; shotAt = Mathf.Min(shotAt, Time.time + 0.6f); OnOrder?.Invoke(m); return true;
        }
        bool Sees(Mech m) => !Physics.Linecast(Mech.Rig.Muzzle.position, m.Center, Layers.WorldMask) || !Physics.Linecast(Mech.Center + Vector3.up * 1.2f, m.Center, Layers.WorldMask);
        void Update()
        {
            if (Time.timeScale <= 0) return;
            if (FocusOn && (FocusOn.Stopped || Time.time > focusUntil)) FocusOn = null;
            if (Time.time > lookAt)
            {
                lookAt = Time.time + 0.4f; target = null; float best = Balance.AllyRange;
                if (FocusOn && Sees(FocusOn)) target = FocusOn;
                else foreach (var e in EnemyPilot.All) { if (e.Mech.Stopped) continue; float d = Vector3.Distance(e.transform.position, transform.position); if (d < best && Sees(e.Mech)) { best = d; target = e.Mech; } }
            }
            var ahead = new Vector3(-0.35f, 0, 1).normalized; Mech.Wish = Vector3.zero;
            if (Follow != null)
            {
                var to = Follow(); float gap = Vector3.Distance(new Vector3(to.x, 0, to.z), new Vector3(transform.position.x, 0, transform.position.z)); walking = gap > (walking ? 1.2f : 3.5f); if (walking) Mech.Wish = path.Direction(transform.position, to, out _) * Mathf.Clamp01(gap / 4); ahead = walking && Mech.Wish.sqrMagnitude > 0.01f ? Mech.Wish.normalized : transform.forward;
            }
            var want = target ? target.Center : transform.position + ahead * 50 + Vector3.up * (Follow != null ? 2 : -3);
            aim = Vector3.MoveTowards(aim, want, 60 * Time.deltaTime); Mech.AimPoint = aim; Mech.Facing = aim - transform.position;
            if (!Active || !target || Time.time < shotAt || Vector3.Distance(aim, want) > 1.2f) return;
            bool focus = target == FocusOn; shotAt = Time.time + (focus ? Balance.AllyFocusInterval : Balance.AllyInterval) * UnityEngine.Random.Range(0.9f, 1.15f);
            var from = Mech.Rig.Muzzle.position; var area = Pick(target, focus); var at = area.Box.bounds.center; var dir = (at - from).normalized; bool hits = UnityEngine.Random.value < (focus ? 0.92f : 0.75f);
            var end = hits ? at : at + UnityEngine.Random.onUnitSphere * 2.4f; Fx.Beam(from, end, Fx.Style.Ally); Fx.Muzzle(from, dir, Fx.Style.Bullet); Sound.At("gun_fire", from, 0.8f, 0.62f); Mech.Pose.Fire("Marksman"); Fx.Impact(end, -dir, Fx.Style.Ally);
            if (hits) target.Hurt(area.Zone, new Damage { Amount = Balance.AllyDamage, From = Mech, Point = end, Dir = dir, PartScale = focus ? 1.5f : 1 });
        }
        static MechRig.Area Pick(Mech m, bool legsFirst)
        {
            var list = new List<MechRig.Area>(); foreach (var a in m.Rig.Areas) if (!m.Broken(a.Zone) && (legsFirst ? a.Zone == (m.Kneeling ? Zone.ArmR : Zone.Legs) : a.Zone != Zone.Head)) list.Add(a);
            return list.Count > 0 ? list[UnityEngine.Random.Range(0, list.Count)] : m.Rig.Areas[0];
        }
    }
}
