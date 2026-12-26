using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>발전소에서 하는 9번 미션에 필요한 것: 지휘 트럭과 셔터</summary>
    public static partial class ContentBuilder
    {
        // 뼈빛 회색과 검정
        static Color Bone(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); bool red = (h > 0.9f || h < 0.06f) && s > 0.35f; return red ? Color.HSVToRGB(0.105f, 0.13f, Mathf.Clamp01(0.2f + v * 0.86f)) : Color.HSVToRGB(0.09f, 0.08f, Mathf.Clamp01(v * 0.62f)); }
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
