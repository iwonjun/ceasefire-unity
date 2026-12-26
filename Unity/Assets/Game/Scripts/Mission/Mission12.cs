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
                if (now == Stage.Prep) { foreach (var s in marks.All("approach")) if (s.At.z < me.transform.position.z - 3) return s.At; return new Vector3(-13, 0, -98); }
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
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "boss" && from != "half"; Nav.Build(new Bounds(new Vector3(0, 12, -100), new Vector3(150, 60, 190))); path = marks.All("bossPath").Select(s => s.At).ToArray(); covers = marks.All("cover").Select(s => s.At).ToArray();
            foreach (var p in Pipes) { p.Setup((float)Balance.R7["Pipe"][Settings.DifficultyIndex]); p.OnHurt += () => { Radio.Say("pipe", 5, 3, true); hud.Hint("뒤가 배관이다 — 낮게 쏘지 않는다", 3); }; p.OnDestroyed += () => StartCoroutine(Lose("failPipe", "온수 배관 파손", "배관은 남쪽 담을 따라 있습니다. R-7의 가슴은 높은 곳에 있으니, 덧문이 열렸을 때만 위를 보고 쏘십시오.")); }
            bridge = (float)Balance.R7["Bridge"][Settings.DifficultyIndex]; var start = marks.One("start"); Enter(fresh ? start.At + Vector3.up * 0.2f : new Vector3(-13, 0.2f, -98), Quaternion.Euler(0, 180, 0), fresh); View(180); Sound.Ambience("wind_loop", 0.45f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Prep(); if (!Alive) yield break; yield return Escort(); if (!Alive) yield break; KeepAt("boss"); }
            yield return Gate(from == "half"); if (!Alive) yield break; if (from != "half") { yield return Heart(0); if (!Alive) yield break; yield return Cool(); if (!Alive) yield break; KeepAt("half"); }
            yield return Heart(1); if (!Alive) yield break; yield return Falling(); if (Alive) yield return Win();
        }
        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("남쪽 마당으로 나간다"); Radio.Say("prep", 1, 20); while (Alive && me.transform.position.z > -84) { foreach (var s in marks.All("approach")) if (s.At.z < me.transform.position.z - 3) { hud.Point(s.At, "남쪽 마당"); break; } yield return null; } hud.Point(null, "");
        }
        IEnumerator Escort()
        {
            now = Stage.Escort; Sound.Music("music_battle", 0.55f); hud.Big("호위대", "다섯 기", 3); hud.Goal("호위 다섯을 멈춘다"); Radio.Say("wave1", 3, 15); var at = marks.All("wave1"); string[] id = { "R21", "R21", "R24", "R22", "R21" }; StartCoroutine(Send(escort, at.Take(5).Select((s, i) => new Foe(id[i], s, null, i < 2)).ToArray())); yield return new WaitForSeconds(2.5f); enemySeen = true; while (Alive && Left(escort).Count > 0) { hud.GoalSub($"남은 적 {Left(escort).Count}"); yield return null; }
            if (!Alive) yield break; Radio.Say("clear1", 3, 20); Sound.Music(null, 0); yield return new WaitForSeconds(1.5f);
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
            boss.OnArmour += () => hud.Hint(boss.Open ? "장갑이 막았다 — 열린 가슴의 코어를 쏜다" : "장갑이 막았다 — 공격할 때 가슴이 열린다", 2); boss.OnBridge += a => { if (Over) return; bridge -= a; hud.Hint("조종실이다 — 쏘지 않기로 약속했다", 3); if (bridge <= 0) StartCoroutine(Lose("failDorn", "약속을 어겼다", "머리 위의 창이 있는 곳이 조종실입니다. 그 아래, 가슴의 열린 코어만 쏘십시오.")); };
            boss.Mech.OnHurt += (d, z, a) => { if (d.From != me || z != Zone.ArmR && z != Zone.ArmL) return; hud.Hit(false, true); weakHits++; if (now == Stage.Right && !talked && boss.Left < 0.55f) { talked = true; Radio.Say("talk", 2, 40); } }; boss.OnCore += (i, d) => hud.Hit(true);
        }
        int weakHits;
        IEnumerator Heart(int side)
        {
            now = side == 0 ? Stage.Right : Stage.Left; if (side == 0) { hud.Big("R-7 모노리스", "회랑군 사령관 헬가 도른", 4); Radio.Say("boss", 3, 30); } boss.Calm = side == 0 ? 1 : 0.8f; Sound.Music("music_fortress", 0.72f); hud.Goal(side == 0 ? "오른쪽 코어를 멈춘다" : "왼쪽 코어를 멈춘다", "공격할 때 가슴이 열린다"); yield return new WaitForSeconds(side == 0 ? 3 : 1); boss.Active = true; Player.CanFire = true;
            while (Alive && boss.Now == side) { hud.GoalSub(boss.Open ? "지금이다 — 열린 코어" : "조종실과 배관은 쏘지 않는다"); yield return null; }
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
            now = Stage.Fall; Player.CanFire = Player.Control = false; Radio.Clear(); Sound.Music(null, 0); boss.Kneel(); hud.Goal("", ""); hud.Point(null, ""); foreach (var p in Pipes) p.Scale = 0; Radio.Say("core2", 5, 30); yield return null; while (Radio.Busy) yield return null; Sound.At("part_break", boss.Arm[0].position, 1, 0.6f); yield return Game.Shade(1, 0.35f);
            boss.enabled = true; boss.transform.SetPositionAndRotation(Knelt, Quaternion.identity); boss.Kneel(true); boss.Pose(1, true); var arm = boss.Shed(ArmAt); arm.rotation = ArmTurn(24); Hold(ArmAt + LeanTo * Under, Quaternion.LookRotation(-LeanTo)); cam.Snap(); me.Heat.Reset(); Radio.Say("armFall", 5, 60); yield return Game.Shade(0, 0.35f); CameraRig.Shake(ArmAt, 0.8f, 60); Sound.At("fall", ArmAt, 1, 0.7f);
            hud.Goal("팔을 밀어낸다", "배관 바깥으로"); var strain = Sound.Loop("servo_loop", me.transform, 0.8f, true); strain.pitch = 0.55f; float lean = 0.12f, spark = 0; push = 0; var stand = me.transform.position; var turn = Quaternion.LookRotation(-LeanTo);
            while (Alive && push < 1)
            {
                float dt = Time.deltaTime; bool on = GameInput.Now.Move.y > 0.3f; push += dt * (on ? 1 / 7f : -1 / 11f); if (push < -0.55f) { yield return Drop(arm, 24 + 20 * 0.55f, 74, 0.5f); foreach (var p in Pipes) p.Scale = 1; yield return Lose("failPipe", "배관 위로 떨어졌다", $"{GameInput.Key("move")}의 앞쪽을 계속 눌러 팔을 밀어내십시오."); yield break; }
                float shake = Mathf.Sin(Time.time * 31) * 0.35f + Mathf.Sin(Time.time * 13) * 0.4f; arm.rotation = ArmTurn((push < 0 ? 24 - 20 * push : Mathf.Lerp(24, -9, push)) + shake * (on ? 1 : 0.4f)); me.Warp(stand - LeanTo * (Mathf.Max(0, push) * 1.9f + shake * 0.02f), turn); me.Heat.Force(Mathf.Lerp(0.42f, 1, push)); me.AimPoint = ArmAt + Vector3.up * 6; strain.volume = (on ? 0.9f : 0.35f) * Settings.Effects; strain.pitch = 0.5f + 0.35f * Mathf.Max(0, push); lean = Mathf.MoveTowards(lean, on ? 0.3f : 0.12f, dt);
                CameraRig.Shake(me.transform.position, lean * 0.1f, 30); if ((spark -= dt) < 0) { spark = on ? 0.09f : 0.3f; var hit = me.Center + Vector3.up * 1.3f - LeanTo * 0.9f; Fx.Impact(hit, LeanTo, Fx.Style.Bullet); Fx.Steam(me.Center + LeanTo, LeanTo + Vector3.up * 0.4f, 1); } hud.Hint($"{GameInput.Key("move")} — 앞으로 민다", 0.3f); hud.GoalSub($"열 {me.Heat.Percent}%"); yield return null;
            }
            if (!Alive) yield break; Won = true; Destroy(strain.gameObject); hud.Goal("", ""); hud.Hint(""); yield return Drop(arm, -9, -84, 1.1f); while (Radio.Busy) yield return null; me.Heat.Force(1); me.Bow = true; Fx.Shutdown(me); Sound.At("mech_stop", me.Center, 1); yield return new WaitForSeconds(0.6f); Radio.Say("armDone", 5, 30); yield return null; while (Radio.Busy) yield return null; yield return new WaitForSeconds(1);
        }
        IEnumerator Drop(Transform arm, float from, float to, float time)
        {
            for (float t = 0; t < 1; t += Time.deltaTime / time) { arm.rotation = ArmTurn(Mathf.Lerp(from, to, t * t)); yield return null; } arm.rotation = ArmTurn(to); var at = ArmAt + (to > 0 ? LeanTo : -LeanTo) * 5; Fx.Slam(at, 3); Fx.Explosion(at + Vector3.up, 0.8f); for (int i = 0; i < 14; i++) Fx.Dust(at + UnityEngine.Random.insideUnitSphere * 4, 3); Sound.At("fall", at, 1, 0.6f); Sound.At("part_break", at, 1, 0.5f); CameraRig.Shake(at, 0.9f, 60); CameraRig.Thump(at, 0.6f, 50);
        }

        // ------------------------------------------------------------ 스위치
        public static Dictionary<string, HangarStage.Shot> Shots12() => new Dictionary<string, HangarStage.Shot> { ["yard"] = new HangarStage.Shot(new Vector3(31, 12.5f, -90.5f), new Vector3(-9, 5.5f, -150), 64, new Vector3(-1.4f, 0.3f, -0.8f)) };
        IEnumerator Act(string id)
        {
            var view = FindFirstObjectByType<DialogueView>(); string key = GameInput.Key("next");
            if (id == "dark") { yield return new WaitForSeconds(0.8f); LampRow.I.Run("grid", false, 0.42f, i => Sound.Ui("relay", Mathf.Lerp(0.65f, 0.2f, i / 9f))); yield return new WaitForSeconds(2.2f); yield break; }
            if (id == "wait") // 표시는 떠 있지만 아직 내리면 안 된다
            {
                float since = Time.unscaledTime; bool said = false; view.Prompt(null, "", $"{key} — 스위치"); while (Time.unscaledTime - since < (said ? 6.5f : 5)) { if (GameInput.Next && !said) { said = true; since = Time.unscaledTime; Sound.Ui("cable", 0.25f); view.Prompt("kaya", "… 아니. 아직. 아직이야.", ""); } yield return null; } view.Prompt(null, "", ""); yield break;
            }
            // 내리는 동안에는 아무 말도 없다
            view.Picture("lever_0"); view.Prompt(null, "", $"{key} — 스위치를 내린다"); while (!GameInput.Next) yield return null; view.Prompt(null, "", ""); Sound.Ambience(null, 0); Sound.Ui("cable", 0.5f); for (int i = 1; i <= 8; i++) { yield return new WaitForSecondsRealtime(Mathf.Lerp(0.24f, 0.07f, i / 8f)); view.Picture("lever_" + i); } Sound.Ui("plug", 1); yield return new WaitForSecondsRealtime(1.6f);
        }
        IEnumerator Win() { now = Stage.Order; Won = true; Record(); Game.Last.Guarded = new[] { ("온수 배관", $"{Mathf.RoundToInt(Pipes.Min(p => p.Ratio) * 100)}%"), ("조종실", "여섯 명 모두 무사") }; yield return Talk("order", Shots12, Act, true); now = Stage.Done; Game.Hangar(Game.HangarPart.After, Story.Now.Back); }
    }
}
