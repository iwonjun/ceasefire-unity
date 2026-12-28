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
        public const string Row = "alley"; public const int First = 9; public static readonly Vector3 Stop = new Vector3(-65.5f, 0.05f, 5.5f), Under = new Vector3(-71.2f, 0, 10.6f);
        const float Speed = 4.2f, Use = 6.5f, Quietly = 6;
        enum Stage { Walk, Switch, Listen, Alley, Stay, Done }
        Stage now; WorkLamp work; Vector3[] lamps; bool[] lit; bool held, ready;
        int Lit => lit?.Count(x => x) ?? 0;
        public override string StageName => now.ToString(); protected override bool Fighting => false; protected override string MechTip => ""; public override string Note => $"켠 등 {Lit}";
        public override Vector3? Errand => now == Stage.Walk ? Stop : now == Stage.Switch ? Spot(First) : now == Stage.Alley && Next() is int n && n >= 0 ? Spot(n) : now == Stage.Stay ? me.transform.position : (Vector3?)null;
        public override bool CanUse => !held && (now == Stage.Switch && Reach(First) || now == Stage.Alley && Near() >= 0 || now == Stage.Stay && ready);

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
            yield return Alley(); yield return Stay(); yield return End();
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
            float since = Time.time; Talking = true; hud.Off(); hud.Point(null, ""); hud.Hint(""); Radio.Clear(); yield return FieldTalk.Run("street", () => { me.Warp(Stop, Quaternion.Euler(0, 315, 0)); cam.Yaw = 315; cam.Pitch = -4; return Shots13(me.transform); }, null, 12); hud.Hidden = false; Talking = false; began += Time.time - since;
        }
        public static Dictionary<string, HangarStage.Shot> Shots13(Transform kaya) => new Dictionary<string, HangarStage.Shot>
        {
            ["alley"] = new HangarStage.Shot(new Vector3(-74.5f, 1.7f, 1), new Vector3(-64.5f, 3.1f, 5), 56, new Vector3(0.7f, 0.1f, 0.3f)), ["names"] = new HangarStage.Shot(new Vector3(-70.6f, 1.7f, 9.3f), new Vector3(-73.8f, 1.75f, 14.6f), 46, new Vector3(-0.7f, 0, 0.3f)), ["stop"] = new HangarStage.Shot(new Vector3(-75.5f, 1.9f, 4.2f), new Vector3(-83, 1.3f, 10.2f), 46, new Vector3(-0.5f, 0, 0.2f)),
            ["box"] = new HangarStage.Shot(new Vector3(-68.5f, 1.75f, 10.7f), new Vector3(-70, 1.35f, 13.1f), 40, new Vector3(-0.12f, -0.02f, 0.2f)), ["kaya"] = Cut(kaya, new Vector3(-3.2f, 1.5f, 6), new Vector3(0, 2.9f, 0), 46, new Vector3(0.5f, 0.05f, -0.2f)), ["back"] = new HangarStage.Shot(new Vector3(-70.8f, 2.1f, 12.2f), new Vector3(-83, 1.2f, 8.6f), 42, new Vector3(0.1f, 0, -0.3f)),
        };
        IEnumerator Switch()
        {
            now = Stage.Switch; string use = GameInput.Key("saber"); hud.Goal("스위치를 올린다"); hud.Point(lamps[First], "첫 번째 등"); while (true) { if (CanUse) { hud.Hint($"{use} — 스위치를 올린다", 0.3f); if (GameInput.Now.Saber) break; } yield return null; }
            held = true; hud.Goal(""); hud.Point(null, ""); hud.Hint(""); Sound.Ui("cable", 0.4f); Light(First, 0.9f); /* 누른 그때 켜진다. 손잡이는 그 뒤에 마저 돌아간다 */ var from = Knob.localRotation; for (float t = 0; t < 1; t += Time.deltaTime / 0.3f) { Knob.localRotation = Quaternion.Slerp(from, Quaternion.identity, Mathf.Sqrt(t)); yield return null; } Knob.localRotation = Quaternion.identity;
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
        /// <summary>골목이 끝까지 밝다. 걸어 다니며 볼 수 있고, 3초 뒤부터 새로 눌러야 마지막 장면으로 넘어간다</summary>
        IEnumerator Stay()
        {
            now = Stage.Stay; ready = false; hud.Goal("골목이 끝까지 밝다", ""); hud.Point(null, ""); hud.Hint(""); yield return new WaitForSeconds(3); while (GameInput.Now.SaberHeld) yield return null; ready = true; yield return null; string use = GameInput.Key("saber"); while (!GameInput.Now.Saber) { hud.Hint($"{use} — 계속", 0.3f); yield return null; } ready = false;
        }
        // 켤 때마다 잠깐 멈춰 듣는다. 다섯 번째부터는 콧노래를 부른다
        IEnumerator One(int i)
        {
            held = true; hud.Hint(""); hud.Point(null, ""); Light(i, 0.8f); int n = Lit; hud.GoalSub($"켠 등 {n}/{lamps.Length}"); yield return new WaitForSeconds(1.6f); if (n >= 5) { Sound.Ui("hum_song_" + (1 + (n - 5) % 4), 0.55f); yield return new WaitForSeconds(2.6f); } if (n == 6) { Radio.Say("hum", 3); while (Radio.Busy) yield return null; } if (n == 8) StartCoroutine(Bells()); held = false;
        }
        IEnumerator Bells() { var top = new Vector3(0, 22, 0); for (int i = 0; i < 9; i++) { Sound.At("bell", top, 1, 1); yield return new WaitForSeconds(2.1f); } }
        const float Axis = -58.5f, From = 15, Pace = 2.3f, Turned = 3.2f, Whole = 17; // 골목의 가운데 줄, 걷기 시작하는 곳, 걷는 빠르기, 돌아서는 데 걸리는 때, 전체 길이
        /// <summary>마지막 카메라가 가는 길(t는 0~1). B1의 앞에서 골목을 따라 물러나며 켜진 등을 한 줄로 담는다. 위에서 내려찍지 않는다</summary>
        public static (Vector3 At, Vector3 Look, float Fov) Leaving(float t)
        {
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 1, t)), up = k * k; return (new Vector3(Mathf.Lerp(-55.6f, -53.6f, k), Mathf.Lerp(2, 4.6f, up), Mathf.Lerp(5.6f, -45, k)), new Vector3(Axis, Mathf.Lerp(3.2f, 7.5f, k), Mathf.Lerp(From + 1, 0, k)), Mathf.Lerp(50, 46, k));
        }
        /// <summary>걷기 시작한 지 s초 뒤에 B1이 있는 곳(골목을 따라 남쪽으로)</summary>
        public static float Gone(float s) => s <= 0 ? 0 : s < 1.2f ? Pace * s * s / 2.4f : Pace * (s - 0.6f);
        /// <summary>뒤따르는 등불들의 자리. 두셋씩 흩어져 걷는다</summary>
        public static Vector3 Follow(int i, float z) => Floor(new Vector3(Axis - 3.4f + i % 4 * 2.2f + (i * 7 % 5) * 0.22f, 0, z + 6 + i / 4 * 2.3f + (i * 5 % 3) * 0.6f));
        static Vector3 Floor(Vector3 p) => new Vector3(p.x, Physics.Raycast(new Vector3(p.x, 3, p.z), Vector3.down, out var h, 6, Layers.WorldMask) ? h.point.y : 0.05f, p.z);
        /// <summary>골목이 끝까지 밝다. B1이 사람들을 돌아보고, 앞장서서 걷는다. 등불들이 뒤를 따르고 카메라는 등이 켜진 골목을 따라 물러난다</summary>
        IEnumerator End()
        {
            now = Stage.Done; held = true; hud.Goal(""); hud.Point(null, ""); hud.Hint(""); Game.Last = new Game.Report { Time = Time.time - began, HP = 1, Tries = Game.Tries, Guarded = new[] { ("켠 등", $"{lamps.Length}개") } }; Settings.Save.Finish(Game.Mission, Game.Last.Time); Settings.SaveProgress(); yield return new WaitForSeconds(1.5f);
            cam.enabled = false; hud.Off(); var eye = cam.transform; Bright.Cut(); Filming = true; var folk = People.Where(p => p != Child).Take(22).ToArray(); bool sang = false, named = false; UnityEngine.UI.Text a = null, b = null; var all = folk.Append(Child).ToArray();
            for (float t = 0; t < Whole + 4.5f; t += Time.deltaTime)
            {
                float gone = Gone(t - Turned), v = t < Turned ? 0 : Mathf.Min(1, (t - Turned) / 1.2f) * Pace, z = From - gone; me.Drive(Floor(new Vector3(Axis, 0, z)), Quaternion.Euler(0, Mathf.Lerp(-22, 180, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.9f, Turned, t))), 0), Vector3.back * v); me.AimPoint = me.Center + me.transform.forward * 30;
                for (int i = 0; i < all.Length; i++) { float late = 0.5f + i % 5 * 0.22f, mine = Gone(t - Turned - late); all[i].SetPositionAndRotation(Follow(i, From - mine), Quaternion.Euler(0, 180 + (i * 37 % 24) - 12, 0)); Crowd.Carry(all[i], t > Turned + late, Time.deltaTime, i); }
                var (at, look, fov) = Leaving(t / Whole); eye.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); cam.Cam.fieldOfView = fov; if (!sang && t > 1) { sang = true; Sound.Ui("hum_song_4", 0.4f); } if (!named && t > Whole * 0.62f) { named = true; Sound.Music("music_end", 0.6f); var c = Ui.Canvas("EndTitle", 30).transform; a = Ui.Label(c, "정전", 118, default, new Vector2(0.5f, 0.5f), new Vector2(0, 268), new Vector2(900, 150), TextAnchor.MiddleCenter, true, false); b = Ui.Label(c, "停戰", 40, default, new Vector2(0.5f, 0.5f), new Vector2(0, 172), new Vector2(900, 60), TextAnchor.MiddleCenter, false, false); }
                if (a) { float k = Mathf.SmoothStep(0, 1, (t - Whole * 0.62f) / 2.6f); a.color = new Color(1, 0.84f, 0.56f, k); b.color = new Color(1, 0.84f, 0.56f, 0.85f * Mathf.Clamp01(k * 2 - 1)); } /* 켜진 등과 같은 색 */ yield return null;
            }
            Filming = false; Won = true; yield return Game.Shade(1, 1.6f); Game.Hangar(Game.HangarPart.After, Story.Now.Back);
        }
        protected override void Update()
        {
            base.Update(); if (!me || !cam) return; var s = held || Talking || now == Stage.Done ? default : GameInput.Now; var basis = Quaternion.Euler(0, cam.Yaw, 0); me.Wish = basis * new Vector3(s.Move.x, 0, s.Move.y); if (!Talking) me.Facing = me.Wish.sqrMagnitude > 0.04f ? me.Wish.normalized : me.transform.forward; me.AimPoint = me.Center + me.transform.forward * 30;
        }
    }
}
