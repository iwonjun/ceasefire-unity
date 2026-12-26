using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Ceasefire
{
    /// <summary>
    /// 사람 없이 처음부터 끝까지 돌려 보는 시험. 사람과 같은 입력만 쓴다.
    /// Ceasefire.exe -autoplay [-mission 06] [-battle] [-from 체크포인트] [-shots 폴더] [-speed 2] [-difficulty 0~2] [-seed 7] [-ride B1] [-stand x,z]
    /// 편집기의 PlayCheck.Run에 같은 인자를 주면 창 없이 돈다.
    /// </summary>
    public sealed class AutoPlay : MonoBehaviour
    {
        static string[] args; static string Arg(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        string shots; float speed = 1, skill = 0.6f, onTarget, warned; int count; float nextShot; string said = ""; float began;
        public static void Begin()
        {
            args = Environment.GetCommandLineArgs(); if (!args.Contains("-autoplay")) return;
            Settings.Volatile = true; GameInput.Bot = true; var a = new GameObject("AutoPlay").AddComponent<AutoPlay>(); DontDestroyOnLoad(a.gameObject); a.shots = Arg("-shots"); if (a.shots != null) Directory.CreateDirectory(a.shots); if (float.TryParse(Arg("-speed"), out var s)) a.speed = s; if (float.TryParse(Arg("-skill"), out var k)) a.skill = k; if (int.TryParse(Arg("-difficulty"), out var d)) Settings.DifficultyIndex = d; if (int.TryParse(Arg("-seed"), out var r)) UnityEngine.Random.InitState(r); if (Arg("-mission") != null) Game.Mission = Arg("-mission"); Settings.Save.ride = Arg("-ride") ?? "B2"; DialogueView.BotPick = Settings.Save.ride == "B1" ? 0 : 1; if (Application.isBatchMode || args.Contains("-mute")) AudioListener.volume = 0; if (Application.isBatchMode) Time.captureFramerate = 30; a.StartCoroutine(a.Run()); a.StartCoroutine(a.Watchdog());
        }
        static void Log(string s) => Debug.Log($"[CF] {s}");
        void Shot(string name) { if (shots == null) return; string file = Path.Combine(shots, $"{count++:00}_{name}.png"); if (Application.isBatchMode) Draw(file); else ScreenCapture.CaptureScreenshot(file); }
        // 창 없이 돌릴 때는 화면이 없으므로 카메라와 화면 요소를 그림 한 장에 직접 그린다
        static void Draw(string file)
        {
            var cam = Camera.main; if (!cam) return; var rt = RenderTexture.GetTemporary(1280, 720, 24); cam.targetTexture = rt; var flat = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList(); foreach (var c in flat) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.05f; }
            Canvas.ForceUpdateCanvases(); cam.Render(); var was = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); RenderTexture.active = was; File.WriteAllBytes(file, t.EncodeToPNG()); Destroy(t); cam.targetTexture = null; foreach (var c in flat) c.renderMode = RenderMode.ScreenSpaceOverlay; RenderTexture.ReleaseTemporary(rt);
        }
        IEnumerator Watchdog() { yield return new WaitForSecondsRealtime(900); Log("자동 시험이 15분을 넘겨 멈췄다"); End(3); }
        IEnumerator Run()
        {
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) errors++; }; yield return new WaitForSecondsRealtime(3); began = Time.realtimeSinceStartup; Shot("title"); yield return new WaitForSecondsRealtime(0.6f);
            Menus.Options(Menus.Title); yield return new WaitForSecondsRealtime(0.5f); Shot("options"); yield return new WaitForSecondsRealtime(0.4f); Menus.Missions(); yield return new WaitForSecondsRealtime(0.3f); Shot("missions"); yield return new WaitForSecondsRealtime(0.3f); Menus.Close();
            if (args.Contains("-keys")) { yield return Keys(); yield break; }
            if (args.Contains("-feel")) { yield return Feel(); yield break; }
            if (args.Contains("-alarms")) { yield return AlarmCheck(); yield break; }
            if (args.Contains("-talks")) { yield return TalkCheck(); yield break; }
            if (args.Contains("-battle")) Game.Battle(Arg("-from") ?? ""); else { HangarStage.I.Play(Game.HangarPart.Briefing); yield return Talk(); }
            Again: while (!Mission.I || !Mission.I.Kaya || Game.Busy) yield return null; if (Mission.I.Player) yield return Battle(); else yield return Walk(); if (Mission.I && Mission.I.Lost) { yield return new WaitForSecondsRealtime(4); Shot("failed"); yield return new WaitForSecondsRealtime(1); Finish(4); yield break; }
            while (Mission.I) { Time.timeScale = Mathf.Max(Time.timeScale, 1); if (Mission.I.Talking) yield return FieldTalk(Mission.I); /* 이긴 뒤의 대화 */ yield return null; } while (Game.Busy) yield return null; yield return Talk(); yield return new WaitForSecondsRealtime(3); Shot("result"); yield return new WaitForSecondsRealtime(1);
            var s = Settings.Save; Log($"저장: 미션 {s.mission} 지점 '{s.checkpoint}' 05 {s.Cleared("05")} {s.Best("05"):0}초 06 {s.Cleared("06")} {s.Best("06"):0}초 07 {s.Cleared("07")} {s.Best("07"):0}초 08 {s.Cleared("08")} {s.Best("08"):0}초 {string.Join(" ", MissionSpec.All.Where(x => string.CompareOrdinal(x.Number, "08") > 0).Select(x => $"{x.Number} {s.Cleared(x.Number)} {s.Best(x.Number):0}초"))}"); var next = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetComponentInChildren<UnityEngine.UI.Text>()?.text.StartsWith("다음 미션") == true);
            if (args.Contains("-chain") && next) { Log("누름: " + next.GetComponentInChildren<UnityEngine.UI.Text>().text); next.onClick.Invoke(); yield return null; yield return Talk(); goto Again; } // 결과 화면의 버튼으로 다음 미션까지 이어서 한다
            Menus.Title(); yield return new WaitForSecondsRealtime(0.6f); Shot("title_after"); yield return new WaitForSecondsRealtime(0.4f); Finish(errors > 0 ? 5 : 0);
        }
        int errors; bool idle => args.Contains("-idle"); int failed;
        // 가상 입력 대신 키보드와 마우스 신호를 넣어 실제 조작 경로를 확인한다
        static void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k));
        static IEnumerator Tap(Key k) { Press(k); yield return null; yield return null; Press(); yield return new WaitForSecondsRealtime(0.25f); }
        void Check(string what, bool ok, string note = "") { if (!ok) failed++; Log($"조작 {(ok ? "통과" : "실패")} · {what} {note}"); }
        // 무게감 확인: 정해진 조작을 넣고 붙는 시간, 멈추는 거리, 걸음 수를 재며 0.1초마다 화면을 남긴다
        IEnumerator Feel()
        {
            Game.Battle(""); while (!Mission.I || !Mission.I.Player || Game.Busy) yield return null; yield return new WaitForSeconds(1.5f); var me = Mission.I.Player.Mech; var cam = CameraRig.I; int steps = 0; me.Pose.OnStep += () => steps++; Time.captureFramerate = 60; int frame = 0;
            float Flat() => new Vector2(me.Velocity.x, me.Velocity.z).magnitude;
            IEnumerator Do(string what, float time, GameInput.State s, bool once = false)
            {
                var from = me.transform.position; steps = 0; float t = 0, full = -1, still = -1, top = 0, high = 0, lean = 0;
                while (t < time) { GameInput.BotState = once && t > 0 ? default : s; yield return null; t += Time.deltaTime; float v = Flat(); if (v > top + 0.05f) { top = v; full = t; } if (v < 0.3f && still < 0 && t > 0.05f) still = t; if (v >= 0.3f) still = -1; high = Mathf.Max(high, me.transform.position.y - from.y); lean = Mathf.Max(lean, Quaternion.Angle(me.transform.rotation, me.Rig["Root"].rotation)); if (frame++ % 6 == 0) Shot(what); }
                Log($"느낌 {what}: {time:0.0}초, 최고 {top:0.0}m/s({full:0.00}초), 멈춤 {still:0.00}초, 거리 {Vector3.Distance(from, me.transform.position):0.0}m, 높이 {high:0.0}m, 걸음 {steps}, 기울기 {lean:0}도");
            }
            yield return Do("walk", 2.2f, new GameInput.State { Move = Vector2.up }); yield return Do("stop", 1.2f, default); yield return Do("turn", 1.2f, new GameInput.State { Look = new Vector2(90, 0) }, true); yield return Do("boost", 1.6f, new GameInput.State { Move = Vector2.right, Boost = true }); yield return Do("skid", 1.8f, default);
            yield return Do("dash", 1.5f, new GameInput.State { Move = Vector2.left, Dash = true }, true); yield return Do("jump", 1.9f, new GameInput.State { Jump = true }, true); yield return Do("shot", 1.0f, new GameInput.State { Fire = true }, true); yield return Do("sights", 1.6f, new GameInput.State { Fire = true, Aim = true }); yield return Do("slash", 1.4f, new GameInput.State { Saber = true }, true);
            Time.captureFramerate = 0; Finish(errors > 0 ? 5 : 0);
        }
        IEnumerator Keys()
        {
            GameInput.Bot = false; Time.captureFramerate = 0; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            /* 시험 때만. 메뉴는 그래도 창이 앞에 있어야 하니 다른 시험과 함께 돌리지 않는다 */ if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>(); if (Mouse.current == null) InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(Keyboard.current); InputSystem.EnableDevice(Mouse.current); /* 창이 뒤로 밀리면 꺼져 있다 */ Menus.Title(); yield return new WaitForSecondsRealtime(0.4f); bool front = Application.isFocused; if (front) { for (int i = 0; i < 2; i++) { yield return Tap(Key.DownArrow); yield return Tap(Key.Enter); } } else { GameInput.Loose = true; Log("조작 건너뜀 · 창이 뒤에 있어 메뉴와 마우스 잠금은 확인하지 않는다"); Game.Battle(""); } float limit = Time.realtimeSinceStartup + 20;
            while ((!Mission.I || !Mission.I.Player || Game.Busy) && Time.realtimeSinceStartup < limit) yield return null; if (front) Check("메뉴: 미션 고르기 → 바로 출격", Mission.I && Mission.I.Player); if (!Mission.I) { Finish(6); yield break; }
            yield return new WaitForSecondsRealtime(1.5f); var p = Mission.I.Player; var me = p.Mech; var cam = CameraRig.I; if (front) Check("마우스 잠금", Cursor.lockState == CursorLockMode.Locked, $"창 활성 {Application.isFocused}"); var at = me.transform.position; Press(Key.W); yield return new WaitForSecondsRealtime(1.5f); Press(); Check("W 전진", me.transform.position.z - at.z > 5, $"{me.transform.position.z - at.z:0.0}m");
            at = me.transform.position; yield return new WaitForSecondsRealtime(0.6f); at = me.transform.position; Press(Key.D); yield return new WaitForSecondsRealtime(1); Press(); Check("D 오른쪽", me.transform.position.x - at.x > 2, $"{me.transform.position.x - at.x:0.0}m"); float en = p.EN; yield return Tap(Key.LeftShift); Check("Shift 대시", p.EN < en, $"EN {en:0}→{p.EN:0}"); yield return new WaitForSecondsRealtime(1); Press(Key.Space); yield return new WaitForSecondsRealtime(0.25f); Check("Space 점프", !me.Grounded); Press(); yield return new WaitForSecondsRealtime(1);
            float yaw = cam.Yaw; for (int i = 0; i < 10; i++) { InputSystem.QueueStateEvent(Mouse.current, new MouseState { delta = new Vector2(30, 0) }); yield return null; } Check("마우스 시점", Mathf.Abs(cam.Yaw - yaw) > 5, $"{cam.Yaw - yaw:0.0}도"); InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Left)); yield return new WaitForSecondsRealtime(1.7f); InputSystem.QueueStateEvent(Mouse.current, new MouseState()); Check("왼쪽 클릭 사격", me.Heat.Percent > 40, $"열 {me.Heat.Percent}%");
            yield return Tap(Key.R); Check("R 방열", me.Heat.Venting || me.Heat.Percent < 5); yield return new WaitForSecondsRealtime(1.5f); InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Right)); yield return new WaitForSecondsRealtime(0.5f); Check("오른쪽 클릭 정조준", p.Sights > 0.9f && cam.Cam.fieldOfView < CameraRig.Fov - 10, $"{p.Sights:0.0}, 시야각 {cam.Cam.fieldOfView:0}"); Shot("sights"); yield return null; InputSystem.QueueStateEvent(Mouse.current, new MouseState()); yield return new WaitForSecondsRealtime(0.4f); Check("놓으면 정조준이 풀림", p.Sights < 0.1f); yield return Tap(Key.F); Check("F 세이버", p.Combo > 0 || p.Cutting); int best = 0; for (int i = 0; i < 12; i++) { yield return Tap(Key.F); best = Mathf.Max(best, p.Combo); yield return new WaitForSecondsRealtime(0.12f); } Check("F 연속 베기", best >= 3, $"{best}타"); yield return new WaitForSecondsRealtime(1.4f); int heavy = p.Heavies; Press(Key.F); yield return new WaitForSecondsRealtime(0.6f); Check("F 누르고 있으면 모으기", p.Charging && p.Charged < 1, $"{p.Charged:0.00}"); yield return new WaitForSecondsRealtime(0.8f); Check("다 모임", p.Charged >= 1); Shot("charge"); yield return null; Press(); yield return new WaitForSecondsRealtime(0.2f); Shot("charge_cut"); Check("놓으면 모아 베기", p.Heavies == heavy + 1 && !p.Charging); yield return new WaitForSecondsRealtime(1.6f); yield return Tap(Key.F); Check("짧게 누르면 바로 베기", p.Combo == 1 && p.Heavies == heavy + 1); yield return new WaitForSecondsRealtime(1.2f);
            // 따닥 누르기: 누르는 길이와 사이를 바꿔도 모으기로 넘어가지 않고 두 번째 베기까지 이어져야 한다
            heavy = p.Heavies; string wrong = ""; foreach (float hold in new[] { 0.05f, 0.1f, 0.15f }) foreach (float gap in new[] { 0.03f, 0.07f, 0.12f, 0.18f })
            {
                int most = 0; bool slow = false; IEnumerator Watch(float time) { for (float end = Time.realtimeSinceStartup + time; Time.realtimeSinceStartup < end;) { most = Mathf.Max(most, p.Combo); slow |= p.Charging; yield return null; } }
                Press(Key.F); yield return Watch(hold); Press(); yield return Watch(gap); Press(Key.F); yield return Watch(hold); Press(); yield return Watch(0.45f); if (slow || p.Heavies != heavy || most < 2) wrong += $" [{hold:0.00}/{gap:0.00} 모으기 {slow} {most}타]"; yield return new WaitForSecondsRealtime(1.1f);
            }
            Check("F 따닥은 언제나 연속 베기", wrong == "", wrong == "" ? "12가지" : wrong); Press(Key.F); yield return new WaitForSecondsRealtime(0.27f); Press(); yield return new WaitForSecondsRealtime(0.1f); Check("조금 길게 누른 것은 보통 베기", p.Heavies == heavy && !p.Charging && p.Combo == 1, $"{p.Combo}타"); yield return new WaitForSecondsRealtime(1.2f); int rolls = p.Rolls; at = me.transform.position; Press(Key.S, Key.LeftCtrl); yield return new WaitForSecondsRealtime(0.12f); Shot("roll"); Press(); yield return new WaitForSecondsRealtime(0.9f); var gone = me.transform.position - at; Check("Ctrl 구르기", p.Rolls == rolls + 1 && gone.magnitude > 4, $"{gone.magnitude:0.0}m"); yield return new WaitForSecondsRealtime(0.3f); yield return Tap(Key.Q); Check("Q 포드", p.PodReady < 1); yield return Tap(Key.E); Check("E 냉각", p.CoolantReady < 1);
            yield return Tap(Key.Escape); Check("Esc 일시 정지", Menus.Open && Time.timeScale == 0); Shot("pause"); yield return new WaitForSecondsRealtime(0.4f); yield return Tap(Key.Escape); Check("Esc 계속", !Menus.Open && Time.timeScale == 1); Log($"조작 시험: 실패 {failed}"); Finish(failed > 0 || errors > 0 ? 6 : 0);
        }
        // 정비고 이야기 19편을 차례로 듣고, 열린 도색과 마크를 하나씩 입혀 화면을 남긴다
        IEnumerator TalkCheck()
        {
            var s = Settings.Save; Menus.Stories(); yield return new WaitForSecondsRealtime(0.4f); Shot("list_locked"); yield return new WaitForSecondsRealtime(0.3f); foreach (var m in MissionSpec.All) s.Finish(m.Number, 100); Menus.Stories(); yield return new WaitForSecondsRealtime(0.4f); Shot("list_new"); yield return new WaitForSecondsRealtime(0.3f); string only = Arg("-only");
            foreach (var t in Talks.All) { if (only != null && !only.Split(',').Contains(t.Id)) { Talks.Hear(t); continue; } Menus.Close(); int from = DialogueView.LinesShown; HangarStage.I.Tell(t); yield return Talk(); yield return new WaitForSecondsRealtime(0.9f); Shot("got_" + t.Id); yield return new WaitForSecondsRealtime(0.3f); Log($"이야기 {t.Id} 「{t.Title}」: 줄 {DialogueView.LinesShown - from}/{t.Lines.Count}, 받음 {t.Heard} {t.GiftLine}"); if (!t.Heard || DialogueView.LinesShown - from != t.Lines.Count) errors++; }
            Menus.Stories(); yield return new WaitForSecondsRealtime(0.4f); Shot("list_done"); yield return new WaitForSecondsRealtime(0.3f);
            foreach (var x in Paints.For) { if (x.Value == "B2") s.paintB2 = x.Key; else s.paintB1 = x.Key; HangarStage.I.Dress(); HangarStage.I.Look(x.Value == "B2" ? "title" : "b1"); Menus.Wardrobe(); yield return new WaitForSecondsRealtime(0.5f); Shot("paint_" + x.Key); yield return new WaitForSecondsRealtime(0.3f); }
            foreach (var t in Talks.Gifts("mark")) { s.mark = t.Gift; HangarStage.I.Dress(); HangarStage.I.Look("mark"); Menus.Wardrobe(); yield return new WaitForSecondsRealtime(0.5f); Shot("mark_" + t.Gift); yield return new WaitForSecondsRealtime(0.3f); }
            Menus.Title(); yield return new WaitForSecondsRealtime(0.5f); Shot("title_dressed"); yield return new WaitForSecondsRealtime(0.4f); Finish(errors > 0 ? 5 : 0);
        }
        // 기체 경보: 상황을 하나씩 일부러 만들고 그 말이 나오는지 본다. 5번은 B2, 8번에 -ride B1을 주면 B1을 본다
        IEnumerator AlarmCheck()
        {
            Game.Battle(""); while (!Mission.I || !Mission.I.Player || Game.Busy) yield return null; var p = Mission.I.Player; var me = p.Mech; var a = Alarms.I; p.CanFire = true;
            IEnumerator Expect(string id, Action once, Action each = null, float limit = 4)
            {
                int from = a.Log.Count; float end = Time.time + limit; once?.Invoke(); while (Time.time < end && !a.Log.Skip(from).Contains(id)) { each?.Invoke(); yield return null; }
                bool ok = a.Log.Skip(from).Contains(id); if (ok) { yield return new WaitForSeconds(0.1f); Shot("alarm_" + id); } Check("경보 " + id, ok, $"화면 '{a.Caption}'"); GameInput.BotState = default; yield return new WaitForSeconds(1.3f);
            }
            Vector3 At(float side) => me.transform.position + Quaternion.Euler(0, CameraRig.I.Yaw + side, 0) * Vector3.forward * 40; void Break(Zone z) => me.Hurt(z, new Damage { Amount = 10, PartScale = 999, Point = me.Center, Dir = Vector3.forward }); void Hurt(float to) => me.Hurt(Zone.Core, new Damage { Amount = Mathf.Max(1, me.HP - me.MaxHP * to) * me.Armor / me.TakenScale / (me.Heat.Venting ? Balance.VentWeak : me.Shut), Point = me.Center, Dir = Vector3.forward });
            yield return Expect("boot", null, null, 6); foreach (var (id, side) in new[] { ("aimLeft", -90f), ("aimRight", 90f), ("aimBack", 180f), ("aimFront", 0f) }) yield return Expect(id, null, () => p.Warn(At(side)));
            yield return Expect("evade", null, () => p.Warn(At(-90), 0.7f)); yield return Expect("sam", null, () => p.Warn(At(90), 0.7f, true));
            var rocket = Balance.Weapons["Missile"]; yield return Expect("launch", () => Projectile.Launch(GameAssets.Prefab("Rocket"), me, me.Center + Vector3.up * 75, Vector3.up, rocket, 0, 0, me, false)); bool active = false; for (float t = 0; t < 6 && !active; t += Time.deltaTime) { active = a.Active; yield return null; } yield return new WaitForSeconds(0.1f); Shot("alarm_active"); active &= a.Caption.StartsWith("M "); Check("유도탄 되풀이", a.Recycles > 0, $"{a.Recycles}번"); Check("유도탄 코앞 M", active, a.Caption); while (a.Active) yield return null;
            yield return Expect("enOut", null, () => GameInput.BotState = new GameInput.State { Move = Vector2.up, Boost = true }, 12); Check("경보 enLow", a.Log.Contains("enLow"));
            if (p.B1) { yield return Expect("ammoLow", null, () => GameInput.BotState = new GameInput.State { Fire = true }, 14); yield return Expect("ammoOut", null, () => GameInput.BotState = new GameInput.State { Fire = true }, 8); yield return Expect("loaded", null, null, 6); }
            else { yield return Expect("charge", () => { me.Heat.Reset(); me.Heat.Fire(0.72f * Balance.HeatMax); }); yield return Expect("hot", () => { me.Heat.Reset(); me.Heat.Fire(0.88f * Balance.HeatMax); }, () => { if (me.Heat.Ratio < 0.8f) me.Heat.Fire(0.1f * Balance.HeatMax); }); yield return Expect("overheat", () => me.Heat.Fire(Balance.HeatMax)); yield return Expect("cooled", () => me.Heat.Vent(true)); }
            foreach (var (id, z) in new[] { ("head", Zone.Head), ("armL", Zone.ArmL), ("armR", Zone.ArmR), ("legs", Zone.Legs) }) yield return Expect(id, () => Break(z));
            yield return Expect("hullHalf", () => Hurt(0.45f)); yield return Expect("hullLow", () => Hurt(0.25f)); if (RepairZone.I) yield return Expect("repaired", () => me.Warp(RepairZone.I.transform.position + Vector3.up * 0.3f, me.transform.rotation), null, 25);
            foreach (var w in Ward.All.ToArray()) { w.Set(0.4f); yield return Expect(w is Generator ? "genLow" : "busLow", null); }
            Settings.Alarm = 0; int quiet = a.Log.Count; for (float t = 0; t < 1; t += Time.deltaTime) { p.Warn(At(-90), 0.9f); yield return null; } Check("끄면 조용하다", a.Log.Count == quiet && a.Caption == ""); Settings.Alarm = 2; yield return Expect("stop", () => Hurt(-1)); Check("말은 정해 둔 낱말만", a.Words.Count > 0 && a.Words.Count < a.Log.Count, string.Join(" ", a.Words)); Log($"경보 시험: 실패 {failed}"); Finish(failed > 0 || errors > 0 ? 6 : 0);
        }
        void Finish(int code) { Log($"자동 시험 끝: 결과 {code}, 오류 {errors}, 대사 {DialogueView.LinesShown}줄, 실제 {Time.realtimeSinceStartup - began:0}초"); End(code); }
        static void End(int code)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
        IEnumerator Talk()
        {
            int seen = DialogueView.LinesShown, n = 0; float idle = 0; bool wasStage = HangarStage.I;
            while (HangarStage.I && !Menus.Open && !(Game.Busy && n > 0)) { if (DialogueView.LinesShown != seen) { seen = DialogueView.LinesShown; n++; idle = 0; yield return new WaitForSecondsRealtime(0.15f); GameInput.BotNext = true; yield return new WaitForSecondsRealtime(0.3f); if (n % 3 == 1 || GameObject.Find("ChoiceCanvas")) { Shot("talk" + seen); yield return new WaitForSecondsRealtime(0.3f); } GameInput.BotNext = true; } idle += Time.unscaledDeltaTime; if (idle > 1.2f) { if (GameObject.Find("Wiring")) Shot("wiring"); if (GameObject.Find("ChoiceCanvas")) { Shot("choice"); yield return null; } GameInput.BotNext = true; idle = 0.3f; } yield return null; }
        }
        IEnumerator Battle()
        {
            var m = Mission.I; var p = m.Player; var me = p.Mech; var cam = CameraRig.I; string held = ""; float heldAt = Time.time, heldReal = Time.realtimeSinceStartup; float t0 = Time.time, strafeAt = 0, dashAt = 0, stats = 0, minHP = 1; int strafe = 1; string stage = m.StageName; nextShot = Time.time + 2; float rollAt = Time.time + 3, dangerFor = 0; Vector3 rollGo = Vector3.zero; p.OnRoll += good => { if (good) Log($"완벽 회피 ({Time.time - t0:0}초)"); if (p.Rolls <= 3 || good && p.Evades <= 3) Shot($"roll{p.Rolls}{(good ? "_good" : "")}"); }; System.Action<Mech, string> ended = (who, kind) => Log($"처형 {kind} {who.Label} ({Time.time - t0:0}초)"); Finisher.Done += ended; Finisher.Count = 0; float filmAt = 0; float chargeAt = Time.time + 6, chargeFrom = -1, sightShot = 0; p.OnRam += (who, held) => { chargeAt = Time.time + UnityEngine.Random.Range(5f, 9f); Log($"돌진 {who.Label} {(held ? "스턴" : "버팀")} ({Time.time - t0:0}초)"); if (p.Rams <= 3) Shot("ram" + p.Rams); }; var path = new PathFollower(); int frames = 0; var times = new List<float>(); int spikes = 0, said = 0, foesWere = 0, swept = 0; float real = Time.realtimeSinceStartup, worst = 0; string Guard() => string.Join(" ", Ward.All.Select(w => $"{w.Label} {w.Ratio:0.00}"));
            int kills = 0, rockets = 0, direct = 0, podShots = 0; float flyShot = 0, gripAt = 0, gripUntil = 0; int heavies = 0, turns = 0; Projectile.Landed += (who, hit) => { if (who != me) return; rockets++; if (hit) direct++; Log($"바주카 {(hit ? $"{hit.Owner.Label} {hit.Zone}" : "빗나감")}"); }; me.OnBreak += (z, d) => Log($"내 부위 파손 {z} ({Time.time - t0:0}초)"); me.OnHurt += (d, z, a) => { minHP = Mathf.Min(minHP, me.HP / me.MaxHP); taken += a; var e = d.From ? d.From.GetComponent<EnemyPilot>() : null; string by = (e ? e.Spec.Id : d.From ? d.From.Label : "?") + (d.Melee ? " 칼" : !e ? "" : e.Spec.Id == "R22" ? d.Heavy ? " 포탄·폭발" : " 미사일" : e.Spec.Id == "R24" ? " 빔" : " 총"); hurtBy.TryGetValue(by, out var was); hurtBy[by] = was + a; };
            int shot = 0, landed = 0, deaths = 0; var deadShots = new List<float>(); var watched = new HashSet<Mech>(); p.OnShot += (h, k) => shot++; var heard = new HashSet<Mech>(); void Hear() { foreach (var e in EnemyPilot.All) if (heard.Add(e.Mech)) e.Mech.OnHurt += (d, z, a) => { if (d.From == me && !d.Melee) landed++; }; foreach (var e in EnemyPilot.All) if (watched.Add(e.Mech)) { var who = e.Mech; who.OnStop += d => { if (d.From != me || Finisher.On) return; Log($"격파 {who.Pose.Playing ?? "멈춤"} {who.Label} ({Time.time - t0:0}초)"); if (deaths++ < 4) for (int i = 0; i < 4; i++) deadShots.Add(Time.time + new[] { 0.04f, 0.22f, 0.5f, 1.7f }[i]); }; } } 
            var wardBy = new Dictionary<string, float>(); foreach (var w in Ward.All) w.OnTake += (d, a) => { var e = d.From ? d.From.GetComponent<EnemyPilot>() : null; string by = $"{w.Label}←{(e ? e.Spec.Id : d.From ? d.From.name : "?")}"; wardBy.TryGetValue(by, out var was); wardBy[by] = was + a; };
            while (Mission.I == m && !m.Over)
            {
                if (m.Talking) { GameInput.BotState = default; yield return FieldTalk(m); heldAt = Time.time; heldReal = Time.realtimeSinceStartup; /* 대화 시간은 멈춤으로 세지 않는다 */ continue; }
                Hear(); string spot = $"{stage} {me.transform.position:0} {m.Note} {string.Join("", EnemyPilot.All.Select(e => $"{e.Mech.HP:0}"))}"; if (spot != held) { held = spot; heldAt = Time.time; heldReal = Time.realtimeSinceStartup; } else if (!idle && Time.time - heldAt > 60 && Time.realtimeSinceStartup - heldReal > 5) { Log($"멈춤: 60초 동안 아무것도 바뀌지 않는다. {spot}"); Shot("stuck"); End(4); yield break; }
                if (deadShots.Count > 0 && deadShots.Any(t => Time.time > t)) { deadShots.RemoveAll(t => Time.time > t); Shot("dead" + deaths); } if (Finisher.On && Time.time > filmAt) { filmAt = Time.time + 0.22f; if (Finisher.Count <= 6) Shot($"finish{Finisher.Count}"); } if (Time.timeScale > 0.9f) Time.timeScale = speed; frames++; float slow = Time.unscaledDeltaTime; times.Add(slow); if (slow > 0.04f && spikes++ < 20) Log($"끊김 {slow * 1000:0}ms · {Time.time - t0:0.0}초 {m.StageName}, 무전 {said}→{m.Radio.Log.Count}, 적 {foesWere}→{EnemyPilot.All.Count}, 메모리 정리 {System.GC.CollectionCount(0) - swept}번"); said = m.Radio.Log.Count; foesWere = EnemyPilot.All.Count; swept = System.GC.CollectionCount(0); worst = Mathf.Max(worst, slow); if (m.StageName != stage) { stage = m.StageName; Log($"단계 {stage} · {Time.time - t0:0}초 · 내구 {me.HP:0} · {Guard()}"); nextShot = Time.time + 3; }
                foreach (var l in m.Radio.Log.Skip(logged)) Log("무전 " + l); logged = m.Radio.Log.Count; if (Time.time > nextShot) { nextShot = Time.time + 6; Shot("battle_" + stage); } if (p.Sights > 0.95f && Time.time > sightShot) { sightShot = Time.time + 15; Shot($"sights_{stage}_{Time.time - t0:0}"); }
                var s = new GameInput.State(); var foes = EnemyPilot.All.Where(e => !e.Mech.Stopped && e.Leave == null && (e.Active || m.Cease)).OrderBy(e => Vector3.Distance(e.transform.position, me.transform.position) + (e.Hunts ? -12 : 0)).ToList(); kills = EnemyPilot.All.Count(e => e.Mech.Stopped); var target = foes.FirstOrDefault(); if (flyShot > 0 && Time.time > flyShot) { flyShot = 0; Shot("pod_fly"); } Vector3 go = Vector3.zero, look = me.transform.position + (m.Errand is Vector3 e0 ? new Vector3(e0.x - me.transform.position.x, 0, e0.z - me.transform.position.z).normalized : Vector3.forward) * 50 + Vector3.up * 3; if (me.HP < me.MaxHP * 0.35f || me.Broken(Zone.ArmR)) mending = true; else if (me.HP > me.MaxHP * 0.85f) mending = false; bool hurt = mending && RepairZone.I; // 사람처럼 한 번 물러나면 웬만큼 고치고 나온다
                if (hurt && !m.Urgent && (!target || Vector3.Distance(target.transform.position, me.transform.position) > 18)) go = path.Direction(me.transform.position, RepairZone.I.transform.position, out var left) * (left > 4 ? 1 : 0);
                else if (!target && m.Errand is Vector3 to0) go = path.Direction(me.transform.position, to0, out var l2) * (l2 > 4 ? 1 : 0);
                if (target)
                {
                    float d = Vector3.Distance(target.transform.position, me.transform.position); var to = (target.Mech.Center - me.Center); var flat = new Vector3(to.x, 0, to.z).normalized; var side = Vector3.Cross(Vector3.up, flat); if (Time.time > strafeAt) { strafeAt = Time.time + UnityEngine.Random.Range(1.2f, 2.4f); strafe = -strafe; }
                    bool clear = !Physics.Linecast(me.Center + Vector3.up * 0.7f, target.Mech.Center, Layers.WorldMask); if (go == Vector3.zero) { if (!clear || d > 48) go = path.Direction(me.transform.position, target.transform.position, out _); else go = side * strafe * 0.9f + flat * (d > 32 ? 0.5f : d < 13 ? -0.7f : 0); }
                    look = target.Mech.Broken(Zone.Legs) || target.Spec.Kind != "R21" && target.Spec.Kind != "Gun" ? target.Mech.Center : target.transform.position + Vector3.up * 1.2f; if (m.Weak(target) is Vector3 weak) look = weak; look += new Vector3(target.Mech.Velocity.x, 0, target.Mech.Velocity.z) * 0.03f;
                    float wob = (1 - skill) * 5f, wt = Time.time * 0.9f; look += Quaternion.LookRotation(look - cam.transform.position) * new Vector3(Mathf.PerlinNoise(wt, 1) - 0.5f, (Mathf.PerlinNoise(1, wt) - 0.5f) * 0.7f, 0) * (wob * d * 0.035f);
                    float off = Vector3.Angle(cam.transform.forward, look - cam.transform.position); onTarget = clear && off < (p.B1 ? Mathf.Max(2.2f, Mathf.Atan(1.1f / d) * Mathf.Rad2Deg) : 2.2f) ? onTarget + Time.deltaTime : 0; warned = p.LockWarning ? warned + Time.deltaTime : 0; s.Fire = onTarget > (1 - skill) * (p.B1 ? 0.25f : 0.6f) && me.Heat.CanFire && Time.frameCount % 3 == 0; if (Finisher.Target && !args.Contains("-gun")) { s.Saber = Time.frameCount % 4 == 0; s.Fire = false; } else s.Saber = !args.Contains("-gun") && clear && d < (p.Combo > 0 ? 11 : 7.5f) && p.SaberReady >= 1 && me.Heat.CanFire && Time.frameCount % 5 == 0; var ripe = args.Contains("-gun") ? null : foes.FirstOrDefault(e => Finisher.Allowed(e.Mech) && Finisher.Ripe(e.Mech) && Vector3.Distance(e.transform.position, me.transform.position) < 16); if (ripe && ripe == target && !hurt && d > 5) go = path.Direction(me.transform.position, ripe.transform.position, out _); /* 무릎 꿇은 적에게 다가가 처형한다 */ if (Time.time > rollAt) { var danger = foes.FirstOrDefault(e => e.Slashing && Vector3.Distance(e.transform.position, me.transform.position) < 13); if (danger) { dangerFor += Time.deltaTime; if (dangerFor > 0.42f + (1 - skill) * 0.3f) { s.Roll = true; rollAt = Time.time + 1.4f; dangerFor = 0; var off_ = me.transform.position - danger.transform.position; off_.y = 0; go = (Vector3.Cross(Vector3.up, off_.normalized) * strafe + off_.normalized * 0.4f).normalized; rollGo = go; } } else dangerFor = 0; } if (Time.time < gripUntil) s.Saber = false; /* 누르고 있는 동안은 다시 누르지 않는다 */ else if (s.Saber && p.Combo == 0 && Time.time > gripAt && d < 9) { gripAt = Time.time + 7; gripUntil = Time.time + 1.25f; } s.SaberHeld = Time.time < gripUntil; if (p.Heavies > heavies) { heavies = p.Heavies; Log($"모아 베기 {heavies}"); Shot("charge_cut"); } if (p.Turns > turns) { turns = p.Turns; Log($"돌아서며 베기 {turns}"); flyShot = Time.time + 0.26f; } s.Pod = clear && d < 70 && p.PodReady >= 1 && off < 5 && me.Heat.Ratio < 0.6f; if (s.Pod && podShots++ < 4) { Shot("pod_lock"); flyShot = Time.time + 0.22f; } s.Focus = AllyPilot.I && p.Control && cam.AimAt && AllyPilot.I.FocusReady >= 1;
                    s.Boost = go.sqrMagnitude > 0.1f && p.EN > 45 && Mathf.PerlinNoise(Time.time * 0.4f, 5) < 0.35f + skill * 0.4f; bool charge = clear && !hurt && d > 3 && d < 30 && p.EN > (chargeFrom < 0 ? 50 : 14) && !target.Mech.Stunned && !target.Own && Time.time > chargeAt && !target.Mech.Fixed; if (charge) { go = flat; s.Boost = true; if (chargeFrom < 0) chargeFrom = Time.time; else if (Time.time > chargeFrom + 2.5f) { chargeAt = Time.time + 5; chargeFrom = -1; } /* 닿지 못하면 그만둔다 */ } else { chargeFrom = -1; s.Aim = clear && d > 12 && off < 9 && !s.Boost; } if (warned > (1 - skill) * 2 && Time.time > dashAt) { s.Dash = true; dashAt = Time.time + 1.1f; } s.Vent = me.Heat.Ratio > 0.84f && !me.Heat.Venting && d > 11; s.Coolant = me.Heat.Overheated && p.CoolantReady >= 1;
                }
                else if (m.Stand is Vector3 stand)
                {
                    if (Arg("-stand") is string away) { var xz = away.Split(','); stand = new Vector3(float.Parse(xz[0]), 0, float.Parse(xz[1])); } // 다른 곳에 서 있으면 어떻게 되는지 본다
                    go = path.Direction(me.transform.position, stand, out var l3) * (l3 > 1.6f ? 1 : 0); s.Boost = go.sqrMagnitude > 0.1f && l3 > 14 && p.EN > 40;
                    if (m.Mark is Vector3 mark)
                    {
                        float d = Vector3.Distance(mark, me.transform.position), wt = Time.time * 0.9f; look = mark; look += Quaternion.LookRotation(look - cam.transform.position) * new Vector3(Mathf.PerlinNoise(wt, 1) - 0.5f, (Mathf.PerlinNoise(1, wt) - 0.5f) * 0.7f, 0) * ((1 - skill) * 5 * d * 0.012f); float off = Vector3.Angle(cam.transform.forward, look - cam.transform.position); onTarget = off < 1 ? onTarget + Time.deltaTime : 0;
                        if (Time.time > strafeAt) { strafeAt = Time.time + UnityEngine.Random.Range(1.2f, 2.4f); strafe = -strafe; } if (l3 < 7) go = Vector3.Cross(Vector3.up, new Vector3(mark.x - me.transform.position.x, 0, mark.z - me.transform.position.z).normalized) * strafe * 0.9f; s.Fire = onTarget > (1 - skill) * 0.9f && (p.B1 || me.Heat.CanFire && me.Heat.Ratio < 0.7f) && Time.frameCount % 3 == 0; s.Pod = onTarget > (1 - skill) * 0.9f && p.PodReady >= 1 && p.PodPart; if (s.Pod && !p.B1 && me.Heat.CanFire) Log($"바주카 겨눔 {p.PodPart.GetComponent<HitArea>().Zone} {Vector3.Distance(p.PodPoint, me.Center):0}m"); warned = p.LockWarning ? warned + Time.deltaTime : 0; if (warned > (1 - skill) * 2.5f && Time.time > dashAt) { s.Dash = true; dashAt = Time.time + 2.2f; }
                    }
                    else look = me.transform.position + new Vector3(m.StageName == "Last" ? 0.6f : 1, 0, m.StageName == "Last" ? 0.4f : 0) * 50 + Vector3.up * 3; if (!p.B1) s.Vent = me.Heat.Ratio > 0.65f && !me.Heat.Venting;
                }
                else { s.Vent = me.Heat.Ratio > 0.4f && !me.Heat.Venting; s.Boost = go.sqrMagnitude > 0.1f && p.EN > 40 && Vector3.Distance(me.transform.position, m.Errand ?? me.transform.position) > 12; }
                if (m.Cease) { s.Fire = s.Saber = s.Pod = s.Dash = s.Boost = false; go = Vector3.zero; } if (m.CanUse) s.Saber = true; if (go.sqrMagnitude > 0.1f && path.Stuck > 0.8f) { go = Quaternion.Euler(0, 75 * strafe, 0) * go; s.Jump = me.Grounded && Time.frameCount % 20 == 0; } // 끼면 옆으로 틀어 뛴다
                if (m.BotLook is Vector3 gaze) { look = gaze; bool at = Vector3.Angle(cam.transform.forward, look - cam.transform.position) < 1.6f; s.Fire = at && Time.frameCount % 3 == 0; } var x = m.Extra; s.Vent |= x.Vent; s.Jump |= x.Jump; s.Hover |= x.Hover; s.Saber |= x.Saber; s.Dash |= x.Dash; if (s.Roll) go = rollGo; if (x.Move != Vector2.zero) go = Quaternion.Euler(0, cam.Yaw, 0) * new Vector3(x.Move.x, 0, x.Move.y);
                var want = Quaternion.LookRotation(look - cam.transform.position).eulerAngles; float yaw = Mathf.DeltaAngle(cam.Yaw, want.y), pitch = -Mathf.DeltaAngle(0, want.x) - cam.Pitch; float max = 320 * Time.deltaTime; s.Look = new Vector2(Mathf.Clamp(yaw * 0.25f, -max, max), Mathf.Clamp(pitch * 0.25f, -max, max));
                if (idle) { s = default; go = Vector3.zero; if (args.Contains("-guard")) me.Heal(9999, 9999); } // -guard: 기체는 멀쩡한 채 지켜야 할 것만 부서지는 경우를 본다
                var local = Quaternion.Euler(0, -cam.Yaw, 0) * go; s.Move = Vector2.ClampMagnitude(new Vector2(local.x, local.z), 1); GameInput.BotState = s; if (Time.time > stats) { stats = Time.time + 10; Log($"  {Time.time - t0:0}초 위치 {me.transform.position:0} 열 {me.Heat.Percent} EN {p.EN:0} 내구 {me.HP:0} {Guard()} 사격 {landed}/{shot} 적 {string.Join(", ", foes.Select(f => $"{f.Spec.Id}:{f.Mech.HP:0}@{Vector3.Distance(f.transform.position, me.transform.position):0}m"))} {m.Note}"); }
                yield return null;
            }
            Finisher.Done -= ended; GameInput.BotState = default; foreach (var l in m.Radio.Log.Skip(logged)) Log("무전 " + l); logged = m.Radio.Log.Count; float took = Time.realtimeSinceStartup - real; Log($"전투 {Game.Mission} {(m.Won ? "Won" : "Lost")}: {Time.time - t0:0}초, 가장 낮은 내구 {minHP:0.00}, 받은 피해 {taken:0} ({string.Join(", ", hurtBy.Select(h => $"{h.Key} {h.Value:0}"))}), {Guard()} ({string.Join(", ", wardBy.Select(h => $"{h.Key} {h.Value:0}"))}), 멈춘 적 {kills}, 돌진 {p.Rams}(스턴 {p.Stuns}), 구르기 {p.Rolls}(완벽 {p.Evades}), 처형 {Finisher.Count}, 바주카 {direct}/{rockets}, 화면 {frames / took:0}fps, 가장 긴 프레임 {worst * 1000:0}ms"); times.Sort(); if (times.Count > 100) Log($"프레임: 가운데 {times[times.Count / 2] * 1000:0.0}ms, 가장 느린 1% 경계 {times[times.Count * 99 / 100] * 1000:0.0}ms, 40ms를 넘긴 때 {spikes}번"); Shot("end_" + (m.Won ? "Won" : "Lost"));
        }
        // 싸움이 없는 미션: 가야 할 곳으로 걷고, 손이 필요하면 미션이 알려 준 대로 움직인다
        IEnumerator Walk()
        {
            var m = Mission.I; var me = m.Kaya; var path = new PathFollower(); float t0 = Time.time, stats = 0, heldAt = Time.time; string stage = "", held = ""; nextShot = Time.time + 1;
            while (Mission.I == m && !m.Over)
            {
                if (m.Talking && DialogueView.Playing) { GameInput.BotState = default; yield return FieldTalk(m); heldAt = Time.time; /* 대화 시간은 멈춤으로 세지 않는다 */ continue; } if (Time.timeScale > 0.9f) Time.timeScale = speed;
                string spot = $"{m.StageName} {me.transform.position:0} {m.Note}"; if (spot != held) { held = spot; heldAt = Time.time; } else if (!idle && Time.time - heldAt > 60) { Log($"멈춤: 60초 동안 아무것도 바뀌지 않는다. {spot}"); Shot("stuck"); End(4); yield break; }
                if (m.StageName != stage) { stage = m.StageName; Log($"단계 {stage} · {Time.time - t0:0}초"); nextShot = Time.time + 1; } foreach (var l in m.Radio.Log.Skip(logged)) Log("무전 " + l); logged = m.Radio.Log.Count; if (Time.time > nextShot) { nextShot = Time.time + (stage == "Lit" || stage == "Dark" ? 0.7f : 6); Shot("walk_" + stage); }
                var s = new GameInput.State(); var cab = Cockpit.I; if (m.Hands is GameInput.State hands) s = hands; else if ((cab || CameraRig.I) && m.Errand is Vector3 to) { float yaw = cab ? cab.Yaw : CameraRig.I.Yaw; var go = path.Direction(me.transform.position, to, out float left) * (left > 1.5f ? 1 : 0); s.Saber = m.CanUse; if (go.sqrMagnitude > 0.1f) { if (path.Stuck > 0.8f) go = Quaternion.Euler(0, 75, 0) * go; float max = 200 * Time.deltaTime; s.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(yaw, Quaternion.LookRotation(go).eulerAngles.y) * 0.2f, -max, max), 0); var local = Quaternion.Euler(0, -yaw, 0) * go; s.Move = new Vector2(local.x, local.z); } }
                GameInput.BotState = idle ? default : s; if (Time.time > stats) { stats = Time.time + 10; Log($"  {Time.time - t0:0}초 위치 {me.transform.position:0} {m.Note}"); } yield return null;
            }
            GameInput.BotState = default; foreach (var l in m.Radio.Log.Skip(logged)) Log("무전 " + l); logged = m.Radio.Log.Count; Log($"걷기 {Game.Mission} {(m.Won ? "Won" : "Lost")}: {Time.time - t0:0}초");
        }
        // 싸움터 안의 대화와 기록 화면을 넘긴다
        IEnumerator FieldTalk(Mission m)
        {
            int seen = DialogueView.LinesShown, n = 0; float idle = 0; Time.timeScale = Mathf.Min(Time.timeScale, 1);
            while (m && Mission.I == m && m.Talking)
            {
                if (DialogueView.LinesShown != seen) { seen = DialogueView.LinesShown; idle = 0; yield return new WaitForSecondsRealtime(0.15f); GameInput.BotNext = true; yield return new WaitForSecondsRealtime(0.25f); if (n++ % 2 == 0) { Shot("field" + seen); yield return null; } GameInput.BotNext = true; }
                bool record = GameObject.Find("Record"); idle += Time.unscaledDeltaTime; if (idle > (record ? 3 : 1.5f)) { if (record) Shot("record"); GameInput.BotNext = true; idle = record ? 2.6f : 0.4f; } yield return null;
            }
        }
        int logged; float taken; bool mending; readonly Dictionary<string, float> hurtBy = new Dictionary<string, float>();
    }
}
