using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 10번 미션 「명령 불복」: 셔터가 올라간다 → 이웃 05소대 넷을 팔이나 다리 하나로 멈춘다 → 소리 없는 확인반 → 반만 열린 정문을 어깨로 민다 → 뒤쫓는 확인반을 막으며 도라의 말을 듣는다 → 트럭과 함께 고개 아래로.
    /// 상대는 모두 하르벤이다. 05소대의 조종석을 쏘거나 트럭을 잃으면 실패한다. 냉각 탱크는 하나뿐이다.
    /// </summary>
    public sealed class Mission10 : Mission
    {
        public Transform Rig; // 장면을 만들 때 놓아 둔 트럭
        /// <summary>정문이 반만 열린 정도와 트럭이 지나갈 수 있는 정도(m)</summary>
        public const float /* 도라가 손으로 돌리기 전 */ Shut = 2.2f, Half = 8.5f, Wide = 17.5f, GateX = -10.1f;
        static readonly Vector3 HomeAt = new Vector3(0, 13.4f, 137); const float HomeLight = 300;
        public static readonly Vector3[] Road = { new Vector3(-5.4f, 0, -33), new Vector3(-5.4f, 0, -24), new Vector3(-5.2f, 0, -10), new Vector3(-4, 0, 6), new Vector3(-6.6f, 0, 26), new Vector3(-9.5f, 0, 42), new Vector3(-15.6f, 0, 54), new Vector3(-15.7f, 0, 67), new Vector3(-11, 0, 79), new Vector3(-4.6f, 0, 89), new Vector3(-1.6f, 0, 102), new Vector3(0, 0, 114), new Vector3(0, 0, 130), new Vector3(0, 0, 146), new Vector3(0, 0, 178) };
        enum Stage { Prep, Ally, Roll, Inspect, Gate, Chase, Road_, Clear }
        Stage now; Truck truck; Transform shutter, gate; Vector3 ammo; float open = Shut; readonly List<EnemyPilot> foes = new List<EnemyPilot>();
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Ally || now == Stage.Inspect || now == Stage.Chase; protected override string MechTip => "냉각 탱크는 한 번뿐입니다. 열이 80%를 넘으면 벽 뒤에서 방열판을 여십시오. 붉은 선이 보이면 옆으로 대시하십시오.";
        Vector3 Edge => new Vector3(GateX + open, 0, 133.2f);
        public override Vector3? Errand => now == Stage.Gate ? (me.transform.position.z < 131.5f || me.transform.position.x > Edge.x + 2 ? new Vector3(Edge.x - 2.8f, 0, 139) : Mathf.Abs(me.transform.position.z - Edge.z) > 2 ? Edge + new Vector3(-2, 0, -3) : me.transform.position + Vector3.right * 5) : now == Stage.Prep ? new Vector3(3, 0, 2) : Beside;
        Vector3 Beside { get { var p = truck.Track.Point(Mathf.Min(truck.At + 14, truck.Track.Length)); var d = truck.Track.Point(Mathf.Min(truck.At + 16, truck.Track.Length)) - p; d.y = 0; d = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward; return p + new Vector3(d.z, 0, -d.x) * 5.5f; } }
        public override bool Urgent => now == Stage.Gate; public override string Note => $"트럭 {truck.At:0}/{truck.Stop:0} {truck.transform.position:0} 정문 {open:0.0}{(truck.InWay ? " 막힘 " + truck.InWay.Label : "")}";

        IEnumerator Start()
        {
            marks = MapMarkers.I; string from = Game.Checkpoint; bool fresh = from != "inspect" && from != "gate"; var movers = GameObject.Find("Map").transform.Find("Movers"); shutter = movers.Find("shutter"); gate = movers.Find("gate"); ammo = marks.One("ammo").At;
            var doors = shutter.GetComponentsInChildren<Collider>().Concat(gate.GetComponentsInChildren<Collider>()).ToArray(); foreach (var c in doors) c.enabled = false; Physics.SyncTransforms(); Nav.Build(new Bounds(new Vector3(0, 12, 70), new Vector3(110, 60, 230))); foreach (var c in doors) c.enabled = true; gate.position += Vector3.right * Shut;
            truck = Rig.gameObject.AddComponent<Truck>(); truck.Setup(Balance.TruckHP); truck.Scale = Settings.Difficulty.Generator; truck.Route("정비 트럭", Road); truck.OnHurt += Hit; truck.OnDestroyed += () => StartCoroutine(Lose("failTruck", "트럭 정지", "확인반 하나는 늘 트럭을 노립니다. 붉은 선이 트럭으로 가면 그 기체부터 쏘거나 앞을 막아서십시오."));
            if (!fresh) { shutter.position += Vector3.up * 13; truck.Place(truck.Near(from == "gate" ? new Vector3(0, 0, 116) : new Vector3(-9.5f, 0, 42))); if (Settings.Save.checkpoint == from) truck.Set(Mathf.Max(0.6f, Settings.Save.bus)); }
            var start = marks.One("start"); Enter(fresh ? start.At + new Vector3(4, 0.2f, 0) : from == "gate" ? new Vector3(4, 0.2f, 118) : new Vector3(0, 0.2f, 44), start.Look, fresh); Player.Tanks = 1; Player.OnNoTank += () => Radio.Say("noCool", 2, 3); Player.OnShot += (p, k) => { if (Player.Tanks == 0 && p >= 80) Radio.Say("noCool", 2, 3); };
            View(me.transform.eulerAngles.y); Sound.Ambience("rain_loop", 0.45f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Prep(); if (!Alive) yield break; yield return Neighbors(); if (!Alive) yield break; }
            if (from != "gate") { yield return Inspectors(); if (!Alive) yield break; } yield return Push(); if (!Alive) yield break; yield return Chase(); if (!Alive) yield break; yield return Down(); if (Alive) yield return Win();
        }
        void Hit() { if (truck.Ratio < 0.8f) Radio.Say("truckHit", 3, 5); }
        protected override void OnAimed(EnemyPilot e) { if (e.Prey == truck && Vector3.Distance(e.Mech.AimPoint, truck.Aim) < 9) Radio.Say("truckAim", 4, 2, false, Fill("side", Side(e.transform.position))); }
        protected override void Sent(EnemyPilot e) { if (e.Spec.Id != "B1_05") return; Careful(e, "05소대 조종사 부상"); e.Mech.OnStop += d => { if (!Over) hud.Check(e.Mech.Center + Vector3.up * 2, "05소대 — 멈췄다"); }; }

        IEnumerator Prep()
        {
            now = Stage.Prep; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("셔터 밖으로 나간다", "트럭이 뒤를 따라온다"); Player.CanFire = false; yield return new WaitForSeconds(0.8f); yield return Lift(); Radio.Say("prep", 1, 20); truck.Go = true; truck.Stop = truck.Near(new Vector3(-4, 0, 4)); hud.Hint("냉각 탱크는 지금 달린 것 하나뿐이다. 다 쓰면 방열판으로만 식힌다", 7);
            while (Alive && (me.transform.position.z < -9 || Radio.Busy && Time.time < began + 16)) yield return null;
        }
        /// <summary>마르타가 손으로 셔터를 올린다</summary>
        IEnumerator Lift()
        {
            var hum = Sound.Loop("hum_loop", shutter, 0.5f, false); var from = shutter.position; for (float t = 0; t < 1; t += Time.deltaTime / 4.2f) { float k = t * t * (3 - 2 * t); shutter.position = from + Vector3.up * 13 * k; if (Random.value < Time.deltaTime * 4) CameraRig.Shake(shutter.position, 0.06f, 60); yield return null; } shutter.position = from + Vector3.up * 13; if (hum) Destroy(hum.gameObject); Sound.At("mech_stop", from, 0.6f);
        }
        IEnumerator Neighbors()
        {
            now = Stage.Ally; Player.CanFire = true; Sound.Music("music_sorrow", 0.6f); hud.Big("05소대", "이웃 소대의 B1 네 기", 3); Radio.Say("ally1", 3, 20); hud.Hint("팔이나 다리 하나만 부순다. 조종석은 쏘지 않는다", 8); foes.Clear(); yield return Send(foes, marks.All("ally1").Select(s => new Foe("B1_05", s)).ToArray()); enemySeen = true;
            while (Alive && Left(foes).Count > 0) { hud.Goal("05소대를 멈춘다", $"팔이나 다리 하나만 · 멈춘 기체 {foes.Count - Left(foes).Count} / {foes.Count}"); yield return null; } if (!Alive) yield break; Radio.Say("down05", 2, 12); Sound.Music("music_tension", 0.4f); now = Stage.Roll; yield return new WaitForSeconds(1); KeepAt("inspect", truck.Ratio);
        }
        IEnumerator Inspectors()
        {
            now = Stage.Roll; Ride(new Vector3(-15.7f, 0, 66)); hud.Goal("트럭과 함께 정문으로 간다"); while (Alive && !truck.There && truck.At < truck.Stop - 9) { Follow(); if (Flat(me.transform.position - ammo) < 30 || truck.At > truck.Near(new Vector3(-9.5f, 0, 48))) Radio.Say("ammo", 1, 12); yield return null; } if (!Alive) yield break;
            now = Stage.Inspect; truck.Stop = Mathf.Min(truck.Stop, truck.At + 3); Sound.Music("music_battle", 0.55f); Radio.Say("inspect", 3, 14); hud.Big("확인반", "신호도 소리도 없다", 3); hud.Hint("멀리서는 표시가 나오지 않는다. 튀는 빗물과 붉은 선을 본다", 8); foes.Clear(); var at = marks.All("ally2"); yield return Send(foes, new Foe("B1I", at[3], new Vector3(-24, 0, 92), true), new Foe("B1I", at[2], new Vector3(24, 0, 94)));
            while (Alive && Left(foes).Count > 0) { hud.Goal("트럭을 지킨다", $"확인반 {Left(foes).Count}"); yield return null; } if (!Alive) yield break; now = Stage.Roll; yield return new WaitForSeconds(0.8f); KeepAt("gate", truck.Ratio);
        }
        void Ride(Vector3 to) { truck.Go = true; truck.Stop = truck.Near(to); }
        void Follow() => hud.GoalSub(truck.InWay == me ? "트럭 앞을 막고 있다" : $"고개 아래까지 {Mathf.CeilToInt(truck.Track.Length - truck.At)}m");
        /// <summary>도라가 정문을 손으로 돌린다. 톱니 하나에 한 번씩 문이 덜컥거리며 반까지 열린다</summary>
        IEnumerator Crank()
        {
            const int teeth = 11; float from = open; for (int i = 0; i < teeth && open < Half; i++)
            {
                Sound.At("mech_stop", Edge, 0.45f, 1.25f + 0.1f * (i % 2)); float to = Mathf.Lerp(from, Half, (i + 1f) / teeth); for (float t = 0; t < 0.24f && open < to; t += Time.deltaTime) { float step = Mathf.Min(to - open, (Half - from) / teeth / 0.2f * Time.deltaTime); open += step; gate.position += Vector3.right * step; yield return null; } Fx.Dust(Edge, 1); yield return new WaitForSeconds(0.3f);
            }
        }
        IEnumerator Push()
        {
            now = Stage.Gate; Sound.Music("music_tension", 0.45f); Ride(new Vector3(0, 0, 120)); Radio.Say("gate", 2, 20); StartCoroutine(Crank()); hud.Goal("정문을 어깨로 민다", "문 옆에 붙어 동쪽으로 걷는다"); hud.Hint("열린 틈에 서서 문 쪽으로 계속 걸으면 문이 밀린다", 8); AudioSource groan = Sound.Loop("skid_loop", gate, 0, false);
            while (Alive && open < Wide)
            {
                hud.Point(Edge + Vector3.up * 2, "정문"); var d = me.transform.position - Edge; bool on = d.x > -3.4f && d.x < 2 && Mathf.Abs(d.z) < 3 && me.Wish.x > 0.35f && !me.Kneeling; if (on) { float step = (me.Boosting ? 2.3f : 1.5f) * Time.deltaTime; open += step; gate.position += Vector3.right * step; CameraRig.Shake(gate.position, 0.05f, 30); if (Random.value < Time.deltaTime * 14) Fx.Impact(new Vector3(Random.Range(Edge.x, Edge.x + 6), 0.1f, 132.7f), Vector3.back, Fx.Style.Bullet); } groan.volume = Mathf.MoveTowards(groan.volume, on ? 0.7f * Settings.Effects : 0, Time.deltaTime * 3); hud.GoalSub($"문 옆에 붙어 동쪽으로 걷는다 · {Mathf.RoundToInt(Mathf.InverseLerp(Half, Wide, open) * 100)}%"); yield return null;
            }
            Destroy(groan.gameObject); hud.Point(null, ""); Sound.At("mech_stop", Edge, 0.8f, 0.8f);
        }
        IEnumerator Chase()
        {
            now = Stage.Chase; truck.Cruise = 2.6f; Ride(new Vector3(0, 0, 152)); hud.Goal("트럭을 먼저 내보낸다"); foes.Clear(); var at = marks.All("ally1"); yield return new WaitForSeconds(1.5f); Radio.Say("dora", 3, 20); yield return new WaitForSeconds(5); Sound.Music("music_battle", 0.42f); hud.Big("뒤에서 온다", "트럭과 함께 고개로", 2.6f); yield return Send(foes, new Foe("B1I", at[2], new Vector3(-7, 0, 108), true), new Foe("B1I", at[3], new Vector3(8, 0, 110)));
            while (Alive && (Left(foes).Count > 0 || Radio.Busy)) { int n = Left(foes).Count; hud.Goal("트럭을 지킨다", n > 0 ? $"뒤쫓는 확인반 {n}" : "도라의 말을 듣는다"); if (n == 0) Sound.Music("music_tension", 0.35f); yield return null; }
        }
        IEnumerator Down()
        {
            now = Stage.Road_; truck.Cruise = 1.9f; Ride(Road[Road.Length - 1]); Radio.Say("keller", 3, 30); hud.Goal("트럭 곁에서 걷는다"); Sound.Music(null, 0); bool cut = false; while (Alive && (!truck.There || Radio.Busy)) { Follow(); if (!cut && Radio.Said("keller") && !Radio.Busy) { cut = true; Sound.Ui("plug", 0.8f); } yield return null; } // 카야가 켈러와의 채널을 끊는다. 비 소리만 남는다
            if (!cut) Sound.Ui("plug", 0.8f);
        }
        IEnumerator Win() { now = Stage.Clear; Won = true; Player.CanFire = false; Record(); hud.Goal("임무 완료", ""); hud.Big("아무도 따라오지 않는다", "", 4); Radio.Say("clear", 3, 20); yield return new WaitForSeconds(1); while (Radio.Busy) yield return null; yield return Home(); Game.Hangar(Game.HangarPart.After, Story.Now.Back); }
        /// <summary>떠나온 CAMP 07의 정문 밑에 등이 하나 켜진다. 밖에서 기지를 돌아보는 짧은 컷이다</summary>
        IEnumerator Home()
        {
            var lamp = new GameObject("HomeLamp").AddComponent<Light>(); lamp.transform.position = HomeAt; lamp.type = LightType.Point; lamp.color = new Color(1, 0.72f, 0.4f); lamp.range = 34; lamp.intensity = 0;
            Torch.Disc(lamp.transform, 1.3f, lamp.color, 5); Torch.Disc(lamp.transform, 6, lamp.color, 0.2f); lamp.gameObject.SetActive(false); // 전구와 둘레의 번짐
            IEnumerator On() { yield return new WaitForSeconds(1.9f); Sound.Ui("relay", 0.45f); lamp.gameObject.SetActive(true); for (float t = 0; t < 4.6f; t += Time.deltaTime) { float on = t < 0.12f || t > 0.22f && t < 0.3f ? 0.3f : 1; lamp.intensity = HomeLight * on; lamp.transform.rotation = cam.Cam.transform.rotation; yield return null; } }
            var gate = new Vector3(0, 9, 135); yield return Show(Clear(new[] { 5.5f, -5.5f, 2.5f, -2.5f }.Select(x => new HangarStage.Shot(new Vector3(x, 2.6f, 161), new Vector3(-x * 0.2f, 8.2f, 135), 46, new Vector3(0, 0.25f, 3))), gate, HomeAt), On());
        }
    }
}
