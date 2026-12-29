using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 12번 미션 「정전」: 남쪽 마당의 호위 다섯 → 요새기 R-7의 오른쪽 코어 → 이 게임에서 가장 긴 방열 → 왼쪽 코어 → 떨어지는 팔을 배관에서 밀어낸다 → 제어실의 스위치를 내린다.
    /// 조종실과 뒤의 배관은 쏘면 안 된다. 스위치는 니나가 말할 때까지 내려가지 않는다.
    /// </summary>
    public sealed class Mission12 : Mission
    {
        public HotPipe[] Pipes; // 장면을 만들 때 놓아 둔다. 0 서쪽, 1 동쪽
        public const float PipeZ = -161, Cold = 31; public static readonly Vector3 ArmAt = new Vector3(14, 0, -156.5f), LeanTo = new Vector3(0.85f, 0, -0.53f).normalized, Knelt = new Vector3(4.5f, 0, -147); public const float Under = 2.7f;
        enum Stage { Prep, Escort, Gate, Right, Cool, Left, Fall, Order, Done }
        Stage now; Fortress boss; readonly List<EnemyPilot> escort = new List<EnemyPilot>(); float bridge, push; bool talked, mend; Vector3 spot; float spotAt = -9; Vector3[] path, covers;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Escort || now == Stage.Right || now == Stage.Left; protected override string MechTip => "총열이 돌면 벽 뒤로, 왼팔이 올라가면 뛰고, 바닥의 원과 붉은 호에서는 벗어나십시오. 공격하는 동안에만 가슴의 덧문이 열립니다.";
        public override Vector3? Errand
        {
            get
            {
                if (now == Stage.Prep) { foreach (var s in marks.All("approach")) if (s.At.z < me.transform.position.z - 7) return s.At; return new Vector3(-13, 0, -98); }
                return now == Stage.Fall ? me.transform.position - LeanTo * 20 : now == Stage.Gate ? new Vector3(-16, 0, -112) : (Vector3?)null;
            }
        }
        public override Vector3? Mark => boss && boss.Active && boss.Open && now != Stage.Cool ? boss.Heart_ : (Vector3?)null; public override bool Cease => now == Stage.Cool && me && me.Heat.Percent > Cold + 1;
        public override string Note => boss ? $"{boss.Doing} 코어 {boss.Now} {boss.Left * 100:0}% 열 {(now == Stage.Cool ? me.Heat.Percent : 0)} 밀기 {push:0.0} 배관 {Pipes.Min(p => p.Ratio) * 100:0}%" : "";
        /// <summary>쏠 자리나 숨을 자리. 총열이 도는 동안에는 벽 뒤, 그 밖에는 코어가 보이는 곳</summary>
        public override Vector3? Stand
        {
            get
            {
                if (!boss || !boss.Active || now == Stage.Fall) return null; if (RepairZone.I) { mend = me.HP < me.MaxHP * (mend ? 0.85f : 0.4f); if (mend) return RepairZone.I.transform.position; } if (Time.time < spotAt) return spot; spotAt = Time.time + 0.7f; bool hide = boss.Doing == "gatling" && !boss.Open || now == Stage.Cool || me.HP < me.MaxHP * 0.4f; var from = boss.Muzzle.position; float best = float.MaxValue;
                foreach (var c in covers) for (int i = 0; i < 9; i++) { var p = i == 0 ? c : c + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 5; if (Mathf.Abs(p.x) > 52 || p.z > -91 || p.z < -153) continue; float far = Vector3.Distance(p, boss.transform.position); bool blocked = Physics.Linecast(hide ? from : boss.Heart_, p + Vector3.up * 2.6f, Layers.WorldMask); float cost = Vector3.Distance(p, me.transform.position) + (blocked != hide ? 200 : 0) + (far < 21 ? 90 : 0) + (far > 46 ? 40 : 0) + (Physics.CheckSphere(p + Vector3.up * 2.2f, 1.2f, Layers.WorldMask) ? 500 : 0); if (cost < best) { best = cost; spot = p; } }
                return spot;
            }
        }

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "boss" && from != "half" && from != "fall"; /* fall은 시험에서만 쓴다: 떨어지는 팔부터 */ Nav.Build(new Bounds(new Vector3(0, 12, -100), new Vector3(150, 60, 190))); path = marks.All("bossPath").Select(s => s.At).ToArray(); covers = marks.All("cover").Select(s => s.At).ToArray();
            foreach (var p in Pipes) { p.Setup((float)Balance.R7["Pipe"][Settings.DifficultyIndex]); p.OnHurt += () => { Radio.Say("pipe", 5, 3, true); hud.Hint("뒤가 배관이다 — 낮게 쏘지 않는다", 3); }; p.OnDestroyed += () => StartCoroutine(Lose("failPipe", "온수 배관 파손", "배관은 남쪽 담을 따라 있습니다. R-7의 가슴은 높은 곳에 있으니, 덧문이 열렸을 때만 위를 보고 쏘십시오.")); }
            bridge = (float)Balance.R7["Bridge"][Settings.DifficultyIndex]; var start = marks.One("start"); Enter(fresh ? start.At + Vector3.up * 0.2f : new Vector3(-13, 0.2f, -98), Quaternion.Euler(0, 180, 0), fresh); View(180); Sound.Ambience("wind_loop", 0.45f); Horns(); if (fresh) horns.Set(0.7f, 0.3f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Prep(); if (!Alive) yield break; yield return Escort(); if (!Alive) yield break; KeepAt("boss"); }
            if (from == "fall") { yield return Gate(true); yield return Falling(); if (Alive) yield return Win(); yield break; }
            yield return Gate(from == "half"); if (!Alive) yield break; if (from != "half") { yield return Heart(0); if (!Alive) yield break; yield return Cool(); if (!Alive) yield break; KeepAt("half"); }
            yield return Heart(1); if (!Alive) yield break; yield return Falling(); if (Alive) yield return Win();
        }
        Broadcast horns;
        /// <summary>남문 두 기둥의 확성기. 왼쪽은 하르벤, 오른쪽은 볼렌이다. 벽등 위의 빈 벽면에 붙인다</summary>
        void Horns()
        {
            horns = Broadcast.Here(transform); foreach (int s in new[] { -1, 1 }) { if (!Physics.Raycast(new Vector3(s * 11.25f, 16.5f, -148), Vector3.back, out var h, 24, Layers.WorldMask)) continue; var way = new Vector3(-s * 0.25f, -0.25f, 1).normalized; horns.Mount(s < 0 ? "pa_harven" : "pa_volen", h.point + Vector3.forward * 0.1f + way * 1.4f, way, 2.7f); }
        }
        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("남쪽 마당으로 나간다"); Radio.Say("prep", 1, 20); while (Alive && me.transform.position.z > -84) { foreach (var s in marks.All("approach")) if (s.At.z < me.transform.position.z - 3) { hud.Point(s.At, "남쪽 마당"); break; } yield return null; } hud.Point(null, "");
        }
        IEnumerator Escort()
        {
            now = Stage.Escort; horns.Set(0.3f, 0.3f); Sound.Music("music_battle", 0.55f); hud.Big("호위대", "다섯 기", 3); hud.Goal("호위 다섯을 멈춘다"); Radio.Say("wave1", 3, 15); var at = marks.All("wave1"); string[] id = { "R21", "R21", "R24", "R22", "R21" }; StartCoroutine(Send(escort, at.Take(5).Select((s, i) => new Foe(id[i], s, null, i < 2)).ToArray())); yield return new WaitForSeconds(2.5f); enemySeen = true; while (Alive && Left(escort).Count > 0) { hud.GoalSub($"남은 적 {Left(escort).Count}"); yield return null; }
            if (!Alive) yield break; Radio.Say("clear1", 3, 20); Sound.Music(null, 0); horns.Set(0, 0.35f); yield return new WaitForSeconds(1.5f);
        }
        /// <summary>문 너머에서 R-7이 걸어 들어온다. 도른이 먼저 말을 건다</summary>
        IEnumerator Gate(bool half)
        {
            now = Stage.Gate; hud.Goal("남문을 본다"); boss = Fortress.Begin(half ? path[3] : marks.One("boss").At, Quaternion.identity, half ? path.Skip(3).Concat(path.Take(3)).ToArray() : path, half ? 1 : 0); Hear(); hud.Point(new Vector3(0, 8, -166), "남문"); if (half) { hud.Point(null, ""); yield return new WaitForSeconds(1.5f); yield break; }
            while (Radio.Busy && Alive) yield return null; Radio.Say("gate", 3, 40); yield return null; while (Alive && (Radio.Busy || boss.transform.position.z < -156)) { if (Player.enabled) boss.Calm = 1; yield return null; } hud.Point(null, "");
        }
        void Hear()
        {
            boss.OnTell += what => { Radio.Say(what, 4, 2.5f); hud.Hint(what == "gatling" ? "총열이 돈다 — 벽 뒤로" : what == "hammer" ? $"왼팔이 올라간다 — {GameInput.Key("jump")} 뛴다" : what == "missile" ? "위에서 떨어진다 — 원에서 벗어난다" : "머리 위 광선 — 붉은 호에서 벗어난다", 2.6f); };
            Player.OnShot += (p, k) => { if (boss && boss.Open) openShots++; }; boss.OnArmour += () => { blocked++; hud.Hint(boss.Open ? "장갑이 막았다 — 열린 가슴의 코어를 쏜다" : "장갑이 막았다 — 공격할 때 가슴이 열린다", 2); }; boss.OnBridge += a => { if (Over) return; bridge -= a; hud.Hint("조종실이다 — 쏘지 않기로 약속했다", 3); if (bridge <= 0) StartCoroutine(Lose("failDorn", "약속을 어겼다", "머리 위의 창이 있는 곳이 조종실입니다. 그 아래, 가슴의 열린 코어만 쏘십시오.")); };
            boss.Mech.OnHurt += (d, z, a) => { if (d.From != me || z != Zone.ArmR && z != Zone.ArmL) return; hud.Hit(false, true); weakHits++; if (now == Stage.Right && !talked && boss.Left < 0.55f) { talked = true; Radio.Say("talk", 2, 40); } }; boss.OnCore += (i, d) => hud.Hit(true);
        }
        int weakHits, openShots, blocked, repairs; float opened; bool inside;
        IEnumerator Heart(int side)
        {
            now = side == 0 ? Stage.Right : Stage.Left; if (side == 0) { hud.Big("R-7 모노리스", "회랑군 사령관 헬가 도른", 4); Radio.Say("boss", 3, 30); } boss.Calm = side == 0 ? 1 : 0.8f; Sound.Music("music_fortress", 0.72f); hud.Goal(side == 0 ? "오른쪽 코어를 멈춘다" : "왼쪽 코어를 멈춘다", "공격할 때 가슴이 열린다"); yield return new WaitForSeconds(side == 0 ? 3 : 1); boss.Active = true; Player.CanFire = true;
            while (Alive && boss.Now == side) { hud.GoalSub(boss.Open ? "지금이다 — 열린 코어" : "조종실과 배관은 쏘지 않는다"); if (boss.Open) { opened += Time.deltaTime; hud.Aim(Hud.Part.Core, boss.Heart_, $"코어 {Mathf.CeilToInt(boss.Left * 100)}%"); } var a = cam.AimAt; if (a && a.Owner == boss.Mech && a.Zone == Zone.Head) hud.Aim(Hud.Part.Never, a.GetComponent<Collider>().bounds.center, "조종실 — 쏘지 않는다"); if (Player.InRepair && !inside) repairs++; inside = Player.InRepair; yield return null; }
            Debug.Log($"[CF] R-7 {(side == 0 ? "오른쪽" : "왼쪽")} 코어: 열린 시간 {opened:0}초, 열렸을 때 쏜 총 {openShots}발, 코어 명중(미사일 포함) {weakHits}번, 장갑에 막힌 {blocked}발, 수리 {repairs}번"); opened = 0; openShots = weakHits = blocked = repairs = 0; // 체력을 고치기 전에 무엇 때문에 길어지는지 본다
        }
        /// <summary>열이 96%까지 찼다. 방열판을 열면 유리가 숫자를 센다. 다 식을 때까지 쏘지 못한다</summary>
        IEnumerator Cool()
        {
            now = Stage.Cool; boss.Calm = 1.7f; Radio.Clear(); Sound.Music("music_fortress", 0.35f); Radio.Say("core1", 5, 30); Radio.Say("heat96", 5, 60); hud.Goal($"{GameInput.Key("vent")} — 방열판을 연다", "벽 뒤에서"); Player.CanFire = false; float heat = 0.96f, since = Time.time;
            while (Alive && !me.Heat.Venting && Time.time - since < 45) { me.Heat.Force(0.96f); hud.Hint($"{GameInput.Key("vent")} — 방열판을 연다. 벽 뒤에서", 0.4f); if (GameInput.Bot) me.Heat.Vent(true); yield return null; }
            hud.Goal("식을 때까지 버틴다", "쏘지 않는다"); float want = 0.96f, coldAt = 0; bool begun = false; while (Alive && coldAt == 0)
            {
                me.Heat.Vent(true); if (!begun && !Radio.Busy) { begun = true; Radio.Say("ventLong", 5, 90); yield return null; } var m = begun ? Regex.Match(Radio.CurrentText ?? "", @"(\d+)%") : null; if (m != null && m.Success) want = int.Parse(m.Groups[1].Value) / 100f; heat = Mathf.MoveTowards(heat, want, (heat - want > 0.2f ? 0.12f : 0.05f) * Time.deltaTime); if (want > 0.32f) heat = Mathf.Max(want, heat - 0.012f * Time.deltaTime); me.Heat.Force(heat); hud.GoalSub($"열 {Mathf.RoundToInt(heat * 100)}%"); if (begun && !Radio.Busy) coldAt = Time.time; yield return null;
            }
            if (!Alive) yield break; me.Heat.Force(Cold / 100); me.Heat.Vent(false); Player.CanFire = true; Sound.At("vent_close", me.Center, 0.8f); hud.Big("31%", "이제 된다", 2);
        }
        protected override void Update() { base.Update(); if (!me || Lost) return; if (now == Stage.Cool) me.TakenScale *= 0.5f; if (now >= Stage.Fall) me.TakenScale = 0; }

        // ------------------------------------------------------------ 떨어지는 팔
        public static Quaternion ArmTurn(float degrees) => Quaternion.AngleAxis(degrees, Vector3.Cross(Vector3.up, LeanTo)) * Quaternion.Euler(0, 180, 0);
        /// <summary>팔이 배관 쪽으로 넘어온다. B2의 어깨로 받아 앞으로 밀면 담 밑으로 넘어간다</summary>
        IEnumerator Falling()
        {
            now = Stage.Fall; Player.CanFire = Player.Control = false; Radio.Clear(); Sound.Music(null, 0); boss.Kneel(); hud.Goal("", ""); hud.Point(null, ""); foreach (var p in Pipes) p.Scale = 0; Radio.Say("core2", 5, 30); yield return null; while (Radio.Busy) yield return null; hud.Quiet = true; yield return Show(new HangarStage.Shot(new Vector3(21, 2.4f, -140.5f), new Vector3(13, 5.4f, -156), 62, new Vector3(-1.6f, 0, -1.4f)), Catch(), 1.2f); Player.CanFire = Player.Control = false; var arm = fallen; Radio.Say("armFall", 5, 60);
            hud.Goal("앞으로 계속 밀기", "배관 바깥으로"); Pushing = true; float pressed = -1; bool was = false; var strain = Sound.Loop("servo_loop", me.transform, 0.8f, true); strain.pitch = 0.55f; float lean = 0.12f, spark = 0; push = 0; var stand = me.transform.position; var turn = Quaternion.LookRotation(-LeanTo);
            while (Alive && push < 1)
            {
                float dt = Time.deltaTime; bool on = GameInput.Now.Move.y > 0.3f; push += dt * (on ? 1 / 7f : -1 / 11f); if (on) pressed = Time.time; Held = on; hud.Shove(push, Slip, on); var soles = new[] { me.Rig["AnkleL"].position, me.Rig["AnkleR"].position };
                if (on && !was) { Sound.At("dash", me.Center, 0.7f, 0.7f); CameraRig.Bump(0.3f); foreach (var f in soles) { Fx.Ignite(f, LeanTo); Fx.Dust(f, 2); } } was = on; if (on) foreach (var f in soles) Fx.Jet(f + Vector3.down * 0.2f, LeanTo + Vector3.down * 0.2f, dt * 45); // 누르는 순간 발밑이 터지고 몸이 일어선다. 놓으면 바로 주저앉는다
                if (push < Slip) { Debug.Log($"[CF] 12 밀기 놓침: 마지막 입력 {GameInput.Now.Move}, 앞으로 민 지 {(pressed < 0 ? "한 번도 없음" : $"{Time.time - pressed:0.0}초 지남")}"); Pushing = false; hud.Shove(null); yield return Drop(arm, 24 - 20 * Slip, 74, 0.5f); foreach (var p in Pipes) p.Scale = 1; yield return Lose("failPipe", "배관 위로 떨어졌다", $"{GameInput.Key("forward")} 단추를 놓지 말고 계속 눌러 팔을 밀어내십시오. 화면 가운데 막대가 왼쪽 끝까지 밀리면 놓칩니다."); yield break; }
                float shake = Mathf.Sin(Time.time * 31) * 0.35f + Mathf.Sin(Time.time * 13) * 0.4f; arm.rotation = ArmTurn((push < 0 ? 24 - 20 * push : Mathf.Lerp(24, -9, push)) + shake * (on ? 1 : 0.4f)); me.Warp(stand - LeanTo * (Mathf.Max(0, push) * 1.9f + shake * 0.02f), turn); me.Heat.Force(Mathf.Lerp(0.42f, 1, push)); me.AimPoint = ArmAt + Vector3.up * 6; if (me.Pose.Playing != "Brace") me.Pose.Play("Brace", 1, null, 1, 0.5f); me.Pose.Bear((push < 0 ? 0.6f - push : 0.6f) + (on ? 0 : 0.22f)); strain.volume = (on ? 0.9f : 0.35f) * Settings.Effects; strain.pitch = 0.5f + 0.35f * Mathf.Max(0, push); lean = Mathf.MoveTowards(lean, on ? 0.3f : 0.12f, dt);
                CameraRig.Shake(me.transform.position, lean * 0.1f, 30); if ((spark -= dt) < 0) { spark = on ? 0.09f : 0.3f; var hit = me.Center + Vector3.up * 1.3f - LeanTo * 0.9f; Fx.Impact(hit, LeanTo, Fx.Style.Bullet); Fx.Steam(me.Center + LeanTo, LeanTo + Vector3.up * 0.4f, 1); } hud.GoalSub($"열 {me.Heat.Percent}%"); yield return null;
            }
            Pushing = false; hud.Shove(null); if (!Alive) yield break; Won = true; Destroy(strain.gameObject); hud.Goal("", ""); hud.Hint(""); cam.Close = 0; me.Pose.Cut(0.5f); yield return Drop(arm, -9, -84, 1.1f); while (Radio.Busy) yield return null; me.Heat.Force(1); me.Bow = true; Fx.Shutdown(me); Sound.At("mech_stop", me.Center, 1); yield return new WaitForSeconds(0.6f); Radio.Say("armDone", 5, 30); yield return null; while (Radio.Busy) yield return null; yield return new WaitForSeconds(1);
        }
        const float Slip = -0.55f; /// <summary>지금 밀고 있는 장면인지, 민 정도(-0.55에서 놓치고 1에서 끝난다), 앞으로 누르고 있는지. 자동 시험이 쓴다</summary>
        public bool Pushing { get; private set; } public float Pushed => push; public bool Held { get; private set; } public override GameInput.State Extra => Pushing ? new GameInput.State { Move = Vector2.up } : default;
        Transform fallen;
        /// <summary>무릎 꿇은 R-7의 어깨에서 팔이 떨어져 팔꿈치로 서고, 배관 쪽으로 기우는 것을 카야가 뛰어들어 받는다. 까만 화면으로 가리지 않는다</summary>
        IEnumerator Catch()
        {
            var end = ArmAt + LeanTo * Under; var from = end + new Vector3(15, 0, 1); var way = (end - from).normalized; var face = Quaternion.LookRotation(way); var push_ = Quaternion.LookRotation(-LeanTo); boss.enabled = true; boss.transform.SetPositionAndRotation(Knelt, Quaternion.identity); boss.Kneel(true); boss.Pose(1, true); me.Warp(from, face); me.Heat.Reset(); me.AimPoint = ArmAt + Vector3.up * 6; me.Poised();
            yield return new WaitForSeconds(0.6f); var joint = boss.Arm[0]; Vector3 was = joint.position; var turn = joint.rotation; Fx.Explosion(was, 1.4f); Sound.At("part_break", was, 1, 0.5f); Sound.At("explosion", was, 0.7f, 0.8f); jolt = 0.6f; var arm = fallen = boss.Shed(ArmAt); var r0 = turn * Quaternion.Inverse(joint.localRotation); var p0 = was - r0 * joint.localPosition;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.75f) { arm.SetPositionAndRotation(new Vector3(Mathf.Lerp(p0.x, ArmAt.x, t), Mathf.Lerp(p0.y, ArmAt.y, t * t), Mathf.Lerp(p0.z, ArmAt.z, t)), Quaternion.Slerp(r0, ArmTurn(-7), Mathf.SmoothStep(0, 1, t))); yield return null; }
            arm.SetPositionAndRotation(ArmAt, ArmTurn(-7)); Fx.Slam(ArmAt, 2.6f); Sound.At("fall", ArmAt, 1, 0.6f); jolt = 1; for (int i = 0; i < 8; i++) Fx.Dust(ArmAt + UnityEngine.Random.insideUnitSphere * 3, 3); const float time = 1.7f; bool gone = false, held = false, laid = false; // 팔꿈치로 선 채 멈칫하다가 배관 쪽으로 기운다
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                arm.rotation = ArmTurn(Mathf.Lerp(-7, 24, Mathf.Pow(t / time, 2.6f))); float k = Mathf.InverseLerp(0.3f, time - 0.08f, t); if (k > 0 && !gone) { gone = true; Sound.At("dash", from, 1, 0.9f); Fx.Slam(from, 0.8f); } if (t > time - 0.24f && !held) { held = true; me.Pose.Play("Brace"); } if (!laid && k > 0.3f) { laid = true; LaidGun.Drop(me, end - way * 6 + Vector3.Cross(Vector3.up, way) * 1.8f, way); } // 두 손을 쓰려고 총을 놓는다
                me.Drive(Vector3.Lerp(from, end, Mathf.SmoothStep(0, 1, k)), Quaternion.Slerp(face, push_, k * k), way * (6 * k * (1 - k) * Vector3.Distance(from, end) / (time - 0.38f)), k > 0.02f && k < 0.82f); yield return null;
            }
            me.Drive(end, push_, null); arm.rotation = ArmTurn(24); HitStop.Do(0.13f); jolt = 1; Sound.At("ram_hit", end, 1, 0.55f); Sound.At("fall", end, 0.8f, 0.8f); Fx.Slam(end, 1.6f); var hand = me.Center + Vector3.up * 2 - LeanTo * 0.9f; for (int i = 0; i < 5; i++) Fx.Impact(hand + UnityEngine.Random.insideUnitSphere * 0.6f, LeanTo, Fx.Style.Bullet);
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { arm.rotation = ArmTurn(24 + 3.5f * Mathf.Exp(-4.5f * t) * Mathf.Cos(14 * t)); me.Warp(end + LeanTo * (0.35f * (1 - Mathf.Exp(-7 * t))), push_); yield return null; } cam.Yaw = push_.eulerAngles.y; cam.Pitch = -4; cam.Close = 1;
        }
        IEnumerator Drop(Transform arm, float from, float to, float time)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / time) { arm.rotation = ArmTurn(Mathf.Lerp(from, to, t * t)); yield return null; } arm.rotation = ArmTurn(to); var at = ArmAt + (to > 0 ? LeanTo : -LeanTo) * 5; Fx.Slam(at, 3); Fx.Explosion(at + Vector3.up, 0.8f); for (int i = 0; i < 14; i++) Fx.Dust(at + UnityEngine.Random.insideUnitSphere * 4, 3); Sound.At("fall", at, 1, 0.6f); Sound.At("part_break", at, 1, 0.5f); CameraRig.Shake(at, 0.9f, 60); CameraRig.Thump(at, 0.6f, 50);
        }

        // ------------------------------------------------------------ 스위치
        public static Dictionary<string, HangarStage.Shot> Shots12() => new Dictionary<string, HangarStage.Shot> { ["yard"] = new HangarStage.Shot(new Vector3(31, 12.5f, -90.5f), new Vector3(-9, 5.5f, -150), 64, new Vector3(-1.4f, 0.3f, -0.8f)) };
        /// <summary>남문 기둥의 등. 무대에 붙박이로 놓인 등이라 골라서 끈다</summary>
        void GateOff()
        {
            var at = new Vector3(0, 6, -166); var ours = boss ? boss.transform : null; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional && Flat(l.transform.position - at) < 26 && !(ours && l.transform.IsChildOf(ours)) && !l.transform.IsChildOf(me.transform)) l.enabled = false; var none = new MaterialPropertyBlock(); none.SetColor("_EmissionColor", Color.black);
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (Flat(r.bounds.center - at) > 26 || r.bounds.size.x > 12 || ours && r.transform.IsChildOf(ours) || r.transform.IsChildOf(me.transform)) continue; var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] && m[i].HasProperty("_EmissionColor") && m[i].GetColor("_EmissionColor").maxColorComponent > 0.05f) r.SetPropertyBlock(none, i); }
        }
        IEnumerator Act(string id)
        {
            var view = FindFirstObjectByType<DialogueView>(); string key = GameInput.Key("next");
            if (id == "dark") { /* 하루 종일 떠들던 방송이 아직 울린다. 등과 함께 한꺼번에 끊긴다 */ var air = view.Air = Broadcast.Flat(view.transform, true); air.Set(1, 1.2f); yield return new WaitForSeconds(2.4f); GateOff(); air.Cut(); Sound.Ui("relay", 0.7f); yield return new WaitForSeconds(0.42f); int n = LampRow.I.Steps("grid"); float gap = 0.42f; for (int i = 0; i < n; i++) { if (!System.Array.Exists(LampRow.I.Lamps, l => l.Group == "grid" && l.Order == i)) continue; if (i == n - 1) yield return new WaitForSeconds(1.3f); LampRow.I.Step("grid", i, false); Sound.Ui("relay", Mathf.Lerp(0.65f, 0.2f, i / 9f)); yield return new WaitForSeconds(gap); gap = Mathf.Min(1, gap * 1.1f); } yield return new WaitForSeconds(1.6f); yield break; } // 남문에서 탑 쪽으로, 갈수록 느리게. 마지막 등 앞에서 한 번 멈칫한다
            if (id == "wait") // 표시는 떠 있지만 아직 내리면 안 된다
            {
                float since = Time.unscaledTime; bool said = false; view.Prompt(null, "", $"{key} — 스위치"); while (Time.unscaledTime - since < (said ? 6.5f : 5)) { if (GameInput.Next && !said) { said = true; since = Time.unscaledTime; Sound.Ui("cable", 0.25f); view.Prompt("kaya", "… 아니. 아직. 아직이야.", ""); } yield return null; } view.Prompt(null, "", ""); yield break;
            }
            // 내리는 동안에는 아무 말도 없다. 누르고 있는 만큼 내려오고, 놓으면 그 자리에 멈춘다
            const int last = 32; const float whole = 3.2f; view.Reel("lever", 0, last); view.Prompt(null, "", $"{key} 누르고 있기 — 스위치를 내린다"); float down = 0, still = 0; int click = 0; bool held = false; var creak = Sound.Loop("servo_loop", view.transform, 0.32f, true); creak.pitch = 0.34f; float full = creak.volume; creak.volume = 0;
            while (down < 1)
            {
                bool on = GameInput.Grip; if (on && !held) { Sound.Ambience(null, 0); Sound.Ui("cable", 0.4f); view.Prompt(null, "", ""); } held = on; still = on ? 0 : still + Time.unscaledDeltaTime; if (still > 1.6f && down > 0) view.Prompt(null, "", $"{key} 누르고 있기"); if (on) down += Time.unscaledDeltaTime / whole * Mathf.Lerp(0.8f, 1.5f, down * down); // 무거워서 처음에는 더디고, 반을 넘으면 제 무게로 내려온다
                creak.volume = Mathf.MoveTowards(creak.volume, on ? full : 0, 3 * Time.unscaledDeltaTime); creak.pitch = 0.34f + 0.1f * down; if (down > (click + 1) * 0.24f) { click++; Sound.Ui("step_3", 0.12f); } view.Reel("lever", Mathf.Min(1, down) * last, last); yield return null;
            }
            Destroy(creak.gameObject); Sound.Ui("plug", 1); view.Prompt(null, "", ""); yield return new WaitForSecondsRealtime(0.12f); view.Picture("lever_32"); view.Ready("lever_off"); Sound.Ui("relay", 0.7f); yield return view.Turn(-1, 0.1f); yield return new WaitForSecondsRealtime(1.9f);
        }
        IEnumerator Win() { now = Stage.Order; Won = true; Record(); Game.Last.Guarded = new[] { ("온수 배관", $"{Mathf.RoundToInt(Pipes.Min(p => p.Ratio) * 100)}%"), ("조종실", "여섯 명 모두 무사") }; yield return Talk("order", Shots12, Act, true); now = Stage.Done; Game.Hangar(Game.HangarPart.After, Story.Now.Back); }
    }
}
