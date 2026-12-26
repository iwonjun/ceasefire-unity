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
        static Bright it; ColorAdjustments tone; LiftGammaGain curve; float exposure, lift; /// <summary>기체 가장자리를 밝히는 정도. 0이면 밝히지 않는다</summary>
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
            var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20; v.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>(); tone = v.sharedProfile.Add<ColorAdjustments>(); curve = v.sharedProfile.Add<LiftGammaGain>();
        }
        /// <summary>설정에서 밝기를 바꾸면 바로 보인다</summary>
        public static void Apply()
        {
            if (!it) return; float mine = Settings.Bright - 1; it.tone.postExposure.Override(it.exposure + mine * 1.1f); it.curve.gamma.Override(new Vector4(1, 1, 1, Mathf.Clamp(it.lift + mine * 0.3f, -0.8f, 0.8f)));
        }
    }

    /// <summary>어두운 전장에서 기체의 가장자리를 밝힌다. 적은 적 표시 색, 우리 편은 푸른 흰색이다. 멈춘 기체에서는 꺼진다</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class RimLight : MonoBehaviour
    {
        static Material foe, own; Mech mech; readonly List<(MeshRenderer r, Mesh mesh)> all = new List<(MeshRenderer, Mesh)>(); Material mat;
        public static void Give(Mech m) { if (Application.isPlaying && Bright.Rim > 0 && !m.Fixed && !m.GetComponent<RimLight>()) m.gameObject.AddComponent<RimLight>().mech = m; }
        static Material Of(bool hostile)
        {
            ref var m = ref own; if (hostile) m = ref foe; if (!m) m = new Material(Resources.Load<Shader>("Fx/Rim")) { name = "Rim" }; m.SetColor("_BaseColor", (hostile ? Color.Lerp(Settings.Enemy, Color.white, 0.4f) * 0.7f : new Color(0.5f, 0.66f, 0.8f)) * Bright.Rim); return m;
        }
        void Start()
        {
            mat = Of(mech.Hostile); foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) { var f = r.GetComponent<MeshFilter>(); bool skip = !f || !f.sharedMesh; for (var t = r.transform; t && t != transform && !skip; t = t.parent) skip = t.name.StartsWith("Saber") || t.name == "Blade"; if (!skip) all.Add((r, f.sharedMesh)); }
        }
        // 자세가 다 정해진 뒤에, 지금 보이는 조각(LOD) 위에만 겹쳐 그린다
        void LateUpdate()
        {
            if (mech.Stopped) { enabled = false; return; } var p = new RenderParams(mat) { layer = gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            foreach (var (r, mesh) in all) { if (!r || !r.isVisible || !r.enabled || r.forceRenderingOff) continue; var at = r.localToWorldMatrix; for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(p, mesh, i, at); }
        }
    }
}
