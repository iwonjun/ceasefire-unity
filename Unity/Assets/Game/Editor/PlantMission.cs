using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>발전소에서 하는 9번 미션에 필요한 것: R-9의 어깨 겹판과 지휘 트럭</summary>
    public static partial class ContentBuilder
    {
        // 뼈빛 회색과 검정
        static Color Bone(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); bool red = (h > 0.9f || h < 0.06f) && s > 0.35f; return red ? Color.HSVToRGB(0.105f, 0.13f, Mathf.Clamp01(0.2f + v * 0.86f)) : Color.HSVToRGB(0.09f, 0.08f, Mathf.Clamp01(v * 0.62f)); }
        /// <summary>긴 육각 판. 위가 붙은 자리이고 아래로 내려온다</summary>
        static Mesh Plate()
        {
            string file = $"{Root}/Meshes/WingPlate.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(file); bool made = !m; if (made) m = new Mesh { name = "WingPlate" }; m.Clear(); var line = new[] { new Vector2(-0.2f, 0.12f), new Vector2(0.22f, 0.12f), new Vector2(0.34f, -0.35f), new Vector2(0.3f, -1.5f), new Vector2(0.02f, -2.15f), new Vector2(-0.2f, -1.6f), new Vector2(-0.3f, -0.4f) }; const float T = 0.035f, B = 0.045f; int n = line.Length; var mid = line.Aggregate(Vector2.zero, (a, b) => a + b) / n; var v = new List<Vector3>(); var f = new List<int>();
            void Ring(float x, float cut) { foreach (var p in line) { var q = p + (mid - p).normalized * cut; v.Add(new Vector3(x, q.y, q.x)); } } void Band(int a, int b) { for (int i = 0; i < n; i++) { int j = (i + 1) % n; int s = v.Count; v.Add(v[a + i]); v.Add(v[a + j]); v.Add(v[b + i]); v.Add(v[b + j]); f.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 }); } } void Cap(int a, bool flip) { int s = v.Count; for (int i = 0; i < n; i++) v.Add(v[a + i]); for (int i = 1; i + 1 < n; i++) f.AddRange(flip ? new[] { s, s + i + 1, s + i } : new[] { s, s + i, s + i + 1 }); }
            Ring(-T, B); Ring(-T + 0.02f, 0); Ring(T - 0.02f, 0); Ring(T, B); Band(0, n); Band(n, 2 * n); Band(2 * n, 3 * n); Cap(0, false); Cap(3 * n, true); m.SetVertices(v); m.SetTriangles(f, 0); m.RecalculateNormals(); var c = m.bounds.center; // 법선이 안쪽을 보면 뒤집는다
            var nn = m.normals; float outward = 0; for (int i = 0; i < v.Count; i++) outward += Vector3.Dot(nn[i], v[i] - c); if (outward < 0) { f.Reverse(); m.SetTriangles(f, 0); m.RecalculateNormals(); } m.RecalculateBounds(); m.RecalculateTangents(); if (made) AssetDatabase.CreateAsset(m, file); else EditorUtility.SetDirty(m); return m;
        }
        /// <summary>왼 어깨에 날개처럼 긴 겹판 셋을 얹는다. 저마다 땜질한 흉터가 하나씩 있고 네 번째 자리는 비어 있다</summary>
        static void Wings(Transform shoulder, Bounds b)
        {
            Material Paint(string n, Color c, float smooth, float metal) => Make("R9_" + n, "Universal Render Pipeline/Lit", x => { x.SetColor("_BaseColor", c); x.SetFloat("_Smoothness", smooth); x.SetFloat("_Metallic", metal); }); Material bone = Paint("Plate", new Color(0.58f, 0.545f, 0.48f), 0.42f, 0.5f), dark = Paint("Dark", new Color(0.06f, 0.06f, 0.065f), 0.5f, 0.7f), weld = Paint("Weld", new Color(0.26f, 0.2f, 0.16f), 0.62f, 0.85f); var mesh = Plate();
            var bar = Shape(PrimitiveType.Cube, "WingBar", shoulder, new Vector3(b.min.x - 0.02f, b.max.y - 0.12f, b.center.z - 0.02f), new Vector3(0.16f, 0.16f, 0.95f), dark); for (int i = 0; i < 4; i++) Shape(PrimitiveType.Cylinder, "WingPin", shoulder, new Vector3(b.min.x - 0.1f - 0.075f * i, b.max.y - 0.12f, b.center.z + 0.12f - 0.13f * i), new Vector3(0.15f, 0.045f, 0.15f), weld, Quaternion.Euler(0, 0, 90));
            for (int i = 0; i < 3; i++)
            {
                var t = new GameObject("WingPlate" + (i + 1)).transform; t.SetParent(shoulder, false); t.localPosition = new Vector3(b.min.x - 0.1f - 0.075f * i, b.max.y - 0.1f, b.center.z + 0.12f - 0.13f * i); t.localRotation = Quaternion.Euler(10 + 13 * i, 0, -3); t.localScale = new Vector3(1, 0.94f + 0.05f * i, 1); t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = bone;
                for (int k = 0; k < 7; k++) Shape(PrimitiveType.Sphere, "Weld", t, new Vector3(-0.038f, -0.62f - 0.12f * i - k * 0.055f, -0.15f + k * 0.052f + 0.012f * (k % 2)), new Vector3(0.022f, 0.075f, 0.06f), weld, Quaternion.Euler(-40, 0, 0), false); Shape(PrimitiveType.Cube, "Edge", t, new Vector3(-0.03f, -0.1f, 0), new Vector3(0.03f, 0.06f, 0.36f), dark, null, false);
            }
        }
        static Transform CommandTruck(Transform parent, Vector3 at, float yaw)
        {
            var t = Scenes.Group("Truck", parent); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); foreach (var p in FieldLibrary("Mission05/Mission05.glb").Where(p => p.Name.StartsWith("CMP_Truck"))) Place(p, t, Vector3.zero); Physics.SyncTransforms(); if (Physics.Raycast(at + Vector3.up * 6, Vector3.down, out var floor, 12, Layers.WorldMask)) t.position = floor.point;
            var l = new GameObject("CabLight").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 2.3f, 3.6f); l.type = LightType.Point; l.color = new Color(1, 0.8f, 0.55f); l.range = 7; l.intensity = 8; t.gameObject.SetActive(false); return t;
        }
        static void PlantMission(Transform root) { var m = new GameObject("Mission").AddComponent<Mission09>(); m.Truck = CommandTruck(m.transform, new Vector3(-70, 0, -1), 90);
            m.Doors = Scenes.Group("Doors", m.transform); Material steel = StageMat("Shutter", new Color(0.2f, 0.215f, 0.215f), 0.45f, 0.75f), edge = StageMat("ShutterEdge", new Color(0.62f, 0.4f, 0.05f), 0.35f, 0.2f);
            for (int i = 0; i < 4; i++) // 문 하나는 너비 11.4m, 높이 11m. 판을 이어 붙인 강철 셔터로 막는다
            {
                var d = Scenes.Group("Door" + i, m.Doors); d.SetPositionAndRotation(Quaternion.Euler(0, 90 * i, 0) * new Vector3(0, 0, 19.7f), Quaternion.Euler(0, 90 * i, 0)); for (int k = 0; k < 14; k++) { Shape(PrimitiveType.Cube, "Slat", d, new Vector3(0, 0.62f + k * 0.8f, 0), new Vector3(11.8f, 0.74f, 0.2f), steel); Shape(PrimitiveType.Cube, "Rib", d, new Vector3(0, 0.22f + k * 0.8f, 0), new Vector3(11.8f, 0.1f, 0.3f), steel); } Shape(PrimitiveType.Cube, "Edge", d, new Vector3(0, 0.12f, 0), new Vector3(11.8f, 0.24f, 0.42f), edge); var wall = new GameObject("Wall") { layer = Layers.World }; wall.transform.SetParent(d, false); wall.AddComponent<BoxCollider>().center = new Vector3(0, 5.6f, 0); wall.GetComponent<BoxCollider>().size = new Vector3(12, 11.2f, 0.6f);
            }
            m.Doors.position = Vector3.up * 11.2f; m.Doors.gameObject.SetActive(false); }
        /// <summary>임무 장면 하나만 다시 만든다. -field Plant_M09처럼 이름을 준다</summary>
        public static void OneField() { SoundList(); BuildFields(FieldFilter()); Scenes.Mirrors(); AssetDatabase.SaveAssets(); }
    }

    public static partial class Snapshot
    {
        static MechPose Posed(GameObject g, Action<MechPose> set, float time = 1.6f) { var p = g.GetComponent<MechPose>(); foreach (var m in new[] { "Awake", "Start" }) typeof(MechPose).GetMethod(m, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p, null); for (float t = 0; t < time; t += 1 / 60f) { set(p); p.Step(1 / 60f); } return p; }
        static void All(string head, Dictionary<string, HangarStage.Shot> shots) { foreach (var s in shots) Shoot(head + s.Key, s.Value.From, s.Value.To, s.Value.Fov); }
        /// <summary>9번 미션의 장면을 찍는다. 게임은 실행하지 않는다</summary>
        public static void Tower()
        {
            try
            {
                Prepare(); EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/Plant_M09.unity"); Object.FindFirstObjectByType<MapWeather>().Apply(); Probe(); var m = Object.FindFirstObjectByType<Mission09>(); m.Truck.gameObject.SetActive(true); var me = Put("RX02", Mission09.KayaAt, 90); var foe = Put("R9", Mission09.RivalAt, 270); Posed(me, p => { }); Posed(foe, p => p.Kneeling = true); All("m09_in_", Mission09.Shots9(foe.transform, me.transform, m.Truck));
                Object.DestroyImmediate(foe); foe = Put("R9", new Vector3(2.4f, 0.1f, 0.5f), 270); me.transform.position = new Vector3(-2.2f, 0.1f, 0); Posed(foe, p => p.Frozen = 0.24f); All("m09_out_", Mission09.Shots9(foe.transform, me.transform, m.Truck)); var w = WingPlates.On(foe.GetComponent<MechRig>()); w.Spread = 1; w.SendMessage("LateUpdate"); Shoot("m09_wings", foe.transform.TransformPoint(new Vector3(-5.5f, 3.4f, 4.5f)), foe.transform.position + Vector3.up * 2.8f, 44); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
    }
}
