using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 좌석 아래 배선반에서 3번 배선을 다시 꽂는 장면. 모형은 모두 Tools/MapBuilder의 wiring.hpp가 만들고 여기에서는 움직이기만 한다.
    /// 카야의 버릇대로 두 번 확인해야 꽂을 수 있다.
    /// </summary>
    public sealed class WiringScene : MonoBehaviour
    {
        const float SocketY = 0.75f, FaceZ = 0.98f, CableLength = 6; // wiring.hpp와 같은 값(스터드)
        static readonly Color Off = new Color(0.10f, 0.035f, 0.02f), Red = new Color(1f, 0.16f, 0.07f), Green = new Color(0.23f, 0.84f, 0.48f);
        Transform bay, plug, tongs, jawA, jawB; Material lamp; Light glow; Mesh cable; Vector3[] rest, bent, normals; float open = 11; Color shade; float blinkAt;

        /// <summary>생성기 좌표(스터드)를 장면 좌표로</summary>
        Vector3 At(float x, float y, float z) => bay.position + Rbx.Point(x, y, z);
        static Transform Group(string name, params string[] keys)
        {
            Transform g = null; foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) foreach (var k in keys) if (r.name == k || r.name.StartsWith(k + "_")) { if (!g) { g = new GameObject(name).transform; g.position = r.transform.position; } r.transform.SetParent(g, true); }
            return g;
        }
        void Awake()
        {
            bay = new GameObject("Bay").transform; bay.position = GameObject.Find("WIR_Bay_Pal").transform.position; bay.SetParent(transform, true);
            plug = Group("Plug", "WIR_Plug"); jawA = Group("JawA", "WIR_Jaw"); jawB = Instantiate(jawA.gameObject).transform; jawB.name = "JawB"; tongs = Group("Tongs", "WIR_Pivot");
            foreach (var j in new[] { jawA, jawB }) { j.SetParent(tongs, false); j.localPosition = Vector3.zero; }
            var bulb = GameObject.Find("WIR_Lamp_Pal_Neon").GetComponent<MeshRenderer>(); lamp = bulb.material; glow = new GameObject("LampGlow").AddComponent<Light>(); glow.transform.SetParent(transform); glow.transform.position = bulb.transform.position + Vector3.back * 0.35f; glow.type = LightType.Point; glow.range = 2.2f; glow.intensity = 0;
            var f = GameObject.Find("WIR_Cable_Pal").GetComponent<MeshFilter>(); cable = f.mesh; cable.MarkDynamic(); rest = cable.vertices; bent = new Vector3[rest.Length]; normals = new Vector3[rest.Length]; f.transform.position = bay.position; f.GetComponent<MeshRenderer>().bounds.ToString();
            Pose(0, 0); Hold(0); Lamp(0);
        }

        // 플러그 자리: 0 늘어진 채, 1 소켓 앞에 맞춘 채, 2 다 꽂힌 채
        void Pose(float k, float sway)
        {
            Vector3 lying = At(1.05f, -1.95f, 2.75f), ready = At(0, SocketY, FaceZ + 1.25f), done = At(0, SocketY, FaceZ);
            var tilt = Quaternion.Euler(-24, 36, 22); float a = Mathf.SmoothStep(0, 1, Mathf.Clamp01(k)), b = Mathf.Clamp01(k - 1);
            var at = k <= 1 ? Vector3.Lerp(lying, ready, a) + (Vector3.back * 0.55f + Vector3.up * 0.15f) * Mathf.Sin(a * Mathf.PI) : Vector3.Lerp(ready, done, b * b);
            plug.SetPositionAndRotation(at + new Vector3(Mathf.Sin(Time.time * 1.7f), Mathf.Sin(Time.time * 2.3f), 0) * sway, Quaternion.Slerp(tilt, Quaternion.identity, a)); Bend();
        }
        // 집게는 플러그를 위아래로 문다. out은 물러난 거리(m)
        void Hold(float grip, float outward = 3.2f)
        {
            var dir = Rbx.Dir(0.62f, 0.2f, 0.72f).normalized; var turn = plug.rotation * Quaternion.LookRotation(-dir, Vector3.up); tongs.SetPositionAndRotation(plug.TransformPoint(Rbx.Point(0, 0, 0.3f)) + plug.rotation * dir * outward, turn);
            float a = open * (1 - grip); jawA.localRotation = Around(a); jawB.localRotation = Around(-a) * Quaternion.Euler(0, 0, 180); jawA.localPosition = Shift(a); jawB.localPosition = Shift(-a);
        }
        static readonly Vector3 Pivot = Rbx.Point(0, 0, 2.25f);
        static Quaternion Around(float a) => Quaternion.Euler(-a, 0, 0);
        static Vector3 Shift(float a) => Pivot - Around(a) * Pivot;

        // C++이 만든 곧은 줄을 바닥 구멍에서 플러그 꼬리까지 휘어 붙인다
        void Bend()
        {
            Vector3 a = At(0, -3.5f, 1.25f) - bay.position, d = plug.TransformPoint(Rbx.Point(0, 0, 1.24f)) - bay.position, back = plug.rotation * Vector3.back; float reach = Vector3.Distance(a, d);
            Vector3 b = a + Vector3.up * Mathf.Max(0.5f, reach * 0.55f) + Vector3.back * 0.12f, c = d + back * Mathf.Clamp(reach * 0.38f, 0.42f, 0.75f) + Vector3.down * 0.08f;
            Vector3 Point(float t) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
            const int n = 61; var mid = new Vector3[n]; var turn = new Quaternion[n]; for (int i = 0; i < n; i++) mid[i] = Point(i / (n - 1f)); var q = Quaternion.identity;
            for (int i = 0; i < n; i++) { var way = (mid[Mathf.Min(n - 1, i + 1)] - mid[Mathf.Max(0, i - 1)]).normalized; q = Quaternion.FromToRotation(q * Vector3.up, way) * q; turn[i] = q; }
            for (int i = 0; i < rest.Length; i++) { int k = Mathf.Clamp(Mathf.RoundToInt(rest[i].y / (CableLength * Rbx.Unit) * (n - 1)), 0, n - 1); var side = turn[k] * new Vector3(rest[i].x, 0, rest[i].z); bent[i] = mid[k] + side; normals[i] = side.normalized; }
            cable.vertices = bent; cable.normals = normals; cable.RecalculateBounds();
        }
        void Lamp(float green) { shade = green > 0 ? Green : Red; float blink = green > 0 ? 1 : Mathf.Repeat(Time.time - blinkAt, 0.9f) < 0.45f ? 1 : 0; var c = Color.Lerp(Off, shade * 1.0f, blink); lamp.color = c; lamp.SetColor("_BaseColor", c); lamp.SetColor("_EmissionColor", c * (blink > 0 ? 3.4f : 0.2f)); glow.color = shade; glow.intensity = blink * 1.6f; }

        // ---------------------------------------------------------------- 진행
        static HangarStage.Shot Shot(Vector3 from, Vector3 to, float fov, Vector3 drift) => new HangarStage.Shot(from, to, fov, drift);
        static HangarStage.Shot Mix(HangarStage.Shot a, HangarStage.Shot b, float k) => Shot(Vector3.Lerp(a.From, b.From, k), Vector3.Lerp(a.To, b.To, k), Mathf.Lerp(a.Fov, b.Fov, k), Vector3.Lerp(a.Drift, b.Drift, k));
        public static IEnumerator Run(HangarStage stage, DialogueView view)
        {
            yield return Game.Shade(1, 0.3f); var w = new GameObject("Wiring").AddComponent<WiringScene>();
            var wide = Shot(w.At(-5.6f, 3.4f, 18.5f), w.At(0.5f, -1.1f, 0.9f), 40, new Vector3(0.18f, 0.03f, 0.35f)); var near = Shot(w.At(-3.6f, 2.9f, 12.4f), w.At(0.4f, -0.55f, 1.1f), 38, new Vector3(0.1f, 0, 0.14f)); var tight = Shot(w.At(-3.0f, 2.7f, 9.4f), w.At(0.25f, 0.3f, 1.0f), 36, new Vector3(0.05f, 0, 0.1f));
            stage.Hold(wide, true); w.blinkAt = Time.time; Sound.Ui("cable", 0.5f); yield return new WaitForSecondsRealtime(0.15f); yield return Game.Shade(0, 0.35f);

            // 첫 번째 확인: 빠진 줄을 찾는다
            yield return w.Wait(view, "빠진 건 3번. 노란 줄.", "확인", () => { w.Pose(0, 0.006f); w.Hold(0, 3.2f); });
            Sound.Ui("ui_ok"); Sound.Ui("servo_loop", 0); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.75f) { float k = Mathf.SmoothStep(0, 1, t); w.Pose(0, 0.006f * (1 - k)); w.Hold(Mathf.Clamp01(t * 4 - 3), 3.2f * (1 - k)); w.Lamp(0); stage.Hold(Mix(wide, near, k)); yield return null; }
            Sound.Ui("vent_close", 0.3f); w.Hold(1, 0);
            // 두 번째 확인: 자리에 맞춰 대 본다
            Sound.Ui("cable", 0.8f); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 1.1f) { float k = Mathf.SmoothStep(0, 1, t); w.Pose(t, 0); w.Hold(1, 0); w.Lamp(0); stage.Hold(Mix(near, tight, k)); yield return null; }
            yield return w.Wait(view, "다시. 3번, 노란 줄, 3번 자리.", "한 번 더 확인", () => { w.Pose(1, 0.009f); w.Hold(1, 0); });
            Sound.Ui("ui_ok"); yield return w.Wait(view, "맞아. 이제 민다.", "꽂기", () => { w.Pose(1, 0.005f); w.Hold(1, 0); });
            Sound.Ui("plug", 1); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.2f) { w.Pose(1 + t, 0); w.Hold(1, 0); yield return null; }
            w.Pose(2, 0); w.Lamp(1); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.28f) { stage.Nudge(Mathf.Sin(t * Mathf.PI * 3) * (1 - t) * 0.022f); yield return null; } stage.Nudge(0); Sound.Ui("ready");
            view.Prompt("kaya", "들어갔다.", ""); for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.7f) { w.Hold(1 - Mathf.Clamp01(t * 3), 3.2f * Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.3f - 0.3f))); yield return null; }
            yield return new WaitForSecondsRealtime(0.7f); view.Prompt(null, "", ""); yield return Game.Shade(1, 0.3f); stage.Look("cockpit"); Destroy(w.gameObject); yield return Game.Shade(0, 0.35f);
        }
        IEnumerator Wait(DialogueView view, string text, string act, System.Action step)
        {
            view.Prompt("kaya", text, $"{GameInput.Key("next")} {act}"); yield return null; while (!GameInput.Next) { step(); Lamp(0); yield return null; }
        }
    }
}
