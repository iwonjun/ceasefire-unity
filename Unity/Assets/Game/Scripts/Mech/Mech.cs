using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    public struct Damage
    {
        public float Amount; public Mech From; public Vector3 Point, Dir; public bool Heavy, Melee;
        public float PartScale; // 부위 내구에 들어가는 배율. 0이면 1로 본다
        public float Shake, Freeze; public bool Knock; // 균형을 무너뜨리는 정도(0이면 종류에 따라), 맞은 순간 멈추는 시간, 넘어뜨리는지
        public int Blow; public string By; // 카야의 몇 번째 공격인지(0이면 세지 않는다)와 무엇이 닿았는지: 칼, 어깨, 발, 내리꽂기, 충격(곁에 있다 밀린 것)
    }

    /// <summary>기체 한 대의 몸: 내구, 부위, 이동. 누가 모는지는 모른다(조작은 PlayerPilot, EnemyPilot이 넣는다).</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Mech : MonoBehaviour
    {
        public static readonly List<Mech> All = new List<Mech>();
        public string Label; public bool Hostile; /// <summary>적끼리도 편이 다르면 싸운다. 0은 어느 편도 아니다</summary>
        [NonSerialized] public int Side; public static bool Foes(Mech a, Mech b) => a.Hostile != b.Hostile || a.Side > 0 && b.Side > 0 && a.Side != b.Side;
        public MechRig Rig { get; private set; }
        public MechPose Pose { get; private set; }
        public CharacterController Body { get; private set; }
        public readonly HeatGauge Heat = new HeatGauge();

        public float MaxHP { get; private set; }
        public float HP { get; private set; }
        public float Armor = 1, TakenScale = 1; [NonSerialized] public float VentWeak, Shut = 1; // 방열판이 열렸을 때와 닫혔을 때 받는 피해 배율. VentWeak가 0이면 공용 값
        /// <summary>싸우지 않을 때 무릎을 꿇고 쉰다</summary>
        [NonSerialized] public bool Bow; /// <summary>아직 부서지지 않는 부위. 없으면 -1</summary>
        [NonSerialized] public Zone Tough = (Zone)(-1);
        public bool Stopped { get; private set; }
        public float LastHurt { get; private set; } = -99;
        readonly Dictionary<Zone, float> partHP = new Dictionary<Zone, float>(), partMax = new Dictionary<Zone, float>();
        readonly HashSet<Zone> broken = new HashSet<Zone>();

        public event Action<Damage, Zone, float> OnHurt;
        public event Action<Zone, Damage> OnBreak;
        public event Action<Damage> OnStop;

        /// <summary>들이받혀 잠깐 움직이지 못한다. 그동안 더 아프게 맞는다</summary>
        public bool Stunned => !Stopped && Time.time < stunUntil; public event Action OnStun; [NonSerialized] public bool Steady; [NonSerialized] public float StunScale = 1; float stunUntil, stunSafe, groggyUntil; bool stunWeak; /// <summary>균형이 무너져 무릎을 꿇고 있다</summary>
        public bool Groggy => Stunned && Time.time < groggyUntil;
        /// <summary>방금 풀렸거나 버티는 기체면 false</summary>
        /// <param name="weak">멈춘 동안 더 아프게 맞는가. 조종사를 살려야 하는 기체는 아니다</param>
        public bool Stun(float time, bool weak = true, bool force = false)
        {
            if (Stopped || Fixed || Steady || Held || Time.time < stunSafe && !force) return false; Poise = 0; hopping = false; rollUntil = 0; stunWeak = weak; stunUntil = Time.time + time * StunScale; stunSafe = stunUntil + Balance.Ram("Again"); Wish = Vector3.zero; WantBoost = WantHover = false; DashLeft = 0; lungeUntil = 0; jumpAt = -1; spool = 0;
            Pose.Impulse("BodyP", 0.5f); Pose.Impulse("BodyR", UnityEngine.Random.value < 0.5f ? -0.3f : 0.3f); Pose.Impulse("Land", 1.2f); Sound.At("stun", Center, 1); OnStun?.Invoke(); return true;
        }
        /// <summary>부딪혀 튕겨 나온다. 대시와 부스트가 끊긴다</summary>
        public void Rebound(Vector3 v) { DashLeft = 0; lungeUntil = 0; spool = 0.2f; BoostBlockedUntil = Time.time + 0.35f; Velocity = new Vector3(v.x, Velocity.y, v.z); }

        // ---- 큰 동작: 균형, 구르기, 넘어짐, 뛰어들기, 처형
        /// <summary>쌓인 충격. 다 차면 무릎을 꿇는다. PoiseMax가 0이면 무너지지 않는다</summary>
        public float Poise { get; private set; } [NonSerialized] public float PoiseMax; /// <summary>안에 다치면 안 되는 사람이 타고 있다</summary>
        [NonSerialized] public bool Gentle; public event Action OnStagger; float poiseAt; /// <summary>처형 장면이 몸을 붙들고 있다</summary>
        [NonSerialized] public bool Held; float thudAt = -1, rollUntil, rollFrom, rollSpeed, downUntil; Vector3 rollDir, hop; bool hopping;
        /// <summary>이때까지 맞지 않는다</summary>
        [NonSerialized] public float SafeUntil; public bool Safe => Time.time < SafeUntil || Held; public bool Rolling => Time.time < rollUntil; public bool Down => !Stopped && Time.time < downUntil; public bool Hopping => hopping;
        /// <summary>구르는 동안 공격이 스쳐 지나갔다</summary>
        public event Action<Damage> OnEvade; public void Evaded(Damage d) { if (!Stopped && !Held) OnEvade?.Invoke(d); }
        /// <param name="safe">맞지 않는 시간. 적은 0이다</param>
        public bool Roll(Vector3 dir, float speed, float time, float safe)
        {
            dir.y = 0; if (Stopped || Stunned && !Down || Kneeling || Held || Rolling || dir.sqrMagnitude < 0.01f || !Grounded) return false; if (Down) { downUntil = 0; stunUntil = 0; }
            rollDir = dir.normalized; rollFrom = Time.time; rollUntil = Time.time + time; rollSpeed = speed; SafeUntil = Mathf.Max(SafeUntil, Time.time + safe); DashLeft = 0; lungeUntil = 0; jumpAt = -1; hopping = false; restUntil = 0;
            thudAt = Time.time + time * 0.44f; Pose.Play("Roll", 0.7f / time, transform.InverseTransformDirection(rollDir)); Sound.At("dash", Center, 0.8f, 0.86f); Fx.Slam(transform.position, 0.7f); return true;
        }
        /// <summary>뒤로 날아가 넘어진다. 무거운 기체와 처형 중인 기체는 버틴다</summary>
        public bool Knock(Vector3 dir, float power = 9, bool force = false)
        {
            dir.y = 0; if (Stopped || Fixed || Steady || Kneeling || Held || Down || Safe) return false; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : -transform.forward;
            DashLeft = 0; lungeUntil = rollUntil = 0; jumpAt = -1; Poise = 0; WantBoost = WantHover = false; Wish = Vector3.zero; hop = dir * power; hopping = true; vertical = 6.5f; Grounded = false; downUntil = Time.time + Balance.Of("Poise.Down"); transform.rotation = Quaternion.LookRotation(-dir); Facing = -dir; legs = transform.eulerAngles.y; Pose.Play("Fall"); OnStun?.Invoke(); return true;
        }
        /// <summary>정한 빠르기로 뛰어올라 땅에 닿을 때까지 그대로 난다</summary>
        public void Hop(Vector3 flat, float up) { hop = new Vector3(flat.x, 0, flat.z); hopping = true; vertical = up; Grounded = false; jumpAt = -1; DashLeft = 0; lungeUntil = 0; }
        /// <summary>공중에서 아래로 내리꽂는다</summary>
        public void Plunge(Vector3 flat, float down) { hop = new Vector3(flat.x, 0, flat.z); hopping = true; vertical = -down; }
        void Unsettle(Damage d)
        {
            if (PoiseMax <= 0 || Stunned || Stopped || Held || Down) return; Poise += d.Shake > 0 ? d.Shake : Balance.Of(d.Melee ? "Poise.Melee" : d.Heavy ? "Poise.Heavy" : "Poise.Light"); poiseAt = Time.time; if (Poise < PoiseMax) return;
            if (Stun(Balance.Of("Poise.Groggy"), !Gentle, true)) { groggyUntil = stunUntil; Sound.At("part_break", Center, 0.7f, 0.8f); Fx.Ram(Center, Vector3.up); OnStagger?.Invoke(); }
        }
        // 맞은 쪽으로 몸이 꺾인다. 센 공격일수록 크게, 공격하던 중이면 칼에 맞았을 때만
        void React(Damage d)
        {
            if (Fixed || Held || Down || Stunned || Rolling || Kneeling || !Pose || d.Dir.sqrMagnitude < 0.01f || Pose.Busy && !(d.Melee && Hostile)) return; var v = transform.InverseTransformDirection(d.Dir); bool big = PoiseMax >= Balance.Of("Poise.R22");
            string name = v.y < -0.55f ? "HitDown" : Mathf.Abs(v.x) > Mathf.Abs(v.z) * 0.8f ? v.x > 0 ? "HitLeft" : "HitRight" : v.z < 0 ? d.Melee && UnityEngine.Random.value < 0.6f ? UnityEngine.Random.value < 0.5f ? "HitLeft" : "HitRight" : "HitFront" : "HitDown";
            float gain = (d.Melee ? 1 : d.Heavy ? 0.8f : 0.36f) * (big ? 0.55f : 1) * (Hostile ? 1 : 0.6f); Pose.Play(name, d.Melee ? 1 : d.Heavy ? 1.25f : 1.9f, null, gain);
        }
        /// <summary>처형이 끝났다. 남은 내구와 상관없이 그 자리에서 멈춘다</summary>
        public void Finish(Damage d) { Held = false; HP = 0; laid = true; Stop(d); } bool laid;
        /// <summary>팔다리 하나를 바로 떼어 낸다</summary>
        public void Tear(Zone zone, Damage d) { if (!broken.Contains(zone) && partHP.ContainsKey(zone)) BreakPart(zone, d); }

        /// <summary>지금 맞히면 크게 다치는 상태: 열린 방열판, 무방비, 열린 코어</summary>
        public bool Bare(Zone zone) => Heat.Venting || Shut > 1 || Stunned && stunWeak || GetComponent<Fortress>() is Fortress f && f.Open && (zone == Zone.ArmL || zone == Zone.ArmR);
        /// <summary>장갑이 막고 있는 상태</summary>
        public bool Plated(Zone zone) => zone == Tough || !Heat.Venting && Shut < 1 || Armor > 1.05f && zone == Zone.Core;

        /// <summary>대시와 뛰어들기를 바로 끊는다</summary>
        public void Settle() { DashLeft = 0; lungeUntil = 0; rollUntil = 0; restUntil = 0; jumpAt = -1; }

        // ---- 움직임. 조종하는 쪽이 매 프레임 채운다
        /// <summary>카야의 기체. 무게는 그대로 보이되 손에는 가볍게 붙는다(weight.json의 Kaya)</summary>
        [NonSerialized] public bool Nimble; float K(float heavy, string light) => Nimble ? Balance.Of(light) : heavy;
        [NonSerialized] public Vector3 Wish;      // 월드, 길이 0~1
        [NonSerialized] public bool WantBoost, WantHover;
        [NonSerialized] public float WalkSpeed, BoostSpeed, MoveScale = 1;
        [NonSerialized] public Vector3 Facing = Vector3.forward, AimPoint;
        [NonSerialized] public float TurnRate = 215, TurnTime = 0.15f; // 몸통이 도는 가장 빠른 속도와 굼뜬 정도
        public Vector3 Velocity { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Boosting { get; private set; }
        public float DashLeft { get; private set; }
        public float DashGuardUntil { get; private set; } /// <summary>이때까지 대시할 때처럼 장갑으로 막는다</summary>
        public void Brace(float until) => DashGuardUntil = Mathf.Max(DashGuardUntil, until);
        public float BoostBlockedUntil;
        /// <summary>빠르게 미끄러지며 멈추는 중</summary>
        public bool Skidding { get; private set; }
        /// <summary>몸통이 보는 쪽과 가려는 쪽의 차이(도). 이만큼 덜 돌았다</summary>
        public float TurnLeft => Vector3.Angle(transform.forward, new Vector3(Facing.x, 0, Facing.z));
        public event Action<Vector3> OnBurst; public event Action OnBoost;
        float spool, turnSpeed, jumpAt = -1, jumpPower, restUntil, legs, lungeFrom, fallSpeed; bool burst, legsTurning, wasBoosting; Vector3 lastFlat, pull;
        Vector3 dashDir; float dashSpeed, dashTime; Vector3 lungeDir; float lungeSpeed, lungeUntil; float vertical;

        /// <summary>몸이 큰 요새기. 스스로 움직이고 자세를 잡으며, 겨눌 곳은 Middle이다</summary>
        [NonSerialized] public bool Fixed; [NonSerialized] public Transform Middle; public Vector3 Center => Middle ? Middle.position : transform.position + Vector3.up * 2.6f;
        public bool Broken(Zone z) => broken.Contains(z);
        public float PartRatio(Zone z) => partMax.TryGetValue(z, out var m) && m > 0 ? Mathf.Clamp01(partHP[z] / m) : 1;
        public bool Kneeling => Broken(Zone.Legs);
        /// <summary>부서진 팔다리 수. 적은 둘을 잃으면 싸움을 멈춘다</summary>
        public int LostLimbs => (Broken(Zone.Legs) ? 1 : 0) + (Broken(Zone.ArmL) ? 1 : 0) + (Broken(Zone.ArmR) ? 1 : 0);

        public void Setup(string label, bool hostile, float hp, Dictionary<string, float> parts)
        {
            Label = label; Hostile = hostile; MaxHP = HP = hp;
            partHP.Clear(); partMax.Clear(); broken.Clear(); Stopped = false;
            foreach (var p in parts) { var z = (Zone)Enum.Parse(typeof(Zone), p.Key); partMax[z] = partHP[z] = hp * p.Value; }
        }
        void Awake()
        {
            Rig = GetComponent<MechRig>(); Pose = GetComponent<MechPose>(); Body = GetComponent<CharacterController>();
            foreach (var a in Rig.Areas)
            {
                a.Box.gameObject.layer = Layers.HitZone;
                var h = a.Box.gameObject.GetComponent<HitArea>() ?? a.Box.gameObject.AddComponent<HitArea>();
                h.Owner = this; h.Zone = a.Zone;
            }
            gameObject.layer = Layers.Mech; Facing = transform.forward; legs = transform.eulerAngles.y;
        }
        void Start() => RimLight.Give(this);
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // ---------------------------------------------------------------- 피해
        public float Hurt(Zone zone, Damage d)
        {
            if (Stopped) return 0; if (Safe) { Evaded(d); return 0; }
            // 안에 있는 사람을 살려야 하는 기체는 근접 공격이 조종석을 비켜 팔다리에 맞는다
            if (Gentle && d.Melee && zone == Zone.Core && d.From && !d.From.Hostile) { zone = !Broken(Zone.ArmR) ? Zone.ArmR : !Broken(Zone.Legs) ? Zone.Legs : !Broken(Zone.ArmL) ? Zone.ArmL : zone; d.PartScale = Mathf.Min(d.PartScale, 0.6f); if (zone == Zone.Core) { d.Amount = 0; } }
            float amount = d.Amount / Armor * TakenScale;
            if (Time.time < DashGuardUntil) amount *= Balance.DashDamage;
            if (Stunned && stunWeak) amount *= Balance.Ram("Weak"); bool mine = d.From && PlayerPilot.I && d.From == PlayerPilot.I.Mech, me = PlayerPilot.I && this == PlayerPilot.I.Mech;
            if (mine && PlayerPilot.I.Countering) amount *= Balance.Of("Dodge.Counter"); amount *= Heat.Venting ? VentWeak > 0 ? VentWeak : Balance.VentWeak : Shut;
            bool limb = partHP.ContainsKey(zone) && !broken.Contains(zone), tough = zone == Tough;
            // 팔다리에 맞으면 몸체에는 절반쯤만 들어간다. 부위를 노리면 덜 부수고 멈출 수 있다
            float loss = amount * (zone == Zone.Core ? 1f : zone == Zone.Head ? mine && !d.Melee ? Balance.Gun("Head") : 1.1f : limb ? 0.5f : 0.75f); hitZone = zone;
            if (mine && d.Melee && Finisher.Take(this, HP - loss)) { LastHurt = Time.time; HitFlash.On(this, zone); PlayerPilot.I.Struck(this, zone, d); return amount; } // 끝낼 만한 적이면 처형으로 이어진다
            HP -= loss; LastHurt = Time.time;
            if (Pose) Pose.Flinch(d.Heavy);
            if (d.Heavy) { var away = new Vector3(d.Dir.x, 0, d.Dir.z); if (away.sqrMagnitude > 0.01f) Shove(away.normalized * (d.Melee ? Balance.Weight.HitMelee : Balance.Weight.HitHeavy)); }
            if (mine) HitStop.Do(d.Freeze > 0 ? d.Freeze : d.Melee ? Balance.Weight.StopSaber : d.Heavy ? Balance.Weight.StopShot : Balance.Of("Feel.StopLight")); else if (me && d.Heavy) HitStop.Do(Balance.Weight.StopHurt);
            if (mine || me && d.Heavy) HitFlash.On(this, zone); React(d); OnHurt?.Invoke(d, zone, amount); if (!Stopped) { Unsettle(d); if (d.Knock) Knock(d.Dir); }
            if (limb && !tough)
            {
                partHP[zone] -= amount * (d.PartScale > 0 ? d.PartScale : 1);
                if (partHP[zone] <= 0) BreakPart(zone, d);
            }
            if (!Stopped && (HP <= 0 || Hostile && LostLimbs >= 2)) Stop(d);
            if (mine && Hostile && amount > 0) PlayerPilot.I.Struck(this, zone, d);
            return amount;
        }
        void BreakPart(Zone zone, Damage d)
        {
            partHP[zone] = 0; broken.Add(zone);
            Rig.Break(zone, World.Debris);
            var at = d.Point.sqrMagnitude > 0 ? d.Point : Center;
            Fx.PartBreak(zone == Zone.ArmL || zone == Zone.ArmR ? Stump(zone, at) : at, Finisher.On); Sound.At("part_break", at, 1f); Sound.At("part_ring", at, 0.75f); if (d.From && !d.From.Hostile) HitStop.Do(Balance.Weight.StopBreak);
            OnBreak?.Invoke(zone, d);
        }
        /// <summary>떨어져 나간 자리. 불꽃은 여기서 나고 날아가는 팔은 덮지 않는다</summary>
        Vector3 Stump(Zone zone, Vector3 or) { var a = Rig[zone == Zone.ArmL ? "ArmL" : "ArmR"]; return a ? a.position : or; }
        public void Stop(Damage d)
        {
            if (Stopped) return;
            Stopped = true; HP = Mathf.Max(0, HP); Wish = Vector3.zero; WantBoost = WantHover = false; DashLeft = 0; Heat.Vent(false);
            Sound.At("mech_stop", Center, 0.9f); Fx.Shutdown(this); bool mine = d.From && PlayerPilot.I && d.From == PlayerPilot.I.Mech, done = laid; if (Hostile && !done) { HitStop.Do(Balance.Weight.StopKill); if (mine) { bool last = LastOne(); HitStop.Drag(Balance.Of(last ? "Feel.LastSlow" : "Feel.KillSlow"), Balance.Of(last ? "Feel.LastTime" : "Feel.KillTime")); CameraRig.Bump(d.Heavy ? 0.42f : 0.28f); CameraRig.I?.Push(0.5f); } } if (isActiveAndEnabled) StartCoroutine(done ? Wreck(0.35f, false) : Die(d) ? Wreck(Pose.Playing == "DeadSlump" ? 1.2f : 0.5f, true) : Collapse());
            OnStop?.Invoke(d);
        }
        Zone hitZone; bool LastOne() { foreach (var e in EnemyPilot.All) if (!e.Mech.Stopped && e.Leave == null) return false; return true; }
        // 적은 맞은 쪽과 무기에 따라 다르게 쓰러진다. 이야기에 쓰는 기체와 사람을 살려야 하는 기체는 조용히 멈춘다
        bool Die(Damage d)
        {
            var e = GetComponent<EnemyPilot>(); if (!e || !Hostile || Fixed || Steady || Gentle || e.Spec.Kind == "R9" || !e.Own && e.Spec.Raw["Core"] != null || !Pose) return false;
            bool blast = !d.Melee && d.Shake >= Balance.Of("Poise.Blast"), big = PoiseMax >= Balance.Of("Poise.R22"), strong = d.Heavy || blast; var flat = new Vector3(d.Dir.x, 0, d.Dir.z); flat = flat.sqrMagnitude > 0.01f ? flat.normalized : -transform.forward; var v = transform.InverseTransformDirection(flat); float power = Balance.Of(d.Melee ? "Death.Melee" : blast ? "Death.Blast" : d.Heavy ? "Death.Heavy" : "Death.Light") * (big ? 0.55f : 1);
            bool side = Mathf.Abs(v.x) > Mathf.Abs(v.z) * 1.1f, twirl = !side && v.z < 0 && !blast && (hitZone == Zone.ArmL || hitZone == Zone.ArmR || UnityEngine.Random.value < 0.25f); // 어깨를 맞으면 팽이처럼 돈다
            string how = Down ? "Dead" : side ? v.x > 0 ? "DeadSpinR" : "DeadSpinL" : twirl ? hitZone == Zone.ArmL || hitZone != Zone.ArmR && UnityEngine.Random.value < 0.5f ? "DeadSpinL" : "DeadSpinR" : v.z > 0 ? "DeadFront" : !d.Melee && !blast && hitZone != Zone.Head && UnityEngine.Random.value < 0.4f ? "DeadSlump" : "Dead"; laid = true; Pose.Play(how, 1, null, 1, Down ? 0.5f : 0);
            if (how == "DeadSlump" || Down) Velocity = flat * (power * 0.6f); else { hop = flat * power; hopping = true; vertical = power * Balance.Of("Death.Up"); Grounded = false; }
            // 맞은 데가 터지고 팔다리가 떨어져 나간다
            var at = d.Point.sqrMagnitude > 0 ? d.Point : Center; if (hitZone == Zone.Head) Tear(Zone.Head, d); if (hitZone == Zone.ArmL || hitZone == Zone.ArmR) Tear(hitZone, d); else if (strong) Tear(UnityEngine.Random.value < 0.5f ? Zone.ArmL : Zone.ArmR, d); if (blast) { Tear(Zone.ArmL, d); Tear(Zone.ArmR, d); }
            Fx.Ram(at, flat); Fx.Explosion(at, blast ? 1 : strong ? 0.6f : 0.4f); Sound.At("explosion", at, blast ? 0.9f : 0.6f, blast ? 0.9f : 1.25f); Sound.At("ram_hit", at, 0.8f, 0.75f); return true;
        }
        /// <summary>쓰러진 뒤: 땅에 처박히고, 전기가 튀다가 안에서 한 번 더 터지고, 연기가 오른다</summary>
        /// <param name="burst">한 번 더 터지는지. 처형한 적은 이미 터졌다</param>
        System.Collections.IEnumerator Wreck(float land, bool burst)
        {
            yield return new WaitForSeconds(land); bool big = PoiseMax >= Balance.Of("Poise.R22"); Vector3 Low() => transform.position + Vector3.up * 0.9f; Sound.At("fall", transform.position, 1); Fx.Slam(transform.position, big ? 2.2f : 1.6f); Fx.Dust(transform.position, 4); CameraRig.Shake(transform.position, 0.55f, 45); CameraRig.Thump(transform.position, 0.3f, 45);
            float until = Time.time + UnityEngine.Random.Range(0.55f, 1.1f); while (Time.time < until) { Fx.Jolt(Low() + UnityEngine.Random.insideUnitSphere * 1.3f); if (UnityEngine.Random.value < 0.4f) Sound.At("hit_tick", Low(), 0.4f, UnityEngine.Random.Range(0.5f, 0.8f)); yield return new WaitForSeconds(UnityEngine.Random.Range(0.08f, 0.2f)); }
            if (burst) { Fx.Explosion(Low(), big ? 1.5f : 0.95f); Fx.PartBreak(Low()); Sound.At("explosion", Low(), 0.85f, big ? 0.8f : UnityEngine.Random.Range(0.95f, 1.1f)); }
            until = Time.time + 6; while (Time.time < until) { Fx.Fume(Low() + UnityEngine.Random.insideUnitSphere * 0.7f, 1); if (UnityEngine.Random.value < 0.12f) Fx.Jolt(Low()); yield return new WaitForSeconds(0.14f); }
        }
        // 멈춘 기체는 한 박자 뒤에 무릎부터 내려앉는다
        System.Collections.IEnumerator Collapse()
        {
            yield return new WaitForSeconds(0.55f); Sound.At("fall", transform.position, 1); Fx.Slam(transform.position, 1.5f); CameraRig.Shake(transform.position, 0.55f, 45); CameraRig.Thump(transform.position, 0.3f, 45);
        }
        public void Heal(float hp, float part)
        {
            if (Stopped) return;
            HP = Mathf.Min(MaxHP, HP + hp);
            if (part <= 0) return;
            foreach (var z in new List<Zone>(partMax.Keys))
            {
                partHP[z] = Mathf.Min(partMax[z], partHP[z] + part);
                if (broken.Contains(z) && partHP[z] >= partMax[z] * 0.5f) { broken.Remove(z); Rig.Restore(z); Sound.At("ready", Center, 0.8f); }
            }
        }
        public void FullRepair()
        {
            HP = MaxHP;
            foreach (var z in new List<Zone>(partMax.Keys)) { partHP[z] = partMax[z]; if (broken.Remove(z)) Rig.Restore(z); }
        }

        // ---------------------------------------------------------------- 이동
        public bool Dash(Vector3 dir, float speed)
        {
            if (Stopped || Stunned || Kneeling || Down || Rolling || Held || dir.sqrMagnitude < 0.01f) return false;
            dashDir = dir.normalized; dashSpeed = speed; dashTime = Balance.DashTime; DashLeft = dashTime + K(Balance.Weight.DashWind, "Kaya.DashWind"); DashGuardUntil = Time.time + Balance.DashGuard; burst = false; jumpAt = -1;
            Sound.At("dash", Center, 0.95f); Pose.Impulse("Land", 0.5f); // 먼저 몸을 낮춘다
            return true;
        }
        public void Lunge(Vector3 dir, float speed, float time, float delay = 0)
        {
            lungeDir = new Vector3(dir.x, 0, dir.z).normalized; lungeFrom = Time.time + delay; lungeUntil = lungeFrom + time; lungeWas = null; float whole = time * 0.725f, lost = Mathf.Min(LungeRise, time * 0.5f) * 0.55f; lungeSpeed = speed * Mathf.Min(1.35f, whole / Mathf.Max(0.01f, whole - lost)); // 처음에 서서히 붙느라 모자란 거리를 채운다
        }
        const float LungeRise = 0.045f; Vector3? lungeWas; // 디딘 발로 밀어 내는 데 걸리는 시간. 첫 프레임에 빠르기가 튀지 않는다
        /// <summary>무릎을 굽혔다가 뛴다</summary>
        public bool Jump(float power) { if (!Grounded || Stopped || Stunned || Kneeling || Down || Rolling || Held || jumpAt >= 0 || DashLeft > 0) return false; jumpAt = Time.time + Balance.Weight.JumpWind; jumpPower = power; Pose.Impulse("Land", 0.75f); return true; }
        /// <summary>맞거나 쏘아서 몸이 밀린다</summary>
        public void Shove(Vector3 v) => Velocity += v;
        /// <summary>장면이 바뀐 순간에 이미 그 자세로 서 있게 한다. 움직이던 몸이 가라앉을 때까지 미리 돌린다</summary>
        public void Poised()
        {
            if (Fixed || !Pose || !Pose.enabled) return; Pose.Velocity = Pose.Pull = Vector3.zero; Pose.Airborne = Pose.Boosting = Pose.Skidding = Pose.Shuffle = false; Pose.LegYaw = 0; Pose.Kneeling = Kneeling || Bow; Pose.Stopped = Stopped; for (int i = 0; i < 50; i++) Pose.Step(0.05f);
        }
        /// <summary>연출이 몸을 끌고 간다. 자리는 연출이 정하고, 걸음과 기울기와 불꽃은 그 빠르기대로 움직인다. null이면 놓는다</summary>
        public void Drive(Vector3 at, Quaternion look, Vector3? speed, bool boost = false) { Warp(at, look); driven = speed; hurry = boost; } Vector3? driven; bool hurry;
        /// <summary>구르기, 대시, 넘어짐에서 남은 힘을 끊는다. 컷은 싸우던 중에 시작되므로, 그대로 두면 컷이 놓은 자리에서 밀려 나간다</summary>
        public void StandStill() { Settle(); downUntil = stunUntil = 0; hopping = false; thudAt = -1; Wish = Vector3.zero; WantBoost = WantHover = false; Velocity = new Vector3(0, Velocity.y, 0); if (Pose && (Pose.Playing == "Roll" || Pose.Playing == "Fall")) Pose.Cut(0.12f); }
        public void Warp(Vector3 at, Quaternion look)
        {
            Body.enabled = false; transform.SetPositionAndRotation(at, look); Body.enabled = true;
            Facing = look * Vector3.forward; Velocity = Vector3.zero; vertical = 0; legs = look.eulerAngles.y; turnSpeed = 0; jumpAt = -1;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; if (thudAt > 0 && Time.time >= thudAt) { thudAt = -1; if (Rolling && Grounded) { Sound.At("land", Center, 0.4f, 1.2f); Fx.Dust(transform.position, 3); } } /* 어깨가 바닥에 닿는다 */ if (Fixed) { Heat.Step(dt); return; } if (Held) { Heat.Step(dt); Velocity = Vector3.zero; vertical = 0; legs = transform.eulerAngles.y; Hand(Vector3.zero, dt); return; } if (driven is Vector3 run) { Heat.Step(dt); Boosting = hurry; Velocity = run; Grounded = true; Hand(run, dt); return; } if (Time.time - poiseAt > Balance.Of("Poise.Hold")) Poise = Mathf.Max(0, Poise - Balance.Of("Poise.Fade") * dt);
            var w = new Vector3(Wish.x, 0, Wish.z); Heat.Step(dt); bool rest = Time.time < restUntil;
            if (Stunned && UnityEngine.Random.value < dt * 16) Fx.Jolt(Center + UnityEngine.Random.insideUnitSphere * 1.6f);
            Boosting = WantBoost && !Stopped && !Stunned && !Kneeling && !Down && !Rolling && Time.time > BoostBlockedUntil && w.sqrMagnitude > 0.01f && jumpAt < 0;
            if (Boosting && !wasBoosting && DashLeft <= 0) { spool = Mathf.Min(spool, 0.25f); OnBoost?.Invoke(); }
            wasBoosting = Boosting;
            var flat = Walk(new Vector3(Velocity.x, 0, Velocity.z), w, rest, dt);

            if (jumpAt >= 0 && Time.time >= jumpAt) { jumpAt = -1; vertical = jumpPower; Grounded = false; Fx.Slam(transform.position, 0.7f); }
            if (WantHover && !Stopped && !Kneeling) vertical = Mathf.MoveTowards(vertical, Balance.HoverRise, Balance.Weight.HoverAccel * dt);
            else vertical -= Balance.Weight.Gravity * dt * (Grounded && vertical <= 0 ? 0.5f : 1);
            vertical = Mathf.Max(vertical, -55);
            bool was = Grounded; if (!Grounded) fallSpeed = Mathf.Min(fallSpeed, vertical);
            var flags = Body.Move((flat + Vector3.up * vertical) * dt);
            bool hit = (flags & CollisionFlags.Below) != 0;
            if (hit && vertical < 0) vertical = -4;
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            Grounded = hit || Grounded && vertical <= 0 && Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 0.55f, Layers.WorldMask);
            if (Pose) { RaycastHit g = default; bool on = Grounded && Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out g, 1.4f, Layers.WorldMask) && g.normal.y > 0.8f; Pose.Ground = on ? g.normal : Vector3.up; Pose.Above = on ? Mathf.Clamp(transform.position.y - g.point.y, 0, 0.4f) : 0; }
            if (Grounded && !was) { hopping = false; if (fallSpeed < -9) { flat *= Nimble ? 0.8f : 0.55f; restUntil = Time.time + K(Balance.Weight.LandRest, "Kaya.LandRest") * Mathf.Clamp01(-fallSpeed / 18); spool = 0; } fallSpeed = 0; } // 착지하면 잠깐 버틴다
            if ((flags & CollisionFlags.Sides) != 0) { var moved = Body.velocity; moved.y = 0; if (moved.magnitude < flat.magnitude * 0.6f) flat = Vector3.MoveTowards(flat, moved, 90 * dt); } // 벽에 막히면 힘을 잃는다
            Velocity = new Vector3(flat.x, vertical, flat.z);
            if (transform.position.y < -12) Warp(new Vector3(transform.position.x * 0.8f, 1, Mathf.Clamp(transform.position.z, 0, 120)), transform.rotation);

            Turn(flat, dt); Hand(flat, dt);
        }
        // 무거운 몸은 천천히 붙고 천천히 멈춘다. 방향을 바꾸려면 가던 힘부터 죽여야 한다
        Vector3 Walk(Vector3 flat, Vector3 wish, bool rest, float dt)
        {
            Skidding = false; if (hopping) return hop; if (Down) return Vector3.MoveTowards(flat, Vector3.zero, 15 * dt);
            if (Rolling) { float u = (Time.time - rollFrom) / Mathf.Max(0.01f, rollUntil - rollFrom); return rollDir * (rollSpeed * Mathf.Lerp(1.15f, 0.42f, u * u)); }
            if (DashLeft > 0)
            {
                DashLeft -= dt;
                if (DashLeft > dashTime) return Vector3.MoveTowards(flat, Vector3.zero, 24 * dt);
                if (!burst) { burst = true; Fx.Dash(this, dashDir); var d = transform.InverseTransformDirection(dashDir); Pose.Impulse("BodyP", -d.z * 0.2f); Pose.Impulse("BodyR", -d.x * 0.2f); OnBurst?.Invoke(dashDir); }
                float left = Mathf.Clamp01(DashLeft / dashTime); if (DashLeft <= 0) { restUntil = Time.time + K(Balance.Weight.DashRest, "Kaya.DashRest"); spool = Nimble ? 0.8f : 0.2f; }
                return dashDir * Mathf.Lerp(BoostSpeed * 0.5f, dashSpeed, Mathf.Sin(left * Mathf.PI * 0.5f));
            }
            if (Time.time < lungeUntil)
            {
                if (Time.time < lungeFrom) return Vector3.MoveTowards(flat, Vector3.zero, 26 * dt); float all = Mathf.Max(0.01f, lungeUntil - lungeFrom); var go = lungeDir * (lungeSpeed * Mathf.Lerp(0.3f, 1.15f, (lungeUntil - Time.time) / all)); lungeWas ??= flat; return Vector3.Lerp(lungeWas.Value, go, Mathf.SmoothStep(0, 1, (Time.time - lungeFrom + dt) / Mathf.Min(LungeRise, all * 0.5f)));
            } // 튀어나갔다가 발을 디디며 잦아든다
            float top = (Boosting ? BoostSpeed : WalkSpeed * (1 + Balance.Weight.StepSurge * Pose.Surge)) * MoveScale * (Heat.Venting ? Balance.VentMove : 1) * (rest && Grounded ? K(0.45f, "Kaya.Rest") : 1);
            var target = Stopped || Stunned || Kneeling || Bow || jumpAt >= 0 ? Vector3.zero : wish * top; float now = flat.magnitude, going = target.magnitude;
            spool = Mathf.MoveTowards(spool, going > 0.1f ? 1 : 0, dt / K(Balance.Weight.Spool, "Kaya.Spool") * (going > 0.1f ? 1 : 2));
            if (Nimble && going > 0.1f && now > 1) flat = Vector3.RotateTowards(flat, target, Balance.Of("Kaya.Carve") * Carve(Vector3.Angle(flat, target)) * Mathf.Deg2Rad * dt, 0); // 가던 빠르기를 거의 잃지 않고 방향을 튼다
            bool brake = going < now - 0.4f || now > 2 && Vector3.Dot(flat, target) < 0; Skidding = brake && Grounded && now > WalkSpeed * 1.35f;
            float rate = !Grounded ? K(Balance.Weight.AirAccel, "Kaya.AirAccel") : brake ? (now > WalkSpeed * 1.2f ? K(Balance.Weight.BoostBrake, "Kaya.BoostBrake") : K(Balance.Weight.WalkBrake, "Kaya.WalkBrake")) : (Boosting ? K(Balance.Weight.BoostAccel, "Kaya.BoostAccel") : K(Balance.Weight.WalkAccel, "Kaya.WalkAccel")) * Mathf.Lerp(K(0.25f, "Kaya.Start"), 1, spool);
            if (Nimble && Boosting && Grounded && brake && now > 1) // 되돌아서기: 발로 버티고 추진기를 거꾸로 뿜는다
            {
                float turn = 1 - Carve(Vector3.Angle(flat, target)); rate *= 1 + (Back >= 0 ? Back : Balance.Of("Kaya.Reverse")) * turn; if (turn > 0.5f && now > WalkSpeed * 1.5f && Time.time > backAt) { backAt = Time.time + 0.9f; Pose.Impulse("Land", 0.75f); Sound.At("dash", Center, 0.55f, 0.72f); Sound.At("land", Center, 0.45f, 1.1f); foreach (var n in new[] { "AnkleL", "AnkleR" }) if (Rig[n]) { Fx.Ignite(Rig[n].position, -target.normalized); Fx.Dust(Rig[n].position + Vector3.down * 0.3f, 2); } }
            }
            return Vector3.MoveTowards(flat, target, rate * (rest && !Nimble ? 0.7f : 1) * dt);
        }
        float backAt; /// <summary>되돌아설 때 더하는 힘을 시험에서 바꿔 본다. 음수면 표의 값</summary>
        public static float Back = -1;
        /// <summary>휘어 도는 힘. 130도까지는 그대로고, 거기서 175도까지 서서히 약해져 되돌아서기로 넘어간다. 한 각도에서 뚝 끊기지 않는다</summary>
        public static float Carve(float angle) => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(130, 175, angle));
        // 몸통이 먼저 돌고 다리는 뒤따라 디딘다
        void Turn(Vector3 flat, float dt)
        {
            if (Stopped || Stunned || Rolling || Down) return;
            float yaw = transform.eulerAngles.y; var face = new Vector3(Facing.x, 0, Facing.z);
            if (face.sqrMagnitude > 0.001f) { yaw = Mathf.SmoothDampAngle(yaw, Quaternion.LookRotation(face).eulerAngles.y, ref turnSpeed, TurnTime, TurnRate, dt); transform.rotation = Quaternion.Euler(0, yaw, 0); }
            float want = legs; bool moving = flat.sqrMagnitude > 1.5f && !Kneeling && (Wish.sqrMagnitude > 0.01f || Skidding);
            if (moving)
            {
                float off = Mathf.DeltaAngle(yaw, Quaternion.LookRotation(flat).eulerAngles.y); if (Mathf.Abs(off) > 100) off -= 180 * Mathf.Sign(off); // 뒷걸음은 다리를 돌리지 않고 거꾸로 걷는다
                want = yaw + Mathf.Clamp(off, -80, 80); legsTurning = false;
            }
            else
            {
                float twist = Mathf.Abs(Mathf.DeltaAngle(legs, yaw)); legsTurning = twist > (legsTurning ? 3 : Balance.Weight.LegHold) && !Kneeling; if (legsTurning || !Grounded || Kneeling) want = yaw;
            }
            legs = Mathf.MoveTowardsAngle(legs, want, K(Balance.Weight.LegTurn, "Kaya.Legs") * dt); legs = yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, legs), -85, 85);
        }
        // 자세에 넘긴다
        void Hand(Vector3 flat, float dt)
        {
            pull = Vector3.Lerp(pull, Vector3.ClampMagnitude((flat - lastFlat) / dt, 40), 1 - Mathf.Exp(-14 * dt)); lastFlat = flat;
            if (Skidding) foreach (var n in new[] { "AnkleL", "AnkleR" }) if (Rig[n]) Fx.Skid(Rig[n].position + Vector3.down * 0.35f, flat, dt);
            var p = Pose; p.Velocity = Velocity; p.Pull = pull; p.Airborne = !Grounded; p.Boosting = Boosting || DashLeft > 0 && burst; p.Skidding = Skidding; p.Venting = Heat.Venting; p.Overheated = Heat.Overheated; p.Kneeling = Kneeling || Bow || Stunned && !Held; p.Stopped = Stopped;
            p.LegYaw = Mathf.DeltaAngle(transform.eulerAngles.y, legs); p.Shuffle = legsTurning;
            var to = AimPoint - (transform.position + Vector3.up * 3.3f);
            p.AimPitch = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -60, 65);
            var flatTo = new Vector3(to.x, 0, to.z); p.AimYaw = flatTo.sqrMagnitude > 4 ? Mathf.Clamp(Vector3.SignedAngle(transform.forward, flatTo, Vector3.up), -Balance.Weight.FireAngle, Balance.Weight.FireAngle) : 0;
        }
    }

    /// <summary>싸움터에 하나씩만 있는 자리들</summary>
    public static class World
    {
        static Transform debris;
        public static Transform Debris { get { if (!debris) debris = new GameObject("Debris").transform; return debris; } }
    }
}
