using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 1번 미션 「첫 출근」: 걷기 → 부스트 → 표적 셋과 장전 → 오름대 → 수리 구역을 하나씩 배우고, 정비고 앞에서 R-21 둘을 돌려보낸다.
    /// 배우는 동안에는 지지 않는다. 정비고 문이 뚫리면 실패한다.
    /// </summary>
    public sealed class Mission01 : Mission
    {
        public Board[] Boards; // 장면을 만들 때 꺼 둔 채로 놓는다
        public static readonly Vector3 Yard = new Vector3(0, 0, 16), Step_ = new Vector3(14.5f, 0, 65);
        enum Stage { Move, Boost, Target, Climb, Repair, Fight }
        Stage now; Rack gate; Vector3 to; float seen; bool looked; EnemyPilot spy; readonly List<EnemyPilot> foes = new List<EnemyPilot>();
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Fight; protected override string MechTip => "팔이나 다리를 노리면 적이 빨리 물러납니다. 체력이 낮으면 서쪽 초록 원에서 고칠 수 있습니다.";
        public override Vector3? Errand => now == Stage.Fight ? Yard : now == Stage.Climb ? (me.transform.position.y > 6 ? to : Step_) : to;
        Board Next => Boards.FirstOrDefault(b => !b.Destroyed);
        public override Vector3? BotLook => now == Stage.Target && Flat(me.transform.position - to) < 9 && Next ? Next.Aim : (Vector3?)null;
        public override GameInput.State Extra
        {
            get
            {
                var s = new GameInput.State(); if (now == Stage.Target && !Next) s.Vent = true; if (now != Stage.Climb || Flat(me.transform.position - Step_) > 6 && me.Grounded) return s;
                s.Jump = me.Grounded && Time.frameCount % 20 == 0; s.Hover = me.transform.position.y < 11; var d = Quaternion.Euler(0, -cam.Yaw, 0) * Vector3.right; s.Move = me.transform.position.y > 9.2f ? new Vector2(d.x, d.z) : Vector2.zero; return s;
            }
        }

        IEnumerator Start()
        {
            marks = MapMarkers.I; Nav.Build(new Bounds(new Vector3(0, 12, 60), new Vector3(110, 60, 170))); bool fresh = Game.Checkpoint != "wave1"; var start = marks.One("start");
            gate = Rack.At("정비고 문", new Bounds(new Vector3(0, 6, -11), new Vector3(24, 12, 4)), Balance.EarlyOf("Gate")); gate.Scale = Settings.Difficulty.Generator; gate.OnDestroyed += () => StartCoroutine(Lose("failGate", "정비고가 뚫렸다", "정비고 쪽으로 가는 적부터 다리를 쏘십시오. 다리가 부서지면 걷지 못합니다.")); gate.enabled = !fresh;
            Enter(start.At + Vector3.up * 0.1f + (fresh ? Vector3.zero : Vector3.forward * 10), start.Look, fresh); var post = marks.One("ally"); var b1 = Instantiate(GameAssets.Prefab("B1_S"), post.At + Vector3.up * 0.1f, post.Look); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0;
            View(0); Sound.Ambience("wind_loop", 0.3f); while (Game.Busy) yield return null; began = Time.time; if (fresh) { yield return Train(); if (!Alive) yield break; } yield return Raid();
        }

        void Task(Stage s, string goal, string sub, Vector3 at, string name, string radio) { now = s; to = at; hud.Goal(goal, sub); hud.Point(at + Vector3.up * 2, name); Guide(s.ToString(), radio); }
        /// <summary>그 단계에서만 쓸모 있는 안내. 먼저 끝내면 지난 안내는 버린다</summary>
        void Guide(string step, string radio, float stale = 40) { if (Radio.Step != step) Radio.Next(step); Radio.Say(radio, 2, stale, false, null, step); }
        /// <summary>해냈다. 그 자리에 체크를 띄우고 다음 목표는 기다리지 않는다</summary>
        void Done(string name) { hud.Check(to + Vector3.up * 2, name); Sound.Ui("ready", 0.55f); }
        bool Near(float r) => Flat(me.transform.position - to) < r;
        IEnumerator Train()
        {
            Player.CanFire = false; hud.Big("01  첫 출근", Story.Now.Place, 3.6f); yield return new WaitForSeconds(1.2f);
            Task(Stage.Move, "노란 표시까지 걷는다", "", marks.One("move").At, "여기까지", "move"); while (!Near(4.5f)) { hud.Hint($"{GameInput.Key("move")} 걷기 · {GameInput.Key("look")} 둘러보기", 0.4f); yield return null; } Done("도착");
            Task(Stage.Boost, "흰 선까지 부스트로 간다", "파란 막대가 전기다", marks.One("boost").At, "흰 선", "boost"); while (!Near(6)) { hud.Hint($"{GameInput.Key("dash")} 누르고 있으면 부스트 · {GameInput.Key("roll")} 구르기", 0.4f); yield return null; } Done("흰 선");
            Player.CanFire = true; foreach (var b in Boards) b.gameObject.SetActive(true); int shots = 0, loads = 0; Player.OnShot += (p, k) => shots++; Player.OnReload += () => loads++; Task(Stage.Target, "표적 셋을 쏜다", "", marks.One("boost").At + new Vector3(0, 0, 4), null, "target"); hud.Point(null, "");
            while (Next) { int left = Boards.Count(b => !b.Destroyed); hud.Goal("표적 셋을 쏜다", $"남은 표적 {left}"); if (left < 3) Guide(nameof(Stage.Target), "hit", 20); hud.Hint($"{GameInput.Key("fire")} 저격총 · {GameInput.Key("aim")} 누르고 있으면 정조준", 0.4f); yield return null; }
            hud.Goal("탄창을 간다", $"{GameInput.Key("vent")}"); Guide("Reload", "reload", 30); while (loads == 0) { hud.Hint($"{GameInput.Key("vent")} 장전 — 탄창은 열 발이다", 0.4f); yield return null; }
            Task(Stage.Climb, "오름대 위로 올라간다", "뛴 다음 누르고 있으면 떠오른다", marks.One("platform").At, "오름대", "platform"); float high = 0; while (!(Near(8.5f) && me.Grounded && me.transform.position.y > 8)) { hud.Hint($"{GameInput.Key("jump")} 뛰기 · 누르고 있으면 뜬다", 0.4f); high = me.Grounded ? high : Mathf.Max(high, me.transform.position.y); if (high > 5 && me.Grounded && me.transform.position.y < 1) { high = 0; Guide(nameof(Stage.Climb), "fall", 6); } yield return null; }
            Done("오름대"); Task(Stage.Repair, "수리 구역에 선다", "서쪽 초록 원", RepairZone.I.transform.position, "수리 구역", "repair"); float stood = 0; while (stood < 2.5f) { stood = Player.InRepair ? stood + Time.deltaTime : 0; hud.Hint("초록 원 안에 서 있으면 체력과 부서진 팔다리가 돌아온다", 0.4f); yield return null; }
            Done("수리 끝"); hud.Point(null, ""); hud.Hint(""); hud.Goal("훈련 끝", ""); Radio.Next("Done"); Radio.Say("done", 2, 60); // 습격은 이 무전이 끝나야 시작한다. 하던 말을 끊지 않으려고 급하기는 앞의 안내와 같다
            yield return new WaitForSeconds(3); foreach (var b in Boards) b.enabled = false; while (Radio.Busy) yield return null; KeepAt("wave1");
        }

        IEnumerator Raid()
        {
            now = Stage.Fight; foreach (var b in Boards) b.enabled = false; Player.CanFire = true; gate.enabled = true; hud.Wards.Clear(); hud.Wards.Add(gate); ally.Active = true; enemySeen = true; Sound.Music("music_battle", 0.55f); hud.Big("훈련 끝", "정비고 앞을 지킨다", 3); Radio.Say("wave1", 3, 20); hud.Hint($"{GameInput.Key("focus")} 겨눈 적의 다리를 세아가 친다 · {GameInput.Key("roll")} 구르기 · {GameInput.Key("swap")} 칼 전환 후 {GameInput.Key("saber")} 이어 베면 얼마 남지 않은 적을 바로 끝낸다", 9); hud.Point(Yard + Vector3.up * 2, "정비고 앞");
            var from = marks.All("wave1"); var hold = marks.All("hold"); StartCoroutine(Later(10, () => $"{GameInput.Key("missile")} 누르고 있으면 적을 하나씩 잡는다 · 놓으면 다연장 미사일이 나간다")); yield return Send(foes, new Foe("R21", from[0], hold[0].At), new Foe("R21", from[1], hold[1].At, true)); Horde(foes, 2, from[0], from[1]); foreach (var e in foes) e.Mech.OnBreak += (z, d) => Radio.Say("part", 2, 8); float t0 = Time.time, whole = foes.Sum(e => e.Mech.MaxHP);
            while (Alive)
            {
                var left = Left(foes); hud.Goal("적을 정비고에서 떼어 놓는다", $"R-21 {left.Count}"); if (left.Count == 0) break; if (Flat(me.transform.position - Yard) < 14) hud.Point(null, ""); float hp = left.Sum(e => e.Mech.HP) / whole;
                if (left.Any(e => Vector3.Distance(e.transform.position, me.transform.position) < 17)) Radio.Say("near", 2, 5);
                if (!looked && (hp < 0.72f || Time.time > t0 + 32)) { looked = true; spy = left.OrderByDescending(e => e.Mech.HP).First(); spy.Active = false; spy.Mech.Wish = Vector3.zero; seen = Time.time; Radio.Say("look", 4, 8); }
                if (spy && !spy.Active) { var d = new Vector3(0, 0, -8) - spy.transform.position; spy.Mech.Facing = d; spy.Mech.AimPoint = spy.Mech.Center + d.normalized * 30; spy.Mech.Pose.Aiming = false; if (Time.time > seen + 4) spy.Active = true; }
                if (looked && Time.time > seen + 6 && (hp < 0.48f || Time.time > t0 + 100)) break; yield return null;
            }
            if (!Alive) yield break; int gone = 0; var end = marks.All("wave1"); foreach (var e in Left(foes)) { e.Active = true; e.Mech.Heal(0, 200); e.Leave = end[gone++ % end.Count].At + Vector3.forward * 6; } yield return Finish(gone > 0 ? "leave" : "leave2", "물러났다", "정비고를 지켰다");
        }
    }
}
