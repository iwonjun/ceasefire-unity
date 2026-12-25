using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Ceasefire
{
    /// <summary>
    /// 7번 미션 「10월의 밤」: 시민회관 앞 → 큰길 → 쓰러진 표지판 → 버스를 먼저 보냄 → 광장과 정류장 → 길목의 파수 → 변전소 → 스위치.
    /// 카야의 복구 보행기를 운전석에서 본다. 적도 실패도 없다. 스위치를 올려야만 끝나고, 기다려도 아무 일도 일어나지 않는다.
    /// </summary>
    public sealed class Mission07 : Mission
    {
        // 장면을 만들 때 놓아 둔다
        public Cockpit Cab; public GameObject MateLamp; public PasuWatch Pasu; public Transform Sign, Lever, Hand, Alarm, Mano;
        // 자리(m). 큰길은 서쪽(-x)에서 동쪽(+x)으로 간다
        public static readonly Vector3 SignTo = new Vector3(-40, 0, -9.4f), SignSpot = new Vector3(-51.5f, 0, 1.5f), Aside = new Vector3(-55, 0, -7.5f), Yard = new Vector3(123.5f, 0.3f, -6.5f), Behind = new Vector3(129.2f, 0.3f, -15.3f), /* 손잡이가 계기판 위로 보이는 거리 */ SwitchSpot = new Vector3(128.4f, 0.3f, -8.6f); public const float SignTurn = 94;
        public static readonly Vector3 BusFrom = new Vector3(-127, 0, 3), BusGoal = new Vector3(104, 0, 2); public static Rect Street => new Rect(-147, -37, 294, 74);
        public const float Before = -63, Past = -29, Corner = 99; const float Lead = 16, Speed = 4, Use = 3, LiftTop = 2.2f; /* 버스와의 간격, 버스가 서는 x, 걷는 빠르기, 스위치에 손이 닿는 거리, 표지판을 들 수 있는 높이 */ /// <summary>이보다 빠르게 닿으면 떨어뜨린 것으로 친다(m/s)</summary>
        public const float Gentle = 0.9f;

        enum Stage { Hall, Road, Sign, Pass, Plaza, Corner, Yard, Switch, Lit, Dark }
        Stage now = Stage.Hall; Bus bus; Road road; WalkerMate mother, pavel; Quaternion signFrom; Vector3 signAt; float best = -999, bestAt, offAt, swing, lift, liftSpeed, swingSpeed, breath; bool crane, soft, rung, called, saw; Text alarm, tag; AudioSource motor, hum;
        public override string StageName => now.ToString(); protected override bool Fighting => false; protected override string MechTip => "";
        public override Vector3? Errand => now == Stage.Sign ? SignSpot : now == Stage.Pass ? Aside : now == Stage.Yard ? Yard : now == Stage.Switch ? Stand : now == Stage.Hall || now >= Stage.Lit ? (Vector3?)null : Yard;
        public override bool CanUse => !crane && now == Stage.Sign && Reach(SignSpot) < 3.5f || now == Stage.Switch && Reach(Stand) < Use;
        public override GameInput.State? Hands => !crane ? null : new GameInput.State { Move = swing < 0.98f ? new Vector2(lift > 0.8f ? 1 : 0, lift < 1.2f ? 1 : 0) : new Vector2(0, liftSpeed > -0.6f ? -1 : 0) };
        public override string Note => bus ? $"버스 {bus.At:0}/{bus.Stop:0} {bus.transform.position:0} 어머니 {mother.transform.position:0} 표지판 {swing:0.00} {lift:0.0}m" : "";
        Vector3 Stand => SwitchSpot; float Reach(Vector3 p) => Flat(p - me.transform.position);

        /// <summary>표지판이 놓인 모습. 0은 길을 막은 자리, 1은 담 밑</summary>
        public static (Vector3 At, Quaternion Turn) SignPose(Vector3 from, Quaternion turn, float k) => (Vector3.Lerp(from, SignTo, k), Quaternion.Slerp(turn, turn * Quaternion.Euler(0, SignTurn, 0), k));
        void PutSign(float k, float up, float sway = 0) { var (p, q) = SignPose(signAt, signFrom, k); Sign.SetPositionAndRotation(p + Vector3.up * up, q * Quaternion.Euler(0, 0, sway)); }
        Vector3 SignHook => Sign.TransformPoint(new Vector3(2.6f, 1.9f, 0));

        IEnumerator Start()
        {
            marks = MapMarkers.I; bool late = Game.Checkpoint == "station"; signAt = Sign.position; signFrom = Sign.rotation; bus = Bus.Take("bus", "버스", Vector3.right); bus.Cruise = 3.6f; Lever.localRotation = Down;
            // 길은 표지판을 치운 뒤의 모습으로 한 번만 찾는다. 그 전에는 표지판 앞에서 기다리므로 막힌 길로 가지 않는다
            PutSign(1, 0); var own = bus.GetComponentsInChildren<Collider>(); foreach (var c in own) c.enabled = false; Physics.SyncTransforms(); road = new Road(Street, 0); Nav.Build(new Bounds(new Vector3(0, 12, 0), new Vector3(300, 60, 212))); foreach (var c in own) c.enabled = true; if (!late) PutSign(0, 0); if (!bus.Route(road, BusGoal)) Debug.LogError("버스가 갈 길이 없다"); if (late) bus.Place(Corner);
            var start = marks.One("start"); var east = Quaternion.LookRotation(Vector3.right); var body = Instantiate(GameAssets.Prefab("Walker_Old"), late ? new Vector3(116, 0.5f, -2) : start.At + Vector3.up * 0.2f, east); body.name = "Walker_6"; var mech = body.AddComponent<Mech>(); mech.Setup("3반 6호", false, 900, new Dictionary<string, float>()); mech.WalkSpeed = Speed; Quiet(mech); Cab.Ride(mech, 90);
            mother = WalkerMate.Make("Walker_1", me.transform.position + new Vector3(late ? -3 : 4, 0, -5), east, Speed * 1.08f, MateLamp); mother.Follow = Beside; pavel = WalkerMate.Make("Walker_2", bus.transform.position - bus.transform.forward * 13.5f + Vector3.up * 0.2f, east, Speed * 1.08f, MateLamp); pavel.Follow = () => bus.transform.position - bus.transform.forward * 13.5f;
            var note = Ui.Sign(Cab.Note, "3반 6호. 카야 것.\n손대지 말 것.", 44, new Color(0.09f, 0.075f, 0.05f), new Vector2(420, 230), 0.00052f); note.transform.parent.localPosition = new Vector3(0, 0.006f, 0); note.transform.parent.localRotation = Quaternion.Euler(90, 0, 0);
            alarm = Ui.Sign(Alarm, "식별 신호 없음", 64, new Color(1, 0.16f, 0.1f), new Vector2(640, 110), 0.0032f); motor = Sound.Loop("servo_loop", me.transform, 0, true); began = Time.time;
            Sound.Music(null, 0); Sound.Ambience("wind_loop", 0.42f); hud.Hidden = true; Cab.Control = false; Talking = true; Game.Mouse(false); while (Game.Busy) yield return null;
            if (!late)
            {
                yield return Hall(); yield return Street1(); yield return Crane(); yield return Pass(); yield return Street2();
            }
            else { Talking = false; Cab.Control = true; hud.Hidden = false; Lamps(true); }
            yield return Station(); yield return Switch(); yield return Night();
        }
        static readonly Quaternion Down = Quaternion.Euler(104, 0, 0); // 스위치 손잡이가 내려간 각
        void Lamps(bool on) { Cab.Lamp.Set(on); foreach (var m in new[] { mother, pavel }) m.GetComponentInChildren<WorkLamp>(true).Set(on); }
        Vector3 Beside() { if (now >= Stage.Yard) return new Vector3(127.2f, 0.3f, -2.6f); var p = me.transform.position; return new Vector3(p.x - 6, p.y, Mathf.Clamp(p.z - 5, -10, 10)); }

        // ------------------------------------------------------------ 대화
        IEnumerator Talk(string scene, Func<Dictionary<string, HangarStage.Shot>> set, Func<string, IEnumerator> act = null)
        {
            float since = Time.time; Talking = true; Cab.Control = false; Cab.Watch(null); hud.Hidden = true; hud.Point(null, ""); hud.Hint(""); Radio.Clear(); yield return FieldTalk.Run(scene, set, act, 1.4f); Cab.Snap(); hud.Hidden = false; Cab.Control = true; Talking = false; began += Time.time - since; StartCoroutine(Game.Shade(0, 0.8f));
        }
        HangarStage.Shot In(Vector3 from, Vector3 to, float fov) => new HangarStage.Shot(Cab.Seat(from.x, from.y, from.z), Cab.Seat(to.x, to.y, to.z), fov, Cab.transform.TransformDirection(new Vector3(0.02f, 0.008f, 0.03f)));
        /// <summary>눈높이에서 바깥의 한 곳을 본다</summary>
        HangarStage.Shot At(Vector3 to, float fov) => new HangarStage.Shot(Cab.Seat(0, 0.03f, -0.05f), to, fov, Cab.transform.forward * 0.04f);
        /// <summary>시민회관 앞 대화의 카메라 자리</summary>
        public Dictionary<string, HangarStage.Shot> HallShots()
        {
            Lamps(false); Cab.Yaw = 90; Cab.Pitch = -2; return new Dictionary<string, HangarStage.Shot> { ["cabin"] = In(new Vector3(0.03f, 0.06f, -0.3f), new Vector3(-0.06f, -0.1f, 1), Cockpit.Fov), ["note"] = In(new Vector3(-0.16f, -0.02f, 0.22f), Cab.transform.InverseTransformPoint(Cab.Note.position), 40) };
        }
        /// <summary>변전소 앞 대화의 카메라 자리</summary>
        public Dictionary<string, HangarStage.Shot> StationShots()
        {
            var east = Quaternion.LookRotation(Vector3.right); me.Warp(Yard + Vector3.up * 0.1f, east); mother.Mech.Warp(new Vector3(127.2f, 0.4f, -2.6f), Quaternion.Euler(0, 150, 0)); Cab.Yaw = 90; Cab.Pitch = 0; Cab.Snap();
            return new Dictionary<string, HangarStage.Shot> { ["cabin"] = In(new Vector3(0.03f, 0.06f, -0.3f), new Vector3(0, -0.06f, 1), Cockpit.Fov), ["warn"] = At(Alarm.position, 24), ["lever"] = At(Lever.position + Vector3.up * 0.3f, 22), ["mother"] = At(mother.transform.position + Vector3.up * 3.5f, 38) };
        }

        // ------------------------------------------------------------ 큰길
        IEnumerator Hall()
        {
            // 발전기가 털털거리다 멎는다
            Lamps(false); var gen = Sound.Loop("generator_loop", transform, 0.6f, true); for (float t = 0; t < 2.6f; t += Time.deltaTime) { float k = Mathf.Clamp01(t / 2.4f); gen.pitch = Mathf.Lerp(1, 0.25f, k * k) + 0.09f * Mathf.Sin(t * 21) * k; gen.volume = 0.6f * (1 - k * k) * Settings.Effects; yield return null; } Destroy(gen.gameObject); yield return new WaitForSeconds(0.8f);
            yield return Talk("hall", HallShots, LampsOn);
        }
        IEnumerator LampsOn(string id) { if (id != "lights") yield break; yield return new WaitForSecondsRealtime(0.3f); Lamps(true); Sound.Ui("plug", 0.7f); yield return new WaitForSecondsRealtime(0.7f); }
        void Say(string id, float stale = 40, bool again = false) => Radio.Say(id, 1, stale, again);
        /// <summary>버스가 뒤를 따른다. 늦거나 길을 벗어나면 무전이 온다</summary>
        void Follow(float limit)
        {
            var p = me.transform.position; bus.Go = true; bus.Stop = Mathf.Max(bus.Stop, bus.Until(Mathf.Min(p.x - Lead, limit))); if (p.x > best + 5 || Radio.Busy) { best = Mathf.Max(best, p.x); bestAt = Time.time; }
            if (Time.time - bestAt > 20) { bestAt = Time.time + 30; Say("slow", 5, true); }
            bool off = Mathf.Abs(p.z) > (Mathf.Abs(p.x) < 26 ? 27 : 14.5f) || p.x < best - 30; if (off && Time.time > offAt && !Radio.Busy) { offAt = Time.time + 25; Say("off", 5, true); }
            hud.GoalSub(bus.InWay == me ? "버스 앞을 막고 있다" : $"변전소까지 {Mathf.Max(0, Mathf.CeilToInt(Yard.x - p.x))}m");
        }
        IEnumerator Street1()
        {
            now = Stage.Road; bestAt = Time.time; hud.Big($"{Story.Now.Number}  {Story.Now.Title}", Story.Now.Place, 4); hud.Goal("버스 앞에 서서 동쪽 변전소로 간다"); Say("move"); float keys = Time.time + 3;
            while (Reach(SignSpot) > 15) { Follow(Before); if (Time.time > keys) { keys = 1e9f; hud.Hint($"{GameInput.Key("move")} 걷기 · 마우스나 오른쪽 스틱으로 둘러보기", 7); } if (me.transform.position.x > -103) Say("laundry"); yield return null; }
        }
        IEnumerator Crane()
        {
            now = Stage.Sign; Say("sign"); string use = GameInput.Key("saber"); hud.Goal("표지판을 치운다"); while (true)
            {
                Follow(Before); hud.GoalSub("큰길을 막고 있다"); hud.Point(SignSpot, "표지판 앞"); if (CanUse) { hud.Hint($"{use} — 크레인 갈고리를 건다", 0.3f); if (GameInput.Now.Saber) break; } yield return null;
            }
            crane = true; hud.Point(null, ""); hud.Hint(""); Cab.Steer = false; me.Facing = SignAhead(); Cab.Grip(SignHook); Sound.Ui("cable", 0.8f); while (!Cab.Gripping) { me.Facing = SignAhead(); yield return null; } Sound.Ui("plug", 0.9f); foreach (var c in Sign.GetComponentsInChildren<Collider>()) c.enabled = false;
            float sway = 0, swaySpeed = 0; bool moved = false; hud.Goal("담 밑에 내려놓는다"); hud.Point(SignTo, "담 밑"); string move = GameInput.UsingPad ? "왼쪽 스틱 위 올리기 · 오른쪽 담 쪽으로 · 아래 내리기" : "W 올리기 · D 담 쪽으로 · S 내리기";
            while (true)
            {
                float dt = Time.deltaTime; var s = GameInput.Now.Move; bool up = s.y > 0.4f, down = s.y < -0.4f; float was = swingSpeed;
                // 내림은 누르고 있을수록 빨라진다. 끊어 누르면 살살 닿는다
                liftSpeed = up ? Mathf.MoveTowards(liftSpeed, 0.85f, 2.2f * dt) : down ? Mathf.MoveTowards(liftSpeed, -2.6f, 1.15f * dt) : Mathf.MoveTowards(liftSpeed, 0, 3.4f * dt); lift += liftSpeed * dt; if (lift > LiftTop) { lift = LiftTop; liftSpeed = Mathf.Min(0, liftSpeed); }
                swingSpeed = Mathf.MoveTowards(swingSpeed, lift > 0.65f ? s.x * 0.24f : 0, 0.3f * dt); swing = Mathf.Clamp01(swing + swingSpeed * dt); if (swing <= 0 || swing >= 1) swingSpeed = 0;
                swaySpeed += ((was - swingSpeed) / Mathf.Max(dt, 0.001f) * 9 - 22 * sway - 1.6f * swaySpeed) * dt; sway = Mathf.Clamp(sway + swaySpeed * dt, -7, 7); moved |= lift > 0.05f;
                bool hit = lift <= 0; if (hit) { lift = 0; float v = -liftSpeed; liftSpeed = 0; if (moved) { if (swing > 0.97f) { soft = v <= Gentle; PutSign(1, 0); break; } moved = false; Sound.At(v > Gentle ? "fall" : "land", Sign.position, 0.5f); } }
                PutSign(swing, lift, lift > 0 ? sway : 0); Cab.Grip(SignHook); motor.volume = Mathf.MoveTowards(motor.volume, Mathf.Clamp01(Mathf.Abs(liftSpeed) + Mathf.Abs(swingSpeed) * 4) * 0.45f * Settings.Effects, 2 * dt);
                hud.GoalSub(swing > 0.97f ? $"높이 {lift:0.0}m — 끊어서 내리면 소리가 나지 않는다" : lift < 0.65f ? "먼저 들어 올린다" : $"담까지 {Mathf.RoundToInt((1 - swing) * 100)}%"); hud.Hint(move, 0.3f); yield return null;
            }
            motor.volume = 0; Fx.Dust(Sign.position, soft ? 2 : 6); Sound.At(soft ? "land" : "fall", Sign.position, soft ? 0.35f : 1); if (!soft) { Cab.Jolt(0.7f); Fx.Slam(Sign.position, 1.2f); } foreach (var c in Sign.GetComponentsInChildren<Collider>()) c.enabled = true; hud.Point(null, ""); hud.Hint(""); Cab.Grip(null); Say(soft ? "signSoft" : "signDrop"); crane = false; Cab.Steer = true; yield return new WaitForSeconds(0.6f);
        }
        Vector3 SignAhead() { var d = SignHook - me.transform.position; d.y = 0; return Vector3.Slerp(Vector3.right, d.normalized, 0.85f); }
        /// <summary>버스를 먼저 보낸다. 옆을 지날 때 창문의 손이 보인다</summary>
        IEnumerator Pass()
        {
            now = Stage.Pass; hud.Goal("버스가 지나가게 비켜선다"); hud.Point(Aside, "비켜설 자리"); bus.Cruise = 2.2f; bus.Stop = Mathf.Max(bus.Stop, bus.Until(Past)); bus.Go = true;
            while (!bus.There)
            {
                var d = bus.transform.position - me.transform.position; hud.GoalSub(bus.InWay == me ? "버스 앞을 막고 있다" : "표지판 옆으로 한 대가 지나갈 만하다"); if (Reach(Aside) < 3) hud.Point(null, "");
                if (!saw && Mathf.Abs(Hand.position.x - me.transform.position.x) < 4 && d.z > 3 && d.magnitude < 16) { saw = true; yield return Wave(); } yield return null;
            }
            bus.Cruise = 3.6f; hud.Point(null, "");
        }
        IEnumerator Wave()
        {
            float cruise = bus.Cruise; bus.Cruise = 0.7f; hud.Point(null, ""); hud.Hint(""); Cab.Watch(() => Hand.position, 20); yield return new WaitForSeconds(2.2f); yield return Cab.Lamp.Blink(); yield return new WaitForSeconds(0.25f); Hand.gameObject.SetActive(false); yield return new WaitForSeconds(0.9f); Hand.gameObject.SetActive(true); yield return new WaitForSeconds(1.5f); Cab.Watch(null); bus.Cruise = cruise;
        }
        IEnumerator Street2()
        {
            now = Stage.Plaza; hud.Goal("다시 버스 앞에 선다", ""); bestAt = Time.time; best = me.transform.position.x; bool led = false;
            while (me.transform.position.x < 107)
            {
                float x = me.transform.position.x; Follow(Corner); if (!led) { if (x > bus.transform.position.x + 9) { led = true; hud.Goal("동쪽 변전소로 간다"); } else hud.GoalSub(bus.InWay == me ? "버스 앞을 막고 있다" : "버스가 앞에서 기다린다"); }
                if (x > -14 && !rung) { rung = true; StartCoroutine(Bells()); Say("clock"); } if (x > 27) Say("stop");
                if (x > 47 && !called) { called = true; now = Stage.Corner; Say("pasu"); StartCoroutine(Greet()); } yield return null;
            }
        }
        // 정전인데도 울린다. 이다가 손으로 친다
        IEnumerator Bells() { var top = new Vector3(0, 22, 0); for (int i = 0; i < 10; i++) { Sound.At("bell", top, 1, 1); yield return new WaitForSeconds(2.1f); } }
        IEnumerator Greet() { for (float t = 0; t < 14; t += Time.deltaTime) { if (Radio.Said("pasu") && !Radio.Busy && t > 4) break; yield return null; } if (now == Stage.Corner || now == Stage.Yard) yield return Cab.Lamp.Blink(); }

        // ------------------------------------------------------------ 변전소
        IEnumerator Station()
        {
            now = Stage.Yard; var s = Settings.Save; s.mission = "07"; s.checkpoint = Game.Checkpoint = "station"; Settings.SaveProgress(); hud.Goal("변전 마당으로 들어간다"); hud.Point(Yard, "변전 마당"); float wait = Time.time + 30;
            while (Reach(Yard) > 5 || Radio.Busy || !bus.There && Time.time < wait) { Follow(Corner); hud.GoalSub("버스는 길목에서 기다린다"); yield return null; } yield return Talk("station", StationShots);
        }
        /// <summary>목표는 스위치 하나다. 기다리는 동안 숨소리만 빨라진다</summary>
        IEnumerator Switch()
        {
            now = Stage.Switch; float since = Time.time; breath = Time.time + 2; hud.Goal("스위치를 올린다"); hud.Point(Lever.position, "스위치"); mother.Look = () => Alarm.position; string use = GameInput.Key("saber");
            while (true)
            {
                if (Time.time > breath) { float k = Mathf.Clamp01((Time.time - since) / 50); breath = Time.time + Mathf.Lerp(3.4f, 1.15f, k); Sound.Ui("breath", 0.35f + 0.4f * k); } if (CanUse) { hud.Hint($"{use} — 스위치를 올린다", 0.3f); if (GameInput.Now.Saber) break; } yield return null;
            }
        }
        IEnumerator Night()
        {
            now = Stage.Lit; Cab.Control = false; hud.Goal(""); hud.Point(null, ""); hud.Hint(""); Record7(); Cab.Watch(() => Lever.position + Vector3.up * 0.3f, 40); yield return new WaitForSeconds(0.9f);
            Sound.Ui("cable", 0.5f); for (float t = 0; t < 1; t += Time.deltaTime / 0.42f) { Lever.localRotation = Quaternion.Slerp(Down, Quaternion.identity, t * t); yield return null; } Lever.localRotation = Quaternion.identity; Sound.Ui("plug", 1); Cab.Jolt(0.25f); Sound.Ambience(null, 0); yield return new WaitForSeconds(0.5f); // 0.5초의 정적
            alarm.enabled = false; hum = Sound.Loop("hum_loop", transform, 0, true); StartCoroutine(Swell(hum, 0.55f, 1.6f)); yield return new WaitForSeconds(0.7f);
            // 가로등이 동쪽 길목부터 서쪽으로 멀어지며 켜진다
            Cab.Watch(() => new Vector3(40, 5, 3), 46); yield return new WaitForSeconds(0.8f); LampRow.I.Run("street", true, 0.15f, i => Sound.Ui("relay", Mathf.Lerp(0.6f, 0.12f, i / 11f))); yield return new WaitForSeconds(1.5f); Sound.Ui("cheer", 0.5f); Radio.Say("lit", 3); yield return new WaitForSeconds(3.4f);
            // 가장 먼저 불이 든 길목에서 둥근 머리가 깨어난다
            Cab.Watch(() => Pasu.Dome, 13); yield return new WaitForSeconds(0.7f); yield return Pasu.Wake(0.055f); Radio.Say("wake", 4); yield return new WaitForSeconds(1.6f); Pasu.Aim(Stand); while (Radio.Busy) yield return null;
            Radio.Say("cut", 5); yield return new WaitForSeconds(1.0f); yield return Shove(); yield return Shots3();
        }
        IEnumerator Swell(AudioSource s, float to, float time) { for (float t = 0; t < 1 && s; t += Time.deltaTime / time) { s.volume = to * t * Settings.Effects; yield return null; } }
        /// <summary>어머니가 카야의 기체를 벽 뒤로 민다. 미는 쪽은 보여 주지 않는다</summary>
        IEnumerator Shove()
        {
            now = Stage.Dark; Talking = true; Radio.Clear(); Sound.Ui("part_break", 0.9f); Sound.Ui("hurt", 0.8f); Cab.Jolt(1.3f); me.Body.enabled = false; me.enabled = false; mother.gameObject.SetActive(false); Vector3 from = me.transform.position; var turn = me.transform.rotation; var to = Quaternion.LookRotation(Vector3.left); Cab.Watch(() => new Vector3(126.5f, 3.4f, Behind.z), 58);
            for (float t = 0; t < 1; t += Time.deltaTime / 0.55f) { float k = 1 - (1 - t) * (1 - t); me.transform.SetPositionAndRotation(Vector3.Lerp(from, Behind, k), Quaternion.Slerp(turn, to, k)); Cab.Roll = 21 * k; Cab.Yaw = Mathf.LerpAngle(Cab.Yaw, -90, k); Cab.Pitch = Mathf.Lerp(Cab.Pitch, 0, k); yield return null; } me.transform.SetPositionAndRotation(Behind, to); Cab.Watch(null); Cab.Yaw = -90; Cab.Roll = 21; Cab.Jolt(0.6f); Sound.Ui("land", 0.8f);
        }
        /// <summary>6번의 봉인 기록과 같은 간격의 세 발. 흰빛은 한 번만 지나간다. 세 번째에 배전반이 뚫려 모든 불이 꺼진다</summary>
        IEnumerator Shots3()
        {
            for (int i = 0; i < 3; i++)
            {
                Sound.Ui("shot_far", 1); Sound.Ui("gun_fire", 0.8f); Cab.Jolt(0.5f); if (i == 0) StartCoroutine(Flash()); if (i == 2) break; yield return new WaitForSeconds(Story.Record.Gap);
            }
            LampRow.I.All("street", false); Pasu.Sleep(); if (hum) Destroy(hum.gameObject); Sound.Ui("mech_stop", 0.35f); yield return Game.Shade(1, 0.12f); Cab.Lamp.Set(false); foreach (var w in new[] { bus.gameObject, pavel.gameObject }) foreach (var a in w.GetComponentsInChildren<AudioSource>()) a.mute = true;
            Won = true; yield return new WaitForSeconds(2.6f); Game.Hangar(Game.HangarPart.After, Story.Now.Back); // 불이 켜지기까지 3초 남짓 아무것도 보이지 않는다
        }
        IEnumerator Flash()
        {
            var l = new GameObject("Flash").AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.92f, 0.96f, 1); l.range = 34; l.shadows = LightShadows.Hard; for (float t = 0; t < 1; t += Time.deltaTime / 0.24f) { l.transform.position = new Vector3(121, 3.6f, Mathf.Lerp(-9, -21, t)); l.intensity = 700 * Mathf.Sin(t * Mathf.PI); yield return null; } Destroy(l.gameObject);
        }
        /// <summary>싸움이 없으므로 걸린 시간과 표지판만 남긴다</summary>
        void Record7() { Game.Last = new Game.Report { Time = Time.time - began, HP = 1, Tries = Game.Tries, Guarded = swing > 0.9f ? new[] { ("표지판", soft ? "살살 내려놓았다" : "떨어뜨렸다") } : null }; Settings.Save.Finish(Game.Mission, Game.Last.Time); Settings.SaveProgress(); }

        protected override void Update()
        {
            base.Update(); if (!me || !alarm) return; bool on = now < Stage.Lit; alarm.enabled = on && Mathf.Repeat(Time.time, 1.3f) < 0.85f;
        }
    }
}
