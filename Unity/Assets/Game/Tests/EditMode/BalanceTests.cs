using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Ceasefire.Tests
{
    public sealed class BalanceTests
    {
        [SetUp] public void Load() => Balance.Load();

        [Test] public void 여섯번째_발에서_과열된다()
        {
            var h = new HeatGauge(); var w = Balance.Weapons["BeamRifle"]; var seen = new List<int>(); int hot = 0; h.OnOverheat += () => hot++;
            for (int i = 0; i < 6; i++) { Assert.IsTrue(h.CanFire, $"{i + 1}번째 발을 쏠 수 있어야 한다"); h.Fire(w.Heat); seen.Add(h.Percent); for (int k = 0; k < Mathf.RoundToInt(w.Interval * 100); k++) h.Step(0.01f); }
            Debug.Log("[CF] 열: " + string.Join(", ", seen)); Assert.AreEqual(1, hot); Assert.IsTrue(h.Overheated); Assert.AreEqual(100, seen[5]);
        }
        [Test] public void 칠십퍼센트를_넘기면_위력이_오른다()
        {
            var h = new HeatGauge(); var w = Balance.Weapons["BeamRifle"]; float last = 1; int first = 0;
            for (int i = 1; i <= 6 && last <= 1; i++) { last = h.Fire(w.Heat); first = i; }
            Assert.AreEqual(Balance.OverchargeBonus, last, 1e-4f); Assert.GreaterOrEqual(h.Ratio, Balance.Overcharge); Assert.Less(first, 6, "과열 전에 강한 한 발을 쓸 기회가 있어야 한다");
        }
        [Test] public void 방열하면_식고_닫힌다()
        {
            var h = new HeatGauge(); h.Fire(80); bool closed = false; h.OnVentEnd += () => closed = true; h.Vent(true); Assert.IsFalse(h.CanFire); float t = 0; while (h.Venting && t < 10) { h.Step(0.02f); t += 0.02f; }
            Assert.IsTrue(closed); Assert.IsTrue(h.CanFire); Assert.AreEqual(0, h.Value, 1e-3f); Assert.Less(t, 1.5f);
        }
        [Test] public void 과열되면_다_식을_때까지_못_쏜다()
        {
            var h = new HeatGauge(); h.Fire(Balance.HeatMax); Assert.IsFalse(h.CanFire); h.Step(0.2f); Assert.IsFalse(h.CanFire); h.Cool(10); Assert.IsTrue(h.CanFire, "냉각 탱크는 과열을 바로 푼다");
        }
        [Test] public void 정조준하면_탄이_모이고_돌진은_잇달아_걸리지_않는다()
        {
            var w = Balance.Weapons["BeamRifle"]; Assert.Less((w.Spread + Balance.Gun("Walk") + Balance.Gun("BloomMax")) * Balance.Gun("Sights"), 0.35f, "정조준이면 60미터에서 몸통을 벗어나지 않아야 한다"); Assert.Greater(w.BoostSpread, w.Spread + Balance.Gun("Walk")); Assert.Greater(Balance.Gun("ZoomFar"), Balance.Gun("Zoom")); Assert.Less(Balance.Gun("SightsMove"), 1);
            Assert.Greater(Balance.Ram("Again"), Balance.Ram("Stun"), "멈춘 적을 계속 묶어 둘 수 없어야 한다"); Assert.Less(Balance.Ram("Boss"), 1); Assert.Greater(Balance.Ram("Weak"), 1); Assert.Less(Balance.Ram("Damage"), Balance.Weapons["BeamSaber"].Damage, "들이받기는 멈추게 하는 것이고, 끝내는 것은 칼과 총이다");
        }
        [Test] public void 구르기는_굴러서_피하되_끝에는_빈틈이_있다()
        {
            Assert.Less(Balance.Of("Dodge.Safe"), Balance.Of("Dodge.Time"), "일어날 때는 맞는다"); Assert.Greater(Balance.Of("Dodge.Safe"), 0.25f); Assert.Greater(100 / Balance.Of("Dodge.Cost"), 4, "잇달아 네 번은 구를 수 있다"); Assert.Greater(Balance.Of("Dodge.Speed") * Balance.Of("Dodge.Time"), 6.8f, "발 구르기 원에서 한 번에 벗어난다"); Assert.Less(Balance.Of("Dodge.EnemySpeed"), Balance.Of("Dodge.Speed"));
            Assert.Greater(Balance.Of("Dodge.Counter"), 1); Assert.Greater(Balance.Of("Dodge.Refund"), Balance.Of("Dodge.Cost"), "완벽 회피는 남는 장사여야 한다");
        }
        [Test] public void 연속_베기_한_벌이면_돌격기가_무릎을_꿇는다()
        {
            float sum = 0; for (int i = 0; i < 4; i++) sum += Balance.Of($"Combo.Shake[{i}]"); Assert.Greater(sum, Balance.Of("Poise.R21")); Assert.Less(sum, Balance.Of("Poise.R22"), "중화기 기체는 한 벌로 무너지지 않는다"); Assert.Greater(Balance.Of("Combo.Power[3]"), Balance.Of("Combo.Power[0]"));
        }
        [Test] public void 칼은_제자리에서_돌지_않고_누르고_있으면_모은다()
        {
            Assert.IsNull(Move.Of("Spin")); foreach (var n in new[] { "Lance", "TurnL", "TurnR", "ChargeHold", "ChargeCut" }) { var m = Move.Of(n); Assert.NotNull(m, n); foreach (var k in m.Keys) Assert.Less(UnityEngine.Mathf.Abs(k.Yaw), 90, n + "는 한 바퀴 돌지 않는다"); }
            Assert.Less(Balance.Of("Charge.Hold"), 0.2f, "첫 베기가 닿기 전에 갈린다"); Assert.Greater(Balance.Of("Charge.Hold") + Balance.Of("Charge.Sure"), 0.3f, "조금 길게 누른 연타를 모으기로 보지 않는다"); Assert.Less(Balance.Of("Charge.Sure"), Balance.Of("Charge.Full")); Assert.Greater(Balance.Of("Charge.Max"), Balance.Of("Charge.Full")); Assert.Greater(Balance.Of("Charge.Shake[1]"), Balance.Of("Poise.R21"), "다 모아 베면 돌격기가 무릎을 꿇는다"); Assert.Less(Balance.Of("Charge.Shake[1]"), Balance.Of("Poise.R22"));
            float sum = Balance.Of("Combo.Power[0]") + Balance.Of("Combo.Power[1]") + 2 * Balance.Of("Combo.Power[2]") + Balance.Of("Combo.Power[3]"); Assert.Less(Balance.Of("Charge.Power[1]"), sum * 0.7f, "모아 베기만 쓰는 것이 이득이 되지 않는다");
        }
        [Test] public void 적은_떼로_오고_플레이어는_버틸_수_있다()
        {
            var ds = Balance.Difficulties; for (int i = 1; i < ds.Count; i++) { Assert.Greater(ds[i].Attackers, ds[i - 1].Attackers); Assert.Greater(ds[i].Extra, ds[i - 1].Extra); } Assert.AreEqual("R21", Balance.Enemies["R21S"].Kind); Assert.Less(Balance.Enemies["R21S"]["HP"], Balance.Enemies["R21"]["HP"] * 0.75f);
        }
        [Test] public void 카야의_기체는_손에_가볍게_붙는다()
        {
            float K(string k) => Balance.Of("Kaya." + k); Assert.Greater(K("WalkAccel"), Balance.Weight.WalkAccel * 1.5f); Assert.Greater(K("BoostBrake"), Balance.Weight.BoostBrake * 1.8f, "부스트하다 돌아설 때 끌려가지 않는다"); Assert.Less(Balance.Boost / K("BoostBrake"), 0.8f, "부스트에서 멈추기까지 1초를 넘지 않는다");
            Assert.Less(K("DashRest"), Balance.Weight.DashRest); Assert.Less(K("LandRest"), Balance.Weight.LandRest); Assert.Less(90 / K("Carve"), 0.5f, "직각으로 트는 데 반 초가 안 걸린다"); Assert.Greater(Balance.Walk / K("WalkAccel"), 0.1f, "그래도 바로 최고 속도가 되지는 않는다");
        }
        [Test] public void 처형은_칼로만_하고_죽는_모습은_여러_가지다()
        {
            Assert.IsNull(Move.Of("X_Gun")); foreach (var k in new[] { "Pierce", "Cross", "Drop", "Back", "Disarm" }) { Assert.NotNull(Move.Of("X_" + k), k); Assert.NotNull(Move.Of("V_" + k), k); } foreach (var n in new[] { "Dead", "DeadFront", "DeadSpinL", "DeadSpinR", "DeadSlump" }) Assert.IsTrue(Move.Of(n).Hold, n + "는 쓰러진 채로 남는다"); Assert.That(Balance.Of("Finish.Low"), Is.InRange(0.15f, 0.35f));
        }
        [Test] public void 어두운_전장은_밝게_덧씌운다()
        {
            Assert.Greater(Balance.Night("Factory_M08", "Lift"), Balance.Night("City_M06", "Lift"), "가장 어두운 곳을 가장 많이 든다"); Assert.Greater(Balance.Night("Factory_M08", "Rim"), 0); Assert.AreEqual(0, Balance.Night("Camp_M01", "Rim")); Assert.NotNull(UnityEngine.Resources.Load<UnityEngine.Shader>("Fx/Rim")); Assert.LessOrEqual(Balance.Of("Lamp.Tell"), 10, "공격 예고가 기체 전체를 물들이지 않는다"); Assert.Greater(Balance.Of("Lamp.Moon"), 0); Assert.Greater(Balance.Of("Lamp.Eye"), Balance.Of("Lamp.Haze"));
        }
        [Test] public void 기체가_무겁게_움직인다()
        {
            Assert.Greater(Balance.Walk / Balance.Weight.WalkAccel, 0.35f, "걷기가 바로 최고 속도에 닿으면 가벼워 보인다"); Assert.Greater(Balance.Walk / Balance.Weight.WalkBrake, 0.3f); Assert.Greater(Balance.Boost / Balance.Weight.BoostBrake, 1, "부스트를 놓으면 미끄러져야 한다"); Assert.Less(Balance.Weight.TurnSpeed, 300); Assert.Less(Balance.Weight.EnemyTurnSpeed, Balance.Weight.TurnSpeed);
            Assert.Greater(2 * Balance.Jump / Balance.Weight.Gravity, 0.75f, "큰 물체는 천천히 떠올랐다 떨어진다"); Assert.Greater(Balance.DashCooldown, Balance.DashTime + Balance.Weight.DashRest); foreach (var d in Balance.Difficulties) Assert.Greater(d.Attackers, 0, d.Name);
        }
        [Test] public void 수치_파일이_다_읽힌다()
        {
            Assert.Greater(Balance.PlayerHP, 100); Assert.AreEqual(3, Balance.Difficulties.Count); foreach (var w in new[] { "BeamRifle", "BeamSaber", "BeamPod", "Coolant", "Shotgun", "Blade", "Missile", "Cannon", "Swarm", "SwarmB1", "Flare" }) Assert.IsTrue(Balance.Weapons.ContainsKey(w), w);
            foreach (var e in Balance.Enemies.Values) { Assert.Greater(e.HP, 0); CollectionAssert.AreEquivalent(new[] { "Head", "ArmL", "ArmR", "Legs" }, e.Parts.Keys); }
        }
    }
    public sealed class StoryTests
    {
        static readonly string[] Moods = { "calm", "hard", "soft", "shock" }, Hangar = { "wide", "b2", "b1", "chest", "back", "terminal", "cockpit", "number" }, NoArt = { "marta", "samira", "mother", "pavel", "orhan", "mano", "pasu", "dur", "pilot", "f2", "vilma", "keller", "clerk", "lead05", "lund", "burn", "hunter", "dorn", "tech", "driver", "soldier", "inspector", "front", "volen", "log", "envoyH", "envoyV", "dweller", "lawyer", "senior", "examiner", "casth", "castv", "guard", "souther", "norther", "ninamom" }; // 새 그림을 기다리는 사람은 이름만 나온다
        static string[] Numbers => MissionSpec.All.Select(m => m.Number).ToArray();
        static Dictionary<string, string[]> Scenes(string number) { if (number == "07") return new Dictionary<string, string[]> { ["hall"] = new[] { "cabin", "note" }, ["station"] = new[] { "cabin", "warn", "mother", "lever" }, ["after"] = Hangar }; var d = new Dictionary<string, string[]> { ["briefing"] = Hangar, ["sortie"] = Hangar, ["after"] = Hangar }; if (number == "06") { d["meet"] = new[] { "stop", "bus", "b2" }; d["walker"] = new[] { "walker", "seat", "b2" }; } if (number == "08") d["gate"] = new[] { "door", "pasu", "kaya", "truck", "back", "lamps" }; if (number == "09") d["inside"] = d["voice"] = new[] { "arena", "rival", "kaya", "truck", "blade" }; if (number == "11") d["stand"] = new[] { "north", "rival", "rear", "kaya", "van" }; if (number == "12") d["order"] = Mission12.Shots12().Keys.ToArray(); if (number == "04") d["rain"] = new[] { "both", "cargo", "kaya", "truck", "over" }; if (number == "13") d["street"] = new[] { "alley", "names", "stop", "box", "kaya", "back" }; return d; }
        // "still:이름"은 정비고가 아닌 곳의 그림이다. 그 그림이 실제로 있어야 한다
        static void CamExists(string cam, string[] allowed, string where) { if (cam.StartsWith("still:")) Assert.IsNotNull(Resources.Load<Texture2D>("Stills/" + cam.Substring(6)), where + " " + cam); else CollectionAssert.Contains(allowed, cam, where); }
        static string Words(string number) { var s = Story.Of(number); return string.Join("\n", Scenes(number).Keys.SelectMany(s.Scene).Concat(s.RadioIds.SelectMany(s.Radio)).Select(l => l.Text)); }

        [Test] public void 싸움_소리를_낮추고_들려줄_말이_대본에_있다()
        {
            Assert.IsTrue(Story.Of("10").Radio("dora").All(l => Radio.Heard("10", "dora", l.Who)) && Story.Of("10").Radio("dora").Count > 3);
            foreach (var id in new[] { "t0", "t2", "t7", "t8", "t10" }) Assert.IsTrue(Story.Of("11").Radio(id).Any(l => Radio.Heard("11", id, l.Who)), id);
            Assert.IsFalse(Radio.Heard("10", "truckHit", "marta"), "싸움을 돕는 말에는 소리를 낮추지 않는다"); Assert.IsFalse(Radio.Heard("11", "van", "marta")); Assert.Greater(Story.Of("06").Radio("names").Count, 3); Assert.Greater(Story.Of("05").Radio("vented").Count, 0);
        }
        [Test] public void 대본의_이름과_표정이_모두_있다([ValueSource(nameof(Numbers))] string number)
        {
            var s = Story.Of(number); int lines = 0; foreach (var text in new[] { s.Title, s.Place, s.Time, s.Go, s.Back }) Assert.IsFalse(string.IsNullOrWhiteSpace(text)); Assert.AreEqual(number, s.Number);
            void Check(Line l, string where)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(l.Text), where); CollectionAssert.Contains(Moods, l.Mood, where); if (l.Who == null) return; Assert.IsNotNull(s.Who(l.Who), $"{where} {l.Who}"); StringAssert.Contains("·", s.Who(l.Who).Full); if (!NoArt.Contains(l.Who)) Assert.IsTrue(Portraits.Get(l.Who, l.Mood), l.Who + " 그림");
            }
            foreach (var scene in Scenes(number))
            {
                var all = s.Scene(scene.Key); Assert.Greater(all.Count, string.CompareOrdinal(number, "05") < 0 ? 3 : number == "11" && scene.Key == "briefing" ? 5 : number == "13" ? 7 : scene.Key != "briefing" && scene.Key != "gate" && number == "08" ? 5 : 9, scene.Key); // 8번의 출격과 다음 날은 고르기가 있는 짧은 장면이다
                 if (scene.Key == "street" || scene.Key == "rain" || scene.Key == "briefing" || scene.Key == "hall" || scene.Key == "station" || scene.Key == "meet" || scene.Key == "walker" || scene.Key == "gate") Assert.IsNotNull(all[0].Cam, scene.Key + ": 첫 줄에 카메라가 있어야 한다"); foreach (var l in all) { lines++; if (l.Cam != null) CamExists(l.Cam, scene.Value, scene.Key); if (l.Do == null) Check(l, scene.Key); if (l.Options != null) foreach (var o in l.Options) { Assert.IsNotNull(l.Pick); Assert.IsFalse(string.IsNullOrWhiteSpace(o.Label)); if (o.Cam != null) CamExists(o.Cam, scene.Value, scene.Key); Assert.IsNotEmpty(o.Then, o.Label); foreach (var t in o.Then) { lines++; Check(t, scene.Key); } } }
            }
            foreach (var id in s.RadioIds) { var all = s.Radio(id); Assert.Greater(all.Count, 0, id); foreach (var l in all) { lines++; Assert.IsNotNull(l.Who, id); Check(l, id); } } Assert.Greater(lines, MissionSpec.Of(number).Quiet ? 70 : 80);
        }
        [Test] public void 대본의_연출이_코드에_있다()
        {
            string[] Acts(string number, string scene) => Story.Of(number).Scene(scene).Where(l => l.Do != null && l.Do != "hold").Select(l => l.Do).ToArray(); // hold는 화면만 보여 주는 줄이라 세지 않는다
            CollectionAssert.AreEqual(new[] { "wire" }, Scenes("05").Keys.SelectMany(k => Acts("05", k))); CollectionAssert.AreEqual(new[] { "record" }, Acts("06", "walker")); CollectionAssert.AreEqual(new[] { "echo" }, Acts("06", "after")); CollectionAssert.AreEqual(new[] { "quarrel", "hush" }, Acts("06", "meet")); CollectionAssert.IsEmpty(Acts("06", "briefing")); CollectionAssert.IsEmpty(Acts("06", "sortie")); CollectionAssert.AreEqual(new[] { "lights" }, Acts("07", "hall")); CollectionAssert.IsEmpty(Acts("07", "station")); CollectionAssert.AreEqual(new[] { "hammer", "table", "tape", "eyes", "lamp", "press" }, Acts("07", "after")); CollectionAssert.AreEqual(new[] { "sentry", "own" }, Acts("09", "after")); CollectionAssert.AreEqual(new[] { "call" }, Acts("11", "after")); CollectionAssert.AreEqual(new[] { "rest" }, Acts("13", "after")); CollectionAssert.IsEmpty(Acts("13", "street")); CollectionAssert.AreEqual(new[] { "pa", "pa" }, Acts("12", "briefing")); CollectionAssert.AreEqual(new[] { "door", "windows", "twice", "mother", "wait", "pull", "dark", "last", "front" }, Acts("12", "order"));
            CollectionAssert.AreEqual(new[] { "seven" }, Acts("01", "briefing")); CollectionAssert.AreEqual(new[] { "papers", "sign", "night" }, Acts("01", "after")); CollectionAssert.AreEqual(new[] { "depot", "dome" }, Acts("02", "after")); CollectionAssert.AreEqual(new[] { "fold", "leave" }, Acts("09", "voice")); CollectionAssert.AreEqual(new[] { "shutter" }, Acts("10", "sortie")); CollectionAssert.AreEqual(new[] { "fold", "leave" }, Acts("11", "stand")); CollectionAssert.AreEqual(new[] { "broadcast", "slam", "gaze", "morrow" }, Acts("08", "after")); foreach (var k in Scenes("08").Keys.Where(k => k != "after")) CollectionAssert.IsEmpty(Acts("08", k), k); foreach (var n in new[] { "03", "04" }) CollectionAssert.IsEmpty(Scenes(n).Keys.SelectMany(k => Acts(n, k)), n);
        }
        [Test] public void 대본의_소리가_게임에_있다()
        {
            int n = 0; foreach (var number in Numbers) { var s = Story.Of(number); foreach (var l in Scenes(number).Keys.SelectMany(s.Scene).Concat(s.RadioIds.SelectMany(s.Radio)).Where(l => l.Sound != null)) { n++; var part = l.Sound.Split('@'); Assert.IsTrue(GameAssets.Clip(part[0].TrimEnd('~')), number + " " + l.Sound); if (part.Length > 1) Assert.That(float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture), Is.InRange(0.05f, 1f), l.Sound); } } Assert.Greater(n, 3);
            foreach (var who in new[] { "casth", "castv" }) Assert.IsTrue(GameAssets.Clip(Broadcast.Voice(who)), who); foreach (var c in new[] { "pa_on", "quarrel_loop" }) Assert.IsTrue(GameAssets.Clip(c), c); Assert.IsNull(Broadcast.Voice("nina")); Assert.IsTrue(Resources.Load<UnityEngine.Material>("Fx/Horn"));
        }
        [Test] public void 긴_이야기는_급한_말에_끊겨도_이어진다()
        {
            string was = Game.Mission; Game.Mission = "10"; var story = Story.Now; var go = new UnityEngine.GameObject("Radio"); try
            {
                var r = go.AddComponent<Radio>(); var hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; void Begin() { var queue = (System.Collections.IList)typeof(Radio).GetField("queue", hidden).GetValue(r); typeof(Radio).GetField("now", hidden).SetValue(r, queue[0]); queue.RemoveAt(0); } /* 편집기에서는 소리를 낼 수 없어 말하기 시작한 상태만 만든다 */ Assert.Greater(Story.Now.Radio("dora").Count, Radio.Long); r.Say("dora", 3, 0.001f); Begin(); Assert.AreEqual("dora", r.On); r.Say("failMech", 9); Assert.IsNull(r.On); Assert.IsTrue(r.Waiting("dora"), "남은 줄을 기다리게 둔다"); r.Clear(); Assert.IsFalse(r.Waiting("dora"));
                r.Say("gate", 2); Begin(); r.Say("keller", 9); Assert.IsFalse(r.Waiting("gate"), "짧은 말은 순간을 놓치면 버린다");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); Game.Mission = was; }
        }
        [Test] public void 지난_단계의_안내는_틀지_않는다()
        {
            string was = Game.Mission; Game.Mission = "01"; var go = new UnityEngine.GameObject("Radio"); try
            {
                var r = go.AddComponent<Radio>(); r.Next("walk"); Assert.IsTrue(r.Say("move", step: "walk")); Assert.IsTrue(r.Say("boost", step: "walk")); r.Next("shoot"); Assert.IsFalse(r.Busy, "걷는 법은 걷고 난 뒤에 말하지 않는다"); r.Say("wave1"); r.Next("end"); Assert.IsTrue(r.Busy, "단계가 없는 무전은 남는다");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); Game.Mission = was; }
        }
        [Test] public void 앞에서_고른_답이_뒤의_장면에_남는다()
        {
            var was = Settings.Save.picks.ToArray(); try
            {
                var coat = Story.Of("08").Scene("after").Single(l => l.If != null); Settings.Save.Choose("04", "manner", "joke"); Assert.IsFalse(coat.Fits); Settings.Save.Choose("04", "manner", "silent"); Assert.IsTrue(coat.Fits, "우비를 벗어 준 사람에게만 돌아온다");
                foreach (var n in Numbers) foreach (var scene in Scenes(n).Keys) foreach (var l in Story.Of(n).Scene(scene).Where(l => l.If != null)) { var a = l.If.Split('.', '='); Assert.IsTrue(Scenes(a[0]).Keys.SelectMany(Story.Of(a[0]).Scene).Where(x => x.Options != null && x.Pick == a[1]).SelectMany(x => x.Options).Any(o => o.Id == a[2]), l.If); }
            }
            finally { Settings.Save.picks.Clear(); Settings.Save.picks.AddRange(was); }
        }
        [Test] public void 출격_전에_볼_할_일과_서류가_있다()
        {
            Assert.AreEqual(3, Story.Of("10").Aims.Count); foreach (var n in Numbers) if (Story.Of(n).Paper is string p) Assert.IsNotNull(Resources.Load<Texture2D>("Stills/" + p), n); Assert.AreEqual("t_board", Story.Of("12").Paper); foreach (var o in Story.Of("08").Scene("sortie").Single(l => l.Pick == "ride").Options) Assert.IsFalse(string.IsNullOrEmpty(o.Role), o.Id);
        }
        [Test] public void 움직이는_그림과_소리가_모두_있다()
        {
            void Pictures(params string[] names) { foreach (var n in names) Assert.IsNotNull(Resources.Load<Texture2D>("Stills/" + n), n); } Pictures(Enumerable.Range(0, 33).Select(i => "lever_" + i).Concat(Enumerable.Range(0, 8).Select(i => "front_" + i)).Concat(Enumerable.Range(0, 40).Select(i => "dome_" + i)).Concat(Enumerable.Range(0, 3).Select(i => "m02_depot_" + i)).ToArray()); Pictures("lever_off", "front", "m02_depot", "m10_open", "w_all", "w_dark", "w_off", "t_papers", "t_order", "tape_up", "tape_down", "t_duty", "t_sentry", "t_proof", "t_board", "thaw_near"); Assert.IsNotNull(Resources.Load<Shader>("Fx/StillMix")); Assert.IsNotNull(GameAssets.Clip("static_loop"));
            foreach (var number in Numbers) foreach (var scene in Scenes(number).Keys) foreach (var l in Story.Of(number).Scene(scene).Where(l => l.Do == "hold")) { Assert.Greater(l.Wait, 0, number + " " + scene); Assert.LessOrEqual(l.Wait, 5, number + " " + scene + ": 말 없는 화면이 너무 길다"); if (l.Act != null) Assert.IsNotNull(GameAssets.Clip(l.Act.TrimEnd('~').Split('*')[0]), l.Act); }
        }
        [Test] public void 무전의_빈칸은_아는_이름뿐이다([ValueSource(nameof(Numbers))] string number)
        {
            var known = new[] { "heat", "last", "next", "side", "meters", "sec", "bus", "truck", "left" }; foreach (var id in Story.Of(number).RadioIds) foreach (var l in Story.Of(number).Radio(id)) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(l.Text, "{(.*?)}")) CollectionAssert.Contains(known, m.Groups[1].Value);
        }
        [Test] public void 여섯번째_미션의_대사_속_숫자가_실제와_같다()
        {
            Balance.Load(); var e = Balance.Enemies["R24"]; string words = Words("06"); StringAssert.Contains($"{e["VentTime"]:0}초 동안", words); StringAssert.Contains($"{Story.Record.After:0}초 뒤", words); StringAssert.Contains("세 발", words); StringAssert.Contains("두 발은", words); Assert.AreEqual(2, Story.Record.Own);
            var t = RecordView.Times(); Assert.AreEqual(5, t.Length); Assert.AreEqual(t[1] - t[0], t[2] - t[1], 1e-3f, "세 발의 간격이 똑같다"); Assert.AreEqual(Story.Record.After, t[3] - t[2], 1e-3f);
        }
        [Test] public void 시월의_밤은_정비고_없이_이어지고_이름을_말하지_않는다()
        {
            var s = Story.Of("07"); Assert.IsTrue(s.Straight); Assert.IsFalse(Story.Of("05").Straight); Assert.IsFalse(Story.Of("06").Straight); Assert.IsTrue(MissionSpec.Of("07").Quiet); Assert.IsNotNull(MissionSpec.Of("07").Point("station")); var tape = s.Scene("tape"); Assert.AreEqual(4, tape.Count); foreach (var l in tape) Assert.Greater(l.Wait, 0); StringAssert.DoesNotContain("에다", Words("07") + s.Who("mother").Full + s.Who("mother").Name); // 어머니의 이름은 12번에서 처음 나온다
            foreach (var id in new[] { "move", "laundry", "sign", "signSoft", "signDrop", "clock", "stop", "pasu", "slow", "off", "lit", "wake", "cut" }) Assert.IsNotEmpty(s.Radio(id), id);
        }
        [Test] public void 여덟번째_미션의_고르기와_숫자가_실제와_같다()
        {
            Balance.Load(); var s = Story.Of("08"); var ride = s.Scene("sortie").Single(l => l.Options != null); Assert.AreEqual("ride", ride.Pick); CollectionAssert.AreEqual(new[] { "B1", "B2" }, ride.Options.Select(o => o.Id)); Assert.AreEqual(3, s.Scene("after").Single(l => l.Options != null).Options.Count); Assert.IsTrue(MissionSpec.Of("08").Rides);
            string words = Words("08"); StringAssert.Contains($"{Story.Record.Gap:0.0}초로 일정", words); StringAssert.Contains($"{Balance.PasuOf("Hold"):0}초다", words); Assert.AreEqual(Balance.Difficulties.Count, Balance.Pasu["Core"].Count()); foreach (var id in new[] { "prep", "walk", "far", "lamp", "pasu", "signal", "rule", "beat", "t30", "down1", "t60", "down2", "t80", "failPilot", "failMech", "empty" }) Assert.IsNotEmpty(s.Radio(id), id); Assert.IsEmpty(s.Radio("failPeople"), "행렬이 맞으면 아무 말도 없다");
        }
        [Test] public void 아홉번째_미션의_숫자와_무전이_실제와_같다()
        {
            Balance.Load(); var e = Balance.Enemies["R9"]; string words = Words("09"); StringAssert.Contains($"{e["OpenTime"]:0}초입니다", words); Assert.Greater(e["Open"], 1.4f); Assert.Less(e["Guard"], 0.7f); foreach (var id in new[] { "DashTell", "SpinTell", "ScatterTell" }) Assert.GreaterOrEqual(e[id], 0.7f, "보고 피할 틈이 있어야 한다"); foreach (var id in new[] { "approach", "dash", "spin", "scatter", "open", "hit", "half", "halt", "shy", "failMech" }) Assert.IsNotEmpty(Story.Of("09").Radio(id), id);
            var rig = GameAssets.Prefab("R9").GetComponent<MechRig>(); Assert.AreEqual(3, rig["ShoulderL"].GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("WingPlate")), "네 번째 자리는 비어 있다");
        }
        [Test] public void 첫째부터_넷째_미션의_무전과_수치가_있다()
        {
            Balance.Load(); void Has(string number, params string[] ids) { foreach (var id in ids) Assert.IsNotEmpty(Story.Of(number).Radio(id), number + " " + id); }
            Has("01", "move", "boost", "target", "hit", "reload", "platform", "repair", "fall", "done", "wave1", "near", "part", "look", "leave", "leave2", "failGate", "failMech"); Has("02", "prep", "teach", "focus", "focusWait", "wave1", "cannon", "clear1", "wave2", "event", "saved", "truckHit", "truckLow", "clear2", "failTruck", "failMech"); Has("03", "prep", "sniper", "dodge", "sniperDown", "tower", "relay", "wave2", "lund", "event", "behind", "rival", "dash", "rivalLong", "rivalEnd", "failTower", "failMech"); Has("04", "prep", "ambush", "wave1", "clear1", "event", "boss", "beam", "sniperCut", "arm", "knee", "sit", "failEscape", "failCore", "failMech");
            Assert.AreEqual(Balance.Weapons["Marksman"].Mag, 10, "세아가 열 발이라고 말한다"); StringAssert.Contains("열 발", Words("01")); Assert.AreEqual(1, Story.Of("04").Scene("rain").Count(l => l.Options != null)); Assert.GreaterOrEqual(Balance.Enemies["R23"]["BeamTell"], 1.2f, "보고 피할 틈이 있어야 한다"); Assert.AreEqual("Sniper", Balance.Enemies["R23"].Kind); foreach (var id in new[] { "R21E", "RX02E" }) Assert.AreEqual(1, Balance.Enemies[id].Or("Spare"), id); Assert.AreEqual(Balance.Difficulties.Count, Balance.Enemies["RX02E"].Raw["Core"].Count()); foreach (var k in new[] { "Gate", "Tower", "Cargo" }) Assert.Greater(Balance.EarlyOf(k), 0, k);
        }
        [Test] public void 아직_부서지지_않는_부위는_남는다()
        {
            Balance.Load(); var g = Object.Instantiate(GameAssets.Prefab("R21")); var m = g.AddComponent<Mech>(); typeof(Mech).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m, null); m.Setup("시험", true, 1000, new Dictionary<string, float> { ["Legs"] = 0.1f }); m.Tough = Zone.Legs; m.Hurt(Zone.Legs, new Damage { Amount = 150 }); Assert.IsFalse(m.Kneeling); Assert.Less(m.HP, 1000); m.Tough = (Zone)(-1); Object.DestroyImmediate(g);
        }
        [Test] public void 열째부터_열두째_미션의_무전과_수치가_있다()
        {
            Balance.Load(); void Has(string number, params string[] ids) { foreach (var id in ids) Assert.IsNotEmpty(Story.Of(number).Radio(id), number + " " + id); }
            Has("10", "ammo", "noCool", "inspect", "gate", "dora", "keller", "clear", "failTruck", "failMech"); Has("11", "prep", "waveA", "waveB", "cross", "sea", "van", "gen", "dish", "t0", "t2", "t7", "t8", "t10", "last", "done", "failSend", "failMech", "failMech2"); Has("12", "prep", "wave1", "clear1", "gate", "boss", "gatling", "hammer", "missile", "laser", "pipe", "talk", "core1", "heat96", "ventLong", "core2", "armFall", "armDone", "failPipe", "failDorn", "failMech");
            StringAssert.Contains($"{Balance.R7Of("GatlingTell"):0}초 뒤", string.Concat(Story.Of("12").Radio("gatling").Select(l => l.Text))); var said = string.Concat(Story.Of("12").Radio("ventLong").Select(l => l.Text)); foreach (var n in new[] { "91%", "74%", "58%", $"{Mission12.Cold:0}%" }) StringAssert.Contains(n, said); foreach (var k in new[] { "Core", "Bridge", "Pipe" }) Assert.AreEqual(Balance.Difficulties.Count, Balance.R7[k].Count(), k); foreach (var k in new[] { "HammerTell", "LaserTell", "MissileTime" }) Assert.GreaterOrEqual(Balance.R7Of(k), 1.2f, "보고 피할 틈이 있어야 한다");
        }
        [Test] public void 결말의_골목에는_켤_등이_있다()
        {
            var s = Story.Of("13"); Assert.IsNotEmpty(s.Radio("next")); Assert.IsNotEmpty(s.Radio("hum")); Assert.IsTrue(MissionSpec.Of("13").Quiet); var g = GameAssets.Prefab("B1_End"); Assert.AreEqual(2, g.GetComponentInChildren<WorkLamp>(true).Lights.Length); Assert.IsNotNull(g.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hook")); Assert.IsNull(g.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Marksman"), "총은 떼어 냈다");
        }
        [Test] public void 같은_편은_서로_쏘지_않고_다른_편끼리는_싸운다()
        {
            Balance.Load(); Assert.AreEqual(1, Balance.Enemies["B1I"].Or("Side", 0)); Assert.AreEqual(2, Balance.Enemies["R21B"].Or("Side", 0)); Assert.AreEqual(0, Balance.Enemies["R21"].Or("Side", 0)); foreach (var id in new[] { "B1_05", "B1I" }) Assert.AreEqual(1, Balance.Enemies[id].Or("Own", 0), id);
        }
        [Test] public void 막아선_자리를_알아본다()
        {
            Vector3 a = new Vector3(20, 0, 30), b = new Vector3(0, 0, 30); Assert.IsTrue(Mission08.Between(a, b, new Vector3(10, 0, 31))); Assert.IsFalse(Mission08.Between(a, b, new Vector3(10, 0, 38))); Assert.IsFalse(Mission08.Between(a, b, new Vector3(28, 0, 30))); Assert.IsFalse(Mission08.Between(a, b, new Vector3(-9, 0, 30)));
        }
        [Test] public void 빔_기체는_쏜_뒤_정한_시간만큼_무르다()
        {
            Balance.Load(); var e = Balance.Enemies["R24"]; var h = new HeatGauge { Quick = Balance.HeatMax / (Balance.VentHotRate * e["VentTime"]) }; h.Fire(Balance.HeatMax); h.Vent(true); float t = 0; while (h.Venting && t < 10) { h.Step(0.02f); t += 0.02f; } Assert.AreEqual(e["VentTime"], t, 0.1f); Assert.Greater(e["VentWeak"], 1.5f); Assert.Less(e["Guard"], 1); Assert.Greater(e["BeamRest"], e["VentTime"]);
        }
        [Test] public void 미션_목록이_이어지고_예전_저장도_읽힌다()
        {
            Assert.AreEqual("06", MissionSpec.After("05").Number); Assert.AreEqual("07", MissionSpec.After("06").Number); Assert.AreEqual("08", MissionSpec.After("07").Number); Assert.AreEqual("09", MissionSpec.After("08").Number); for (int i = 1; i < MissionSpec.All.Length; i++) { Assert.AreEqual(MissionSpec.All[i].Number, MissionSpec.After(MissionSpec.All[i - 1].Number).Number); StringAssert.StartsWith($"다음 — {MissionSpec.All[i].Number}.", MissionSpec.All[i - 1].Ending); } Assert.IsNull(MissionSpec.After(MissionSpec.All.Last().Number)); Assert.AreEqual("01", MissionSpec.Of("").Number); foreach (var n in new[] { "01", "02", "03", "04" }) Assert.IsTrue(MissionSpec.Of(n).B1, n); Assert.AreEqual("2차 교전", MissionSpec.Of("05").Point("wave2")); Assert.IsNull(MissionSpec.Of("06").Point("wave2")); Assert.IsNotNull(MissionSpec.Of("06").Point("plaza")); Assert.IsNotNull(MissionSpec.Of("06").Point("west"));
            var old = JsonUtility.FromJson<Settings.Progress>("{\"mission\":\"05\",\"checkpoint\":\"wave2\",\"generator\":0.7,\"cleared\":true,\"bestTime\":95.0}"); Assert.IsTrue(old.Cleared("05")); Assert.IsFalse(old.Cleared("06")); Assert.AreEqual(95, old.Best("05")); Assert.AreEqual(1, old.bus); old.Finish("06", 300); Assert.IsTrue(old.Cleared("06")); Assert.AreEqual(95, old.Best("05")); Assert.AreEqual(300, old.Best("06")); Assert.AreEqual("", old.checkpoint); old.Finish("06", 400); Assert.AreEqual(300, old.Best("06")); Assert.IsFalse(old.Cleared("07")); old.Finish("07", 380); Assert.IsTrue(old.Cleared("07")); Assert.AreEqual(380, old.Best("07")); Assert.IsFalse(old.Cleared("08")); Assert.AreEqual("B2", old.ride); old.Finish("08", 200); Assert.IsTrue(old.Cleared("08")); Assert.AreEqual(200, old.Best("08")); Assert.AreEqual(380, old.Best("07")); Assert.AreEqual(300, old.Best("06")); Assert.AreEqual(95, old.Best("05"));
        }
        [Test] public void 고르기의_답은_저장했다_읽어도_남는다()
        {
            var s = new Settings.Progress(); Assert.IsNull(s.Pick("08", "manner")); s.Choose("08", "manner", "joke"); s.Choose("08", "manner", "silent"); s.Choose("09", "manner", "ask"); s.Choose("08", "ride", "B1"); s.Finish("09", 210); s = JsonUtility.FromJson<Settings.Progress>(JsonUtility.ToJson(s));
            Assert.AreEqual("silent", s.Pick("08", "manner")); Assert.AreEqual("ask", s.Pick("09", "manner")); Assert.AreEqual("B1", s.ride); Assert.AreEqual(3, s.picks.Count); Assert.IsTrue(s.Cleared("09")); Assert.AreEqual(210, s.Best("09")); Assert.IsFalse(s.Cleared("10"));
        }
    }
    public sealed class AssetTests
    {
        [Test] public void 화면과_대본의_모든_글자가_글꼴에_있다()
        {
            var miss = new System.Collections.Generic.HashSet<char>(); foreach (var f in new[] { Ui.Font, Ui.Heavy }) { Assert.IsNotNull(f); foreach (var t in Resources.LoadAll<TextAsset>("Data")) foreach (char c in t.text) if (c > ' ' && !f.HasCharacter(c)) miss.Add(c); foreach (char c in "→◀▶▲▼●○×·…—“”‘’「」％°") if (!f.HasCharacter(c)) miss.Add(c); }
            Assert.AreEqual("", new string(miss.ToArray()));
        }
        [Test] public void 기체에_필요한_관절과_총구가_있다()
        {
            foreach (var n in new[] { "RX02", "R21", "R22", "R24", "R23", "R9", "B1", "B1_S", "B1_P", "B1_05", "B1I", "Walker_Old" })
            {
                var rig = GameAssets.Prefab(n).GetComponent<MechRig>(); foreach (var j in new[] { "Root", "Core", "Head", "Legs", "HipL", "HipR", "KneeL", "KneeR", "AnkleL", "AnkleR", "ArmL", "ArmR", "ElbowL", "ElbowR", "WristL", "WristR", "ShoulderL", "ShoulderR", "Back" }) Assert.IsNotNull(rig[j], n + "." + j);
                Assert.IsNotNull(rig.Muzzle, n); Assert.AreEqual(2, rig.PodMuzzles.Length, n); foreach (var z in new[] { Zone.Core, Zone.Head, Zone.ArmL, Zone.ArmR, Zone.Legs }) Assert.IsTrue(rig.Areas.Any(a => a.Zone == z), n + z);
            }
        }
        [Test] public void 요새기는_덧문이_열려야_코어가_맞는다()
        {
            var g = Object.Instantiate(GameAssets.Prefab("R7")); var f = g.GetComponent<Fortress>(); f.Rest(); f.Pose(1, true); Assert.IsFalse(f.Heart[0].enabled || f.Heart[1].enabled); var all = new Bounds(); foreach (var r in g.GetComponentsInChildren<Renderer>()) all.Encapsulate(r.bounds); Assert.AreEqual(16, all.max.y, 1); Assert.AreEqual(0, all.min.y, 0.3f);
            // 앞에서 가슴 높이로 쏘면 열린 코어가 몸통보다 먼저 맞는다. 조종실은 코어보다 위에 있다
            for (int i = 0; i < 2; i++) { f.Heart[i].enabled = true; Physics.SyncTransforms(); var c = f.Heart[i].bounds.center; Assert.IsTrue(Physics.Raycast(new Vector3(c.x, 2.8f, c.z + 30), c - new Vector3(c.x, 2.8f, c.z + 30), out var h, 60, 1 << Layers.HitZone, QueryTriggerInteraction.Collide)); Assert.AreEqual(f.Heart[i], h.collider); } Assert.Greater(f.Muzzle.position.z, 4); Assert.Greater(f.Eye.position.y, 14); Assert.IsTrue(g.GetComponent<MechRig>().Areas.Any(a => a.Zone == Zone.Head && a.Box.bounds.min.y > f.Heart[0].bounds.max.y - 0.3f)); Object.DestroyImmediate(g);
        }
        [Test] public void 다연장_미사일은_여럿을_잡고_한_번에_격파하지_못한다()
        {
            Balance.Load(); Assert.IsFalse(Balance.Weapons.ContainsKey("Bazooka"), "바주카는 뺐다"); var old = Balance.Weapons["BeamPod"]; foreach (var id in new[] { "Swarm", "SwarmB1" })
            {
                var w = Balance.Weapons[id]; Assert.Greater(w.Locks, 1, id); Assert.GreaterOrEqual(w.Count, w.Locks, "잡은 적마다 한 발은 간다"); Assert.AreEqual(0, w.Count % 2, "발사관은 두 줄이다"); Assert.Greater(w.Cooldown, old.Cooldown); Assert.GreaterOrEqual(w.Speed * w.Life, w.LockRange * 1.3f, "휘어 날아도 닿는다"); Assert.Less(w.Locks * w.LockTime, 1.2f, "다 잡는 데 오래 걸리지 않는다"); Assert.Less(w.Damage * w.Count, Balance.Enemies["R21"].HP * 0.5f);
            }
            var b2 = Balance.Weapons["Swarm"]; Assert.Greater(b2.Damage * b2.Count, old.Damage * old.Count, "B2에서는 바주카 자리를 메운다"); Assert.Less(Balance.Weapons["SwarmB1"].Count, b2.Count); Assert.AreEqual(0, Balance.Weapons["SwarmB1"].Heat, "B1은 열을 쓰지 않는다");
        }
        [Test] public void 플레이어_기체의_왼_어깨는_발사관_오른_어깨는_플레어다()
        {
            foreach (var (n, tail) in new[] { ("RX02", ""), ("B1", "_B1") })
            {
                var g = Object.Instantiate(GameAssets.Prefab(n)); var rig = g.GetComponent<MechRig>(); var l = rig["ShoulderL"].Find("SwarmPod" + tail); var r = rig["ShoulderR"].Find("FlarePod" + tail); Assert.IsNotNull(l, n); Assert.IsNotNull(r, n); Assert.IsNull(rig["ShoulderL"].Find("Bazooka"));
                Assert.IsTrue(rig.PodMuzzles[0].IsChildOf(l)); Assert.IsTrue(rig.PodMuzzles[1].IsChildOf(r)); Assert.Less(rig.PodMuzzles[0].position.x, -0.5f); Assert.Greater(rig.PodMuzzles[1].position.x, 0.5f); Assert.Greater(rig.PodMuzzles[0].position.z, rig["ShoulderL"].position.z + 0.3f, "앞에서 나간다"); Object.DestroyImmediate(g);
            }
        }
        [Test] public void 플레어는_한_번의_유도탄_공격을_덮고_끝없이_뿌리지_못한다()
        {
            Balance.Load(); var f = Balance.Weapons["Flare"]; var m = Balance.Weapons["Missile"]; Assert.Greater(f.Count, 1); Assert.Greater(f.Life, m.Count * 0.13f + 1, "네 발이 다 나올 때까지 퍼져 있다"); Assert.Greater(f.Range, 50); Assert.Less(f.Radius, 6, "코앞에 온 것만 늦는다"); Assert.Less(f.Life / f.Cooldown, 0.35f, "내내 퍼뜨려 둘 수 없다");
        }
        [Test] public void 기관단총은_탄이_한정되고_빔_라이플은_열로_묶인다()
        {
            Balance.Load(); var g = Balance.Weapons["SMG"]; var b = Balance.Weapons["BeamRifle"]; int all = g.Mag * (g.Packs + 1); Assert.AreEqual(0, g.Heat); Assert.Greater(b.Heat, 0); Assert.AreEqual(0, b.Mag, "빔은 탄을 세지 않는다"); Assert.Greater(g.Damage / g.Interval, b.Damage / b.Interval, "탄이 한정된 만큼 세다");
            Assert.Less(g.Mag * g.Interval, 6, "탄창 하나를 몇 초에 쓴다"); float pool = all * g.Damage; Assert.Greater(pool, Balance.Enemies["R22"].HP * 4); Assert.Less(pool, Balance.Enemies["R22"].HP * 9, "끝까지 쏘아 댈 만큼 많으면 안 된다"); Assert.Greater(g.Spread, b.Spread); Assert.AreEqual("beam", new Settings.Progress().gun, "옛 저장은 빔 라이플로 이어진다");
            foreach (var m in MissionSpec.All) if (m.Number == "05" || m.Number == "06") Assert.AreEqual(1, Story.Of(m.Number).Radio("lastGun").Count);
        }
        [Test] public void 기관단총은_B2의_손에_숨어_있다가_고르면_나온다()
        {
            var o = Object.Instantiate(GameAssets.Prefab("RX02")); var r = o.GetComponent<MechRig>(); Assert.IsNotNull(r.Smg); Assert.IsFalse(r.Smg.activeSelf); Assert.IsTrue(r.Rifle.activeSelf); Assert.AreSame(r.RifleMuzzle, r.Muzzle); r.Hold(true); Assert.IsTrue(r.Smg.activeSelf); Assert.IsFalse(r.Rifle.activeSelf); Assert.AreSame(r.SmgMuzzle, r.Muzzle); Assert.IsTrue(r.Muzzle.IsChildOf(r["WristR"])); Object.DestroyImmediate(o);
            foreach (var n in new[] { "B1", "RX02_0" }) Assert.IsNull(GameAssets.Prefab(n).GetComponent<MechRig>().Smg, n);
        }
        [Test] public void 코드가_찾는_소리가_다_있다()
        {
            foreach (var n in "fall boost_start skid_loop servo_loop plug cable beam_fire beam_hit pod_fire smg_fire smg_load smg_unload smg_drop swarm_fire flare_fire saber_swing saber_hit gun_fire cannon_fire missile_fire explosion step_1 step_2 step_3 land dash boost_loop vent_open vent_loop vent_close overheat lock ready part_break mech_stop generator_loop rain_loop ui_move ui_ok text radio hurt repair_loop coolant hangar_loop bus_loop shot_far signal wind_loop bell hum_loop relay cheer breath hammer music_title music_hangar music_talk music_tension music_battle music_duel music_fortress music_sorrow music_end".Split(' ')) Assert.IsNotNull(GameAssets.Clip(n), n);
        }
    }
}
