using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ceasefire
{
    /// <summary>
    /// 화면 밝기. 어두운 전장은 밤 느낌을 두고 그림자만 들어 올린다(weight.json의 Night). 설정의 밝기도 여기서 더한다.
    /// 장면을 다시 만들지 않고 불러올 때마다 덧씌운다.
    /// </summary>
    public sealed class Bright : MonoBehaviour
    {
        static Bright it; ColorAdjustments tone; LiftGammaGain curve; MotionBlur blur; float exposure, lift; /// <summary>기체 가장자리를 밝히는 정도. 0이면 밝히지 않는다</summary>
        public static float Rim { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return; float look = 0; foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.isGlobal && v.sharedProfile && v.sharedProfile.TryGet<ColorAdjustments>(out var c)) look = c.postExposure.value;
            float N(string key) => Balance.Night(scene.name, key); it = new GameObject("Bright").AddComponent<Bright>(); it.exposure = look + N("Exposure"); it.lift = N("Lift"); Rim = N("Rim"); float around = 1 + N("Ambient");
            RenderSettings.ambientSkyColor *= around; RenderSettings.ambientEquatorColor *= around; RenderSettings.ambientGroundColor *= around; RenderSettings.fogDensity *= 1 - N("Fog"); it.Make(); Apply();
        }
        void Make()
        {
            var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20; v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); tone = v.sharedProfile.Add<ColorAdjustments>(); curve = v.sharedProfile.Add<LiftGammaGain>(); blur = v.sharedProfile.Add<MotionBlur>(); blur.mode.Override(MotionBlurMode.CameraAndObjects); blur.quality.Override(MotionBlurQuality.Medium); blur.clamp.Override(0.035f);
        }
        /// <summary>번지는 길이를 프레임이 아니라 시간(1/180초)에 맞춘다. 프레임이 느려도 화면이 뭉개지지 않는다</summary>
        public static void Cut() { if (it) it.still = 2; } int still; // 카메라가 다른 자리로 바로 바뀌면 그 프레임은 번지지 않게 한다
        void LateUpdate() { float frame = Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime); still--; blur.intensity.Override(Settings.Blur && still < 0 && frame > 0 ? Mathf.Min(0.6f, 1 / 180f / frame) : 0); var me = PlayerPilot.I ? PlayerPilot.I.Mech : null; if (me == sharp) return; sharp = me; if (me) foreach (var r in me.GetComponentsInChildren<Renderer>(true)) r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; } // 내 기체는 또렷하게 두고 둘레만 번진다
        Mech sharp;
        /// <summary>설정에서 밝기를 바꾸면 바로 보인다</summary>
        public static void Apply()
        {
            if (!it) return; float mine = Settings.Bright - 1; it.tone.postExposure.Override(it.exposure + mine * 1.1f); it.curve.gamma.Override(new Vector4(1, 1, 1, Mathf.Clamp(it.lift + mine * 0.3f, -0.8f, 0.8f)));
        }
    }

    /// <summary>
    /// 어두운 전장에서 기체를 배경과 떼어 놓는다. 편을 색으로 칠하지 않는다. 모두 같은 달빛을 어깨와 등에 받고, 켜져 있는 머리 등만 어둠 속에서 번져 보인다.
    /// 등은 기체마다 원래 달린 색이다. 머리가 부서지거나 기체가 멈추면 꺼진다
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class RimLight : MonoBehaviour
    {
        static Material moon, edge; Mech mech; readonly List<(MeshRenderer r, Mesh mesh)> steel = new List<(MeshRenderer, Mesh)>(); readonly List<(MeshRenderer r, Mesh mesh)> all = new List<(MeshRenderer, Mesh)>(); readonly List<(Transform on, Vector3 at, Color color)> lamps = new List<(Transform, Vector3, Color)>();
        public static void Give(Mech m) { if (Application.isPlaying && Bright.Rim > 0 && !m.Fixed && !m.GetComponent<RimLight>()) m.gameObject.AddComponent<RimLight>().mech = m; }
        /// <summary>장면의 달빛이나 하늘빛에서 색과 방향을 가져온다</summary>
        static Material Moon()
        {
            if (!moon) moon = new Material(Resources.Load<Shader>("Fx/Rim")) { name = "Rim" }; var sun = RenderSettings.sun; var c = sun ? sun.color : RenderSettings.ambientSkyColor; c /= Mathf.Max(0.01f, c.maxColorComponent);
            moon.SetColor("_BaseColor", Color.Lerp(c, new Color(0.8f, 0.84f, 0.88f), 0.6f) * (Bright.Rim * Balance.Of("Lamp.Moon"))); moon.SetVector("_From", ((sun ? -sun.transform.forward : Vector3.up) + Vector3.up * 0.8f).normalized); if (!edge) edge = new Material(moon) { name = "RimBlade" }; edge.CopyPropertiesFromMaterial(moon); edge.SetColor("_BaseColor", moon.GetColor("_BaseColor") * 0.45f); return moon; // 쇠 칼의 등에는 절반쯤만 얹는다
        }
        static Color Tint(string n) => n.Contains("Cyan") ? new Color(0.5f, 0.9f, 1) : n.Contains("Red") ? new Color(1, 0.3f, 0.2f) : n.Contains("Yellow") ? new Color(1, 0.8f, 0.42f) : new Color(1, 0.58f, 0.24f);
        void Start()
        {
            Moon(); foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) { var f = r.GetComponent<MeshFilter>(); bool skip = !f || !f.sharedMesh, sword = false; for (var t = r.transform; t && t != transform && !skip; t = t.parent) { skip = t.name.StartsWith("Saber"); sword |= t.name == "Blade"; } if (!skip) (sword ? steel : all).Add((r, f.sharedMesh)); }
            var head = mech.Rig["Head"]; if (!head) return; foreach (var r in head.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || r.name.Contains("LOD") && !r.name.Contains("LOD0")) continue; var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length && i < f.sharedMesh.subMeshCount; i++) if (mats[i] && mats[i].name.Contains("Glow")) lamps.Add((r.transform, f.sharedMesh.GetSubMesh(i).bounds.center, Tint(mats[i].name)));
            }
        }
        // 자세가 다 정해진 뒤에, 지금 보이는 조각(LOD) 위에만 겹쳐 그린다
        void LateUpdate()
        {
            if (mech.Stopped) { enabled = false; return; } var p = new RenderParams(moon) { layer = gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            foreach (var (r, mesh) in all) { if (!r || !r.isVisible || !r.enabled || r.forceRenderingOff || CameraRig.Cleared(r)) continue; var at = r.localToWorldMatrix; for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(p, mesh, i, at); }
            if (steel.Count > 0) { p.material = edge; foreach (var (r, mesh) in steel) { if (!r || !r.isVisible || !r.enabled || r.forceRenderingOff || CameraRig.Cleared(r)) continue; for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(p, mesh, i, r.localToWorldMatrix); } }
            var cam = Camera.main; if (!cam) return; foreach (var (on, at, color) in lamps)
            {
                if (!on || !on.gameObject.activeInHierarchy || on.TryGetComponent<MeshRenderer>(out var eye) && CameraRig.Cleared(eye)) continue; var w = on.TransformPoint(at); var to = cam.transform.position - w; float face = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.1f, 0.7f, Vector3.Dot(transform.forward, to.normalized)));
                if (face <= 0) continue; float size = Balance.Of("Lamp.EyeSize") + to.magnitude * 0.007f; Glare.Draw(cam, w, color * (face * Balance.Of("Lamp.Eye")), size); Glare.Draw(cam, w, color * (face * Balance.Of("Lamp.Haze")), size * 4); // 또렷한 심과 옅은 번짐
            }
        }
    }

    /// <summary>작은 불빛 하나. 카메라를 보는 둥근 번짐을 한 장 그린다. 조명에 붙이면 그 밝기를 따라간다(적의 공격 예고)</summary>
    [DefaultExecutionOrder(1001)]
    public sealed class Glare : MonoBehaviour
    {
        static Mesh quad; static Material mat; static MaterialPropertyBlock block; Light on; public static void Give(Light l) => l.gameObject.AddComponent<Glare>().on = l;
        public static void Draw(Camera cam, Vector3 at, Color color, float size)
        {
            if (!quad) { quad = new Mesh { name = "Glare", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; quad.RecalculateBounds(); }
            if (!mat) { mat = new Material(GameAssets.Mat("FxFlare")) { name = "Glare" }; mat.SetFloat("_Shape", 0); block = new MaterialPropertyBlock(); }
            color.a = 1; block.SetColor("_BaseColor", color); var to = cam.transform.position - at; at += to.normalized * Mathf.Min(0.9f, to.magnitude * 0.3f); // 기체 겉면에 묻히지 않게 조금 앞에 그린다
            Graphics.RenderMesh(new RenderParams(mat) { matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(at, Vector3.one * size) }, quad, 0, Matrix4x4.TRS(at, cam.transform.rotation, Vector3.one * size));
        }
        void LateUpdate() { var cam = Camera.main; if (!on || !cam || on.intensity <= 0) return; float k = on.intensity / Balance.Of("Lamp.Tell"); Draw(cam, on.transform.position, on.color * (1.6f * k), 0.25f + 0.4f * k); Draw(cam, on.transform.position, on.color * (0.12f * k), 1.8f * k); }
    }
}
