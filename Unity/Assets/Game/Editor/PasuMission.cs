using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>8번 미션에 필요한 것: 싸우는 파수 셋, 등불을 든 행렬, 지휘 트럭. Factory_M08에만 놓는다.</summary>
    public static partial class ContentBuilder
    {
        /// <summary>외투: 옆모습을 돌려 만든 얇은 통. 앞뒤를 조금 눌러 쓴다</summary>
        static Mesh Coat()
        {
            string file = $"{StageRoot}/Coat.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(file); if (m) return m; var side = new[] { (0.30f, 0.3f), (0.27f, 0.55f), (0.215f, 0.92f), (0.235f, 1.14f), (0.255f, 1.32f), (0.2f, 1.42f), (0.09f, 1.48f) }; const int N = 14; var v = new List<Vector3>(); var f = new List<int>();
            foreach (var (r, y) in side) for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N, fold = y < 0.9f && i % 2 == 0 ? 0.93f : 1; v.Add(new Vector3(Mathf.Cos(a) * r * fold, y, Mathf.Sin(a) * r * fold)); } for (int k = 0; k + 1 < side.Length; k++) for (int i = 0; i < N; i++) { int a = k * N + i, b = k * N + (i + 1) % N, c = a + N, d = b + N; f.AddRange(new[] { a, c, b, b, c, d }); }
            m = new Mesh { name = "Coat" }; m.SetVertices(v); m.SetTriangles(f, 0); m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, file); return m;
        }
        /// <summary>외투를 두른 사람의 윤곽. 서너 사람마다 하나씩 등불을 든다</summary>
        static Transform Walker(int i, Transform parent, Material[] cloth, Material skin, Material pack, Material frame, Material lit)
        {
            var t = new GameObject("Person" + i).transform; t.SetParent(parent, false); float tall = new[] { 1, 0.94f, 1.05f, 0.68f, 0.98f, 1.02f, 0.9f }[i % 7]; var body = new GameObject("Body").transform; body.SetParent(t, false); body.localScale = Vector3.one * tall; var coat = cloth[i % cloth.Length];
            var c = new GameObject("Coat"); c.transform.SetParent(body, false); c.transform.localScale = new Vector3(1, 1, 0.74f); c.AddComponent<MeshFilter>().sharedMesh = Coat(); c.AddComponent<MeshRenderer>().sharedMaterial = coat; foreach (int s in new[] { -1, 1 }) Shape(PrimitiveType.Capsule, "Arm", body, new Vector3(s * 0.27f, 1.08f, 0.05f), new Vector3(0.12f, 0.29f, 0.13f), coat, Quaternion.Euler(-14, 0, s * 9)); foreach (int s in new[] { -1, 1 }) Shape(PrimitiveType.Capsule, "Leg", body, new Vector3(s * 0.1f, 0.24f, s * 0.08f), new Vector3(0.14f, 0.25f, 0.17f), pack);
            Shape(PrimitiveType.Sphere, "Hood", body, new Vector3(0, 1.58f, -0.02f), new Vector3(0.24f, 0.29f, 0.27f), coat); Shape(PrimitiveType.Sphere, "Face", body, new Vector3(0, 1.565f, 0.055f), new Vector3(0.155f, 0.2f, 0.15f), skin, null, false); if (i % 3 != 2) Shape(PrimitiveType.Cube, "Pack", body, new Vector3(0, 1.08f, -0.3f), new Vector3(0.44f, 0.5f, 0.26f), i % 2 == 0 ? pack : cloth[(i + 1) % cloth.Length]);
            if (i % 3 == 0) { var l = Lantern("Lantern", Vector3.zero, frame, lit); l.SetParent(t, false); l.localPosition = new Vector3(0.38f, 0.62f, 0.16f) * tall; var g = l.GetComponentInChildren<Light>(); g.intensity = 5; g.range = 7; } return t;
        }
        static void FactoryMission(Transform root)
        {
            Material frame = StageMat("Cab_Frame", new Color(0.075f, 0.08f, 0.085f), 0.42f, 0.6f), yellow = StageMat("Cab_Yellow", new Color(0.52f, 0.36f, 0.08f), 0.32f, 0.2f), lit = StageMat("Lamp_On", new Color(1, 0.92f, 0.76f), 0.5f, 0, 5), dark = StageMat("Lamp_Off", new Color(0.03f, 0.032f, 0.035f), 0.55f, 0.2f), shell = StageMat("Pasu_Shell", new Color(0.05f, 0.055f, 0.06f), 0.5f, 0.6f), dim = StageMat("Pasu_Off", new Color(0.13f, 0.145f, 0.155f), 0.72f, 0.4f), white = StageMat("Pasu_On", new Color(0.8f, 0.92f, 1), 0.6f, 0, 1.7f), red = StageMat("Pasu_Red", new Color(0.9f, 0.035f, 0.02f), 0.6f, 0, 1.5f), skin = StageMat("Folk_Skin", new Color(0.42f, 0.29f, 0.22f), 0.2f, 0), pack = StageMat("Folk_Pack", new Color(0.12f, 0.1f, 0.08f), 0.12f, 0);
            var cloth = new[] { StageMat("Folk_A", new Color(0.16f, 0.17f, 0.2f), 0.1f, 0), StageMat("Folk_B", new Color(0.24f, 0.17f, 0.12f), 0.1f, 0), StageMat("Folk_C", new Color(0.13f, 0.18f, 0.15f), 0.1f, 0), StageMat("Folk_D", new Color(0.3f, 0.27f, 0.22f), 0.1f, 0) };
            foreach (var l in root.GetComponent<LampRow>().Lamps) if (l.Group == "power" && l.Light) l.Light.intensity *= 0.45f; // 투광등 밑에서 싸워서 바닥이 하얗게 날아가지 않게 줄인다
            var m = new GameObject("Mission").AddComponent<Mission08>(); m.MateLamp = MateLamp(yellow, lit, dark); m.Red = red; m.White = white;
            m.Pasu = new[] { (54f, 15f, 200f), (54f, -16f, -20f), (52f, 34.5f, 270f) }.Select(s => { var p = Pasu(new MapMarkers.Spot { Name = "pasu", At = new Vector3(s.Item1, 0, s.Item2), Yaw = s.Item3 }, shell, red, dim, true); p.gameObject.SetActive(false); return p; }).ToArray();
            m.Crowd = new GameObject("Crowd").AddComponent<Crowd>(); m.Crowd.People = Enumerable.Range(0, 18).Select(i => Walker(i, m.Crowd.transform, cloth, skin, pack, frame, lit)).ToArray(); var spots = root.GetComponent<MapMarkers>(); var camp = spots.One("refuge").At; for (int i = 0; i < 18; i++) m.Crowd.People[i].position = camp + new Vector3(i % 4 * 1.4f, 0, i / 4 * 1.4f);
            m.Truck = Scenes.Group("Truck", m.transform); m.Truck.SetPositionAndRotation(new Vector3(-20.5f, 0, 31), Quaternion.identity); foreach (var p in FieldLibrary("Mission05/Mission05.glb").Where(p => p.Name.StartsWith("CMP_Truck"))) Place(p, m.Truck, Vector3.zero); m.Truck.gameObject.SetActive(false); // 끝난 뒤에 와서 선다
        }
        /// <summary>Factory_M08을 다시 만든다</summary>
        public static void Factory() { SoundList(); BuildFields("Factory_M08"); Scenes.Mirrors(); AssetDatabase.SaveAssets(); }
    }

    public static partial class Snapshot
    {
        /// <summary>8번 미션의 장면을 찍는다. 게임은 실행하지 않는다</summary>
        public static void Pasu()
        {
            try
            {
                Prepare(); EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/Factory_M08.unity"); Object.FindFirstObjectByType<MapWeather>().Apply(); Probe(); var m = Object.FindFirstObjectByType<Mission08>(); var route = Object.FindFirstObjectByType<MapMarkers>().Spots.Where(s => s.Name == "refuge").Select(s => s.At).ToList(); Physics.SyncTransforms();
                GameObject Dur(Vector3 at, Vector3 to) { var g = Put("Walker_Old", at, Quaternion.LookRotation(to).eulerAngles.y); var l = Object.Instantiate(m.MateLamp, g.transform); l.SetActive(true); var w = l.GetComponent<WorkLamp>(); w.Lights[1].enabled = false; w.Lenses[1].sharedMaterial = w.Dark; return g; }
                void Line(float head) { m.Crowd.Begin(route, head); for (int i = 0; i < 18; i++) { m.Crowd.On(head - Crowd.First - i * Crowd.Gap, out var d); m.Crowd.People[i].rotation = Quaternion.LookRotation(d); } }
                Line(40); var p0 = m.Crowd.On(40, out var d0); var dur = Dur(p0, d0); var me = Put("RX02", p0 + new Vector3(d0.z, 0, -d0.x) * -5.5f, Quaternion.LookRotation(d0).eulerAngles.y); Shoot("m08_walk", p0 - d0 * 13 + new Vector3(3, 6, -4), p0 + Vector3.up * 2, 55); Shoot("m08_people", p0 - d0 * 6 + new Vector3(4.5f, 2, 0), p0 - d0 * 9 + Vector3.up * 1.1f, 45); Object.DestroyImmediate(dur); Object.DestroyImmediate(me);
                foreach (var l in Object.FindFirstObjectByType<LampRow>().Lamps) if (l.Group == "power") { if (l.Light) l.Light.enabled = true; if (l.Glow) l.Glow.SetActive(true); } float end = m.Crowd.Length - 14; Line(end); foreach (var x in m.Crowd.People) x.rotation *= Quaternion.Euler(82, 0, 0); p0 = m.Crowd.On(end, out d0); dur = Dur(p0, d0);
                void Stand(PasuWatch w, Vector3 at, Vector3 look, Material on) { w.gameObject.SetActive(true); w.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); foreach (var r in w.Plates) r.sharedMaterial = on; w.Glow.enabled = true; w.Glow.intensity = on == m.Red ? 0.8f : 2.5f; w.Glow.color = on == m.Red ? new Color(1, 0.25f, 0.16f) : new Color(0.85f, 0.94f, 1); }
                Stand(m.Pasu[0], Mission08.PostA, Mission08.Front, m.Red); Stand(m.Pasu[1], Mission08.PostB, Mission08.Front, m.Red); me = Put("B1", Mission08.Front, 90); Shoot("m08_front", new Vector3(3, 6.4f, -2.5f), new Vector3(38, 3, 0), 60); Shoot("m08_pasu", Mission08.PostA + new Vector3(-7, 3.4f, -2.4f), m.Pasu[0].transform.position + Vector3.up * 3.1f, 42); Shoot("m08_dome", m.Pasu[0].Glow.transform.position + m.Pasu[0].transform.forward * 3 + m.Pasu[0].transform.right, m.Pasu[0].Glow.transform.parent.position, 34); Shoot("m08_line", new Vector3(30, 7, 6), new Vector3(-4, 1, 6), 60);
                Stand(m.Pasu[2], Mission08.PostC, new Vector3(0, 0, 30), m.White); me.transform.SetPositionAndRotation(Mission08.KayaAt, Quaternion.Euler(0, 62, 0)); m.Truck.gameObject.SetActive(true); foreach (var x in m.Crowd.People) x.rotation = Quaternion.identity; m.Pasu[2].transform.rotation = Quaternion.Euler(0, 250, 0); foreach (var s in Mission08.Gate(m.Pasu[2].transform, me.transform, m.Truck)) Shoot("m08_gate_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
    }
}
