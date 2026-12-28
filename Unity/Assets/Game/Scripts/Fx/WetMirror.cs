using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ceasefire
{
    /// <summary>
    /// 젖은 바닥의 평면 반사. 카메라를 바닥 아래로 뒤집어 절반 크기로 한 번 더 그리고, 표면 셰이더가 거칠기만큼 흐린 단계를 골라 쓴다.
    /// 발밑의 바닥 높이를 따라가고, 높이가 바뀔 때는 잠깐 옅어졌다가 새 높이에서 다시 진해진다. 그 높이가 아닌 바닥은 미리 구운 반사를 쓴다
    /// </summary>
    public sealed class WetMirror : MonoBehaviour
    {
        static readonly int picture = Shader.PropertyToID("_WetMirror"), at = Shader.PropertyToID("_WetMirrorAt"); const int Steps = 7;
        static WetMirror it; Camera main, back; RenderTexture rt; float level, shown; bool found;

        public static void Give(Camera to)
        {
            if (it) return; var go = new GameObject("WetMirror"); it = go.AddComponent<WetMirror>(); it.main = to; it.back = go.AddComponent<Camera>(); it.back.enabled = Application.isPlaying; it.back.depth = to.depth - 10;
            var d = it.back.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; d.SetRenderer(1); // 1번은 그늘과 안개 단계가 없는 가벼운 그리기다
            RenderPipelineManager.beginCameraRendering += it.Begin; RenderPipelineManager.endCameraRendering += it.End;
        }
        /// <summary>편집기 사진을 찍기 전에 한 번 그린다. 반사가 없는 장면이면 아무 일도 없다</summary>
        public static void Draw(Camera to) { if (Air.Mirror <= 0) { Drop(); return; } Give(to); it.main = to; Physics.SyncTransforms(); it.found = false; it.Follow(1); it.back.targetTexture = it.Fit(); it.back.Render(); }
        public static void Drop() { if (it) { if (Application.isPlaying) Destroy(it.gameObject); else DestroyImmediate(it.gameObject); } it = null; Shader.SetGlobalVector(at, Vector4.zero); }
        void OnDestroy() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; if (back) back.targetTexture = null; if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); } Shader.SetGlobalVector(at, Vector4.zero); if (it == this) it = null; }

        RenderTexture Fit()
        {
            int w = Mathf.Max(64, main.pixelWidth / 2), h = Mathf.Max(64, main.pixelHeight / 2); if (rt && rt.width == w && rt.height == h) return rt; if (rt) { back.targetTexture = null; rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); }
            rt = new RenderTexture(new RenderTextureDescriptor(w, h, RenderTextureFormat.RGB111110Float, 24) { useMipMap = true, autoGenerateMips = false, mipCount = Steps }) { name = "WetMirror", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; rt.Create(); return rt;
        }
        void LateUpdate() { if (!Application.isPlaying) return; if (!main) { back.enabled = false; Shader.SetGlobalVector(at, Vector4.zero); return; } Follow(Time.unscaledDeltaTime * 4); back.enabled = shown > 0 && Air.Mirror > 0 && main.isActiveAndEnabled; if (back.enabled) back.targetTexture = Fit(); }
        void Follow(float step)
        {
            var p = main.transform.position; float now = level; bool hit = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 60, Layers.WorldMask); if (hit && h.normal.y > 0.99f) now = h.point.y; if (!found) { level = now; found = true; }
            bool same = Mathf.Abs(now - level) < 0.12f; if (!same && shown <= 0) { level = now; same = true; } shown = step >= 1 ? 1 : Mathf.MoveTowards(shown, same ? 1 : 0, step); Shader.SetGlobalVector(at, new Vector4(level, shown * Air.Mirror, Steps - 1, 0));
        }
        void Begin(ScriptableRenderContext context, Camera c)
        {
            if (c != back || !main) return; back.cullingMask = main.cullingMask; back.fieldOfView = main.fieldOfView; back.aspect = main.aspect; back.nearClipPlane = main.nearClipPlane; back.farClipPlane = Mathf.Min(main.farClipPlane, 420); back.clearFlags = main.clearFlags; back.backgroundColor = main.backgroundColor; back.allowHDR = true;
            var flip = Matrix4x4.identity; flip.m11 = -1; flip.m13 = 2 * level; var eye = main.transform.position; eye.y = 2 * level - eye.y; var f = main.transform.forward; f.y = -f.y; back.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(f));
            back.worldToCameraMatrix = main.worldToCameraMatrix * flip; back.ResetProjectionMatrix(); var m = back.worldToCameraMatrix; var n = m.MultiplyVector(Vector3.up).normalized; var o = m.MultiplyPoint(new Vector3(0, level + 0.01f, 0)); // 바닥 아래는 그리지 않는다
            if (main.transform.position.y - level > 0.12f) /* 화면이 바닥 높이까지 내려오거나, 높은 바닥에서 내려와 아직 옛 높이 밑에 있으면 자르는 면이 눈을 지나 투영이 깨진다. 그때는 자르지 않는다 */ back.projectionMatrix = back.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n))); GL.invertCulling = true;
        }
        void End(ScriptableRenderContext context, Camera c) { if (c != back) return; GL.invertCulling = false; rt.GenerateMips(); Shader.SetGlobalTexture(picture, rt); }
    }
}
