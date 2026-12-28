using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>화면 개선(높이 안개, 젖은 바닥 반사, 차량 도장, 긴 그림자)에 필요한 설정을 코드로 맞춘다. 여러 번 돌려도 같다</summary>
    public static class LookSetup
    {
        static readonly System.Text.RegularExpressions.Regex Vehicles = new System.Text.RegularExpressions.Regex("^(CMP_Truck|CTY_Bus|CTY_Van|CTY_Sedan|FAC_Forklift|RDG_Bus|BAS_Carrier)(?![A-Za-z])"); // 정류장(BusStop)과 모선(Busbar)은 차가 아니다
        /// <summary>차량의 칠한 면이면 투명한 막을 입힌 재질을, 아니면 원래 재질을 준다</summary>
        internal static Material Coated(string mesh, Material m)
        {
            if (!m || !Vehicles.IsMatch(mesh) || mesh.Contains("_Burnt") || m.name.EndsWith("_Coat") || m.name.EndsWith("_Neon") || m.name.EndsWith("_Glass") || m.name.EndsWith("_Cut") || m.name == "Srf_Soft") return m;
            string path = $"Assets/Game/Generated/Materials/{m.name}_Coat.mat"; var c = AssetDatabase.LoadAssetAtPath<Material>(path); if (!c) { c = new Material(m); AssetDatabase.CreateAsset(c, path); } else c.CopyPropertiesFromMaterial(m); c.name = m.name + "_Coat"; c.EnableKeyword("_CLEARCOAT"); c.enableInstancing = true; EditorUtility.SetDirty(c); return c;
        }
        public static void Run() { try { Pipeline(); Scenes_(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        static void Pipeline()
        {
            ProjectSetup.Apply(); ProjectSetup.Outline(); var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); const string light = "Assets/Settings/Mirror_Renderer.asset";
            var air = data.rendererFeatures.OfType<AirFeature>().FirstOrDefault(); if (!air) { air = ScriptableObject.CreateInstance<AirFeature>(); air.name = "Air"; AssetDatabase.AddObjectToAsset(air, data); data.rendererFeatures.Add(air); }
            air.Shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Shaders/Air.shader") ?? throw new Exception("Air.shader가 없다"); EditorUtility.SetDirty(air); data.SetDirty(); EditorUtility.SetDirty(data); AssetDatabase.SaveAssets();
            // 반사용 그리기: 같은 설정에서 덧붙인 단계만 뺀다
            var bare = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(light); if (!bare) { bare = ScriptableObject.CreateInstance<UniversalRendererData>(); EditorUtility.CopySerialized(data, bare); bare.name = "Mirror_Renderer"; AssetDatabase.CreateAsset(bare, light); }
            var so = new SerializedObject(bare); so.FindProperty("m_RendererFeatures").ClearArray(); so.FindProperty("m_RendererFeatureMap").ClearArray(); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(bare);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var a = new SerializedObject(asset); var list = a.FindProperty("m_RendererDataList"); if (list.arraySize < 2) list.arraySize = 2; list.GetArrayElementAtIndex(1).objectReferenceValue = bare; a.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
            Debug.Log($"[CF] 단계 {string.Join(", ", data.rendererFeatures.Select(f => f.name))} / 반사용 {bare.rendererFeatures.Count}");
        }
        /// <summary>이미 만든 장면의 차량에 도장 재질을 물린다. 장면을 다시 만들면 ContentBuilder가 같은 일을 한다</summary>
        static void Scenes_()
        {
            foreach (string path in Directory.GetFiles("Assets/Game/Scenes", "*.unity", SearchOption.AllDirectories))
            {
                var scene = EditorSceneManager.OpenScene(path.Replace('\\', '/'), OpenSceneMode.Single); int n = 0; var names = new System.Collections.Generic.HashSet<string>();
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var r = f.GetComponent<MeshRenderer>(); if (!f.sharedMesh || !r) continue; var to = Coated(f.sharedMesh.name, r.sharedMaterial); if (to == r.sharedMaterial) continue; r.sharedMaterial = to; EditorUtility.SetDirty(r); names.Add(f.sharedMesh.name); n++; }
                if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); } Debug.Log($"[CF] {scene.name} 차량 도장 {n}개 {string.Join(" ", names)}");
            }
        }
    }
}
