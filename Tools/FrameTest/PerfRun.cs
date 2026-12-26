using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ceasefire
{
    /// <summary>
    /// 프레임을 재는 시험. Ceasefire.exe -perf 폴더. 쓰는 법은 Tools/FrameTest/run.sh에 있다.
    /// 정비고와 CAMP 07의 시점들, 화질 항목을 하나씩 바꾼 비교, 실제 전투를 차례로 재고 스스로 꺼진다. 결과는 폴더의 perf.csv와 battle.csv에 남는다.
    /// -what fields,camp처럼 주면 그것만 잰다. fields는 전장 맵 13개다(PerfFields.cs).
    /// GPU 시간이 나오려면 Editor/PerfBuild.cs로 만든 실행 파일이어야 한다.
    /// </summary>
    public sealed partial class PerfRun : MonoBehaviour
    {
        const float Full = 2560f, Hd = 1920f; static string dir; readonly StringBuilder rows = new StringBuilder("scene,view,variant,frames,ms,ms95,ms99,gpu,gpu95,cpuMain,cpuRender\n");
        readonly FrameTiming[] one = new FrameTiming[1]; UniversalRenderPipelineAsset urp; ScreenSpaceAmbientOcclusion ao; bool failed;
        struct Sample { public float Ms, Gpu, Main, Render; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Early()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-perf"); if (i < 0 || i + 1 >= a.Length) return; dir = a[i + 1]; Directory.CreateDirectory(dir); Settings.Volatile = true; GameInput.Bot = true; AudioListener.volume = 0;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (dir != null) DontDestroyOnLoad(new GameObject("PerfRun").AddComponent<PerfRun>().gameObject); }

        void Start()
        {
            urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; foreach (var d in urp.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion s) ao = s;
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { failed = true; File.AppendAllText(Path.Combine(dir, "errors.txt"), m + "\n" + s + "\n"); } }; StartCoroutine(Watchdog()); StartCoroutine(Run());
        }
        IEnumerator Watchdog() { yield return new WaitForSecondsRealtime(1080); Done("시간 초과", 3); }
        void Done(string how, int code) { AudioListener.volume = 0; File.WriteAllText(Path.Combine(dir, "perf.csv"), rows.ToString()); Debug.Log($"[CF] 프레임 시험 끝: {how}"); File.WriteAllText(Path.Combine(dir, "done.txt"), how); Application.Quit(failed && code == 0 ? 5 : code); }
        bool resting; void Update() { FrameTimingManager.CaptureFrameTimings(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = resting ? 15 : -1; AudioListener.volume = 0; if (Time.frameCount % 30 == 0 && Others) disturbed = true; }
        /// <summary>도중에 오류가 나도 그 덩어리만 멈추고 다음으로 넘어간다</summary>
        static IEnumerator Safe(string what, IEnumerator run)
        {
            var deep = new Stack<IEnumerator>(); deep.Push(run);
            while (deep.Count > 0)
            {
                object now; try { if (!deep.Peek().MoveNext()) { deep.Pop(); continue; } now = deep.Peek().Current; } catch (Exception e) { Debug.LogError($"[CF] {what}: {e}"); yield break; }
                if (now is IEnumerator inner) deep.Push(inner); else yield return now;
            }
        }
        // run.sh가 다른 Unity나 게임을 보면 busy 파일을 둔다
        static bool Others => File.Exists(Path.Combine(dir, "busy")); bool disturbed;
        /// <summary>한 덩어리를 잰다. 도중에 다른 게임이 끼어들었으면 그 값을 버리고, 조용해진 뒤 다시 잰다(두 번까지)</summary>
        IEnumerator Quietly(string what, Func<IEnumerator> part)
        {
            for (int go = 0; go < 3; go++)
            {
                resting = true; while (Others) yield return new WaitForSecondsRealtime(1); resting = false; disturbed = false; int keep = rows.Length; yield return Safe(what, part()); yield return new WaitForSecondsRealtime(2.2f); if (Others) disturbed = true; if (!disturbed) yield break;
                Debug.Log($"[CF] {what}: 다른 프로그램이 끼어들어 {(go < 2 ? "다시 잰다" : "값을 표시만 해 둔다")}"); if (go < 2) rows.Length = keep; else rows.AppendLine($"{what},disturbed,note,0,0,0,0,0,0,0,0");
            }
        }
        void Width(float w) => urp.renderScale = w / Screen.width;
        static T Get<T>(object o, string f) => (T)o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
        static void Set(object o, string f, object v) => o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);

        Sample Now() { FrameTimingManager.GetLatestTimings(1, one); var t = one[0]; return new Sample { Ms = Time.unscaledDeltaTime * 1000, Gpu = (float)t.gpuFrameTime, Main = (float)t.cpuMainThreadFrameTime, Render = (float)t.cpuRenderThreadFrameTime }; }
        static float Part(List<float> l, float q) { l.Sort(); return l.Count == 0 ? 0 : l[Mathf.Min(l.Count - 1, (int)(l.Count * q))]; }
        float last;
        IEnumerator Measure(string scene, string view, string variant, float settle, float time)
        {
            if (Application.isEditor) { settle *= 0.2f; time *= 0.2f; } yield return new WaitForSecondsRealtime(settle); var l = new List<Sample>(); float end = Time.realtimeSinceStartup + time; while (Time.realtimeSinceStartup < end) { yield return null; l.Add(Now()); } Row(scene, view, variant, l);
        }
        void Row(string scene, string view, string variant, List<Sample> l)
        {
            if (l.Count == 0) return; var ms = l.Select(s => s.Ms).ToList(); var gpu = l.Select(s => s.Gpu).Where(g => g > 0).ToList(); last = gpu.Count > 0 ? Part(gpu, 0.5f) : Part(ms, 0.5f);
            rows.AppendLine(FormattableString.Invariant($"{scene},{view},{variant},{l.Count},{ms.Average():0.00},{Part(ms, 0.95f):0.00},{Part(ms, 0.99f):0.00},{last:0.00},{Part(gpu, 0.95f):0.00},{Part(l.Select(s => s.Main).ToList(), 0.5f):0.00},{Part(l.Select(s => s.Render).ToList(), 0.5f):0.00}")); File.WriteAllText(Path.Combine(dir, "perf.csv"), rows.ToString());
        }
        IEnumerator Shot(string name) { yield return null; ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return null; yield return null; }

        // 화질 항목을 하나씩 바꾸고, 재고, 되돌린다
        IEnumerable<(string name, Action on, Action off, bool shot)> Variants()
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToList(); var sun = lights.Where(l => l.type == LightType.Directional).ToList(); var lamps = lights.Where(l => l.type != LightType.Directional).ToList(); var casts = lamps.Where(l => l.shadows != LightShadows.None).ToList(); var sunCasts = sun.Where(l => l.shadows != LightShadows.None).ToList();
            var all = FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled).ToList(); var mechs = all.Where(r => r.GetComponentInParent<MechRig>()).ToList(); var rain = all.Where(r => r is ParticleSystemRenderer).ToList(); var map = all.Except(mechs).Except(rain).ToList(); var mapCasts = map.Where(r => r.shadowCastingMode != ShadowCastingMode.Off).ToDictionary(r => r, r => r.shadowCastingMode);
            var cuts = map.Where(r => r.sharedMaterials.Any(m => m && m.IsKeywordEnabled("_CUT"))).ToList(); var cutCasts = cuts.Where(mapCasts.ContainsKey).ToList(); var eye = Camera.main.transform.position; float Size(Renderer r) => r.bounds.extents.magnitude; float Far(Renderer r) => Vector3.Distance(r.bounds.center, eye); var tiny = map.Where(r => Size(r) / Mathf.Max(1, Far(r)) < 0.012f).ToList(); var tinyCasts = mapCasts.Keys.Where(r => Size(r) < 2f).ToList(); void Shade(IEnumerable<Renderer> l, bool v) { foreach (var r in l) if (r) r.shadowCastingMode = v ? mapCasts[r] : ShadowCastingMode.Off; }
            Debug.Log($"[CF] 그리는 물건 {all.Count}, 배경 {map.Count}, 그림자 내는 배경 {mapCasts.Count}, 뚫린 면과 나무 {cuts.Count}, 멀고 작은 것 {tiny.Count}, 작은 그림자 {tinyCasts.Count}, 켜진 등 {lamps.Count}(그림자 {casts.Count})");
            var cam = Camera.main.GetUniversalAdditionalCameraData(); object s = Get<object>(ao, "m_Settings"); var soft = Get<SoftShadowQuality>(urp, "m_SoftShadowQuality"); int main = urp.mainLightShadowmapResolution, extra = urp.additionalLightsShadowmapResolution, cas = urp.shadowCascadeCount; float reach = urp.shadowDistance; var split = urp.cascade4Split; bool opaque = urp.supportsCameraOpaqueTexture; var aa = cam.antialiasing; var aq = cam.antialiasingQuality; var an = QualitySettings.anisotropicFiltering; bool half = Get<bool>(s, "Downsample");
            void Soft(SoftShadowQuality q) => Set(urp, "m_SoftShadowQuality", q); void On(IEnumerable<Renderer> l, bool v) { foreach (var r in l) if (r) r.enabled = v; } void Casts(IEnumerable<Light> l, bool v) { foreach (var x in l) if (x) x.shadows = v ? LightShadows.Soft : LightShadows.None; }
            yield return ("base", () => { }, () => { }, true);
            yield return ("1080p", () => Width(Hd), () => Width(Full), false);
            yield return ("soft medium", () => Soft(SoftShadowQuality.Medium), () => Soft(soft), true);
            yield return ("soft low", () => Soft(SoftShadowQuality.Low), () => Soft(soft), true);
            yield return ("sun map 2048", () => urp.mainLightShadowmapResolution = 2048, () => urp.mainLightShadowmapResolution = main, true);
            yield return ("lamp map 2048", () => urp.additionalLightsShadowmapResolution = 2048, () => urp.additionalLightsShadowmapResolution = extra, true);
            yield return ("cascades 3", () => { urp.shadowCascadeCount = 3; urp.cascade3Split = new Vector2(0.12f, 0.36f); }, () => { urp.shadowCascadeCount = cas; }, true);
            yield return ("cascades 2", () => { urp.shadowCascadeCount = 2; urp.cascade2Split = 0.25f; }, () => { urp.shadowCascadeCount = cas; }, false);
            yield return ("shadow 60m", () => urp.shadowDistance = 60, () => urp.shadowDistance = reach, true);
            yield return ("no sun shadow", () => Casts(sunCasts, false), () => Casts(sunCasts, true), false);
            yield return ("no lamp shadow", () => Casts(casts, false), () => Casts(casts, true), false);
            yield return ("no lamps", () => { foreach (var l in lamps) l.enabled = false; }, () => { foreach (var l in lamps) l.enabled = true; }, false);
            yield return ("map casts nothing", () => { foreach (var r in mapCasts.Keys) r.shadowCastingMode = ShadowCastingMode.Off; }, () => { foreach (var r in mapCasts) r.Key.shadowCastingMode = r.Value; }, false);
            yield return ("ao half", () => Set(s, "Downsample", true), () => Set(s, "Downsample", half), true);
            yield return ("ao off", () => ao.SetActive(false), () => ao.SetActive(true), false);
            yield return ("no cut", () => On(cuts, false), () => On(cuts, true), true);
            yield return ("cut casts nothing", () => Shade(cutCasts, false), () => Shade(cutCasts, true), true);
            yield return ("tiny off", () => On(tiny, false), () => On(tiny, true), true);
            yield return ("tiny casts nothing", () => Shade(tinyCasts, false), () => Shade(tinyCasts, true), true);
            yield return ("base again", () => { }, () => { }, false);
            yield return ("fxaa", () => cam.antialiasing = AntialiasingMode.FastApproximateAntialiasing, () => cam.antialiasing = aa, false);
            yield return ("smaa medium", () => cam.antialiasingQuality = AntialiasingQuality.Medium, () => cam.antialiasingQuality = aq, false);
            yield return ("no post", () => cam.renderPostProcessing = false, () => cam.renderPostProcessing = true, false);
            yield return ("no opaque copy", () => urp.supportsCameraOpaqueTexture = false, () => urp.supportsCameraOpaqueTexture = opaque, false);
            yield return ("no aniso", () => QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable, () => QualitySettings.anisotropicFiltering = an, false);
            yield return ("no rain", () => On(rain, false), () => On(rain, true), false);
            yield return ("no mechs", () => On(mechs, false), () => On(mechs, true), false);
            yield return ("no map", () => On(map, false), () => On(map, true), false);
            yield return ("flat surface", () => Shader.SetGlobalFloat("_SurfDebug", -1), () => Shader.SetGlobalFloat("_SurfDebug", 0), false);
            yield return ("surface unlit", () => Shader.SetGlobalFloat("_SurfDebug", 1), () => Shader.SetGlobalFloat("_SurfDebug", 0), false);
            yield return ("set A", () => { Soft(SoftShadowQuality.Medium); Set(s, "Downsample", true); urp.supportsCameraOpaqueTexture = false; }, () => { Soft(soft); Set(s, "Downsample", half); urp.supportsCameraOpaqueTexture = opaque; }, true);
            yield return ("set B", () => { Soft(SoftShadowQuality.Medium); Set(s, "Downsample", true); urp.supportsCameraOpaqueTexture = false; urp.shadowCascadeCount = 3; urp.cascade3Split = new Vector2(0.12f, 0.36f); urp.shadowDistance = 75; urp.additionalLightsShadowmapResolution = 2048; }, () => { Soft(soft); Set(s, "Downsample", half); urp.supportsCameraOpaqueTexture = opaque; urp.shadowCascadeCount = cas; urp.shadowDistance = reach; urp.additionalLightsShadowmapResolution = extra; }, true);
            yield return ("set C", () => { On(tiny, false); Shade(tinyCasts, false); Shade(cutCasts, false); }, () => { On(tiny, true); Shade(tinyCasts, true); Shade(cutCasts, true); }, true);
            yield return ("base end", () => { }, () => { }, false);
        }
        static bool Try(string name, Action a) { try { a(); return true; } catch (Exception e) { Debug.LogError($"[CF] {name}: {e}"); return false; } } // 한 항목이 안 되어도 나머지는 잰다
        IEnumerator Compare(string scene, string view, string[] only = null)
        {
            foreach (var (name, on, off, shot) in Variants().Where(v => only == null || only.Contains(v.name)).ToList()) { if (!Try(name, on)) { Try(name, off); continue; } yield return Measure(scene, view, name, 0.35f, 0.9f); if (shot) yield return Shot($"{scene}_{view}_{name.Replace(' ', '-')}"); Try(name, off); }
        }
        /// <summary>실제로 줄일 수 있는 항목만 고른 비교</summary>
        static readonly string[] Main = { "base", "1080p", "soft medium", "cascades 3", "shadow 60m", "no sun shadow", "no lamp shadow", "no lamps", "map casts nothing", "ao half", "no cut", "cut casts nothing", "tiny off", "tiny casts nothing", "base again", "no mechs", "no map", "flat surface", "set A", "set B", "set C", "base end" };
        static readonly (string name, Vector3 from, Vector3 to)[] Views = {
            ("player", new Vector3(2.35f, 4.4f, 30.5f), new Vector3(2, 3.4f, 60)), ("gate", new Vector3(3, 4.5f, 72), new Vector3(0, 5, 130)), ("repair", new Vector3(-14, 5, 44), new Vector3(-34, 2, 55)),
            ("ally", new Vector3(10, 4, 48), new Vector3(28, 9, 66)), ("north", new Vector3(0, 4, 118), new Vector3(0, 5, 180)), ("south", new Vector3(4, 5, 88), new Vector3(0, 5, 0)) };

        IEnumerator Run()
        {
            AudioListener.volume = 0; Application.runInBackground = true; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-what"); var what = (i >= 0 ? a[i + 1] : "hangar,camp").Split(','); yield return new WaitForSecondsRealtime(4); while (!HangarStage.I || Game.Busy) yield return null; Width(Full);
            Debug.Log($"[CF] 창 {Screen.width}x{Screen.height}, 안쪽 {Screen.width * urp.renderScale:0}x{Screen.height * urp.renderScale:0}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}, GPU 시간 {FrameTimingManager.IsFeatureEnabled()}");
            if (what.Contains("hangar")) yield return Quietly("hangar", Hangar); if (what.Contains("fields")) { Menus.Close(); yield return Fields(); } if (what.Contains("camp")) yield return Quietly("camp", Camp); /* 전투가 끝나면 게임이 장면을 넘기므로 맨 뒤에 잰다 */ Done("정상", 0);
        }
        IEnumerator Hangar()
        {
            foreach (var v in new[] { "title", "wide", "b1", "chest", "back", "terminal" }) { HangarStage.I.Look(v); yield return Measure("hangar", v, "base", 0.5f, 1.2f); yield return Shot("hangar_" + v); }
            HangarStage.I.Look("wide"); yield return Compare("hangar", "wide");
        }
        IEnumerator Camp()
        {
            Time.timeScale = 1; while (Game.Busy) yield return null; Game.Battle("wave2"); yield return null; while (Game.Busy || !Mission05.I || !Mission05.I.Player) yield return null; yield return new WaitForSecondsRealtime(6);
            Time.timeScale = 0; CameraRig.I.enabled = false; var cam = Camera.main.transform; string worst = "player"; float most = 0; void Go(string n) { var v = Views.First(x => x.name == n); cam.SetPositionAndRotation(v.from, Quaternion.LookRotation(v.to - v.from)); }
            foreach (var v in Views) { Go(v.name); yield return Measure("camp", v.name, "base", 0.5f, 1.2f); yield return Shot("camp_" + v.name); if (last > most) { most = last; worst = v.name; } }
            Go(worst); yield return Compare("camp", worst, Main); Time.timeScale = 1; CameraRig.I.enabled = true; yield return Battle();
        }
        /// <summary>실제 전투 40초. 가까운 적을 보며 움직이고 쏜다. 기체는 계속 고쳐서 도중에 끝나지 않게 한다</summary>
        IEnumerator Battle()
        {
            var m = Mission05.I; var me = m.Player.Mech; var cam = CameraRig.I; var l = new List<Sample>(); var csv = new StringBuilder("time,ms,gpu,cpuMain,cpuRender,x,z,gc\n"); float t0 = Time.realtimeSinceStartup, heal = 0, shot = 5, skip = 0; int gc = GC.CollectionCount(0);
            while (Mission05.I == m && !m.Over && Time.realtimeSinceStartup - t0 < (Application.isEditor ? 8 : 40))
            {
                float t = Time.realtimeSinceStartup - t0; var foe = EnemyPilot.All.Where(e => !e.Mech.Stopped).OrderBy(e => Vector3.Distance(e.transform.position, me.transform.position)).FirstOrDefault(); if (t > heal) { heal = t + 1; me.Heal(9999, 9999); }
                var s = new GameInput.State { Move = new Vector2(Mathf.Sin(t * 0.9f), 0.35f + 0.6f * Mathf.Sin(t * 0.37f)), Boost = Mathf.Sin(t * 0.5f) > 0.2f, Fire = Time.frameCount % 3 == 0 && me.Heat.CanFire, Vent = me.Heat.Ratio > 0.84f, Dash = Mathf.Repeat(t, 5) < 0.02f, Pod = Mathf.Repeat(t, 9) < 0.02f };
                if (foe) { var want = Quaternion.LookRotation(foe.Mech.Center - cam.transform.position).eulerAngles; float max = 320 * Time.deltaTime; s.Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(cam.Yaw, want.y) * 0.25f, -max, max), Mathf.Clamp((-Mathf.DeltaAngle(0, want.x) - cam.Pitch) * 0.25f, -max, max)); } GameInput.BotState = s;
                yield return null; var x = Now(); if (t > skip) l.Add(x); /* 화면을 저장한 순간은 빼고 센다 */ int g = GC.CollectionCount(0); csv.AppendLine(FormattableString.Invariant($"{t:0.000},{x.Ms:0.00},{x.Gpu:0.00},{x.Main:0.00},{x.Render:0.00},{me.transform.position.x:0.0},{me.transform.position.z:0.0},{g - gc}")); gc = g; if (t > shot) { shot += 10; skip = t + 0.15f; ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"battle_{t:00}.png")); }
            }
            GameInput.BotState = default; Row("camp", "battle", "base", l); File.WriteAllText(Path.Combine(dir, "battle.csv"), csv.ToString());
        }
    }
}
