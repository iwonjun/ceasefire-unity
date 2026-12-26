using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>10번부터 결말까지의 미션에 필요한 것을 맵에 놓는다</summary>
    public static partial class ContentBuilder
    {
        static void RelayMission(Transform root) { new GameObject("Mission").AddComponent<Mission11>(); Circle(new Vector3(0.6f, 12.03f, 1.6f), 4.2f); }
        /// <summary>기체를 고치는 초록 원</summary>
        static void Circle(Vector3 at, float radius)
        {
            var supply = new GameObject("Supply").transform; supply.position = at; supply.gameObject.AddComponent<RepairZone>().Radius = radius; foreach (var p in FieldLibrary("Mission05/Mission05.glb").Where(p => p.Name.StartsWith("CMP_RepairZone"))) Place(p, supply, Vector3.zero).transform.localScale = Vector3.one * (radius / 8.24f);
        }
        /// <summary>12번: 남쪽 담을 따라 온수 배관을 놓는다. 마당에 있는 배관과 같은 모양이다</summary>
        static void DarkMission(Transform root)
        {
            var m = new GameObject("Mission").AddComponent<Mission12>(); m.Pipes = new HotPipe[2]; Circle(new Vector3(0, 0.04f, -88.5f), 4.2f); var parts = FieldLibrary("Field/Plant.glb").Where(p => p.Name.StartsWith("PLT_YardPipe")).ToList();
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1; var g = new GameObject(i == 0 ? "HotPipe_W" : "HotPipe_E") { layer = Layers.World }; g.transform.SetParent(m.transform, false); g.transform.position = new Vector3(side * 34.5f, 0, Mission12.PipeZ); var b = new Bounds(Vector3.up, Vector3.zero);
                for (int k = 0; k < 2; k++) foreach (var p in parts) { var o = Place(p, g.transform, new Vector3((k - 0.5f) * 19.9f, 0, 0)); o.layer = Layers.World; foreach (var c in o.GetComponents<Collider>()) Object.DestroyImmediate(c); b.Encapsulate(new Bounds(o.transform.localPosition + p.Mesh.bounds.center, p.Mesh.bounds.size)); }
                var box = g.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; m.Pipes[i] = g.AddComponent<HotPipe>(); m.Pipes[i].Label = i == 0 ? "온수 배관 · 서쪽" : "온수 배관 · 동쪽"; Debug.Log($"[CF] 온수 배관 {i} 상자 {b.center} {b.size}");
            }
        }
        /// <summary>결말의 B1에 이동 발전기, 크레인, 둥근 작업등 두 개를 단다</summary>
        static void Rig13()
        {
            string path = $"{Root}/Prefabs/B1_End.prefab"; var g = PrefabUtility.LoadPrefabContents(path); var rig = g.GetComponent<MechRig>(); Material frame = StageMat("Cab_Frame", new Color(0.075f, 0.08f, 0.085f), 0.42f, 0.6f), yellow = StageMat("Cab_Yellow", new Color(0.52f, 0.36f, 0.08f), 0.32f, 0.2f), lit = StageMat("Lamp_On", new Color(1, 0.92f, 0.76f), 0.5f, 0, 5), dark = StageMat("Lamp_Off", new Color(0.03f, 0.032f, 0.035f), 0.55f, 0.2f), tape = StageMat("Cab_Tape", new Color(0.86f, 0.7f, 0.2f), 0.2f, 0);
            Transform On(string name, string joint, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(rig[joint], false); t.position = at; t.rotation = Quaternion.identity; return t; } GameObject B(Transform t, string n, float x, float y, float z, float w, float h, float d, Material m, float rx = 0) => Shape(PrimitiveType.Cube, n, t, new Vector3(x, y, z), new Vector3(w, h, d), m, Quaternion.Euler(rx, 0, 0));
            var back = Bound(rig["Back"]); var gen = On("Generator", "Back", new Vector3(0, back.center.y + 0.1f, back.min.z - 0.42f)); B(gen, "Body", 0, 0, 0, 1.5f, 0.95f, 0.72f, yellow); B(gen, "Grill", 0, 0.02f, -0.37f, 1.1f, 0.6f, 0.04f, frame); for (int i = 0; i < 5; i++) B(gen, "Slat", 0, -0.2f + i * 0.11f, -0.4f, 1.05f, 0.04f, 0.04f, dark); foreach (int s in new[] { -1, 1 }) { B(gen, "Rail", s * 0.8f, 0, 0, 0.07f, 1.15f, 0.85f, frame); B(gen, "Strap", s * 0.4f, 0.49f, 0.2f, 0.12f, 0.04f, 0.9f, frame); } Shape(PrimitiveType.Cylinder, "Pipe", gen, new Vector3(0.52f, 0.72f, -0.1f), new Vector3(0.13f, 0.3f, 0.13f), frame); Shape(PrimitiveType.Cylinder, "Reel", gen, new Vector3(-0.45f, 0.7f, 0), new Vector3(0.5f, 0.12f, 0.5f), tape, Quaternion.Euler(0, 0, 90));
            // 크레인: 오른 어깨 뒤의 기둥에서 앞으로 뻗은 두 마디 팔과 갈고리
            var sh = Bound(rig["ShoulderR"]); var core = Bound(rig["Core"]); var crane = On("Crane", "Core", new Vector3(core.max.x * 0.62f * Mathf.Sign(sh.center.x), core.max.y - 0.1f, back.max.z * 0.5f - 0.5f)); B(crane, "Mast", 0, 0.55f, 0, 0.26f, 1.3f, 0.26f, yellow); B(crane, "Turn", 0, 0, 0, 0.44f, 0.24f, 0.44f, frame); var boom = new GameObject("Boom").transform; boom.SetParent(crane, false); boom.localPosition = new Vector3(0, 1.15f, 0); boom.localRotation = Quaternion.Euler(-16, 0, 0); B(boom, "Beam", 0, 0, 1.3f, 0.2f, 0.24f, 2.7f, yellow); B(boom, "Jib", 0, 0.02f, 3.1f, 0.13f, 0.15f, 1.3f, frame); B(boom, "Ram", 0, -0.24f, 0.8f, 0.1f, 0.1f, 1.3f, frame, 14); Shape(PrimitiveType.Cylinder, "Cable", crane, new Vector3(0, 1.45f, 3.62f), new Vector3(0.035f, 0.55f, 0.035f), dark); B(crane, "Hook", 0, 0.82f, 3.62f, 0.2f, 0.26f, 0.2f, tape);
            var lamp = On("WorkLamp", "Core", Vector3.zero); var w = lamp.gameObject.AddComponent<WorkLamp>(); w.Lit = lit; w.Dark = dark; var lens = new System.Collections.Generic.List<Renderer>(); var beams = new System.Collections.Generic.List<Light>(); foreach (int s in new[] { -1, 1 }) { var at = new Vector3(s * 0.62f, core.max.y + 0.16f, core.max.z - 0.35f); var up = Quaternion.Euler(96, 0, 0); Shape(PrimitiveType.Cylinder, "Can", lamp, at, new Vector3(0.36f, 0.13f, 0.36f), yellow, up); lens.Add(Shape(PrimitiveType.Cylinder, "Lens", lamp, at + new Vector3(0, -0.01f, 0.125f), new Vector3(0.3f, 0.02f, 0.3f), lit, up, false).GetComponent<Renderer>()); beams.Add(Beam(lamp, at + new Vector3(0, 0, 0.3f), 20, s * 9, 62, s < 0)); } w.Lights = beams.ToArray(); w.Lenses = lens.ToArray();
            PrefabUtility.SaveAsPrefabAsset(g, path); PrefabUtility.UnloadPrefabContents(g);
        }
        static Bounds Bound(Transform t) => t.GetComponent<MeshRenderer>().bounds;
        /// <summary>결말: 정류장의 사람들, 배선함과 스위치. 등은 맵에 이미 있다</summary>
        static void EndMission(Transform root)
        {
            var m = new GameObject("Mission").AddComponent<Mission13>(); Material frame = StageMat("Cab_Frame", new Color(0.075f, 0.08f, 0.085f), 0.42f, 0.6f), lit = StageMat("Lamp_On", new Color(1, 0.92f, 0.76f), 0.5f, 0, 5), dark = StageMat("Lamp_Off", new Color(0.03f, 0.032f, 0.035f), 0.55f, 0.2f), box = StageMat("Shed_Door", new Color(0.24f, 0.255f, 0.25f), 0.36f, 0.45f), tape = StageMat("Cab_Tape", new Color(0.86f, 0.7f, 0.2f), 0.2f, 0), brown = StageMat("Shed_Rust", new Color(0.2f, 0.11f, 0.065f), 0.16f, 0.2f), skin = StageMat("Folk_Skin", new Color(0.42f, 0.29f, 0.22f), 0.2f, 0), pack = StageMat("Folk_Pack", new Color(0.12f, 0.1f, 0.08f), 0.12f, 0);
            var cloth = new[] { StageMat("Folk_A", new Color(0.16f, 0.17f, 0.2f), 0.1f, 0), StageMat("Folk_B", new Color(0.24f, 0.17f, 0.12f), 0.1f, 0), StageMat("Folk_C", new Color(0.13f, 0.18f, 0.15f), 0.1f, 0), StageMat("Folk_D", new Color(0.3f, 0.27f, 0.22f), 0.1f, 0) }; var folk = new GameObject("People").transform; folk.SetParent(m.transform, false);
            m.People = Enumerable.Range(0, 24).Select(i => { var t = Walker(i, folk, cloth, skin, pack, frame, lit); int row = i / 8; float x = -77.4f - (i % 8) * 1.45f - row * 0.5f, z = 7.2f + row * 1.15f + (i * 5 % 3) * 0.25f; t.position = new Vector3(x, Physics.Raycast(new Vector3(x, 3, z), Vector3.down, out var h, 6, Layers.WorldMask) ? h.point.y : 0.05f, z); t.rotation = Quaternion.LookRotation(new Vector3(-67 - x, 0, 9 - z)) * Quaternion.Euler(0, (i * 37 % 50) - 25, 0); foreach (var l in t.GetComponentsInChildren<Light>()) { l.shadows = LightShadows.None; l.intensity = 3; } return t; }).ToArray(); m.Child = m.People[3]; m.Child.position += new Vector3(2.4f, 0, -0.6f);
            // 첫 등의 배선함. 뚜껑이 열려 있고 세 번 선에 노란 테이프가 감겨 있다
            var b = new GameObject("WireBox").transform; b.SetParent(m.transform, false); b.position = new Vector3(-70, 1.35f, 13.12f); GameObject B(string n, float x, float y, float z, float w, float h, float d, Material k, float ry = 0) => Shape(PrimitiveType.Cube, n, b, new Vector3(x, y, z), new Vector3(w, h, d), k, Quaternion.Euler(0, ry, 0)); B("Case", 0, 0, 0.08f, 0.56f, 0.76f, 0.1f, box); B("Inside", 0, 0, 0.02f, 0.5f, 0.7f, 0.03f, dark); foreach (int s in new[] { -1, 1 }) { B("Side", s * 0.27f, 0, -0.02f, 0.03f, 0.76f, 0.16f, box); B("Edge", 0, s * 0.37f, -0.02f, 0.56f, 0.03f, 0.16f, box); } B("Lid", -0.5f, 0, -0.17f, 0.5f, 0.74f, 0.025f, box, 38);
            B("Wire1", -0.14f, 0.05f, -0.01f, 0.022f, 0.5f, 0.022f, brown); B("Wire2", -0.07f, 0.05f, -0.01f, 0.022f, 0.5f, 0.022f, box); B("Wire3", 0, 0.05f, -0.01f, 0.026f, 0.5f, 0.026f, frame); B("Tape", 0, 0.1f, -0.012f, 0.045f, 0.16f, 0.045f, tape); B("Plate", 0.14f, -0.02f, -0.005f, 0.13f, 0.24f, 0.02f, frame); m.Knob = new GameObject("Knob").transform; m.Knob.SetParent(b, false); m.Knob.localPosition = new Vector3(0.14f, -0.02f, -0.02f); Shape(PrimitiveType.Cube, "Lever", m.Knob, new Vector3(0, 0.07f, -0.02f), new Vector3(0.035f, 0.14f, 0.035f), tape); m.Knob.localRotation = Quaternion.Euler(-140, 0, 0);
            var glow = new GameObject("BoxLight").AddComponent<Light>(); glow.transform.SetParent(b, false); glow.transform.localPosition = new Vector3(0.5f, 0.5f, -1); glow.type = LightType.Point; glow.range = 3.5f; glow.intensity = 1.6f; glow.color = new Color(1, 0.86f, 0.66f);
        }
        static void CampMission(Transform root) { var m = new GameObject("Mission").AddComponent<Mission10>(); m.Rig = CommandTruck(m.transform, new Vector3(-5.4f, 0, -26), 0); m.Rig.gameObject.SetActive(true); }
    }

    public static partial class Snapshot
    {
        /// <summary>장소 그림으로 쓸 장면을 찍어 Resources/Stills에 넣는다</summary>
        static void Still(string name, Vector3 from, Vector3 to, float fov)
        {
            var cam = Camera.main; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from)); cam.fieldOfView = fov; var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply(); var file = Path.Combine(Application.dataPath, "Game/Resources/Stills", name + ".jpg"); File.WriteAllBytes(file, t.EncodeToJPG(90)); cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
        }
        static void Run(string scene, Action act) { try { Prepare(); EditorSceneManager.OpenScene($"Assets/Game/Scenes/Field/{scene}.unity"); Object.FindFirstObjectByType<MapWeather>().Apply(); Probe(); act(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        /// <summary>11번 미션의 철문 앞 그림과 비탈의 추격중대를 찍는다</summary>
        public static void Relay() => Run("Ridge_M11", () =>
        {
            foreach (var g in Mission11.Company().ToArray()) Posed(g, p => { }); var rival = GameObject.Find("R9(Clone)").transform; var me = Put("RX02", Mission11.Watch_, 0); Posed(me, p => { }); var sea = Put("B1_S", Mission11.SeaAt, 40); Posed(sea, p => { }); foreach (var s in Mission11.Shots11(rival, me.transform)) Shoot("m11_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); Shoot("m11_top", new Vector3(-16, 21, -13), new Vector3(3, 12, 3), 58);
            var t = new GameObject("Beam").AddComponent<Light>(); t.type = LightType.Spot; t.transform.SetPositionAndRotation(new Vector3(-126, 2.2f, -60), Quaternion.Euler(-8, 270, 0)); t.spotAngle = 60; t.range = 40; t.intensity = 900; t.color = new Color(1, 0.86f, 0.62f); RenderSettings.ambientIntensity = 0.4f; Still("m11_door", new Vector3(-124, 2.3f, -66.5f), new Vector3(-145, 5.2f, -57.5f), 56);
        });
        /// <summary>12번 미션의 마당 그림과 R-7의 자세를 찍는다</summary>
        public static void Dark() => Run("Plant_M12", () =>
        {
            var g = Put("R7", new Vector3(0, 0, -125), 0); var f = g.GetComponent<Fortress>(); f.Rest(); f.Pose(1, true); Shoot("m12_boss", new Vector3(9, 3.4f, -96), new Vector3(0, 8.6f, -125), 58); Shoot("m12_far", new Vector3(-13, 4.6f, -90), new Vector3(0, 7, -125), 60); var y = Mission12.Shots12()["yard"]; Shoot("m12_yard_shot", y.From, y.To, y.Fov); Shoot("m12_pipe", new Vector3(30, 5, -140), new Vector3(24, 1.5f, -161), 60);
            Object.DestroyImmediate(g); g = Put("R7", Mission12.Knelt, 0); f = g.GetComponent<Fortress>(); f.Rest(); f.Kneel(true); f.Pose(1, true); var arm = f.Shed(Mission12.ArmAt); arm.rotation = Mission12.ArmTurn(24); var me = Put("RX02", Mission12.ArmAt + Mission12.LeanTo * Mission12.Under, Quaternion.LookRotation(-Mission12.LeanTo).eulerAngles.y); Posed(me, p => { }); Shoot("m12_arm", new Vector3(22, 3.6f, -153), Mission12.ArmAt + Vector3.up * 3.2f, 60); var back = me.transform; Shoot("m12_push", back.position - back.forward * 6.4f + Vector3.up * 4.6f, back.position + back.forward * 4 + Vector3.up * 3.2f, 62);
            arm.rotation = Mission12.ArmTurn(-84); Object.DestroyImmediate(me); me = Put("RX02", new Vector3(12.6f, 0.1f, -135.5f), 215); Posed(me, p => p.Kneeling = true); foreach (var l in Object.FindFirstObjectByType<LampRow>().Lamps) { l.Light.enabled = false; l.Glow.SetActive(false); } var t = new GameObject("Beam").AddComponent<Light>(); t.type = LightType.Spot; t.transform.SetPositionAndRotation(new Vector3(20, 6, -120), Quaternion.LookRotation(new Vector3(-13, -1, -22))); t.spotAngle = 75; t.range = 60; t.intensity = 1500; t.color = new Color(0.78f, 0.86f, 1); Still("m12_yard", new Vector3(17.5f, 2.4f, -124.5f), new Vector3(5.5f, 6.4f, -146), 60);
        });
        /// <summary>결말의 대화 카메라와, 뒷이야기에 쓰는 골목 그림 둘을 찍는다</summary>
        public static void End() => Run("City_End", () =>
        {
            var row = Object.FindFirstObjectByType<LampRow>(); foreach (var l in row.Lamps) { l.Light.enabled = false; l.Glow.SetActive(false); } var me = Put("B1_End", Mission13.Stop, 315); Posed(me, p => { }); foreach (var s in Mission13.Shots13(me.transform)) Shoot("m13_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); Shoot("m13_b1", new Vector3(-70, 2.6f, 13), new Vector3(-65.5f, 3, 5.5f), 50); Shoot("m13_rear", new Vector3(-60, 4.6f, -1.5f), new Vector3(-66, 3, 6), 60);
            foreach (var l in row.Lamps) { l.Light.enabled = true; l.Glow.SetActive(true); } Shoot("m13_lit", new Vector3(-74.5f, 2.6f, 1), new Vector3(-66, 3, 8), 60); Shoot("m13_over", Mission13.Above, Mission13.Below, 50); Object.DestroyImmediate(me); me = Put("B1_End", new Vector3(-60, 0.05f, 25), 20); Posed(me, p => { }); Still("m13_street", new Vector3(-57, 1.7f, 8), new Vector3(-59.5f, 4, 34), 58); Object.DestroyImmediate(me); var eye = new Vector3(-56.2f, 1.65f, 17.2f); // 새로 칠한 문짝과 노란 테이프
            if (Physics.Raycast(new Vector3(-55, 1.4f, 20.2f), Vector3.right, out var wall, 9, Layers.WorldMask)) { Debug.Log($"[CF] 문 옆 벽 {wall.point}"); GameObject Piece(Vector3 at, Vector3 size, Color c, float roll = 0) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetPositionAndRotation(new Vector3(wall.point.x + at.x, at.y, wall.point.z + at.z), Quaternion.Euler(roll, 0, 0)); g.transform.localScale = size; var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); g.GetComponent<Renderer>().sharedMaterial = m; return g; } Piece(new Vector3(-0.04f, 1.12f, 0), new Vector3(0.1f, 2.24f, 1.25f), new Color(0.16f, 0.3f, 0.29f)); Piece(new Vector3(-0.12f, 1.05f, -0.45f), new Vector3(0.08f, 0.05f, 0.16f), new Color(0.5f, 0.48f, 0.42f)); Piece(new Vector3(-0.1f, 1.62f, 0.02f), new Vector3(0.02f, 0.13f, 0.78f), new Color(0.85f, 0.64f, 0.1f), 3); Piece(new Vector3(-0.1f, 1.44f, -0.06f), new Vector3(0.02f, 0.13f, 0.52f), new Color(0.85f, 0.64f, 0.1f), -2); foreach (int s in new[] { -1, 1 }) Piece(new Vector3(-0.6f, 1.5f, 1.45f + s * 0.24f), new Vector3(0.05f, 3.2f, 0.05f), new Color(0.45f, 0.42f, 0.36f)); for (int i = 0; i < 9; i++) Piece(new Vector3(-0.6f, 0.3f + i * 0.33f, 1.45f), new Vector3(0.04f, 0.04f, 0.48f), new Color(0.45f, 0.42f, 0.36f)); eye = new Vector3(wall.point.x - 3.6f, 1.6f, wall.point.z - 1.7f); Still("m13_door", eye, new Vector3(wall.point.x, 1.6f, wall.point.z + 0.9f), 50); }
        });
        /// <summary>10번 미션의 장소 그림 둘과 싸움터를 찍는다</summary>
        public static void Escape() => Run("Camp_M10", () =>
        {
            GameObject Stand(string n, float x, float z, float yaw) { var g = Put(n, new Vector3(x, 0.05f, z), yaw); Posed(g, p => { }); return g; }
            var b2 = Stand("RX02", 3.4f, -21, 0); Still("m10_shutter", new Vector3(6.6f, 2.3f, -31), new Vector3(-2.5f, 3.4f, -15), 52); Object.DestroyImmediate(b2);
            Stand("B1I", -5.6f, 124, 150); Stand("B1I", 4.5f, 126, 185); Stand("B1I", -13, 119, 130); Stand("B1_05", 11.5f, 118, 215); Still("m10_gate", new Vector3(6.5f, 1.9f, 106), new Vector3(-1.5f, 4.2f, 130), 50);
            Stand("RX02", 0, 40, 0); Stand("B1_05", -4, 56, 180); Shoot("m10_foes", new Vector3(3.5f, 4.6f, 35), new Vector3(-2, 2.5f, 56), 55);
        });
    }
}
