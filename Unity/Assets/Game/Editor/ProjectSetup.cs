using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    public static class ProjectSetup
    {
        /// <summary>층, 제품 이름, 그림자, 윤곽선처럼 손으로 맞추던 설정을 코드로 고정한다.</summary>
        public static void Apply()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var layers = tags.FindProperty("layers");
            foreach (var (i, n) in new[] { (Layers.World, "World"), (Layers.Mech, "Mech"), (Layers.HitZone, "HitZone"), (Layers.PlayerWall, "PlayerWall") }) layers.GetArrayElementAtIndex(i).stringValue = n; tags.ApplyModifiedProperties();
            PlayerSettings.companyName = "Ceasefire"; PlayerSettings.productName = "Ceasefire"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false; PlayerSettings.usePlayerLog = true; PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed; PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var so = new SerializedObject(asset);
            void F(string k, float v) => so.FindProperty(k).floatValue = v; void N(string k, int v) => so.FindProperty(k).intValue = v;
            F("m_ShadowDistance", 95); N("m_MainLightShadowmapResolution", 4096); N("m_AdditionalLightsShadowmapResolution", 4096); N("m_AdditionalLightsPerObjectLimit", 8);
            foreach (var off in new[] { "m_MixedLightingSupported", "m_SupportsLightCookies", "m_SupportsLightLayers", "m_EnableLODCrossFade", "m_SupportsTerrainHoles" }) so.FindProperty(off).boolValue = false; // 안 쓰는 기능을 꺼서 빌드를 줄인다
            so.ApplyModifiedProperties(); EditorUtility.SetDirty(asset);
        }
        /// <summary>예전의 검은 윤곽선을 걷어 내고, 틈새 그늘(SSAO)을 실사 화면에 맞춘다</summary>
        public static void Outline()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); var f = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault();
            if (f) { data.rendererFeatures.Remove(f); AssetDatabase.RemoveObjectFromAsset(f); Object.DestroyImmediate(f, true); }
            foreach (var ao in data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>()) { var so = new SerializedObject(ao); void F(string k, float v) => so.FindProperty("m_Settings." + k).floatValue = v; F("Intensity", 1.15f); F("Radius", 0.55f); F("DirectLightingStrength", 0.12f); F("Falloff", 120); so.FindProperty("m_Settings.Samples").intValue = 0; so.ApplyModifiedProperties(); EditorUtility.SetDirty(ao); }
            data.SetDirty(); EditorUtility.SetDirty(data);
        }

        [MenuItem("Ceasefire/Windows용으로 만들기")]
        public static void BuildWindows()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build", Environment.GetEnvironmentVariable("CF_BUILD") ?? "Windows")); Directory.CreateDirectory(dir);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Path.Combine(dir, "Ceasefire.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            Debug.Log($"[CF] 빌드 {r.summary.result}, {r.summary.totalSize / 1048576}MB, 오류 {r.summary.totalErrors}, {r.summary.totalTime.TotalSeconds:0}초"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        /// <summary>명령줄용: 콘텐츠를 만들고 이어서 빌드한다</summary>
        public static void All() { try { ContentBuilder.BuildAll(); BuildWindows(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        public static void Content() { try { ContentBuilder.BuildAll(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
    }
}
