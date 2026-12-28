using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ceasefire.EditorTools
{
    /// <summary>장면을 실행하지 않고 여러 각도에서 찍어 Captures에 둔다.</summary>
    public static partial class Snapshot
    {
        const int W = 1280, H = 720; static string dir;
        static void Shoot(string name, Vector3 from, Vector3 to, float fov)
        {
            var cam = Camera.main; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); cam.fieldOfView = fov; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; WetMirror.Draw(cam); cam.Render(); cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }
        public static void All() { Prepare(); Hangar(); Mechs(); Camp(); EditorApplication.Exit(0); }
        public static void Fresh() { try { ContentBuilder.BuildAll(); All(); } catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        /// <summary>정비고와 CAMP 07만 만들고 찍는다. -field Hangar로 하나만, -shot으로 이름에 든 것만</summary>
        public static void Stage() { try { string only = ContentBuilder.FieldFilter(); if (System.Environment.GetEnvironmentVariable("CF_KEEP") == null) ContentBuilder.Stages(); Prepare(); if (only == null || only.Contains("Hangar")) Hangar(); if (only == null || only.Contains("Camp07")) { Mechs(); Camp(); } EditorApplication.Exit(0); } catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        /// <summary>표면 셰이더의 중간값을 찍는다: -field Hangar 또는 장면 이름</summary>
        public static void Debug_() { Prepare(); string only = ContentBuilder.FieldFilter() ?? "Hangar"; EditorSceneManager.OpenScene(only.Contains("_") ? $"Assets/Game/Scenes/Field/{only}.unity" : $"Assets/Game/Scenes/{only}.unity"); var s = HangarStage.Shots["wide"]; foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Take(3)) Debug.Log($"[CF] {f.name} {string.Join(" ", f.sharedMesh.GetVertexAttributes().Select(a => a.attribute + ":" + a.format + a.dimension))}"); for (int i = 1; i < 7; i++) { Shader.SetGlobalFloat("_SurfDebug", i); Shoot("debug_" + i, s.From, s.To, s.Fov); } EditorApplication.Exit(0); }
        /// <summary>모듈을 하나씩 밝은 자리에 세워 찍는다: -field TRN 처럼 이름 앞머리를 준다. CF_LIB로 메시 묶음 이름을 고른다</summary>
        public static void Modules()
        {
            try
            {
                Prepare(); EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); string head = ContentBuilder.FieldFilter() ?? ""; var file = (System.Environment.GetEnvironmentVariable("CF_LIB") ?? "Mission05/Mission05.glb,Mission05").Split(','); var lib = ContentBuilder.Peek(file[0], file[1]).Where(m => head.Split('+').Any(h => m.Name.StartsWith(h))).ToList();
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.2f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 150, 0); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.68f); RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.4f); RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.22f); Scenes.MainCamera(900); var cam = Camera.main; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.45f, 0.5f, 0.56f);
                string Stem(string n) { foreach (var t in new[] { "_Neon", "_Mark", "_Glass", "_Cut", "_Pal_Neon", "_Pal" }) if (n.EndsWith(t)) return n.Substring(0, n.Length - t.Length); return n; }
                foreach (var g in lib.GroupBy(m => Stem(m.Name)))
                {
                    var root = new GameObject(g.Key); var b = new Bounds(); bool first = true; foreach (var m in g) { var go = new GameObject(m.Name); go.transform.SetParent(root.transform); go.AddComponent<MeshFilter>().sharedMesh = m.Mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m.Material; if (first) b = m.Mesh.bounds; else b.Encapsulate(m.Mesh.bounds); first = false; }
                    float r = b.extents.magnitude; var view = new Vector3(0.62f, 0.42f, -1).normalized; if (System.Environment.GetEnvironmentVariable("CF_SIDE") == "back") view.z = -view.z; Shoot("mod_" + g.Key, b.center + view * r * 2.35f, b.center, 42);
                    // CF_EYE로 가까이 볼 자리를 준다: "x,y,z,보는x,y,z,화각;..." 단위는 미터, 원점은 모듈의 원점
                    int k = 0; foreach (var e in (System.Environment.GetEnvironmentVariable("CF_EYE") ?? "").Split(';').Where(e => e.Length > 0)) { var q = e.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); Shoot($"mod_{g.Key}_{++k}", new Vector3(q[0], q[1], q[2]), new Vector3(q[3], q[4], q[5]), q[6]); }
                    Object.DestroyImmediate(root);
                }
                EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
        static void Prepare() { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); AssetDatabase.SaveAssets(); foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (AssetDatabase.Contains(m) && AssetDatabase.GetAssetPath(m).StartsWith("Assets/Game")) Resources.UnloadAsset(m); // 방금 다시 만든 메시는 디스크에서 새로 읽어야 옛 모양이 안 나온다
            dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Captures/editor")); Directory.CreateDirectory(dir); }
        static void Probe() { foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) if (!p.customBakedTexture) Debug.LogError("[CF] 반사 그림이 없다: " + p.name); }
        static void Hangar() { EditorSceneManager.OpenScene("Assets/Game/Scenes/Hangar.unity"); Probe(); foreach (var s in HangarStage.Shots) Shoot("hangar_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); }
        static GameObject Put(string prefab, Vector3 at, float yaw) => (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Generated/Prefabs/{prefab}.prefab"), at, Quaternion.Euler(0, yaw, 0));
        static void Mechs()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Camp07.unity"); int i = 0; var o = new Vector3(-6, 0.05f, 36); foreach (var n in new[] { "RX02", "R21", "R22", "B1" }) { var g = Put(n, o + Vector3.right * i++ * 4.4f, 180); if (n == "RX02") g.GetComponent<MechRig>().SaberBlade.SetActive(true); }
            var l = new GameObject("Key").AddComponent<Light>(); l.type = LightType.Point; l.range = 30; l.intensity = 170; l.transform.position = o + new Vector3(3, 8, -9);
            Shoot("mechs_front", o + new Vector3(6.6f, 2.8f, -14), o + new Vector3(6.6f, 2.5f, 0), 48); Shoot("mechs_side", o + new Vector3(-9, 3.2f, -5), o + new Vector3(4, 2.4f, 0), 50); Shoot("mechs_back", o + new Vector3(4.6f, 3.4f, 12), o + new Vector3(6.6f, 2.5f, 0), 52); Shoot("mechs_close", o + new Vector3(1.6f, 3.4f, -6), o + new Vector3(0.3f, 3f, 0), 46);
        }
        /// <summary>플레이어 기체의 양 어깨 무장을 다시 조립해 앞, 뒤, 위와 게임 화면의 자리에서 찍는다</summary>
        public static void Pods()
        {
            try
            {
                if (System.Environment.GetEnvironmentVariable("CF_KEEP") == null) ContentBuilder.Mechs(); Prepare(); Balance.Load();
                foreach (var n in new[] { "RX02", "B1", "SMG" }) // SMG는 기관단총을 든 B2
                {
                    EditorSceneManager.OpenScene("Assets/Game/Scenes/Camp07.unity"); var o = new Vector3(0, 0.05f, 40); Put(n == "SMG" ? "RX02" : n, o, 0); if (n == "SMG") foreach (var r in Object.FindObjectsByType<MechRig>(FindObjectsSortMode.None)) r.Hold(true); var l = new GameObject("Key").AddComponent<Light>(); l.type = LightType.Point; l.range = 30; l.intensity = 170; l.transform.position = o + new Vector3(3, 8, 9);
                    Shoot("pods_" + n + "_front", o + new Vector3(-3.4f, 5.6f, 7.5f), o + new Vector3(0, 3.6f, 0), 42); Shoot("pods_" + n + "_side", o + new Vector3(6.5f, 6.2f, 3), o + new Vector3(0, 4, 0), 42); Shoot("pods_" + n + "_play", o + new Vector3(3.2f, 4.6f, -10.6f), o + new Vector3(3.2f, 4.6f, 30), 57); Shoot("pods_" + n + "_aim", o + new Vector3(2.2f, 4.6f, -Balance.Gun("Near")), o + new Vector3(2.2f, 4.6f, 30), 40);
                }
                EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
        static void Camp()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Camp07.unity"); Probe(); Put("RX02", new Vector3(0, 0.05f, 40), 0); Put("R21", new Vector3(-6, 0.05f, 96), 180); Put("R22", new Vector3(5, 0.05f, 104), 180);
            Shoot("camp_player", new Vector3(2.35f, 4.4f, 30.5f), new Vector3(2, 3.4f, 60), 60); Shoot("camp_gate", new Vector3(3, 4.5f, 72), new Vector3(0, 5, 130), 60); Shoot("camp_repair", new Vector3(-14, 5, 44), new Vector3(-34, 2, 55), 60); Shoot("camp_ally", new Vector3(10, 4, 48), new Vector3(28, 9, 66), 60); Shoot("camp_top", new Vector3(-30, 48, 0), new Vector3(0, 0, 70), 62); Shoot("camp_north", new Vector3(0, 4, 118), new Vector3(0, 5, 180), 60); Shoot("camp_south", new Vector3(4, 5, 88), new Vector3(0, 5, 0), 60);
        }
    }
}
