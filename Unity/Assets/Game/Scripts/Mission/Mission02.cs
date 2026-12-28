using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 2번 미션 「보급로」: 제철소 서쪽 문에서 동쪽 창고까지 수송차 셋과 걷는다. 세아에게 다리를 맡기는 법을 배우고, 북쪽 철길과 창고 앞 골목에서 두 번 막힌다.
    /// 둘째 수송차를 겨눈 포탄은 카야가 몸으로 막는다. 수송차를 둘 잃으면 실패한다.
    /// </summary>
    public sealed class Mission02 : Mission
    {
        enum Stage { Prep, Wave1, Roll, Wave2, Last }
        /// <summary>1차와 2차 습격 때 선두가 서는 자리와 창고</summary>
        public static readonly Vector3 First = new Vector3(12, 0, 0), Second = new Vector3(54, 0, 30), Depot = new Vector3(103, 0, -7); public const float Gap = 15.5f;
        Stage now; readonly Truck[] trucks = new Truck[3]; float limit; readonly List<EnemyPilot> foes = new List<EnemyPilot>(); bool shoved;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Wave1 || now == Stage.Wave2; bool teach; public override bool Cease => teach; protected override string MechTip => "붉은 선이 보이면 옆으로 대시하십시오. 수송차 옆에 서면 적이 수송차보다 카야를 먼저 봅니다.";
        IEnumerable<Truck> Rolling => trucks.Where(t => !t.Destroyed); Truck Lead => Rolling.FirstOrDefault();
        public override Vector3? Errand { get { var t = Lead; if (!t) return null; return t.transform.position + t.transform.forward * 2 + t.transform.right * 6.5f; } }
        public override string Note => string.Join(" ", trucks.Where(t => t).Select(t => $"{t.At:0}/{t.Stop:0}m {t.Ratio:0.00}{(t.InWay ? " 앞에 " + t.InWay.name : "")}"));

        IEnumerator Start()
        {
            marks = MapMarkers.I; bool fresh = Game.Checkpoint != "wave2"; var movers = GameObject.Find("Map").transform.Find("Movers"); var bodies = Enumerable.Range(1, 3).Select(i => movers.Find("truck" + i)).ToArray(); foreach (var c in bodies.SelectMany(b => b.GetComponentsInChildren<Collider>())) c.enabled = false; Physics.SyncTransforms(); Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(262, 60, 204))); foreach (var c in bodies.SelectMany(b => b.GetComponentsInChildren<Collider>())) c.enabled = true;
            var road = new List<Vector3> { new Vector3(-122, 0.3f, -1.5f), new Vector3(-100, 0.3f, -1.5f), new Vector3(-80, 0, -1.5f) }; road.AddRange(marks.All("route").Select(s => s.At)); road.Add(new Vector3(103, 0.3f, 0)); road.Add(new Vector3(103, 0.3f, -9)); string[] names = { "선두 수송차", "둘째 수송차", "셋째 수송차" };
            for (int i = 0; i < 3; i++) { int n = i; var t = bodies[i].gameObject.AddComponent<Truck>(); t.Setup(Balance.EarlyOf("Cargo")); t.Scale = Settings.Difficulty.Generator * 0.5f; t.Route(names[i], road.ToArray()); t.Go = true; t.Block(); trucks[i] = t; t.Place(fresh ? t.Near(marks.All("truck")[i].At) + Truck.Axle : t.Near(Second) - i * Gap); t.OnHurt += () => { Radio.Say(t.Ratio < 0.4f ? "truckLow" : "truckHit", t.Ratio < 0.4f ? 4 : 3, 4, false, Fill("truck", names[n])); }; t.OnDestroyed += () => Down(t); }
            if (!fresh && Settings.Save.checkpoint == "wave2") for (int i = 0; i < 3; i++) trucks[i].Set(Mathf.Max(0.5f, i == 0 ? Settings.Save.bus : Settings.Save.bus2)); limit = Lead.At;
            var start = marks.One("start"); Enter(fresh ? start.At + Vector3.up * 0.1f : new Vector3(47, 0.1f, 24), fresh ? Quaternion.Euler(0, 90, 0) : Quaternion.identity, fresh); var b1 = Instantiate(GameAssets.Prefab("B1_S"), fresh ? new Vector3(-72, 0.1f, 6) : new Vector3(60, 0.1f, 18), Quaternion.Euler(0, 90, 0)); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0; ally.Follow = () => { var t = Rolling.LastOrDefault() ?? trucks[2]; return t.transform.position - t.transform.forward * 4 + t.transform.right * 6; };
            View(me.transform.eulerAngles.y); Sound.Ambience("wind_loop", 0.3f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Prep(); if (!Alive) yield break; yield return Fight("wave1"); if (!Alive) yield break; yield return Ahead(); if (!Alive) yield break; } yield return Fight("wave2"); if (!Alive) yield break; yield return Home();
        }
        protected override void Update()
        {
            base.Update(); if (!trucks[2] || Talking) return; float free = limit; foreach (var t in trucks) { if (t.Destroyed) continue; t.Stop = Mathf.Max(t.At, free); free = Mathf.Min(free, t.At) - Gap; } // 앞차와 거리를 둔다
        }
        void Down(Truck t)
        {
            StartCoroutine(Aside(t)); if (Rolling.Count() < 2) StartCoroutine(Lose("failTruck", "수송차 두 대 정지", "세아에게 멀리 있는 적의 다리를 맡기고, 카야는 수송차에 가장 가까운 적을 막으십시오."));
        }
        /// <summary>멈춘 수송차는 길 옆으로 비켜 선다</summary>
        IEnumerator Aside(Truck t) { while (t.Speed > 0.01f) yield return null; var from = t.transform.position; for (float k = 0; k < 1; k += Time.deltaTime / 3) { t.transform.position = from + t.transform.right * 4.6f * k * k * (3 - 2 * k); yield return null; } }
        protected override void OnAimed(EnemyPilot e) => Radio.Say("cannon", 3, 3, false, Fill("side", Side(e.transform.position)));

        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big("02  보급로", Story.Now.Place, 3.6f); hud.Goal("수송차 곁에서 걷는다", "동쪽 창고까지"); Radio.Say("prep", 1, 20); limit = Lead.Near(new Vector3(-50, 0, -1.5f)); hud.Hint("수송차 앞을 막고 서면 차가 멈춘다", 6); while (Alive && Lead.At < limit - 6) yield return null; if (!Alive) yield break;
            // 겨눈 채로 부르면 세아가 다리를 친다
            var one = EnemyPilot.Spawn("R21", new Vector3(-13, 0.2f, 5), Quaternion.Euler(0, 200, 0), new Vector3(-13, 0, 5), true); one.Active = false; Watch(one); teach = true; enemySeen = true; Radio.Say("teach", 2, 20); hud.Big("굴뚝 아래, 하나", "", 2.4f); float until = Time.time + 26;
            while (Alive && !one.Mech.Stopped) { hud.Goal("세아에게 맡긴다", "적을 겨눈 채로 부른다"); hud.Point(one.Mech.Center, "R-21"); hud.Hint($"{GameInput.Key("focus")} — 겨눈 적의 다리를 세아가 친다", 0.4f); ally.Active = ally.FocusOn; if (!one.Active && (one.Mech.HP < one.Mech.MaxHP - 1 || Time.time > until)) { teach = false; one.Active = true; Sound.Music("music_battle", 0.4f); } yield return null; }
            teach = false; hud.Point(null, ""); hud.Hint(""); limit = Lead.Near(First); hud.Goal("수송차 곁에서 걷는다", "동쪽 창고까지"); while (Alive && Lead.At < limit - 14) yield return null;
        }
        IEnumerator Fight(string wave)
        {
            bool second = wave == "wave2"; now = second ? Stage.Wave2 : Stage.Wave1; ally.Active = true; Sound.Music("music_battle", 0.6f); hud.Big(second ? "창고 앞 골목" : "북쪽 철길", second ? "기다리고 있었다" : "수송차로 온다", 2.8f); Radio.Say(wave, 4, 20); enemySeen = true; foes.Clear(); var from = marks.All(wave); var hold = marks.All("hold");
            if (!second) yield return Send(foes, new Foe("R21", from[0], new Vector3(-4, 0, -8), true), new Foe("R21", from[1], new Vector3(8, 0, -9)), new Foe("R21", from[2], new Vector3(20, 0, -9), true), new Foe("R22", from[3], new Vector3(-22, 0, -20))); else yield return Send(foes, new Foe("R21", from[0], new Vector3(44, 0, 46), true), new Foe("R22", from[1], hold[2].At), new Foe("R21", from[2], new Vector3(60, 0, 46), true), new Foe("R22", from[3], new Vector3(84, 0, 56)));
            Horde(foes, second ? 3 : 2, from[0], from[2]); float t0 = Time.time; bool fifth = !second; while (Alive)
            {
                var left = Left(foes); if (!fifth && left.Count <= 2) { fifth = true; yield return Send(foes, new Foe("R21", from[4], new Vector3(42, 0, 34), true)); left = Left(foes); } hud.Goal("수송차를 지킨다", $"남은 적 {left.Count + (fifth ? 0 : 1)}"); if (left.Count == 0) break; if (second && !shoved && Time.time > t0 + 14 && !Radio.Busy && !me.Kneeling && !trucks[1].Destroyed) { var gun = left.FirstOrDefault(e => e.Spec.Kind == "R22" && !e.Mech.Broken(Zone.ArmR)); if (gun) yield return Shield(gun); }
                yield return null;
            }
            if (Alive) { Radio.Say(second ? "clear2" : "clear1", 2, 30); Sound.Music("music_tension", 0.4f); }
        }
        /// <summary>둘째 수송차의 운전석을 겨눈 포탄 앞으로 카야가 뛰어든다</summary>
        IEnumerator Shield(EnemyPilot gun)
        {
            shoved = true; Radio.Say("event", 5, 6); var t = trucks[1]; var way = gun.Mech.Center - t.Nose; way.y = 0; way.Normalize(); hud.Big("둘째 수송차", "붉은 선이 운전석에 멎었다", 1.4f); hud.Point(t.Nose + Vector3.up, "둘째 수송차"); for (float k = 0; k < 1.3f && Alive && !t.Destroyed && !gun.Mech.Stopped; k += Time.deltaTime) { var muzzle = gun.Mech.Rig.Muzzle ? gun.Mech.Rig.Muzzle.position : gun.Mech.Center; Fx.Trace(muzzle, t.Nose + Vector3.up * 1.4f, new Color(1, 0.16f, 0.1f, 0.9f), 0.05f + k * 0.05f, 0.05f); yield return null; } hud.Point(null, ""); // 누가 어디를 겨누는지 먼저 보인 뒤에 컷으로 넘어간다
            if (!Alive || t.Destroyed) yield break; var at = t.Nose - t.transform.forward * 1.6f; var side = Vector3.Cross(Vector3.up, way); var end = at + way * 4.6f + Vector3.up * 2.4f; if (Physics.SphereCast(end, 1.7f, side, out _, 8, Layers.WorldMask) && !Physics.SphereCast(end, 1.7f, -side, out _, 8, Layers.WorldMask)) side = -side; // 트인 쪽에서 뛰어든다
            var tries = new List<HangarStage.Shot>(); foreach (float far in new[] { 9f, 7, 11.5f }) foreach (float ahead in new[] { -5f, 9, 4, 12, 0 }) foreach (int s in new[] { 1, -1 }) tries.Add(new HangarStage.Shot(at + side * (far * s) + way * ahead + Vector3.up * 2.6f, at + way * 2.6f + Vector3.up * 2.4f, 58, way * (ahead < 2 ? 0.6f : -0.6f))); var shot = Clear(tries, end, end + side * 4, t.Nose + Vector3.up * 1.6f + way * 0.6f, end + Vector3.up * 2);
            foreach (var e in EnemyPilot.All) e.Active = false; yield return Show(shot, Leap(t, at, way, side)); foreach (var e in EnemyPilot.All) if (!e.Mech.Stopped) e.Active = true; t.Cruise = 3; Radio.Say("saved", 4, 12);
        }
        IEnumerator Leap(Truck t, Vector3 at, Vector3 way, Vector3 side)
        {
            var from = at + side * 7 + way * 4.6f; var end = at + way * 4.6f; Vector3 G(Vector3 p) => Physics.Raycast(p + Vector3.up * 5, Vector3.down, out var h, 12, Layers.WorldMask) ? h.point + Vector3.up * 0.05f : p; var eye = at + Vector3.up * 2.4f;
            for (float k = 0; k < 1.1f; k += Time.deltaTime) { Fx.Trace(eye + way * 60, eye, new Color(1, 0.16f, 0.1f, 0.9f), 0.05f + k * 0.05f, 0.05f); yield return null; }
            Sound.At("dash", from, 1); for (float k = 0; k < 1; k += Time.deltaTime / 0.35f) { me.Warp(G(Vector3.Lerp(from, end, k)), Quaternion.LookRotation(way)); yield return null; } me.Warp(G(end), Quaternion.LookRotation(way));
            var hit = me.Center + Vector3.up * 1.2f + side * 0.9f; Fx.Explosion(hit, 1.6f); Fx.Light(hit, new Color(1, .6f, .3f), 900, 30, 0.25f); Sound.At("explosion", hit, 1); me.Pose.Flinch(true); t.Hurt(new Damage { Amount = t.MaxHP * 0.22f / Mathf.Max(0.1f, t.Scale), Point = t.Nose, Dir = -way }); Sound.At("part_break", t.Nose, 0.9f); for (int i = 0; i < 10; i++) Fx.Dust(t.Nose + Random.insideUnitSphere * 2, 2); yield return new WaitForSeconds(1.9f);
        }
        IEnumerator Ahead()
        {
            now = Stage.Roll; me.Heal(me.MaxHP * 0.45f, 1); Player.Refill(); hud.Hint("적이 없는 동안 숨을 고른다 — 내구와 탄이 찬다", 5); limit = Lead.Near(Second); while (Alive && Lead.At < limit - 5) { hud.Goal("수송차 곁에서 걷는다", $"창고까지 {Mathf.CeilToInt(Lead.Near(Depot) - Lead.At)}m"); yield return null; } if (Alive) { KeepAt("wave2", trucks[0].Ratio, Mathf.Min(trucks[1].Ratio, trucks[2].Ratio)); }
        }
        IEnumerator Home()
        {
            now = Stage.Last; ally.Active = false; limit = Lead.Near(Depot); while (Alive && Lead.At < limit - 1) { hud.Goal("창고까지 함께 간다", $"{Mathf.Max(0, Mathf.CeilToInt(limit - Lead.At))}m"); hud.Point(Depot + Vector3.up * 3, "동쪽 창고"); yield return null; }
            if (Alive) yield return Finish(null, "창고 도착", $"수송차 {Rolling.Count()}대");
        }
    }
}
