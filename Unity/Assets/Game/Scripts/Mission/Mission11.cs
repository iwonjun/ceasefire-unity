using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 11번 미션 「송출」: 중계소에서 송출 차량, 발전기, 접시 안테나를 지킨다. 서쪽 터널로 확인반이, 동쪽 비탈로 소각대가 온다. 둘은 서로도 싸운다.
    /// 세아가 돌아와 코드를 부르면 12분짜리 송출이 시작된다. 이야기의 12분은 실제로는 4분 남짓이고, 중요한 말이 나오는 동안은 천천히 간다. 셋 가운데 하나라도 부서지면 실패다.
    /// </summary>
    public sealed class Mission11 : Mission
    {
        public const float Whole = 720, Pace = 3; public static readonly Vector3 SeaAt = new Vector3(3.6f, 12.1f, -4.6f), RivalAt = new Vector3(5, 0, 37), Watch_ = new Vector3(2.2f, 12.1f, 9.8f);
        enum Stage { Prep, Hold, Code, Send, Stand, Last, Done }
        Stage now; Broadcast horns; Rack van, power, dish; float clock, thunder; bool here; readonly List<EnemyPilot> foes = new List<EnemyPilot>(); GameObject[] north; int sent;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Hold || now == Stage.Send || now == Stage.Last; protected override string MechTip => "초록 원에서 기체를 고칠 수 있습니다. 확인반과 소각대는 서로도 쏩니다. 둘이 붙어 있을 때는 끼어들지 말고 남은 쪽을 치십시오.";
        public override Vector3? Errand => Flat(me.transform.position - new Vector3(0, 12, 0)) > 14 ? new Vector3(0, 12, 0) : (Vector3?)null; public override string Note => $"송출 {clock / 60:0.0}분 {string.Join(" ", foes.Where(e => e && !e.Mech.Stopped).Select(e => e.Spec.Id))}";

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "send" && from != "half"; Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(290, 70, 200))); var hard = Settings.Difficulty.Generator;
            van = Rack.Take("Transmit_Trailer", "송출 차량", Balance.RelayOf("Van")); power = Rack.Take("Transmit_Generator", "발전기", Balance.RelayOf("Generator")); dish = Rack.Take("Transmit_Dish", "접시 안테나", Balance.RelayOf("Dish"));
            foreach (var (w, id) in new[] { (van, "van"), (power, "gen"), (dish, "dish") }) { w.Scale = hard; w.Repair = Balance.RelayOf("Repair") / Mathf.Max(0.5f, hard); w.OnHurt += () => { if (w.Ratio < 0.5f) Radio.Say(id, 4, 6); }; w.OnDestroyed += () => StartCoroutine(Lose("failSend", w.Label + " 파손", "셋 가운데 가장 많이 맞은 것부터 막으십시오. 맞지 않는 동안에는 마르타가 고칩니다.")); if (!fresh && Settings.Save.checkpoint == from) w.Set(0.8f); }
            var start = marks.One("start"); Enter(start.At + Vector3.up * 0.2f, start.Look, fresh); Player.Tanks = 0; if (!fresh) Sea(); horns = Broadcast.Tower(transform); horns.Set(fresh ? 0.5f : 0.06f); View(90); Sound.Ambience("wind_loop", 0.5f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Prep(); if (!Alive) yield break; yield return Hold_(); if (!Alive) yield break; yield return Code(); if (!Alive) yield break; }
            if (from != "half") { yield return Send_(0, 300, new[] { (12f, "A", 2), (95f, "B", 2), (200f, "H", 1), (215f, "A", 1) }, new[] { (4f, "t0"), (120f, "t2") }); if (!Alive) yield break; yield return Stand_(); if (!Alive) yield break; }
            yield return Send_(300, 612, new[] { (320f, "A", 2), (440f, "B", 2), (520f, "A", 1) }, new[] { (420f, "t7"), (510f, "t8"), (600f, "t10") }); if (!Alive) yield break; yield return Final(); if (Alive) yield return Win();
        }
        /// <summary>세아의 2번기. 단말 창 앞에 서서 쏜다</summary>
        void Sea() { here = true; var b = Instantiate(GameAssets.Prefab("B1_S"), SeaAt, Quaternion.Euler(0, 40, 0)); b.name = "B1_Sea"; ally = b.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0; ally.Active = true; }
        /// <summary>셋 가운데 방금 맞은 것을 가리킨다. 화면 밖이면 가장자리에 걸린다</summary>
        protected override void Update()
        {
            base.Update(); if (!hud || !van || Talking || Over) return; Rack worst = null; if (Fighting) foreach (var w in new[] { van, power, dish }) if (Time.time - w.LastHurt < 3 && (!worst || w.Ratio < worst.Ratio)) worst = w; bool on = worst; if (on) hud.Point(worst.Aim, $"{worst.Label} {Mathf.CeilToInt(worst.Ratio * 100)}%"); else if (pointed) hud.Point(null, ""); pointed = on;
        }
        bool pointed;
        protected override void OnAimed(EnemyPilot e) { }
        Foe From(string road, int i, bool hunts) { var s = marks.All(road == "A" ? "waveA" : "waveB")[i % 4]; string id = road == "A" ? "B1I" : road == "H" ? "R22" : "R21B"; return new Foe(id, s, road == "A" ? new Vector3(-34 + 7 * (i % 2), 12, i % 2 == 0 ? 3 : -3) : new Vector3(33, 12, i % 2 == 0 ? 3 : -3), hunts); }
        IEnumerator Wave(string road, int count) { for (int i = 0; i < count && Left(foes).Count < 6; i++) yield return Send(foes, From(road, sent++, i == 0)); }

        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("차량, 발전기, 접시를 지킨다", "서쪽 터널과 동쪽 비탈"); Radio.Say("prep", 1, 20); yield return new WaitForSeconds(3); hud.Hint("셋 가운데 하나라도 부서지면 처음부터다. 가운데의 초록 원에서 고칠 수 있다", 7); while (Radio.Busy && Alive) yield return null;
        }
        IEnumerator Hold_()
        {
            now = Stage.Hold; Sound.Music("music_battle", 0.55f); hud.Big("양쪽에서 온다", "서쪽은 확인반, 동쪽은 소각대", 3); Radio.Say("waveA", 3, 15); yield return Wave("A", 2); enemySeen = true; Radio.Say("waveB", 2, 25); yield return new WaitForSeconds(2); yield return Wave("B", 2); Horde(foes, 2, marks.All("waveB").ToArray()); float from = Time.time;
            while (Alive)
            {
                var left = Left(foes); hud.Goal("셋을 지킨다", $"남은 적 {left.Count}"); if (left.Any(a => left.Any(b => Mech.Foes(a.Mech, b.Mech) && Vector3.Distance(a.transform.position, b.transform.position) < 34))) Radio.Say("cross", 1, 12); float t = Time.time - from; if (left.Count <= 1 && t > 14 && !Radio.Busy || t > 80) break; yield return null;
            }
        }
        IEnumerator Code()
        {
            now = Stage.Code; Sea(); var prey = Left(foes).OrderBy(e => Vector3.Distance(e.transform.position, power.transform.position)).FirstOrDefault(); if (prey) { var muzzle = ally.Mech.Rig.Muzzle.position; var at = prey.Mech.Center + Vector3.down * 1.4f; Fx.Beam(muzzle, at, Fx.Style.Ally); ally.Mech.Pose.Fire("Marksman"); prey.Mech.Hurt(Zone.Legs, new Damage { Amount = 9999, From = ally.Mech, Point = at, Dir = (at - muzzle).normalized, PartScale = 1 }); } Sound.At("gun_fire", SeaAt, 1, 0.62f);
            Radio.Say("sea", 4, 30); hud.Big("2번기", "세아 반", 3); hud.Goal("코드를 부르는 동안 버틴다"); Sound.Music("music_tension", 0.45f); yield return null; while (Alive && Radio.Busy) yield return null; if (!Alive) yield break; hud.Goal("코드 입력", "숫자 열두 개"); for (int i = 0; i < 12 && Alive; i++) { Sound.Ui("signal", 0.4f); hud.GoalSub(string.Join(" ", Enumerable.Range(0, 12).Select(k => k <= i ? "■" : "·"))); yield return new WaitForSeconds(0.32f); } Sound.Ui("ready", 0.8f); KeepAt("send");
        }
        /// <summary>이야기의 시계를 돌리며 정한 때에 적과 말을 내보낸다</summary>
        IEnumerator Send_(float from, float to, (float At, string Road, int Count)[] waves, (float At, string Id)[] words)
        {
            now = Stage.Send; horns.Set(0.06f, 0.3f); clock = from; int w = 0, r = 0; Sound.Music("music_sorrow", 0.6f); if (from == 0) hud.Big("송출 시작", "12분", 3); hud.Hint("중요한 말이 나오는 동안에도 적은 온다", 0.1f);
            while (Alive && (clock < to || Radio.Busy))
            {
                float next = r < words.Length ? words[r].At : to; float pace = Radio.Busy && next - clock < 24 ? 0.25f : Pace; clock = Mathf.Min(clock + pace * Time.deltaTime, to);
                if (r < words.Length && clock >= words[r].At) { var id = words[r++].Id; Radio.Say(id, 3, 40); if (id == "t8") { StartCoroutine(Shell()); StartCoroutine(Carry_()); } } if (w < waves.Length && clock >= waves[w].At) { var x = waves[w++]; StartCoroutine(Wave(x.Road, x.Count)); } Show_(); yield return null;
            }
        }
        void Show_() { hud.Goal("송출이 끝날 때까지 지킨다", $"송출 {Mathf.FloorToInt(clock / 60)}분 {Mathf.FloorToInt(clock % 60):00}초 / 12분 · {Mathf.RoundToInt(clock / Whole * 100)}%"); }
        /// <summary>카야의 고백을 들은 고개 수비대가 통신실 뒤에서 나와 접시를 둘러선다. 사람은 보이지 않고 등불 넷만 보인다. 카메라는 건드리지 않고, 가까이 있을 때만 돌아볼 자리를 알려 준다</summary>
        IEnumerator Carry_()
        {
            while (Alive && !(Radio.On == "t8" && Radio.Current != null && Radio.Current.Who == "guard")) { if (Radio.Said("t10")) yield break; yield return null; } if (!Alive) yield break; var at = dish.Aim; at.y = 12; var lamps = new List<Torch>(); var ring = new[] { new Vector3(-2.7f, 0, 2.2f), new Vector3(0.7f, 0, 3.3f), new Vector3(3.2f, 0, 1.1f), new Vector3(2.9f, 0, -2.1f) };
            for (int i = 0; i < 4; i++) { var t = Torch.Put(new Vector3(-0.5f + 1.3f * i, 12, -12.8f), transform); t.Walk(3.1f, at + Vector3.up * 2.4f, new Vector3(-5, 12, -11.6f), new Vector3(-4.7f, 12, -6.6f + 0.8f * (3 - i)), at + ring[i]); lamps.Add(t); yield return new WaitForSeconds(0.15f); }
            for (float t = 0; t < 7 && Alive && lamps.Exists(l => !l.There); t += Time.deltaTime) yield return null; if (!Alive || Flat(me.transform.position - at) > 45) yield break; hud.Behind(at + Vector3.up * 2, "접시를 등불이 둘러쌌다"); float seen = 0; for (float t = 0; t < 7 && seen < 1.4f && Alive; t += Time.deltaTime) { if (cam.Looking) seen += Time.deltaTime; yield return null; } hud.Behind(null);
        }
        IEnumerator Shell() { yield return new WaitForSeconds(9); if (Over) yield break; var at = van.transform.position + new Vector3(4, -1.5f, -7); Fx.Explosion(at, 1.6f); Sound.At("explosion", at, 1); CameraRig.Shake(at, 0.7f, 60); }

        /// <summary>5분. 추격중대가 비탈에서 멈춘다. 그동안 다른 적은 움직이지 않는다</summary>
        IEnumerator Stand_()
        {
            now = Stage.Stand; foreach (var e in Left(foes)) e.Active = false; yield return Talk("stand", North, Act); foreach (var g in north) Destroy(g); foreach (var e in Left(foes)) e.Active = true; KeepAt("half"); clock = 300; hud.Big("추격중대가 돌아간다", "송출은 이어진다", 3);
        }
        Dictionary<string, HangarStage.Shot> North() { Hold(Watch_, Quaternion.Euler(0, 0, 0)); north = Company().ToArray(); north[0].GetComponent<MechPose>().Frozen = 0.5f; return Shots11(north[0].transform, me.transform); }
        /// <summary>대본의 do. fold는 R-9가 칼을 접고, leave는 추격중대가 돌아서서 비탈을 올라간다</summary>
        IEnumerator Act(string id)
        {
            var pose = north.Select(g => g.GetComponent<MechPose>()).ToArray(); if (id == "fold") { yield return new WaitForSeconds(1.2f); Sound.At("vent_close", north[0].transform.position, 0.6f); for (float t = 0.5f; t < MechPose.SwingEnd; t += Time.deltaTime * 0.32f) { pose[0].Frozen = t; yield return null; } pose[0].Frozen = -1; yield return new WaitForSeconds(1.2f); yield break; }
            for (float t = 0; t < 7.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < north.Length; i++) { float mine = t - (i == 0 ? 1.5f : i * 0.24f), turn = Mathf.SmoothStep(0, 1, mine / 2.2f), pace = 2.9f * Mathf.Clamp01((mine - 2) / 0.9f); var g = north[i].transform; var way = Quaternion.Euler(0, 180 + 176 * turn, 0); var p = g.position + way * Vector3.forward * (pace * Time.deltaTime); if (Physics.Raycast(new Vector3(p.x, 40, p.z), Vector3.down, out var h, 60, Layers.WorldMask)) p.y = Mathf.MoveTowards(g.position.y, h.point.y + 0.05f, 2 * Time.deltaTime); g.SetPositionAndRotation(p, way); pose[i].Velocity = way * Vector3.forward * pace; } yield return null;
            }
            foreach (var p in pose) p.Velocity = Vector3.zero;
        }
        /// <summary>비탈 중간의 R-9와 뒤에 선 다섯</summary>
        public static IEnumerable<GameObject> Company()
        {
            Vector3 Ground(float x, float z) => Physics.Raycast(new Vector3(x, 40, z), Vector3.down, out var h, 60, Layers.WorldMask) ? h.point : new Vector3(x, 0, z); GameObject Stand(string id, float x, float z) { var g = Instantiate(GameAssets.Prefab(id), Ground(x, z) + Vector3.up * 0.05f, Quaternion.Euler(0, 180, 0)); g.SetActive(true); if (g.TryGetComponent<CharacterController>(out var c)) c.enabled = false; return g; }
            yield return Stand("R9", RivalAt.x, RivalAt.z); for (int i = 0; i < 5; i++) yield return Stand("R21", RivalAt.x + (i - 2) * 5.2f + (i % 2) * 0.9f, RivalAt.z + 9 + (i % 2) * 4);
        }
        public static Dictionary<string, HangarStage.Shot> Shots11(Transform rival, Transform kaya)
        {
            var r = rival.position; return new Dictionary<string, HangarStage.Shot>
            {
                ["north"] = new HangarStage.Shot(r + new Vector3(-11, 6.5f, -15), r + new Vector3(1.5f, 2.6f, 5), 50, new Vector3(1.4f, -0.3f, 0.8f)), ["rival"] = Cut(rival, new Vector3(-2.6f, 1.5f, 5.6f), new Vector3(0.1f, 2.6f, 0), 42, new Vector3(0.5f, 0.05f, -0.3f)), ["rear"] = new HangarStage.Shot(r + new Vector3(4.6f, 2.2f, 2.4f), r + new Vector3(-1, 2.8f, 11), 48, new Vector3(-0.6f, 0.05f, 0.2f)),
                ["kaya"] = Cut(kaya, new Vector3(3, 1.6f, 5.6f), new Vector3(0, 2.8f, 0), 44, new Vector3(-0.5f, 0.05f, -0.2f)), ["van"] = new HangarStage.Shot(new Vector3(2.6f, 13.6f, 1.2f), new Vector3(8, 14, 7), 48, new Vector3(0.5f, 0.05f, 0.2f)),
            };
        }
        IEnumerator Final()
        {
            now = Stage.Last; Radio.Say("last", 4, 20, false, Fill("heat", me.Heat.Percent.ToString())); hud.Big("마지막 2분", "양쪽에서 함께 온다", 3); Sound.Music("music_battle", 0.7f); StartCoroutine(Wave("A", 2)); yield return new WaitForSeconds(1.5f); StartCoroutine(Wave("B", 3)); while (Alive && clock < Whole) { clock = Mathf.Min(Whole, clock + Pace * 0.8f * Time.deltaTime); Show_(); yield return null; }
        }
        IEnumerator Win()
        {
            now = Stage.Done; horns.Set(0, 0.5f); Won = true; Record(); foreach (var e in Left(foes)) e.Leave = e.Mech.Side == 1 ? marks.All("waveA")[0].At : marks.All("waveB")[0].At; Player.CanFire = false; Sound.Music(null, 0); foreach (var w in Ward.All) w.Scale = 0; me.TakenScale = 0; Radio.Clear(); for (int i = 0; i < 3; i++) { Sound.Ui("ready", 0.8f); yield return new WaitForSeconds(0.55f); } hud.Goal("임무 완료", ""); hud.Big("수신 확인", "세 곳 모두", 4); Radio.Say("done", 4, 20); yield return new WaitForSeconds(1.5f); while (Radio.Busy) yield return null; yield return new WaitForSeconds(3); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        protected override IEnumerator Fail(string radio, string why, string tip) => base.Fail(radio == "failMech" && here ? "failMech2" : radio, why, tip);
    }
}
