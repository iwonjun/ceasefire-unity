using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>게임을 켜지 않고 기체의 크기, 자세, 총구 방향, 삼각형 수를 재고 Captures/mechs에 사진을 남긴다.</summary>
    public static class MechShots
    {
        // 다섯 대씩 세워 찍는다. 사진 이름 앞의 숫자가 묶음이다
        static readonly string[][] Sets = { new[] { "RX02", "R24", "R9", "R23", "R22" }, new[] { "R21", "B1_S", "B1_P", "B1I", "Walker_Old" } }; static string[] Names = Sets[0]; static int set;
        const int W = 1920, H = 1000; static string dir;

        public static void Run() { try { Shoot(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        /// <summary>기체를 다시 조립하고 찍는다</summary>
        public static void Fresh() { try { ContentBuilder.BuildAll(); Shoot(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        /// <summary>훈련장에 임무 5의 기체 여섯 대를 세우고, 있을 때와 없을 때 한 장을 그리는 시간을 잰다</summary>
        public static void Time()
        {
            try
            {
                EditorSceneManager.OpenScene("Assets/Game/Scenes/Camp07.unity"); var all = new List<GameObject>(); foreach (var row in new[] { ("RX02", 0f, 40f, 0f), ("B1", 14f, 62f, 0f), ("R21", -6f, 64f, 180f), ("R21", 4f, 72f, 180f), ("R21", -2f, 84f, 180f), ("R22", 5f, 104f, 180f) }) { var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Generated/Prefabs/{row.Item1}.prefab"), new Vector3(row.Item2, 0.05f, row.Item3), Quaternion.Euler(0, row.Item4, 0)); all.Add(g); }
                var cam = Camera.main; cam.transform.SetPositionAndRotation(new Vector3(2.35f, 4.4f, 32.5f), Quaternion.LookRotation(new Vector3(-0.4f, -0.8f, 30))); cam.fieldOfView = 60; var rt = new RenderTexture(1920, 1080, 24); cam.targetTexture = rt; var tiny = new Texture2D(1, 1);
                double Measure() { var w = new System.Diagnostics.Stopwatch(); for (int i = 0; i < 150; i++) { if (i == 30) w.Start(); cam.Render(); RenderTexture.active = rt; tiny.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } return w.Elapsed.TotalMilliseconds / 120; }
                var with = new List<double>(); var without = new List<double>(); for (int k = 0; k < 3; k++) { foreach (var g in all) g.SetActive(true); with.Add(Measure()); foreach (var g in all) g.SetActive(false); without.Add(Measure()); }
                Debug.Log($"[CF] 1920x1080 한 장: 기체 6대 {string.Join(" ", with.Select(x => x.ToString("0.00")))} ms, 기체 없음 {string.Join(" ", without.Select(x => x.ToString("0.00")))} ms ({SystemInfo.graphicsDeviceName})"); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
        static void Shoot()
        {
            dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Captures/mechs")); Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .66f, .72f); RenderSettings.ambientEquatorColor = new Color(.45f, .46f, .48f); RenderSettings.ambientGroundColor = new Color(.24f, .23f, .22f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 12; floor.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.36f, .37f, .39f) };
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.2f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 148, 0);
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.60f, .63f, .67f); cam.nearClipPlane = 0.05f;
            var log = new StringBuilder(); var poses = new Dictionary<string, Action<MechPose, float>>
            {
                ["1_서기"] = (p, t) => { },
                ["2_걷기"] = (p, t) => p.Velocity = p.transform.forward * 6.2f,
                ["3_조준"] = (p, t) => p.Aiming = true,
                ["4_부스트"] = (p, t) => { p.Velocity = p.transform.forward * 24; p.Boosting = true; },
                ["5_무릎"] = (p, t) => p.Kneeling = true,
                ["6_베기"] = (p, t) => { if (Mathf.Abs(t - 2.0f) < 1e-3f) p.Slash(); },
                ["7_방열"] = (p, t) => p.Venting = true,
                ["8_뛰기"] = (p, t) => p.Airborne = true,
            };
            for (set = 0; set < Sets.Length; set++) foreach (var pose in poses)
            {
                Names = Sets[set];
                var group = new List<GameObject>(); float until = pose.Key == "6_베기" ? 2.34f : pose.Key == "2_걷기" ? 2.62f : 2.4f;
                for (int n = 0; n < Names.Length; n++)
                {
                    var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Generated/Prefabs/{Names[n]}.prefab"), new Vector3((n - 2f) * 4.7f, 0, 0), Quaternion.Euler(0, 180, 0)); group.Add(g);
                    var p = g.GetComponent<MechPose>(); foreach (var m in new[] { "Awake", "Start" }) typeof(MechPose).GetMethod(m, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);
                    const float dt = 1 / 60f; int steps = Mathf.RoundToInt(until / dt); for (int i = 0; i < steps; i++) { pose.Value(p, Mathf.Round(i * dt * 60) / 60); p.Step(dt); }
                    var rig = g.GetComponent<MechRig>(); var b = Extent(g, null); float footL = Extent(rig["AnkleL"].gameObject, null).min.y, footR = Extent(rig["AnkleR"].gameObject, null).min.y, kneeR = Extent(rig["KneeR"].gameObject, "Knee").min.y;
                    var barrel = rig["ArmR"].rotation * rig.BarrelAxis; log.AppendLine($"{pose.Key} {Names[n]}: 높이 {b.max.y:0.00}m 폭 {b.size.x:0.00} 앞뒤 {b.size.z:0.00} 발바닥 {footL:0.000}/{footR:0.000} 오른 정강이 아래 {kneeR:0.000} 총열과 정면 {Vector3.Angle(barrel, g.transform.forward):0.0}도 총구 높이 {rig.Muzzle.position.y:0.00} 어깨 총구 {rig.PodMuzzles[0].position - g.transform.position}/{rig.PodMuzzles[1].position - g.transform.position}");
                    if (pose.Key == "1_서기")
                    {
                        var groups = g.GetComponentsInChildren<LODGroup>().Select(x => x.GetLODs()).ToArray(); var fs = groups.Select(x => x[0].renderers[0].GetComponent<MeshFilter>()).ToArray();
                        log.AppendLine($"   {Names[n]} 부품 {fs.Length}, 그리기 단위 {fs.Sum(f => f.sharedMesh.subMeshCount)}, 단계별 삼각형 " + string.Join(" / ", Enumerable.Range(0, 3).Select(l => groups.Sum(x => ContentBuilder.Triangles(x[l].renderers[0].GetComponent<MeshFilter>().sharedMesh)).ToString("N0"))));
                        foreach (var a in rig.Areas.Where(a => a.Zone != Zone.Core)) { var c = (BoxCollider)a.Box; log.AppendLine($"     상자 {a.Box.name} {a.Zone} {c.size:F2}"); }
                    }
                }
                Snap(pose.Key + "_앞", new Vector3(3.2f, 3.4f, -15.5f), new Vector3(0, 2.35f, 0), 40);
                if (pose.Key != "8_뛰기") Snap(pose.Key + "_옆", new Vector3(-15.5f, 3.0f, -7.5f), new Vector3(0.6f, 2.35f, 0), 40);
                if (pose.Key == "1_서기" || pose.Key == "7_방열") Snap(pose.Key + "_뒤", new Vector3(-3.2f, 3.8f, 15.5f), new Vector3(0, 2.35f, 0), 40);
                if (pose.Key == "1_서기") for (int n = 0; n < Names.Length; n++) Snap("얼굴_" + Names[n], group[n].transform.position + new Vector3(-1.1f, 4.5f, -3.4f), group[n].transform.position + new Vector3(0, 4.1f, 0), 38);
                if (pose.Key == "1_서기")
                {
                    var rs = group.SelectMany(g => g.GetComponentsInChildren<LODGroup>()).ToArray(); for (int l = 0; l < 3; l++) { foreach (var r in rs) r.ForceLOD(l); Snap("단계_" + l, new Vector3(3.2f, 3.4f, -15.5f), new Vector3(0, 2.35f, 0), 40); }
                    foreach (var r in rs) r.ForceLOD(-1);
                }
                if (pose.Key == "1_서기" || pose.Key == "3_조준") for (int n = 0; n < Names.Length; n++) { var h = group[n].GetComponent<MechRig>().HandR.position; Snap($"손_{pose.Key}_{Names[n]}", h + new Vector3(-1.9f, 0.7f, -2.2f), h, 38); }
                foreach (var n in new[] { 0, 3 }) if (pose.Key == "1_서기" || pose.Key == "6_베기") { var h = group[n].GetComponent<MechRig>().HandL.position; Snap($"왼손_{pose.Key}_{Names[n]}", h + new Vector3(3.4f, 1.0f, -4.2f), h + new Vector3(0, 0, -0.6f), 42); }
                if (pose.Key == "1_서기" || pose.Key == "2_걷기" || pose.Key == "5_무릎" || pose.Key == "6_베기") foreach (var n in new[] { 0, 1, 3 }) { var g = group[n]; foreach (var w in new[] { "BeamRifle", "Marksman", "BeamSaber", "Blade" }) { var at = g.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == w && !t.GetComponent<MeshFilter>()); if (at) log.AppendLine($"   {pose.Key} {Names[n]} {w}: 바닥에서 {Extent(at.gameObject, null).min.y:0.00}~{Extent(at.gameObject, null).max.y:0.00}m"); } }
                foreach (var g in group) Object.DestroyImmediate(g);
            }
            File.WriteAllText(Path.Combine(dir, "수치.txt"), log.ToString()); Debug.Log("[CF] 기체 검사 사진 저장: " + dir);
        }
        static Bounds Extent(GameObject g, string only)
        {
            var b = new Bounds(); bool any = false; foreach (var f in g.GetComponentsInChildren<MeshFilter>()) { if (f.name.StartsWith("LOD") || only != null && !f.name.Contains(only)) continue; var m = f.transform.localToWorldMatrix; foreach (var v in f.sharedMesh.vertices) { var w = m.MultiplyPoint3x4(v); if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w); } }
            return b;
        }
        static void Snap(string name, Vector3 from, Vector3 to, float fov)
        {
            var cam = Camera.main; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); cam.fieldOfView = fov; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(dir, $"{set}_{name}.jpg"), t.EncodeToJPG(90)); cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }
    }
}
