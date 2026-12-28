using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 8번 미션 「파수」: 천막에서 행렬과 함께 용광로 건물로 걷는다 → 예정보다 일찍 불이 켜진다 → 파수 셋이 신호 없는 보행기를 겨눈다 → 내 신호를 끄고 90초를 버틴다.
    /// 파수 안에는 아군 조종사가 있다. 머리와 팔만 부순다. 마지막 한 기는 사람들 앞에 있어 쏘지 못하고 막아선다.
    /// </summary>
    public sealed class Mission08 : Mission
    {
        // 장면을 만들 때 놓아 둔다
        public PasuWatch[] Pasu; public Crowd Crowd; public GameObject MateLamp; public Transform Truck; public Material Red, White; public SlideDoor Shed;
        /// <summary>앞의 두 기가 설 곳, 마지막 한 기가 설 용광로 문 앞, 카야가 버틸 곳</summary>
        public static readonly Vector3 PostA = new Vector3(40, 0, 3.5f), PostB = new Vector3(38, 0, -4), PostC = new Vector3(18.5f, 0, 28), KayaAt = new Vector3(8.5f, 0.1f, 23.5f), Front = new Vector3(13, 0, 0);
        const float Short = 14, Again = 28; /* 불이 켜질 때 맨 앞이 문까지 남긴 거리, 행렬이 카야를 기다리는 거리 */ public static float Need => Balance.PasuOf("Hold");
        enum Stage { Walk, Lamps, Wake, Hold, Last, Confirm }
        Stage now; WalkerMate dur; AllyPilot sea; readonly List<PasuPilot> pasu = new List<PasuPilot>(); (Vector3 position, Quaternion rotation) back; float clock; bool off, failing; int down;
        public override string StageName => now.ToString(); protected override bool Fighting => now == Stage.Hold || now == Stage.Last; protected override string MechTip => "세 발을 쏘고 나면 조준을 고칩니다. 그 사이에 옆으로 움직이십시오. 둥근 머리나 총 든 팔이 부서지면 멈춥니다.";
        public override Vector3? Errand => now == Stage.Walk ? Beside : (Vector3?)null;
        Vector3 Beside { get { var p = Crowd.On(Crowd.Head + 3, out var d); return p + new Vector3(d.z, 0, -d.x) * -5.5f; } }
        public override Vector3? Stand => now == Stage.Last ? Guard : now >= Stage.Lamps && now <= Stage.Hold ? Front : (Vector3?)null;
        public override Vector3? Mark { get { if (now != Stage.Hold || !off) return null; foreach (var p in pasu) if (!p.Last && !p.Mech.Stopped && p.Sees(me.Center)) return p.Dome; return null; } }
        public override string Note => $"행렬 {Crowd.Head:0}/{Crowd.Length:0} 시계 {clock:0} 파수 {string.Join(" ", pasu.Select(p => $"{(p.Mech.Stopped ? "멈춤" : p.Friend ? "확인" : p.OnPeople ? "사람" : "카야")}{p.Pilot * 100:0}@{p.transform.position:0}"))}";
        PasuPilot LastOne => pasu.FirstOrDefault(p => p.Last);
        /// <summary>마지막 파수와 행렬 사이</summary>
        Vector3 Guard { get { var c = LastOne; var a = c ? c.transform.position : PostC; var b = People(a); var p = Vector3.Lerp(a, b, 0.5f); p.y = 0; return p; } }

        IEnumerator Start()
        {
            marks = MapMarkers.I; back = (Pasu[2].transform.position, Pasu[2].transform.rotation); bool fresh = Game.Checkpoint != "pasu"; Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(262, 60, 204))); var route = marks.All("refuge").Select(s => s.At).ToList(); Crowd.Begin(route, 8); float lampAt = Crowd.Length - Short; if (!fresh) Crowd.Begin(route, lampAt);
            var start = marks.One("start"); Enter((fresh ? start.At : new Vector3(6, 0, 6)) + Vector3.up * 0.2f, fresh ? start.Look : Quaternion.Euler(0, 90, 0), fresh); Player.CanFire = false;
            var at = Crowd.On(Crowd.Head, out var ahead); dur = WalkerMate.Make("Walker_Dur", at + Vector3.up * 0.2f, Quaternion.LookRotation(ahead), Crowd.Speed * 1.3f, MateLamp); dur.Follow = () => Crowd.On(Crowd.Head); { var l = dur.GetComponentInChildren<WorkLamp>(); l.Lights[1].enabled = false; l.Lenses[1].sharedMaterial = l.Dark; } // 한쪽 등이 나가 있다
            var tail = fresh ? marks.One("start").At + new Vector3(6, 0.2f, 6) : Crowd.On(Crowd.Head - Crowd.Size - 6) + Vector3.up * 0.2f; var b1 = Instantiate(GameAssets.Prefab("B1_S"), tail, start.Look); b1.name = "B1_Sea"; sea = b1.AddComponent<AllyPilot>(); sea.Mech.TakenScale = 0; sea.Follow = () => Crowd.On(Crowd.Head - Crowd.Size - 5); // 세아는 행렬의 끝을 지킨다
            View(me.transform.eulerAngles.y); Sound.Ambience("wind_loop", 0.3f); while (Game.Busy) yield return null; began = Time.time;
            if (fresh) { yield return Walk(lampAt); if (!Alive) yield break; yield return Lamps(); } else { LampRow.I.All("power", true); Crowd.Down = true; }
            if (!Alive) yield break; yield return Wake(); if (!Alive) yield break; yield return Ninety(); if (Alive) yield return Win();
        }
        void Keep() { var s = Settings.Save; s.mission = "08"; s.checkpoint = Game.Checkpoint = "pasu"; Settings.SaveProgress(); Carry(); }

        IEnumerator Walk(float to)
        {
            now = Stage.Walk; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 3.6f); hud.Goal("행렬 앞에서 함께 걷는다", "피란민 약 130명"); Radio.Say("prep", 1, 20); yield return new WaitForSeconds(2); hud.Hint("맨 앞의 낡은 보행기 옆에서 걷는다. 멀어지면 행렬이 기다린다", 7); yield return new WaitForSeconds(5); float away = 0, farAt = -99, half = Crowd.Length * 0.47f;
            while (Alive && Crowd.Head < to)
            {
                float d = Flat(dur.transform.position - me.transform.position); Crowd.Go = d < Again; away = d > Again ? away + Time.deltaTime : 0; if (away > 1.2f && Time.time > farAt + 18) { farAt = Time.time; Radio.Say("far", 2, 4, true); } if (Crowd.Head > half) Radio.Say("walk", 1, 30);
                hud.Point(d > 14 ? dur.transform.position : (Vector3?)null, "두르"); hud.GoalSub(d > Again ? "행렬이 기다리고 있다" : $"용광로 건물까지 {Mathf.CeilToInt(Crowd.Length - Crowd.Head)}m"); yield return null;
            }
            Crowd.Go = false; hud.Point(null, "");
        }
        IEnumerator Lamps()
        {
            now = Stage.Lamps; while (Radio.Busy && Alive) yield return null; Keep(); hud.Goal("", ""); Sound.Ui("hum_loop", 0.5f); yield return new WaitForSeconds(1.2f); LampRow.I.Run("power", true, 0.42f, i => Sound.Ui("relay", 0.5f)); yield return new WaitForSeconds(1.6f); Radio.Say("lamp", 3, 20); bool cheer = false, back = false;
            while (Alive && Radio.Busy) { if (Radio.Current != null && Radio.Current.Who == "f2" && !cheer) { cheer = true; Sound.Ui("cheer", 0.5f); } if (Radio.Current != null && Radio.Current.Who == "kaya" && !back) { back = true; me.Shove(-me.transform.forward * 7); Crowd.Down = true; } yield return null; } // 기체가 뒤로 한 걸음 물러난다
            Crowd.Down = true;
        }
        PasuPilot Out(int i, Vector3 post, bool last)
        {
            var p = PasuPilot.Begin(Pasu[i], Red, post, last); p.Choose = Choose; pasu.Add(p); p.OnPilotHurt += () => { if (!Over) hud.Hint("조종석이다 — 안에 사람이 있다. 머리와 팔만 쏜다", 3); }; p.OnPilotLost += () => { if (!failing) { failing = true; StartCoroutine(Lose("failPilot", "파수 조종사 부상", "조종석은 몸통 한가운데입니다. 둥근 머리나 총을 든 오른팔을 쏘면 멈춥니다.")); } };
            p.OnCrowd += () => { if (!failing) { failing = true; StartCoroutine(Dark("행렬이 맞았다", "파수는 보이는 것 가운데 무장한 쪽을 먼저 겨눕니다. 숨으면 총구가 행렬로 돌아갑니다. 늘 파수의 눈앞에 서 있으십시오.")); } }; p.OnEnd += Ended; p.Mech.OnHurt += (d, z, a) => { if (d.From == me && a > 0) hud.Hit(false); }; return p;
        }
        void Ended(PasuPilot p) { if (Over) return; hud.Hit(true); if (++down == 1) Radio.Say("down1", 2, 12); }
        /// <summary>파수가 겨눌 것. 신호를 끄기 전에는 두르의 보행기, 그 뒤에는 보이는 카야가 먼저다</summary>
        (Vector3, bool)? Choose(PasuPilot p)
        {
            if (!off) return (dur.Mech.Center, false); var from = p.transform.position; var crowd = People(from); if (p.Last) { if (Between(from, crowd, me.transform.position)) return (me.Center, false); return (crowd + Vector3.up, true); }
            if (p.Sees(me.Center) || p.Sees(me.Center + Vector3.up * 1.4f)) return (me.Center, false); if (p.Sees(dur.Mech.Center)) return (dur.Mech.Center, true); foreach (var x in Crowd.People) if (p.Sees(x.position + Vector3.up)) return (x.position + Vector3.up, true); return null;
        }
        Vector3 People(Vector3 from) { var best = dur.transform.position; float near = Flat(best - from); foreach (var x in Crowd.People) { float d = Flat(x.position - from); if (x.gameObject.activeSelf && d < near) { near = d; best = x.position; } } return best; }
        /// <summary>p가 a와 b를 잇는 선을 몸으로 막고 있는지</summary>
        public static bool Between(Vector3 a, Vector3 b, Vector3 p) { a.y = b.y = p.y = 0; var d = b - a; float t = Vector3.Dot(p - a, d) / Mathf.Max(0.01f, d.sqrMagnitude); return t > 0.02f && t < 1.05f && (a + d * t - p).magnitude < 4.2f; }

        IEnumerator Wake()
        {
            now = Stage.Wake; while (Radio.Busy && Alive) yield return null; if (!Alive) yield break; yield return Show(ShedShot(Shed.transform), Doors()); Sound.Music("music_tension", 0.6f); hud.Goal("행렬 앞을 막아선다", "동쪽 창고에서 파수가 나온다"); hud.Point(Front, "여기"); Out(0, PostA, false); yield return new WaitForSeconds(1.2f); Out(1, PostB, false); Radio.Say("pasu", 3, 20); yield return null; while (Alive && Radio.Busy) yield return null;
        }
        /// <summary>창고 안에서 바깥을 보고 선 세 기의 자리. 문은 창고의 +Z 쪽이다</summary>
        public static Vector3 Berth(int i) => new Vector3((i - 1) * 4.1f, 0.04f, -1.1f);
        public static HangarStage.Shot ShedShot(Transform shed) => Cut(shed, new Vector3(-6.4f, 1.9f, 11.5f), new Vector3(0.4f, 2.7f, -1), 52, new Vector3(0.9f, 0.1f, -1.6f));
        /// <summary>창고 문이 안에서 밀려 열린다. 육각판에 불이 차례로 들어온다</summary>
        IEnumerator Doors()
        {
            for (int i = 0; i < 3; i++) { Pasu[i].Driven = true; Pasu[i].transform.SetPositionAndRotation(Shed.transform.TransformPoint(Berth(i)), Shed.transform.rotation); Pasu[i].gameObject.SetActive(true); }
            yield return new WaitForSeconds(0.5f); var open = StartCoroutine(Shed.Open(2.6f)); yield return new WaitForSeconds(1.3f); foreach (var p in Pasu) { StartCoroutine(p.Wake(0.022f)); yield return new WaitForSeconds(0.45f); } yield return open; yield return new WaitForSeconds(1.1f);
            Pasu[2].Sleep(); Pasu[2].gameObject.SetActive(false); Pasu[2].transform.SetPositionAndRotation(back.position, back.rotation); /* 마지막 한 기는 창고 뒤로 돌아 북쪽에서 나온다 */
        }
        IEnumerator Ninety()
        {
            now = Stage.Hold; hud.Point(null, ""); float from = Time.time; Sound.Music("music_sorrow", 0.65f); hud.Big($"{Need:0}초", "명부가 다 들어올 때까지 버틴다", 3); Radio.Say("signal", 3, 20); Player.CanFire = true; bool told = false;
            while (Alive && clock < Need - 0.5f)
            {
                clock = Time.time - from; if (!off && clock > 3 && !Radio.Busy) { off = true; hud.Blink(); foreach (var p in pasu) p.Hold = false; Sound.Ui("plug", 0.9f); hud.Big("식별 신호 끔", "총구가 이쪽을 본다", 2.6f); hud.Hint("머리의 둥근 것이나 총 든 팔을 쏜다. 몸통에는 사람이 타고 있다", 8); Radio.Say("rule", 3, 20); }
                if (off && pasu.Any(p => p.Bursts > 0)) Radio.Say("beat", 1, 30); foreach (var (t, id) in new[] { (30, "t30"), (60, "t60"), (80, "t80") }) if (clock > t && clock < t + 4) Radio.Say(id, 4, 4);
                if (clock > 56 && down < 2) Help(); var c = LastOne; bool two = down >= 2; if (!c && two && clock > 40) { c = Out(2, PostC, true); c.Hold = false; if (!told) hud.Hint("북쪽 창고 뒤에서 한 기가 더 나온다", 4); } if (c && two && !told) { told = true; now = Stage.Last; Player.CanFire = false; Radio.Say("down2", 3, 12); hud.Big("쏘지 않는다", "마지막 파수와 행렬 사이에 선다", 3.4f); }
                hud.Goal(now == Stage.Last ? "쏘지 않고 막아선다" : "행렬 앞에서 버틴다", $"명부 확인까지 {Mathf.CeilToInt(Need - clock)}초"); if (c) hud.Point(Guard, "막아설 곳"); if (off) Cover(); yield return null;
            }
        }
        /// <summary>지금 총구와 행렬 사이를 막고 있는지, 아니면 어느 쪽으로 얼마나 가야 하는지를 한곳에 보여 준다</summary>
        void Cover()
        {
            PasuPilot open = null; bool any = false; foreach (var p in pasu) { if (p.Mech.Stopped || p.Friend || p.Hold) continue; any = true; bool free = p.OnPeople || p.Last && !Between(p.transform.position, People(p.transform.position), me.transform.position); if (free && (!open || p.Last)) open = p; }
            if (!any) return; if (!open) { hud.Shield(true, "행렬 보호 중"); return; } var a = open.transform.position; var at = open.Last ? Guard : Vector3.Lerp(a, People(a), 0.5f); hud.Shield(false, $"{Hud.Toward(at)}으로 {Mathf.Max(1, Mathf.CeilToInt(Flat(at - me.transform.position)))}m — 총구 앞을 막는다");
        }
        /// <summary>마지막 한 기가 나오기 전에 남은 파수의 총 든 팔을 세아가 쏜다. 두 쪽을 한꺼번에 막을 수는 없다</summary>
        void Help()
        {
            foreach (var p in pasu.ToArray()) if (!p.Last && !p.Mech.Stopped) { var from = sea.Mech.Rig.Muzzle.position; var at = p.Mech.Rig["ElbowR"].position; var dir = (at - from).normalized; Fx.Beam(from, at, Fx.Style.Ally); Sound.At("gun_fire", from, 1, 0.62f); sea.Mech.Pose.Fire("Marksman"); p.Mech.Hurt(Zone.ArmR, new Damage { Amount = 9999, From = sea.Mech, Point = at, Dir = dir, PartScale = 1 }); }
        }
        IEnumerator Win()
        {
            now = Stage.Confirm; Won = true; hud.Point(null, ""); foreach (var p in pasu) p.Confirm(White); Player.CanFire = false; Sound.Ui("ready", 0.9f); Sound.Music(null, 0); Record(); Game.Last.Guarded = new[] { ("행렬", "모두 무사"), ("멈춘 파수", $"{down}기") }; hud.Goal("임무 완료", ""); hud.Big("아군 확인", "총이 스스로 내려간다", 4); yield return new WaitForSeconds(4); while (Radio.Busy) yield return null; yield return Talk("gate", GateShots, null, true); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        /// <summary>용광로 건물 앞 대화의 카메라 자리</summary>
        public Dictionary<string, HangarStage.Shot> GateShots()
        {
            var c = LastOne ? LastOne.Mech : null; if (c) { c.Warp(PostC + Vector3.up * 0.1f, Quaternion.Euler(0, 250, 0)); c.Bow = true; } Truck.gameObject.SetActive(true); Hold(KayaAt, Quaternion.Euler(0, 62, 0)); me.Bow = true; Crowd.Down = false; Crowd.Go = true; dur.Follow = null; dur.Mech.Warp(new Vector3(-9, 0.1f, 30), Quaternion.Euler(0, 30, 0)); return Gate(c ? c.transform : me.transform, me.transform, Truck);
        }
        public static Dictionary<string, HangarStage.Shot> Gate(Transform pasu, Transform kaya, Transform truck) => new Dictionary<string, HangarStage.Shot>
        {
            ["door"] = new HangarStage.Shot(new Vector3(1.5f, 2.6f, 13), new Vector3(-1.5f, 4.6f, 42), 50, new Vector3(-1.2f, 0.1f, 0.6f)), ["pasu"] = Cut(pasu, new Vector3(3.6f, 1.6f, 6.2f), new Vector3(0, 3.0f, 0), 46, new Vector3(-0.6f, 0.05f, -0.3f)), ["kaya"] = Cut(kaya, new Vector3(-3.4f, 1.5f, 5.8f), new Vector3(0.1f, 2.6f, 0), 44, new Vector3(0.6f, 0.1f, -0.2f)),
            ["truck"] = Cut(truck, new Vector3(5.6f, 2.2f, 7.5f), new Vector3(0, 2, 1), 46, new Vector3(-0.6f, 0.05f, -0.2f)), ["back"] = Cut(truck, new Vector3(3.6f, 2, -10.5f), new Vector3(0, 2, -4.5f), 42, new Vector3(-0.4f, 0.05f, 0.4f)), ["lamps"] = new HangarStage.Shot(new Vector3(3.5f, 2.4f, 34), new Vector3(5, 5, 0), 50, new Vector3(0.4f, 0.1f, -0.4f)),
        };
    }
}
