using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>
    /// 7번 미션에 필요한 것: 복구 보행기의 운전석, 작업등, 파수의 임시 머리, 그리고 City_M07에만 놓는 임무 물건.
    /// 여기서 만든 재질과 메시는 작아서 Git에 넣는다(Assets/Game/Stage). 맵 생성기의 배치표는 그대로 둔다.
    /// </summary>
    public static partial class ContentBuilder
    {
        const string StageRoot = "Assets/Game/Stage";
        static Material StageMat(string name, Color c, float smooth, float metal, float glow = 0)
        {
            Directory.CreateDirectory(StageRoot); string path = $"{StageRoot}/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); if (glow > 0) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", c * glow); } EditorUtility.SetDirty(m); return m;
        }
        /// <summary>얇은 육각판. 반지름과 두께가 1이다</summary>
        static Mesh Hex()
        {
            string path = $"{StageRoot}/Hex.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (m) return m; m = new Mesh { name = "Hex" }; var v = new List<Vector3>(); var f = new List<int>();
            Vector3 P(int i, float r, float z) { float a = i * Mathf.PI / 3; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int n = v.Count; v.AddRange(new[] { a, b, c, d }); f.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 }); }
            for (int i = 0; i < 6; i++) { int n = v.Count; v.AddRange(new[] { new Vector3(0, 0, 1), P(i, 0.9f, 1), P(i + 1, 0.9f, 1) }); f.AddRange(new[] { n, n + 1, n + 2 }); Quad(P(i, 0.9f, 1), P(i, 1, 0), P(i + 1, 1, 0), P(i + 1, 0.9f, 1)); } // 앞면(+Z)과 비스듬한 옆면
            m.SetVertices(v); m.SetTriangles(f, 0); m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, path); return m;
        }
        static GameObject Shape(PrimitiveType kind, string name, Transform parent, Vector3 at, Vector3 size, Material m, Quaternion? turn = null, bool shadow = true)
        {
            var g = GameObject.CreatePrimitive(kind); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = turn ?? Quaternion.identity; g.transform.localScale = size; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off; return g;
        }
        static Light Beam(Transform parent, Vector3 at, float pitch, float yaw, float power, bool shadow)
        {
            var l = new GameObject("Beam").AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.localPosition = at; l.transform.localRotation = Quaternion.Euler(pitch, yaw, 0); l.type = LightType.Spot; l.spotAngle = 66; l.innerSpotAngle = 24; l.range = 52; l.intensity = power; l.color = new Color(1, 0.93f, 0.8f); l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.9f; return l;
        }
        static Cockpit Cab(Material frame, Material yellow, Material tape, Material lit, Material dark)
        {
            // 원점이 눈이다. 앞이 트여 있고 계기판이 화면 아래에 걸린다
            var t = new GameObject("Cab").transform; var cab = t.gameObject.AddComponent<Cockpit>(); GameObject B(string n, float x, float y, float z, float w, float h, float d, Material m, float rx = 0, float ry = 0, float rz = 0) => Shape(PrimitiveType.Cube, n, t, new Vector3(x, y, z), new Vector3(w, h, d), m, Quaternion.Euler(rx, ry, rz), false);
            foreach (int s in new[] { -1, 1 })
            {
                B("Pillar", s * 0.8f, 0.05f, 0.86f, 0.07f, 1.5f, 0.09f, yellow, 0, 0, s * 4); B("PillarIn", s * 0.755f, 0.05f, 0.84f, 0.02f, 1.5f, 0.05f, frame, 0, 0, s * 4); B("Sill", s * 0.92f, -0.5f, 0.2f, 0.1f, 0.09f, 1.5f, yellow); B("Rail", s * 0.92f, 0.76f, 0.1f, 0.06f, 0.06f, 1.6f, frame); B("Brace", s * 0.9f, 0.2f, -0.55f, 0.06f, 1.5f, 0.06f, frame, 14);
                B("Grip", s * 0.34f, -0.5f, 0.5f, 0.05f, 0.2f, 0.05f, dark, -12); B("Boot", s * 0.34f, -0.63f, 0.48f, 0.13f, 0.08f, 0.13f, frame); B("Bolt", s * 0.62f, -0.405f, 0.715f, 0.03f, 0.015f, 0.03f, frame, -20);
            }
            B("Roof", 0, 0.78f, 0.88f, 1.78f, 0.09f, 0.1f, yellow); B("RoofIn", 0, 0.725f, 0.86f, 1.6f, 0.02f, 0.05f, frame); var dash = B("Dash", 0, -0.44f, 0.86f, 1.62f, 0.05f, 0.34f, frame, -20).transform; B("DashFace", 0, -0.66f, 0.76f, 1.62f, 0.4f, 0.04f, frame, 8); B("Lip", 0, -0.375f, 1.02f, 1.62f, 0.035f, 0.03f, yellow, -20);
            GameObject On(string n, float x, float z, float w, float h, float d, Material m, PrimitiveType kind = PrimitiveType.Cube) => Shape(kind, n, t, new Vector3(x, -0.44f, 0.86f) + Quaternion.Euler(-20, 0, 0) * new Vector3(0, 0.025f + h / 2, z), new Vector3(w, kind == PrimitiveType.Cylinder ? h / 2 : h, d), m, Quaternion.Euler(-20, 0, 0), false);
            foreach (float x in new[] { 0.06f, 0.2f, 0.34f }) { On("Rim", x, 0.03f, 0.115f, 0.03f, 0.115f, dark, PrimitiveType.Cylinder); On("Dial", x, 0.03f, 0.092f, 0.034f, 0.092f, tape, PrimitiveType.Cylinder); On("Needle", x, 0.03f, 0.008f, 0.04f, 0.075f, dark).transform.Rotate(0, x * 330, 0, Space.Self); }
            for (int i = 0; i < 5; i++) On("Switch", 0.47f + 0.045f * i, 0.04f - 0.01f * (i % 2), 0.016f, 0.035f, 0.016f, i == 1 ? lit : yellow); On("Box", -0.5f, 0.02f, 0.2f, 0.07f, 0.15f, dark); On("BoxTape", -0.5f, 0.02f, 0.06f, 0.074f, 0.156f, tape); // 기록 장치. 6번에서 사라지지 않고 남아 있던 그 상자다
            cab.Note = On("Note", -0.23f, 0.0f, 0.235f, 0.004f, 0.135f, tape).transform; cab.Note.Rotate(0, -7, 0, Space.Self); var face = new GameObject("NoteFace").transform; face.SetParent(t, false); face.SetPositionAndRotation(cab.Note.position, cab.Note.rotation); cab.Note = face; // 글씨는 크기가 1인 자리에 붙인다
            Transform Rod(string n, params (Vector3 At, float W, float H, Material M)[] bars) { var r = new GameObject(n).transform; r.SetParent(t, false); foreach (var b in bars) Shape(PrimitiveType.Cube, "Bar", r, b.At + Vector3.forward * 0.5f, new Vector3(b.W, b.H, 1), b.M, null, false); return r; }
            cab.Boom = Rod("Boom", (new Vector3(0, 0.07f, 0), 0.13f, 0.05f, yellow), (new Vector3(-0.05f, -0.05f, 0), 0.04f, 0.04f, yellow), (new Vector3(0.05f, -0.05f, 0), 0.04f, 0.04f, yellow)); cab.Cable = Rod("Cable", (Vector3.zero, 0.035f, 0.035f, dark));
            var lamp = new GameObject("Lamp").AddComponent<WorkLamp>(); lamp.transform.SetParent(t, false); lamp.Lights = new[] { Beam(lamp.transform, new Vector3(-1.15f, 1.05f, 0.9f), 9, -5, 420, true), Beam(lamp.transform, new Vector3(1.15f, 1.05f, 0.9f), 9, 5, 420, false) }; lamp.Lenses = Array.Empty<Renderer>(); lamp.Lit = lit; lamp.Dark = dark; cab.Lamp = lamp; t.gameObject.SetActive(false); return cab;
        }
        /// <summary>동료의 보행기에 다는 둥근 작업등 두 개</summary>
        static GameObject MateLamp(Material yellow, Material lit, Material dark)
        {
            var t = new GameObject("MateLamp").transform; var w = t.gameObject.AddComponent<WorkLamp>(); w.Lit = lit; w.Dark = dark; var lens = new List<Renderer>(); var beams = new List<Light>();
            foreach (int s in new[] { -1, 1 }) { var at = new Vector3(s * 0.72f, 4.42f, 0.55f); var up = Quaternion.Euler(96, 0, 0); Shape(PrimitiveType.Cylinder, "Can", t, at, new Vector3(0.34f, 0.12f, 0.34f), yellow, up); lens.Add(Shape(PrimitiveType.Cylinder, "Lens", t, at + new Vector3(0, -0.01f, 0.115f), new Vector3(0.28f, 0.02f, 0.28f), lit, up, false).GetComponent<Renderer>()); Shape(PrimitiveType.Cube, "Leg", t, at + new Vector3(0, -0.24f, -0.03f), new Vector3(0.09f, 0.3f, 0.09f), dark); beams.Add(Beam(t, at + new Vector3(0, 0, 0.2f), 10, s * 5, 230, false)); }
            w.Lights = beams.ToArray(); w.Lenses = lens.ToArray(); t.gameObject.SetActive(false); return t.gameObject;
        }
        /// <param name="fight">움직이고 맞는 파수. 아니면 길목에 서 있기만 한다</param>
        static PasuWatch Pasu(MapMarkers.Spot spot, Material shell, Material on, Material off, bool fight = false)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/B1.prefab")); g.name = "Pasu"; g.transform.SetPositionAndRotation(new Vector3(spot.At.x, 0.02f, spot.At.z), Quaternion.Euler(0, fight ? spot.Yaw : 215, 0)); g.GetComponent<CharacterController>().enabled = false; foreach (var l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;
            // 전기가 끊겨 있다. 빛나던 곳은 검게 둔다
            Material Out(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{n}.mat"); Material glow = Out("Mech_B1_Glow_Cyan__Walker"), lens = Out("Mech_B1_Lens__Walker"); if (!fight) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => m.name.Contains("_Glow") ? glow : m.name.Contains("_Lens") ? lens : m).ToArray();
            var rig = g.GetComponent<MechRig>(); var head = rig["Head"]; var old = head.GetComponentsInChildren<Renderer>(true); var b = old[0].bounds; foreach (var r in old) { b.Encapsulate(r.bounds); r.enabled = false; }
            var dome = new GameObject("Dome").transform; dome.SetParent(head, true); dome.SetPositionAndRotation(new Vector3(b.center.x, b.min.y + 0.36f, b.center.z), g.transform.rotation); const float R = 0.58f; Shape(PrimitiveType.Sphere, "Shell", dome, Vector3.zero, Vector3.one * R * 2, shell); Shape(PrimitiveType.Cylinder, "Collar", dome, new Vector3(0, -0.4f, 0), new Vector3(1.0f, 0.1f, 1.0f), shell);
            var p = g.AddComponent<PasuWatch>(); var plates = new List<Renderer>(); for (int ring = 0; ring <= 4; ring++) for (int i = 0; i < Mathf.Max(1, ring * 6); i++)
            {
                float a = ring * 23.5f, turn = ring == 0 ? 0 : i * 60f / ring; var dir = Quaternion.Euler(0, 0, turn) * Quaternion.Euler(-a, 0, 0) * Vector3.forward; if (dir.y < -0.45f) continue; var h = new GameObject("Plate"); h.transform.SetParent(dome, false); h.transform.localPosition = dir * (R - 0.012f); h.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up); h.transform.localScale = new Vector3(0.118f, 0.118f, 0.03f); h.AddComponent<MeshFilter>().sharedMesh = Hex(); var r = h.AddComponent<MeshRenderer>(); r.sharedMaterial = off; r.shadowCastingMode = ShadowCastingMode.Off; plates.Add(r);
            }
            p.Plates = plates.ToArray(); p.Lit = on; p.Dark = off; var light = new GameObject("Glow").AddComponent<Light>(); light.transform.SetParent(dome, false); light.transform.localPosition = new Vector3(0, 0.05f, 0.95f); light.type = LightType.Point; light.range = 7; light.intensity = 2.5f; light.color = new Color(0.85f, 0.94f, 1); light.enabled = false; p.Glow = light;
            if (fight) { foreach (var a in rig.Areas) if (a.Zone == Zone.Head && a.Box is BoxCollider hb) { hb.center = hb.transform.InverseTransformPoint(dome.position); var k = hb.transform.lossyScale; hb.size = new Vector3(1.3f / k.x, 1.3f / k.y, 1.3f / k.z); } return p; }
            var block = new GameObject("Block"); block.layer = Layers.World; block.transform.SetParent(g.transform, false); var box = block.AddComponent<BoxCollider>(); box.center = new Vector3(0, 2.2f, 0); box.size = new Vector3(3, 4.4f, 2.8f); return p;
        }
        /// <summary>사람 모형이 없어서 등불로 사람이 있는 자리를 알린다</summary>
        static Transform Lantern(string name, Vector3 at, Material frame, Material lit)
        {
            var t = new GameObject(name).transform; t.position = at; Shape(PrimitiveType.Cube, "Base", t, new Vector3(0, 0.03f, 0), new Vector3(0.2f, 0.05f, 0.2f), frame); Shape(PrimitiveType.Cube, "Glass", t, new Vector3(0, 0.17f, 0), new Vector3(0.13f, 0.2f, 0.13f), lit, null, false); Shape(PrimitiveType.Cube, "Cap", t, new Vector3(0, 0.3f, 0), new Vector3(0.19f, 0.05f, 0.19f), frame); var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = new Vector3(0, 0.6f, 0); l.type = LightType.Point; l.color = new Color(1, 0.72f, 0.38f); l.range = 8; l.intensity = 7; return t;
        }
        static void OctoberMission(Transform root)
        {
            Material frame = StageMat("Cab_Frame", new Color(0.075f, 0.08f, 0.085f), 0.42f, 0.6f), yellow = StageMat("Cab_Yellow", new Color(0.52f, 0.36f, 0.08f), 0.32f, 0.2f), tape = StageMat("Cab_Tape", new Color(0.86f, 0.7f, 0.2f), 0.2f, 0), lit = StageMat("Lamp_On", new Color(1, 0.92f, 0.76f), 0.5f, 0, 5), dark = StageMat("Lamp_Off", new Color(0.03f, 0.032f, 0.035f), 0.55f, 0.2f), shell = StageMat("Pasu_Shell", new Color(0.05f, 0.055f, 0.06f), 0.5f, 0.6f), off = StageMat("Pasu_Off", new Color(0.13f, 0.145f, 0.155f), 0.72f, 0.4f), on = StageMat("Pasu_On", new Color(0.8f, 0.92f, 1), 0.6f, 0, 1.7f), skin = StageMat("Hand", new Color(0.78f, 0.56f, 0.44f), 0.25f, 0, 0.12f), frost = StageMat("Frost", new Color(0.52f, 0.58f, 0.63f), 0.12f, 0);
            var spots = root.GetComponent<MapMarkers>(); var m = new GameObject("Mission").AddComponent<Mission07>(); m.Cab = Cab(frame, yellow, tape, lit, dark); m.MateLamp = MateLamp(yellow, lit, dark); m.Pasu = Pasu(spots.One("pasu"), shell, on, off);
            // 6번과 같은 까닭으로 매점과 방벽을 비킨다. 표지판을 내려놓을 담 밑의 짐도 옮긴다
            Shift(root, "CTY_Kiosk", Rbx.Point(-18, 0, -14), new Vector3(-8.4f, 0, -31), 3); Shift(root, "CTY_Barrier", Rbx.Point(20, 0, -16), new Vector3(10.4f, 0, 10.6f), 2); Shift(root, "CTY_Luggage", new Vector3(-33, 0, -7), new Vector3(-27, 0, -12.6f), 1);
            // 어머니가 카야를 밀어 넣을 벽을 스위치 옆으로 옮긴다. 원래 자리는 스위치에서 20m나 떨어져 있다
            var by = new Vector3(5, 0, -25.4f); foreach (float z in new[] { 10, 12.5f, 7.6f }) Shift(root, z == 10 ? "CTY_SlitWall" : "slitwall", new Vector3(121.5f, 0, z), new Vector3(121.5f, 0, z) + by, 1);
            // 표지판을 남쪽으로 조금 당긴다. 그래야 북쪽은 세워 둔 차가, 남쪽은 가로등이 막아 버스가 옆으로 빠져나갈 틈이 없다
            root.Find("Movers/sign").position += new Vector3(0, 0, -2.4f);
            // 버스는 보행기 뒤에서 동쪽을 보고 기다린다
            var bus = root.Find("Movers/bus"); bus.position = new Vector3(Mission07.BusFrom.x, bus.position.y, Mission07.BusFrom.z); foreach (Transform c in bus) { c.localPosition = new Vector3(0, c.localPosition.y, 0); c.localRotation = Quaternion.Euler(0, 90, 0); }
            var glass = bus.GetComponentsInChildren<MeshFilter>().First(f => f.name == "CTY_Bus_A").transform; var hand = new GameObject("Hand").transform; var window = new GameObject("Window").transform; window.SetParent(glass, false); window.localPosition = new Vector3(2.13f, 3.15f, 1.62f); window.localRotation = Quaternion.Euler(0, -90, 0); Shape(PrimitiveType.Cube, "Frost", window, new Vector3(0, 0, 0.012f), new Vector3(1.05f, 0.72f, 0.02f), frost, null, false); hand.SetParent(window, false); hand.localRotation = Quaternion.Euler(0, 0, 9); hand.localScale = Vector3.one * 1.5f; // 창문에 댄 아이의 손바닥. 창은 밖에서 -Z 쪽으로 본다
            Shape(PrimitiveType.Sphere, "Palm", hand, Vector3.zero, new Vector3(0.088f, 0.095f, 0.02f), skin, null, false); for (int i = 0; i < 4; i++) { float a = (i - 1.5f) * -13; Shape(PrimitiveType.Capsule, "Finger", hand, Quaternion.Euler(0, 0, a) * new Vector3(0, 0.082f - Mathf.Abs(i - 1.4f) * 0.006f, 0), new Vector3(0.018f, 0.034f, 0.016f), skin, Quaternion.Euler(0, 0, a), false); } Shape(PrimitiveType.Capsule, "Thumb", hand, new Vector3(-0.055f, 0.008f, 0), new Vector3(0.019f, 0.028f, 0.016f), skin, Quaternion.Euler(0, 0, 52), false); m.Hand = hand;
            // 스위치 손잡이: 방향이 있는 축 밑에 넣어 한 각도로만 돌린다
            var lever = root.Find("Movers/lever").GetComponentsInChildren<MeshFilter>().First().transform; var axis = new GameObject("Axis").transform; axis.SetParent(lever.parent, false); axis.SetPositionAndRotation(lever.position, lever.rotation); lever.SetParent(axis, true); m.Lever = lever; m.Sign = root.Find("Movers/sign");
            var alarm = new GameObject("Alarm").transform; alarm.position = new Vector3(133.62f, 5.75f, -9); alarm.rotation = Quaternion.Euler(0, 90, 0); Shape(PrimitiveType.Cube, "Panel", alarm, new Vector3(0, 0, 0.07f), new Vector3(2.4f, 0.52f, 0.12f), dark); m.Alarm = alarm;
            Lantern("Lantern_Laundry", new Vector3(-95, 0.27f, -13.9f), frame, lit); m.Mano = Lantern("Lantern_Mano", new Vector3(40.6f, 0.27f, -13.7f), frame, lit); foreach (var (n, x, z) in new[] { ("Lantern_Laundry", -95f, -13.9f), ("Lantern_Mano", 40.6f, -13.7f) }) if (Physics.Raycast(new Vector3(x, 2, z), Vector3.down, out var h, 4)) GameObject.Find(n).transform.position = h.point;
            // 자리표도 바뀐 길에 맞춘다
            var list = spots.Spots.Where(s => s.Name != "busroute").ToList(); foreach (var p in new[] { new Vector3(-104, 0, 3.4f), new Vector3(-60, 0, 2), new Vector3(-29, 0, 2.5f), new Vector3(28, 0, 5), new Vector3(70, 0, 1), Mission07.BusGoal }) list.Add(new MapMarkers.Spot { Name = "busroute", At = p, Yaw = 90 });
            for (int i = 0; i < list.Count; i++) { var s = list[i]; if (s.Name == "bus") s.At = new Vector3(Mission07.BusFrom.x, s.At.y, Mission07.BusFrom.z); if (s.Name == "wall") s.At = new Vector3(Mission07.Behind.x, s.At.y, Mission07.Behind.z); list[i] = s; } spots.Spots = list.ToArray();
        }
        /// <summary>새로 만든 소리를 자산 목록에 넣는다. 다른 것은 다시 만들지 않는다</summary>
        [MenuItem("Ceasefire/소리 목록만 고치기")]
        public static void SoundList()
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset"); a.Clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Game/Audio" }).Select(AssetDatabase.GUIDToAssetPath).Select(p => new GameAssets.NamedClip { Name = Path.GetFileNameWithoutExtension(p), Asset = AssetDatabase.LoadAssetAtPath<AudioClip>(p) }).ToArray(); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); Debug.Log($"[CF] 소리 {a.Clips.Length}개");
        }
        /// <summary>소리 목록을 고치고 City_M07을 다시 만든다</summary>
        public static void October() { SoundList(); BuildFields("City_M07"); Scenes.Mirrors(); AssetDatabase.SaveAssets(); }
    }

    public static partial class Snapshot
    {
        /// <summary>7번 미션의 장면을 운전석에서 본 모습으로 찍는다. 게임은 실행하지 않는다</summary>
        public static void October()
        {
            try
            {
                Prepare(); EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/City_M07.unity"); Object.FindFirstObjectByType<MapWeather>().Apply(); Probe(); var m = Object.FindFirstObjectByType<Mission07>(); var cab = m.Cab.transform; m.Cab.gameObject.SetActive(true); m.Lever.localRotation = Quaternion.Euler(104, 0, 0); var from = m.Sign.position; var turn = m.Sign.rotation; Physics.SyncTransforms();
                var note = Ui.Sign(m.Cab.Note, "3반 6호. 카야 것.\n손대지 말 것.", 44, new Color(0.09f, 0.075f, 0.05f), new Vector2(420, 230), 0.00052f); note.transform.parent.localPosition = new Vector3(0, 0.006f, 0); note.transform.parent.localRotation = Quaternion.Euler(90, 0, 0); Ui.Sign(m.Alarm, "식별 신호 없음", 64, new Color(1, 0.16f, 0.1f), new Vector2(640, 110), 0.0032f);
                void Rod(Transform t, Vector3 a, Vector3 b) { t.SetPositionAndRotation(a, Quaternion.LookRotation(b - a)); t.localScale = new Vector3(1, 1, (b - a).magnitude); }
                void Eye(string name, Vector3 at, float body, float yaw, float pitch, float fov = Cockpit.Fov, float roll = 0, Vector3? grip = null) { cab.SetPositionAndRotation(at + Vector3.up * 3.3f, Quaternion.Euler(0, body, roll)); cab.position += cab.forward * 0.55f; Physics.SyncTransforms(); m.Cab.Lamp.Dim(m.Cab.Near()); var tip = grip.HasValue ? grip.Value + Vector3.up * 3.4f : cab.TransformPoint(Cockpit.Stowed); Rod(m.Cab.Boom, cab.TransformPoint(1.25f, 0.42f, 0.5f), tip); Rod(m.Cab.Cable, tip, grip ?? tip + Vector3.down * 0.9f); Look7(name, cab.position, Quaternion.Euler(-pitch, yaw, roll), fov); }
                GameObject Mate(Vector3 at, float yaw) { var g = Put("Walker_Old", at, yaw); var l = Object.Instantiate(m.MateLamp, g.transform); l.SetActive(true); return g; }
                var start = MapSpot("start"); var mother = Mate(start + new Vector3(4, 0.1f, -5), 90); Eye("start", start, 90, 90, -2); Eye("start_mother", start, 90, 128, -1); Eye("start_down", start, 90, 84, -26); Eye("start_back", start, 90, 180, 0, 75); Look7("note", cab.TransformPoint(-0.16f, -0.02f, 0.22f), Quaternion.LookRotation(m.Cab.Note.position - cab.TransformPoint(-0.16f, -0.02f, 0.22f)), 40); Object.DestroyImmediate(mother);
                var spot = Mission07.SignSpot; Eye("sign", spot, 90, 92, -6); for (int i = 1; i <= 2; i++) { float k = i * 0.5f; var (p, q) = Mission07.SignPose(from, turn, k); m.Sign.SetPositionAndRotation(p + Vector3.up * (i == 1 ? 1.4f : 0), q); if (i == 1) Eye("sign_lift", spot, 115, 115, -4, 62, 0, m.Sign.TransformPoint(2.6f, 1.9f, 0)); else Eye("sign_done", spot, 125, 125, -6); }
                var bus = GameObject.Find("Map").transform.Find("Movers/bus"); var was = bus.position; bus.position = new Vector3(-54, bus.position.y, 1.6f); bus.localScale = Vector3.one * Bus.Size; Eye("bus", Mission07.Aside, 5, 5, 0); Look7("hand", cab.position, Quaternion.LookRotation(m.Hand.position - cab.position), 20); bus.localScale = Vector3.one; bus.position = was;
                Eye("mano", new Vector3(28, 0, 0), 90, 130, -4); var pasu = m.Pasu; Eye("pasu", new Vector3(50, 0, 0), 90, 60, 2); Eye("pasu_side", new Vector3(58, 0, 1), 28, 28, 3, 36);
                mother = Mate(new Vector3(127.2f, 0.4f, -2.6f), 150); Eye("yard", Mission07.Yard, 90, 95, 0); Look7("warn", cab.position, Quaternion.LookRotation(m.Alarm.position - cab.position), 24); Look7("lever", cab.position, Quaternion.LookRotation(m.Lever.position + Vector3.up * 0.3f - cab.position), 22); Look7("mother", cab.position, Quaternion.LookRotation(mother.transform.position + Vector3.up * 3.5f - cab.position), 38); Object.DestroyImmediate(mother);
                var stand = Mission07.SwitchSpot; Eye("switch", stand, 92, 92, -8); foreach (var l in Object.FindFirstObjectByType<LampRow>().Lamps) { l.Light.enabled = true; l.Glow.SetActive(true); } Eye("lit", stand, 278, 278, 1, 46); foreach (var p in pasu.Plates) p.sharedMaterial = pasu.Lit; pasu.Glow.enabled = true; Look7("pasu_far", cab.position, Quaternion.LookRotation(pasu.Glow.transform.position - cab.position), 13); Eye("pasu_on", new Vector3(58, 0, 1), 28, 28, 3, 30);
                var f = new GameObject("Flash").AddComponent<Light>(); f.type = LightType.Point; f.color = new Color(0.92f, 0.96f, 1); f.range = 34; f.intensity = 700; f.shadows = LightShadows.Hard; f.transform.position = new Vector3(121, 3.6f, -15); Eye("flash", Mission07.Behind, 270, 270, 0, 58, 21); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
        static Vector3 MapSpot(string n) => Object.FindFirstObjectByType<MapMarkers>().Spots.First(s => s.Name == n).At;
        static void Look7(string name, Vector3 from, Quaternion look, float fov) => Shoot("m07_" + name, from, from + look * Vector3.forward * 10, fov);
    }
}
