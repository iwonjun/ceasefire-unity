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
        /// <summary>파수가 서 있던 임시 격납고. 길가 정비동의 앞벽에 붙여 짓는다. 문은 +Z 쪽이고 원점은 바닥 한가운데다</summary>
        static SlideDoor Shed(Transform parent, Material frame, Material yellow, Material lit)
        {
            const float W = 14.6f, D = 6.4f, H = 6.1f, Open = 12.6f, Top = 5.3f; Material wall = StageMat("Shed_Wall", new Color(0.17f, 0.2f, 0.19f), 0.3f, 0.35f), leaf = StageMat("Shed_Door", new Color(0.24f, 0.255f, 0.25f), 0.36f, 0.45f), rust = StageMat("Shed_Rust", new Color(0.2f, 0.11f, 0.065f), 0.16f, 0.2f), pit = StageMat("Shed_Inside", new Color(0.03f, 0.033f, 0.036f), 0.2f, 0.1f);
            var t = new GameObject("Shed").transform; t.SetParent(parent, false); GameObject B(string n, Transform on, float x, float y, float z, float w, float h, float d, Material m) => Shape(PrimitiveType.Cube, n, on, new Vector3(x, y, z), new Vector3(w, h, d), m);
            void Solid(float x, float y, float z, float w, float h, float d) { var g = new GameObject("Wall"); g.layer = Layers.World; g.transform.SetParent(t, false); g.transform.localPosition = new Vector3(x, y, z); g.AddComponent<BoxCollider>().size = new Vector3(w, h, d); }
            foreach (int s in new[] { -1, 1 }) { B("Side", t, s * (W / 2 - 0.15f), H / 2, 0, 0.3f, H, D, wall); Solid(s * (W / 2 - 0.15f), H / 2, 0, 0.3f, H, D); B("Jamb", t, s * (Open / 2 + 0.42f), H / 2, D / 2 - 0.1f, 0.85f, H, 0.42f, wall); B("Post", t, s * (Open / 2 + 0.1f), Top / 2, D / 2 + 0.16f, 0.24f, Top, 0.16f, yellow); for (int i = 0; i < 9; i++) B("Rib", t, s * (W / 2 + 0.03f), H / 2, -D / 2 + 0.4f + i * 0.7f, 0.08f, H - 0.3f, 0.16f, wall); }
            B("Roof", t, 0, H + 0.12f, 0.15f, W + 0.7f, 0.26f, D + 0.9f, wall); Solid(0, H + 0.12f, 0.15f, W + 0.7f, 0.26f, D + 0.9f); B("Gutter", t, 0, H - 0.06f, D / 2 + 0.52f, W + 0.7f, 0.2f, 0.18f, rust); B("Lintel", t, 0, (H + Top) / 2, D / 2 - 0.1f, Open + 0.4f, H - Top, 0.42f, wall); B("Track", t, 0, Top + 0.12f, D / 2 + 0.3f, W + 9, 0.2f, 0.24f, frame); B("Back", t, 0, H / 2, -D / 2 + 0.55f, W, H, 0.12f, pit); B("Ground", t, 0, 0.015f, 0, W - 0.6f, 0.03f, D, pit);
            for (int i = 0; i < 5; i++) B("Beam", t, 0, H - 0.2f, -D / 2 + 0.7f + i * 1.3f, W - 0.6f, 0.2f, 0.16f, frame); for (int i = 0; i < 12; i++) Shape(PrimitiveType.Cube, "Stripe", t, new Vector3(-6 + i * 1.09f, Top + 0.42f, D / 2 + 0.13f), new Vector3(0.36f, 0.34f, 0.03f), i % 2 == 0 ? yellow : pit, Quaternion.Euler(0, 0, -28), false);
            var door = t.gameObject.AddComponent<SlideDoor>(); door.Slide = Open / 2 - 0.55f; door.Leaves = new[] { -1, 1 }.Select(s =>
            {
                var l = new GameObject("Leaf").transform; l.SetParent(t, false); l.localPosition = new Vector3(s * Open / 4, 0, D / 2 + 0.3f); float w = Open / 2 + 0.02f; B("Panel", l, 0, Top / 2, 0, w, Top - 0.08f, 0.1f, leaf); for (int i = 0; i < 14; i++) B("Rib", l, -w / 2 + 0.24f + i * 0.45f, Top / 2, 0.07f, 0.13f, Top - 0.5f, 0.07f, leaf); foreach (float y in new[] { 0.24f, Top / 2, Top - 0.22f }) B("Bar", l, 0, y, 0.09f, w, 0.22f, 0.1f, frame); B("Brace", l, 0, Top / 2, 0.1f, 0.18f, Top - 0.3f, 0.09f, frame); B("Edge", l, -s * (w / 2 - 0.09f), Top / 2, 0.1f, 0.18f, Top - 0.1f, 0.12f, yellow); B("Rust", l, s * 0.6f, 0.62f, 0.058f, w - 1.6f, 0.5f, 0.02f, rust); foreach (int k in new[] { -1, 1 }) Shape(PrimitiveType.Cylinder, "Wheel", l, new Vector3(k * w * 0.36f, Top + 0.1f, 0.12f), new Vector3(0.3f, 0.06f, 0.3f), rust, Quaternion.Euler(90, 0, 0)); return l;
            }).ToArray();
            var block = new GameObject("Block"); block.layer = Layers.PlayerWall; block.transform.SetParent(t, false); block.transform.localPosition = new Vector3(0, 3, D / 2 + 0.3f); var c = block.AddComponent<BoxCollider>(); c.size = new Vector3(Open, 6, 0.5f); door.Block = c;
            var glow = new GameObject("Inside").AddComponent<Light>(); glow.transform.SetParent(t, false); glow.transform.localPosition = new Vector3(0, 5.4f, -2.2f); glow.type = LightType.Point; glow.color = new Color(1, 0.62f, 0.4f); glow.range = 10; glow.intensity = 9; Shape(PrimitiveType.Cube, "Bulb", t, new Vector3(0, 5.75f, -2.2f), new Vector3(1.4f, 0.09f, 0.16f), lit, null, false);
            foreach (int s in new[] { -1, 1 }) { var l = Beam(t, new Vector3(s * 5.6f, H + 0.9f, D / 2 + 1.1f), 62, 180, 90, false); l.range = 13; l.spotAngle = 96; Shape(PrimitiveType.Cube, "Lamp", t, new Vector3(s * 5.6f, H + 0.75f, D / 2 + 0.95f), new Vector3(0.5f, 0.22f, 0.36f), lit, null, false); B("Arm", t, s * 5.6f, H + 0.6f, D / 2 + 0.5f, 0.09f, 0.09f, 0.9f, frame); } return door;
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
            m.Shed = Shed(m.transform, frame, yellow, lit); m.Shed.transform.SetPositionAndRotation(new Vector3(68, 0, 9.5f), Quaternion.Euler(0, 180, 0)); Physics.SyncTransforms(); if (Physics.Raycast(new Vector3(68, 3, 9.5f), Vector3.down, out var floor, 6, Layers.WorldMask)) m.Shed.transform.position = floor.point; // 길 북쪽 정비동의 앞벽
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
                foreach (var l in Object.FindFirstObjectByType<LampRow>().Lamps) if (l.Group == "power") { if (l.Light) l.Light.enabled = true; if (l.Glow) l.Glow.SetActive(true); } float end = m.Crowd.Length - 14; Line(end); { var sh = Mission08.ShedShot(m.Shed.transform); Shoot("m08_shed_shut", sh.From, sh.To, sh.Fov); var was = m.Pasu.Select(p => (p.transform.position, p.transform.rotation)).ToArray(); m.Shed.SendMessage("Awake"); m.Shed.Set(1); for (int i = 0; i < 3; i++) { var p = m.Pasu[i]; p.gameObject.SetActive(true); p.transform.SetPositionAndRotation(m.Shed.transform.TransformPoint(Mission08.Berth(i)), m.Shed.transform.rotation); foreach (var r in p.Plates) r.sharedMaterial = m.Red; p.Glow.enabled = true; p.Glow.intensity = 0.8f; p.Glow.color = new Color(1, 0.25f, 0.16f); } Shoot("m08_shed_open", sh.From + sh.Drift, sh.To, sh.Fov); Shoot("m08_shed_road", new Vector3(30, 5, -3), new Vector3(68, 3, 7), 50); for (int i = 0; i < 3; i++) { m.Pasu[i].transform.SetPositionAndRotation(was[i].Item1, was[i].Item2); m.Pasu[i].gameObject.SetActive(false); } } foreach (var x in m.Crowd.People) x.rotation *= Quaternion.Euler(82, 0, 0); p0 = m.Crowd.On(end, out d0); dur = Dur(p0, d0);
                void Stand(PasuWatch w, Vector3 at, Vector3 look, Material on) { w.gameObject.SetActive(true); w.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at)); foreach (var r in w.Plates) r.sharedMaterial = on; w.Glow.enabled = true; w.Glow.intensity = on == m.Red ? 0.8f : 2.5f; w.Glow.color = on == m.Red ? new Color(1, 0.25f, 0.16f) : new Color(0.85f, 0.94f, 1); }
                Stand(m.Pasu[0], Mission08.PostA, Mission08.Front, m.Red); Stand(m.Pasu[1], Mission08.PostB, Mission08.Front, m.Red); me = Put("B1", Mission08.Front, 90); Shoot("m08_front", new Vector3(3, 6.4f, -2.5f), new Vector3(38, 3, 0), 60); Shoot("m08_pasu", Mission08.PostA + new Vector3(-7, 3.4f, -2.4f), m.Pasu[0].transform.position + Vector3.up * 3.1f, 42); Shoot("m08_dome", m.Pasu[0].Glow.transform.position + m.Pasu[0].transform.forward * 3 + m.Pasu[0].transform.right, m.Pasu[0].Glow.transform.parent.position, 34); Shoot("m08_line", new Vector3(30, 7, 6), new Vector3(-4, 1, 6), 60);
                Stand(m.Pasu[2], Mission08.PostC, new Vector3(0, 0, 30), m.White); me.transform.SetPositionAndRotation(Mission08.KayaAt, Quaternion.Euler(0, 62, 0)); m.Truck.gameObject.SetActive(true); foreach (var x in m.Crowd.People) x.rotation = Quaternion.identity; m.Pasu[2].transform.rotation = Quaternion.Euler(0, 250, 0); foreach (var s in Mission08.Gate(m.Pasu[2].transform, me.transform, m.Truck)) Shoot("m08_gate_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
    }
}
