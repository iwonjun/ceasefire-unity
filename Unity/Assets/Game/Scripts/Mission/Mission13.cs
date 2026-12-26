using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 결말 「가로등」: 불 꺼진 골목을 걸어 정류장에 간다 → 첫 등의 스위치를 올린다 → 아무 소리도 나지 않는 것을 기다린다 → 골목의 등을 마음대로 하나씩 켠다.
    /// 적도 실패도 시간 제한도 없다. 다섯 번째 등부터는 기다리는 동안 콧노래가 나온다.
    /// </summary>
    public sealed class Mission13 : Mission
    {
        // 장면을 만들 때 놓아 둔다
        public Transform[] People; public Transform Child, Knob;
        public const string Row = "alley"; public const int First = 9; public static readonly Vector3 Stop = new Vector3(-65.5f, 0.05f, 5.5f), Under = new Vector3(-71.2f, 0, 10.6f); /// <summary>마지막에 골목을 내려다보는 자리</summary>
        public static readonly Vector3 Above = new Vector3(-61, 92, -27), Below = new Vector3(-59, 0, 3); const float Speed = 4.2f, Use = 6.5f, Quietly = 6;
        enum Stage { Walk, Switch, Listen, Alley, Done }
        Stage now; WorkLamp work; Vector3[] lamps; bool[] lit; bool held; float breath;
        int Lit => lit?.Count(x => x) ?? 0;
        public override string StageName => now.ToString(); protected override bool Fighting => false; protected override string MechTip => ""; public override string Note => $"켠 등 {Lit}";
        public override Vector3? Errand => now == Stage.Walk ? Stop : now == Stage.Switch ? Spot(First) : now == Stage.Alley && Next() is int n && n >= 0 ? Spot(n) : (Vector3?)null;
        public override bool CanUse => !held && (now == Stage.Switch && Reach(First) || now == Stage.Alley && Near() >= 0);

        /// <summary>등 앞에 서는 자리. 골목 한가운데나 큰길 쪽으로 물러난 곳이다</summary>
        Vector3 Spot(int i) { var p = lamps[i]; return Mathf.Abs(p.x + 58.5f) < 7.5f ? new Vector3(-58.5f + (p.x + 58.5f) * 0.45f, 0, p.z) : new Vector3(p.x + (p.x < -58.5f ? 3 : -3), 0, p.z - 5.2f); }
        bool Reach(int i) => Flat(Spot(i) - me.transform.position) < Use || Flat(lamps[i] - me.transform.position) < Use;
        int Next() { int best = -1; float near = 1e9f; for (int i = 0; i < lamps.Length; i++) { float d = Flat(Spot(i) - me.transform.position); if (!lit[i] && d < near) { near = d; best = i; } } return best; }
        int Near() { int n = Next(); return n >= 0 && Reach(n) ? n : -1; }

        IEnumerator Start()
        {
            marks = MapMarkers.I; bool late = Game.Checkpoint == "lamps"; var row = LampRow.I; int count = row.Steps(Row); lamps = new Vector3[count]; lit = new bool[count]; foreach (var l in row.Lamps) if (l.Group == Row) { var p = l.Light.transform.position; lamps[l.Order] = new Vector3(p.x, 0, p.z); } row.All(Row, false); Nav.Build(new Bounds(new Vector3(-60, 12, 0), new Vector3(150, 60, 160)));
            var start = marks.One("start"); var body = Instantiate(GameAssets.Prefab("B1_End"), late ? Stop : start.At + Vector3.up * 0.1f, late ? Quaternion.Euler(0, 315, 0) : start.Look); body.name = "B1_End"; Paints.Dress(body.GetComponent<MechRig>()); var mech = body.AddComponent<Mech>(); mech.Setup("B1", false, 900, new Dictionary<string, float>()); mech.WalkSpeed = Speed; mech.TurnRate = 95; mech.TurnTime = 0.3f; mech.TakenScale = 0; Quiet(mech); work = body.GetComponentInChildren<WorkLamp>(true); work.Set(true);
            me.Pose.OnStep = () => { Sound.At("step_" + UnityEngine.Random.Range(1, 4), me.transform.position, 0.55f); CameraRig.Thump(me.transform.position, 0.05f, 30); Fx.Step(me.Rig, 0.5f); };
            cam = Camera.main.gameObject.AddComponent<CameraRig>(); cam.Target = me; cam.Yaw = me.transform.eulerAngles.y; cam.Snap(); Game.Mouse(false); began = Time.time; Sound.Music(null, 0); Sound.Ambience("wind_loop", 0.4f); held = true; while (Game.Busy) yield return null; held = false;
            if (!late) { yield return Walk(); yield return Talk(); yield return Switch(); yield return Listen(); Keep(); } else { Light(First, 0); Child.position = Under; Knob.localRotation = Quaternion.identity; }
            yield return Alley(); yield return End();
        }
        void Keep() { var s = Settings.Save; s.mission = Game.Mission; s.checkpoint = Game.Checkpoint = "lamps"; Settings.SaveProgress(); }
        void Light(int i, float loud) { lit[i] = true; LampRow.I.Step(Row, i, true); if (loud > 0) { Sound.At("relay", lamps[i] + Vector3.up * 5, loud); Sound.At("plug", lamps[i] + Vector3.up, loud); } }

        IEnumerator Walk()
        {
            now = Stage.Walk; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 4); hud.Goal("골목을 지나 정류장으로 간다", "서두르지 않아도 된다"); hud.Point(Stop, "정류장"); hud.Hint($"{GameInput.Key("move")} 걷기", 6); while (Flat(Stop - me.transform.position) > 4) yield return null;
        }
        /// <summary>정류장 앞의 대화. 카메라 자리는 그림을 찍을 때도 쓴다</summary>
        IEnumerator Talk()
        {
            float since = Time.time; Talking = true; hud.Hidden = true; hud.Point(null, ""); hud.Hint(""); Radio.Clear(); yield return FieldTalk.Run("street", () => { me.Warp(Stop, Quaternion.Euler(0, 315, 0)); cam.Yaw = 315; cam.Pitch = -4; return Shots13(me.transform); }, null, 12); cam.Snap(); hud.Hidden = false; Talking = false; began += Time.time - since; StartCoroutine(Game.Shade(0, 0.9f));
        }
        public static Dictionary<string, HangarStage.Shot> Shots13(Transform kaya) => new Dictionary<string, HangarStage.Shot>
        {
            ["alley"] = new HangarStage.Shot(new Vector3(-74.5f, 1.7f, 1), new Vector3(-64.5f, 3.1f, 5), 56, new Vector3(0.7f, 0.1f, 0.3f)), ["names"] = new HangarStage.Shot(new Vector3(-70.6f, 1.7f, 9.3f), new Vector3(-73.8f, 1.75f, 14.6f), 46, new Vector3(-0.7f, 0, 0.3f)), ["stop"] = new HangarStage.Shot(new Vector3(-75.5f, 1.9f, 4.2f), new Vector3(-83, 1.3f, 10.2f), 46, new Vector3(-0.5f, 0, 0.2f)),
            ["box"] = new HangarStage.Shot(new Vector3(-68.5f, 1.75f, 10.7f), new Vector3(-70, 1.35f, 13.1f), 40, new Vector3(-0.12f, -0.02f, 0.2f)), ["kaya"] = Cut(kaya, new Vector3(-3.2f, 1.5f, 6), new Vector3(0, 2.9f, 0), 46, new Vector3(0.5f, 0.05f, -0.2f)), ["back"] = new HangarStage.Shot(new Vector3(-70.8f, 2.1f, 12.2f), new Vector3(-83, 1.2f, 8.6f), 42, new Vector3(0.1f, 0, -0.3f)),
        };
        IEnumerator Switch()
        {
            now = Stage.Switch; string use = GameInput.Key("saber"); hud.Goal("스위치를 올린다"); hud.Point(lamps[First], "첫 번째 등"); while (true) { if (CanUse) { hud.Hint($"{use} — 스위치를 올린다", 0.3f); if (GameInput.Now.Saber) break; } yield return null; }
            held = true; hud.Goal(""); hud.Point(null, ""); hud.Hint(""); Sound.Ui("cable", 0.4f); var from = Knob.localRotation; for (float t = 0; t < 1; t += Time.deltaTime / 0.42f) { Knob.localRotation = Quaternion.Slerp(from, Quaternion.identity, t * t); yield return null; } Knob.localRotation = Quaternion.identity; Light(First, 0.9f);
        }
        /// <summary>10월에는 여기서 세 발이 났다. 이번에는 아무 일도 일어나지 않는다</summary>
        IEnumerator Listen()
        {
            now = Stage.Listen; Sound.Ambience(null, 0); yield return new WaitForSeconds(Quietly); Sound.Ambience("wind_loop", 0.3f); var from = Child.position; float far = Vector3.Distance(from, Under), time = far / 1.3f; Child.rotation = Quaternion.LookRotation(Under - from); for (float t = 0; t < 1; t += Time.deltaTime / time) { Child.position = Vector3.Lerp(from, Under, t); Child.rotation = Quaternion.LookRotation(Under - from); Crowd.Carry(Child, true, Time.deltaTime); yield return null; } Child.rotation = Quaternion.LookRotation(me.transform.position - Under);
            for (float t = 0; t < 1.4f; t += Time.deltaTime) { Crowd.Carry(Child, false, Time.deltaTime); yield return null; } yield return work.Blink(); yield return new WaitForSeconds(0.6f); var flame = Child.GetChild(0).Find("Glass").gameObject; var shine = Child.GetComponentInChildren<Light>(); flame.SetActive(false); shine.enabled = false; yield return new WaitForSeconds(0.3f); flame.SetActive(true); shine.enabled = true; /* 작업등에 등불이 대답한다 */ yield return new WaitForSeconds(1.2f); Radio.Say("next", 3); while (Radio.Busy) yield return null; held = false;
        }
        IEnumerator Alley()
        {
            now = Stage.Alley; string use = GameInput.Key("saber"); hud.Goal("골목의 등을 켠다", ""); float told = Time.time;
            while (Lit < lamps.Length)
            {
                int next = Next(); hud.GoalSub($"켠 등 {Lit}/{lamps.Length} · 순서는 마음대로다"); hud.Point(lamps[next], "꺼진 등"); int at = Near(); if (at >= 0) { hud.Hint($"{use} — 등을 켠다", 0.3f); if (GameInput.Now.Saber) yield return One(at); } yield return null;
            }
        }
        // 켤 때마다 잠깐 멈춰 듣는다. 다섯 번째부터는 콧노래를 부른다
        IEnumerator One(int i)
        {
            held = true; hud.Hint(""); hud.Point(null, ""); Light(i, 0.8f); int n = Lit; hud.GoalSub($"켠 등 {n}/{lamps.Length}"); yield return new WaitForSeconds(1.6f); if (n >= 5) { Sound.Ui("hum_song_" + (1 + (n - 5) % 4), 0.55f); yield return new WaitForSeconds(2.6f); } if (n == 6) { Radio.Say("hum", 3); while (Radio.Busy) yield return null; } if (n == 8) StartCoroutine(Bells()); held = false;
        }
        IEnumerator Bells() { var top = new Vector3(0, 22, 0); for (int i = 0; i < 9; i++) { Sound.At("bell", top, 1, 1); yield return new WaitForSeconds(2.1f); } }
        /// <summary>골목이 끝까지 밝다. 화면이 천천히 위로 올라간다</summary>
        IEnumerator End()
        {
            now = Stage.Done; held = true; hud.Goal(""); hud.Point(null, ""); hud.Hint(""); Game.Last = new Game.Report { Time = Time.time - began, HP = 1, Tries = Game.Tries, Guarded = new[] { ("켠 등", $"{lamps.Length}개") } }; Settings.Save.Finish(Game.Mission, Game.Last.Time); Settings.SaveProgress(); yield return new WaitForSeconds(1.5f);
            cam.enabled = false; var eye = cam.transform; Vector3 a = eye.position, b = Above; var from = eye.rotation; var to = Quaternion.LookRotation(Below - b); float fov = cam.Cam.fieldOfView; Sound.Ui("hum_song_4", 0.4f);
            for (float t = 0; t < 1; t += Time.deltaTime / 13) { float k = Mathf.SmoothStep(0, 1, t); eye.SetPositionAndRotation(Vector3.Lerp(a, b, k * k), Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t * 1.6f))); cam.Cam.fieldOfView = Mathf.Lerp(fov, 50, k); yield return null; }
            Sound.Music("music_end", 0.6f); hud.Big("정전", "", 5); yield return new WaitForSeconds(5.5f); Won = true; yield return Game.Shade(1, 1.6f); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        protected override void Update()
        {
            base.Update(); if (!me || !cam) return; var s = held || Talking || now == Stage.Done ? default : GameInput.Now; var basis = Quaternion.Euler(0, cam.Yaw, 0); me.Wish = basis * new Vector3(s.Move.x, 0, s.Move.y); if (!Talking) me.Facing = me.Wish.sqrMagnitude > 0.04f ? me.Wish.normalized : me.transform.forward; me.AimPoint = me.Center + me.transform.forward * 30;
        }
    }
}
