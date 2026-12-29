using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire
{
    /// <summary>
    /// 6번 미션 「돌아온 도시」: 출발 → 동쪽 교차로 교전 → 정류장에서 사미라를 만남 → 광장의 신호를 찾음 → 서쪽 교차로 교전 → 서쪽 집결소.
    /// 버스 두 대 가운데 하나라도 서거나 카야의 기체를 잃으면 실패한다.
    /// </summary>
    public sealed class Mission06 : Mission
    {
        /// <summary>광장의 옛 보행기와 보급 자리. 장면을 만들 때 놓아 둔다</summary>
        public GameObject Walker, Supply;
        // 버스가 서는 곳(m, 서쪽으로 갈수록 작다)
        public const float East = 82.5f, Stop = 40, West = -42, Behind = 19.5f; const float Use = 8.5f;
        public static Vector3 GoalFront => Rbx.Point(-268, 0, -12); public static Vector3 GoalBack => Rbx.Point(-262, 0, 12);
        /// <summary>버스가 다닐 만한 거리. 큰길과 광장만 본다</summary>
        public static Rect Street => new Rect(-147, -37, 294, 74);

        enum Stage { Depart, Wave1, Plaza, Meet, Search, Roll, Wave2, Last }
        Stage now; Bus front, back; Road road; float blockFor, farFor, blockAt, farAt; Bus[] Buses => new[] { front, back };
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Wave1 || now == Stage.Wave2;
        protected override string MechTip => "R-24의 붉은 선은 벽 뒤로 피하십시오. 한 발을 쏘고 나면 등의 방열판이 3초 동안 열립니다.";
        public override Vector3? Errand => now == Stage.Search ? Walker.transform.position + Walker.transform.forward * 5 : now == Stage.Meet ? front.transform.TransformPoint(5.5f, 0, 2) : (front.Track.Length - front.At > 24 ? front.Track.Point(front.At + 16) : GoalFront + new Vector3(-2, 0, 8.5f)); // 버스가 갈 길의 조금 앞. 여기 있으면 길을 막지 않으면서 앞장선다
        public override bool Urgent => now == Stage.Search || now == Stage.Meet; public override bool CanUse => now == Stage.Search && Reach < Use;
        public override string Note => $"버스 {front.At:0}/{front.Stop:0} {front.transform.position:0} · {back.At:0}/{back.Stop:0} {back.transform.position:0} 세아 {ally.transform.position:0}";
        float Reach => Flat(Walker.transform.position - me.transform.position);

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "plaza" && from != "west"; front = Bus.Take("bus", "앞 버스"); back = Bus.Take("bus2", "뒤 버스"); back.Leader = front;
            foreach (var b in Buses) { b.Setup(Balance.BusHP); b.Scale = Settings.Difficulty.Generator; b.OnHurt += () => BusHurt(b); b.OnDestroyed += () => StartCoroutine(Lose("failBus", "버스 정지", "돌격기 한 대는 늘 버스를 노립니다. 쏘아 맞히면 이쪽을 봅니다. 버스 곁에서 싸우십시오.")); }
            var boxes = Buses.SelectMany(b => b.GetComponentsInChildren<Collider>()).ToArray(); foreach (var c in boxes) c.enabled = false; Supply.SetActive(true); Physics.SyncTransforms(); road = new Road(Street, 0); Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(300, 60, 212))); foreach (var c in boxes) c.enabled = true; Supply.SetActive(!fresh);
            if (!front.Route(road, GoalFront) | !back.Route(road, GoalBack)) Debug.LogError("버스가 갈 길이 없다");
            if (!fresh) { front.Place(Stop); back.Place(Stop + Behind); var s = Settings.Save; if (s.checkpoint == from) { front.Set(Mathf.Max(0.6f, s.bus)); back.Set(Mathf.Max(0.6f, s.bus2)); } }
            var start = marks.One("start"); var beside = front.transform.position + new Vector3(-9, 0.3f, 6.5f); var west = Quaternion.LookRotation(Vector3.left); Enter(fresh ? start.At + Vector3.up * 0.2f : from == "west" ? Before(Walker.transform, 9) : beside, fresh ? start.Look : west, fresh);
            var b1 = Instantiate(GameAssets.Prefab("B1_S"), back.transform.position + (fresh ? new Vector3(13, 0.2f, 1.5f) : new Vector3(13, 0.2f, 0)), west); b1.name = "B1_Sea"; ally = b1.AddComponent<AllyPilot>(); ally.Mech.TakenScale = 0; ally.Follow = () => back.transform.position - back.transform.forward * 13;
            View(me.transform.eulerAngles.y); Sound.Ambience("wind_loop", 0.3f); if (!fresh) { foreach (var id in new[] { "beam", "beamVent", "vent", "cannon" }) Radio.Mute(id); }
            while (Game.Busy) yield return null; began = Time.time;
            if (fresh)
            {
                yield return Depart(); if (!Alive) yield break; var w = marks.All("wave1"); yield return Fight(Stage.Wave1, "wave1", "동쪽 교차로", ("R21", w[0], w[0].At, true, false), ("R24", w[1], w[1].At, false, false), ("R21", w[2], w[2].At, false, false)); if (!Alive) yield break; yield return Plaza(); if (!Alive) yield break;
            }
            if (from != "west") { yield return Meet(); yield return Search(); if (!Alive) yield break; }
            yield return Roll(); if (!Alive) yield break; { var w = marks.All("wave2"); var far = marks.All("route")[11].At; yield return Fight(Stage.Wave2, "wave2", "서쪽 교차로", ("R22", w[0], far, false, false), ("R24", w[1], w[1].At, false, false), ("R21", w[2], w[2].At, true, false), ("R24", w[3], w[3].At, false, true)); if (!Alive) yield break; }
            yield return Last(); if (Alive) yield return Win();
        }
        static Vector3 Before(Transform t, float meters) { var p = t.position + t.forward * meters; return Physics.Raycast(p + Vector3.up * 4, Vector3.down, out var h, 8, Layers.WorldMask) ? h.point + Vector3.up * 0.1f : p; }
        void BusHurt(Bus b) { Radio.Say("busHit", 2, 4, false, Fill("bus", b.Label)); if (b.Ratio < 0.42f) Radio.Say("busLow", 3, 6, false, Fill("bus", b.Label)); }
        protected override void OnOpened(EnemyPilot e) => Radio.Say("beamVent", 3, 0.7f, false, Fill("sec", Mathf.RoundToInt(e.Spec["VentTime"]).ToString())); // 바로 말할 수 없으면 다음에 열릴 때 말한다
        void Keep(string point) { var s = Settings.Save; s.mission = "06"; s.checkpoint = Game.Checkpoint = point; s.bus = front.Ratio; s.bus2 = back.Ratio; Settings.SaveProgress(); Carry(); }

        IEnumerator Depart()
        {
            now = Stage.Depart; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("버스 앞에 서서 서쪽으로 간다", "주민 마흔한 명, 버스 두 대"); Radio.Say("prep"); yield return new WaitForSeconds(1.5f); hud.Hint("버스보다 앞에 서되, 너무 멀어지지 않는다. 앞을 막으면 버스가 선다", 7); yield return new WaitForSeconds(6);
            yield return Drive(front.Until(East), back.Until(East + Behind));
        }
        /// <summary>두 버스를 정한 자리까지 보낸다</summary>
        IEnumerator Drive(float a, float b)
        {
            front.Stop = a; back.Stop = b; front.Go = back.Go = true; blockFor = farFor = 0;
            while (Alive && !(front.There && back.There))
            {
                bool block = front.InWay == me || back.InWay == me; blockFor = block ? blockFor + Time.deltaTime : 0; if (blockFor > 1 && Time.time > blockAt) { blockAt = Time.time + 16; Radio.Say("block", 2, 3, true); }
                bool far = Mathf.Min(Flat(front.transform.position - me.transform.position), Flat(back.transform.position - me.transform.position)) > 60; farFor = far ? farFor + Time.deltaTime : 0; if (farFor > 1.5f && Time.time > farAt) { farAt = Time.time + 20; Radio.Say("far", 2, 3, true); }
                bool names = Radio.On == "names"; if (names != hud.Quiet) { hud.Quiet = names; hud.Goal(names ? "" : "버스 곁에서 함께 걷는다", ""); if (names) hud.Point(null, ""); } // 이름을 읽는 동안 화면에는 이름만 남는다
                if (!names && (now != Stage.Depart || Time.time > began + 9)) hud.GoalSub(block ? "버스 앞을 막고 있다" : $"서쪽 집결소까지 {Mathf.CeilToInt(front.Track.Length - front.At)}m"); yield return null;
            }
        }
        IEnumerator Fight(Stage stage, string radio, string title, params (string Id, MapMarkers.Spot From, Vector3 Post, bool Hunts, bool Stay)[] who)
        {
            now = stage; front.Go = back.Go = false; Radio.Say(radio, 2, 20); Sound.Music("music_battle", 0.62f); hud.Big(title, "버스를 지키고 적을 모두 멈추십시오", 2.8f); ally.Active = true; var mine = new List<EnemyPilot>();
            foreach (var w in who) { var e = EnemyPilot.Spawn(w.Id, w.From.At + Vector3.up * 0.2f, w.From.Look, w.Post, w.Hunts, w.Stay); Watch(e); mine.Add(e); yield return new WaitForSeconds(0.35f); }
            { var on = who.Where(w => !w.Stay && w.Id == "R21").Select(w => w.From).ToArray(); Horde(mine, 2, on); } bool told = stage == Stage.Wave1; while (Alive)
            {
                var left = mine.Where(e => !e.Mech.Stopped).ToList(); hud.Goal("버스를 지킨다", $"남은 적 {left.Count}"); if (left.Count == 0) break; if (left.Any(e => Vector3.Distance(e.transform.position, me.transform.position) < 75)) enemySeen = true; if (!told && left.Count == 1 && !Radio.Busy) { told = true; LastOne(left[0]); } yield return null;
            }
            ally.Active = false; if (!Alive) yield break; Sound.Music("music_tension", 0.35f); yield return new WaitForSeconds(1.2f);
            // 쓰러진 기체를 돌아서 가도록 길을 다시 찾는다. 길이 없으면 있던 길로 가며 천천히 민다
            foreach (var e in mine) { road.Block(e.transform.position, 1.6f); var o = e.gameObject.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.radius = 1.4f; o.height = 4; o.center = Vector3.up * 2; o.carving = true; }
            if (front.Blocked(road) || back.Blocked(road)) { System.Threading.Tasks.Task Find(Bus b, Vector3 goal) => b.Blocked(road) ? System.Threading.Tasks.Task.Run(() => b.Route(road, goal)) : System.Threading.Tasks.Task.CompletedTask; var find = System.Threading.Tasks.Task.WhenAll(Find(front, GoalFront), Find(back, GoalBack)); while (!find.IsCompleted) yield return null; if (find.IsFaulted) Debug.LogException(find.Exception); } // 1초까지도 걸려서 화면이 멈추지 않게 뒤에서 찾는다
        }
        IEnumerator Plaza()
        {
            now = Stage.Plaza; Radio.Say("clear1", 2, 20); hud.Big("동쪽 교차로 정리", "버스와 함께 시계탑 광장으로 갑니다", 3); hud.Goal("버스와 함께 정류장으로"); yield return new WaitForSeconds(3); yield return Drive(front.Until(Stop), back.Until(Stop + Behind));
        }

        IEnumerator Meet()
        {
            now = Stage.Meet; Supply.SetActive(true); front.Go = back.Go = false; Keep("plaza"); hud.Goal("앞 버스 옆으로 간다", "광장의 초록 원에서 기체를 고칠 수 있다"); hud.Point(front.transform.position, "앞 버스"); Radio.Say("supply", 1, 40);
            while (Alive && (Flat(front.transform.position - me.transform.position) > 13 || Radio.Busy)) yield return null; if (!Alive) yield break;
            yield return Talk("meet", MeetShots, Quarrel); front.Brawl = 0; if (row) Destroy(row.gameObject);
        }
        AudioSource row;
        /// <summary>앞 버스 안의 몸싸움. 차체가 들썩이고 유리 너머로 다투는 목소리가 샌다. 카야가 외치면 멎고, 엔진 소리만 남는다</summary>
        IEnumerator Quarrel(string id)
        {
            if (id == "quarrel") { row = Sound.Loop("quarrel_loop", front.transform, 0.5f, true); for (int i = 0; i < 3; i++) { front.Brawl = 1; Sound.Ui(i % 2 == 0 ? "land" : "step_2", 0.14f); yield return StillActs.Wait(0.55f + 0.25f * i); } yield break; }
            front.Brawl = 0; for (float t = 0; t < 1 && row; t += Time.unscaledDeltaTime / 0.35f) { row.volume *= 1 - 0.2f * t; yield return null; } if (row) Destroy(row.gameObject); yield return StillActs.Wait(1.3f);
        }
        /// <summary>정류장 대화의 카메라 자리</summary>
        public Dictionary<string, HangarStage.Shot> MeetShots()
        {
            var b = front.transform; Hold(b.TransformPoint(7, 0.1f, 3.5f), Quaternion.LookRotation(-b.right)); var t = Quaternion.LookRotation(-b.right); var body = me.transform;
            return new Dictionary<string, HangarStage.Shot>
            {
                ["stop"] = new HangarStage.Shot(Rbx.Point(94, 5, 12.5f), Rbx.Point(80, 5.4f, 24), 46, Rbx.Point(-3, 0, 0)), ["bus"] = Cut(b, new Vector3(3.4f, 2.1f, 10.6f), new Vector3(-0.2f, 1.9f, 5.2f), 34, new Vector3(-0.8f, 0.05f, -0.3f)), ["b2"] = Cut(b, new Vector3(2.9f, 1.5f, 9.4f), new Vector3(6.9f, 3.2f, 3.5f), 46, new Vector3(0.3f, 0.1f, -0.7f)), // 버스 앞 모서리 밖에서 기체를 올려다본다. 버스 안에 들어가지 않는다
            };
        }
        IEnumerator Search()
        {
            now = Stage.Search; hud.Goal("신호가 커지는 쪽으로 간다", "신호 0%"); float beep = 0, since = Time.time; var spot = Walker.transform.position; string use = GameInput.Key("use");
            while (Alive)
            {
                float d = Reach, turn = Vector3.Angle(Quaternion.Euler(0, cam.Yaw, 0) * Vector3.forward, new Vector3(spot.x - me.transform.position.x, 0, spot.z - me.transform.position.z)), k = Mathf.Clamp01(1.08f - d / 66) * Mathf.Lerp(1, 0.82f, turn / 180); hud.GoalSub($"신호 {Mathf.RoundToInt(k * 100)}%");
                if (Time.time > beep) { beep = Time.time + Mathf.Lerp(1.5f, 0.17f, k * k); Sound.Ui("signal", 0.2f + 0.35f * k); } if (d < 30) Radio.Say("near", 1, 8); if (Time.time - since > 45) hud.Point(spot, "신호");
                Player.CanFire = d > 14; if (d < Use) { hud.Hint($"{use} — 보행기를 살펴본다", 0.3f); if (GameInput.Interact) break; } yield return null; // 가까이에서는 무기를 거둔다
            }
            if (Alive) yield return Talk("walker", WalkerShots, id => id == "record" ? RecordView.Run() : null);
        }
        /// <summary>보행기 앞 대화의 카메라 자리</summary>
        public Dictionary<string, HangarStage.Shot> WalkerShots()
        {
            var w = Walker.transform; Hold(Before(w, 6.5f), Quaternion.LookRotation(-w.forward)); me.Bow = true; var b = me.transform;
            return new Dictionary<string, HangarStage.Shot>
            {
                ["walker"] = Cut(w, new Vector3(3.3f, 1.3f, 5), new Vector3(0, 2.1f, 0), 42, new Vector3(-0.6f, 0.05f, -0.3f)), ["seat"] = Cut(w, new Vector3(-1.2f, 2.5f, 3.1f), new Vector3(0, 2.3f, 0), 34, new Vector3(0.2f, 0, -0.3f)), ["b2"] = Cut(b, new Vector3(-3.6f, 1.6f, 5.2f), new Vector3(0.1f, 2.5f, 0), 44, new Vector3(0.6f, 0.1f, -0.2f)),
            };
        }
        IEnumerator Roll()
        {
            now = Stage.Roll; foreach (var b in Buses) b.Restore(0.6f); Keep("west"); hud.Point(null, ""); hud.Big("서쪽 교차로로", "버스가 다시 움직입니다", 3); hud.Goal("앞장서서 서쪽 교차로로 간다"); Radio.Say("roll", 2, 20); Sound.Music("music_tension", 0.45f);
            for (float end = Time.time + 14; Alive && Time.time < end;) { hud.GoalSub($"광장의 초록 원에서 고칠 수 있다 · 출발까지 {Mathf.CeilToInt(end - Time.time)}초"); if (me.HP >= me.MaxHP - 1 && me.LostLimbs == 0 && !Radio.Busy) break; yield return null; }
            yield return Drive(front.Until(West), back.Until(West + Behind));
        }
        IEnumerator Last()
        {
            now = Stage.Last; Sound.Music(null, 0); Radio.Say("clear2", 2, 20); hud.Big("길이 열렸다", "버스 곁에서 함께 걷습니다", 3.4f); hud.Goal("버스 곁에서 함께 걷는다"); yield return new WaitForSeconds(3); front.Cruise = 2.8f; back.Cruise = 3; Radio.Say("names", 1, 90); yield return Drive(front.Track.Length, back.Track.Length);
        }
        IEnumerator Win()
        {
            Won = true; front.Go = back.Go = false; Record(); while (Radio.Busy) yield return null; hud.Quiet = false; hud.Goal("임무 완료", ""); Radio.Say("arrive", 2, 20); hud.Big("대피 완료", "마흔한 명 전원", 4); yield return new WaitForSeconds(1); while (Radio.Busy) yield return null; yield return new WaitForSeconds(1.2f); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
    }
}
