using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    public static partial class ContentBuilder
    {
        /// <summary>그림에 세울 파수 한 기. 재질은 7번 미션의 것과 같다</summary>
        /// <summary>4번의 화물을 덮는 천. 지도의 덮개 재질을 게임 중에 불러 쓸 수 있는 곳에 둔다</summary>
        public static void Cover() { AssetDatabase.CopyAsset("Assets/Game/Generated/Materials/Map_CMP_Tarp_T.mat", "Assets/Game/Resources/Fx/Tarp.mat"); AssetDatabase.SaveAssets(); }
        internal static PasuWatch Watcher(Vector3 at, float yaw) => Pasu(new MapMarkers.Spot { Name = "pasu", At = new Vector3(at.x, 0, at.z), Yaw = yaw }, StageMat("Pasu_On", new Color(0.8f, 0.92f, 1), 0.6f, 0, 1.7f), StageMat("Pasu_Off", new Color(0.13f, 0.145f, 0.155f), 0.72f, 0.4f), true);
    }

    /// <summary>
    /// 대화 중에 움직이는 그림(Mission/StillActs)을 게임 장면에서 찍는다. 같은 자리에서 여러 장을 찍어 두면 게임이 그 사이를 이어 보인다.
    /// ./unity.sh acts -quit -executeMethod Ceasefire.EditorTools.Snapshot.ActCamp (ActDepot, ActFront)
    /// </summary>
    public static partial class Snapshot
    {
        /// <summary>10번: 닫힌 셔터와 다 올라간 셔터</summary>
        public static void ActCamp() => Run("Camp_M10", () =>
        {
            var b2 = Put("RX02", new Vector3(3.4f, 0.05f, -21), 0); Posed(b2, p => { }); var door = GameObject.Find("Map").transform.Find("Movers").Find("shutter"); Vector3 from = new Vector3(6.6f, 2.3f, -31), to = new Vector3(-2.5f, 3.4f, -15);
            foreach (int s in new[] { -1, 1 }) { var l = new GameObject("Beam").AddComponent<Light>(); l.type = LightType.Spot; l.transform.SetPositionAndRotation(new Vector3(-3 + s * 5, 4.5f, 6), Quaternion.LookRotation(new Vector3(s * -1.5f, -2.4f, -22))); l.spotAngle = 52; l.range = 46; l.intensity = 1500; l.color = new Color(0.8f, 0.88f, 1); l.shadows = LightShadows.Soft; } // 밖에서 비추는 탐조등
            Still("m10_shutter", from, to, 52); door.position += Vector3.up * 9; Still("m10_open", from, to, 52);
        });
        /// <summary>2번: 동쪽 창고. 작업등이 하나도 없을 때부터 셋이 다 켜질 때까지</summary>
        public static void ActDepot() => Run("Factory_M02", () =>
        {
            var t = GameObject.Find("Map").transform.Find("Movers"); t.Find("truck2").SetPositionAndRotation(new Vector3(103, 0.3f, 6), Quaternion.Euler(0, 180, 0)); var me = Put("B1", new Vector3(98, 0.35f, -4), 60); Posed(me, p => { }); RenderSettings.ambientIntensity = 0.18f; RenderSettings.reflectionIntensity *= 0.4f; foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.intensity *= 0.1f; var spot = new[] { new Vector3(104, 7.5f, 10), new Vector3(100.5f, 7.5f, 3.5f), new Vector3(99, 9, -4) };
            Vector3 from = new Vector3(93.5f, 2, 12), to = new Vector3(106, 3, -2); Still("m02_depot_0", from, to, 58);
            for (int i = 0; i < 3; i++) { var l = new GameObject("Work").AddComponent<Light>(); l.type = LightType.Spot; l.transform.SetPositionAndRotation(spot[i], Quaternion.Euler(90, 0, 0)); l.spotAngle = 95; l.range = 16; l.intensity = 700; l.color = new Color(1, 0.84f, 0.6f); Still(i == 2 ? "m02_depot" : "m02_depot_" + (i + 1), from, to, 58); }
        });
        /// <summary>13번: 마지막에 카메라가 물러나는 길을 찍어 본다</summary>
        public static void ActEnd() => Run("City_End", () =>
        {
            var row = Object.FindFirstObjectByType<LampRow>(); foreach (var l in row.Lamps) { l.Light.enabled = true; l.Glow.SetActive(true); Debug.Log($"[CF] 등 {l.Group} {l.Order} {l.Light.transform.position}"); } var me = Put("B1_End", Vector3.zero, 180); Posed(me, p => { }); var folk = Object.FindFirstObjectByType<Mission13>().People;
            for (int i = 0; i <= 8; i++) { float z = 15 - Mission13.Gone(i / 8f * 17 - 3.2f); me.transform.position = new Vector3(-58.5f, 0.05f, z); for (int k = 0; k < folk.Length; k++) folk[k].SetPositionAndRotation(Mission13.Follow(k, z), Quaternion.Euler(0, 180, 0)); var (at, look, fov) = Mission13.Leaving(i / 8f); Shoot("m13_leave_" + i, at, look, fov); }
        });
        /// <summary>12번: 회랑의 전선. 눈 위의 파수 스물넷이 겨누고 있다가(front_0) 불이 꺼지고(front_1) 총이 내려간다(front_8)</summary>
        public static void ActFront() => Run("Ridge_M11", () =>
        {
            const float High = 30; Physics.Raycast(new Vector3(Mission11.RivalAt.x, 60, Mission11.RivalAt.z), Vector3.down, out var snow, 90, Layers.WorldMask); var field = GameObject.CreatePrimitive(PrimitiveType.Plane); field.transform.position = new Vector3(0, High, 160); field.transform.localScale = Vector3.one * 40; field.GetComponent<Renderer>().sharedMaterial = snow.collider.GetComponentInParent<MeshRenderer>() ? snow.collider.GetComponentInParent<MeshRenderer>().sharedMaterial : field.GetComponent<Renderer>().sharedMaterial; Debug.Log($"[CF] 눈밭 {snow.collider.name} {field.GetComponent<Renderer>().sharedMaterial.name}");
            Vector3 Ground(float x, float z) => new Vector3(x, High, z); var line = new List<(PasuWatch W, MechPose P)>(); var at = new Vector3(0, 0, 150); for (int i = 0; i < 24; i++) { var w = ContentBuilder.Watcher(Vector3.zero, 0); w.transform.SetPositionAndRotation(Ground(at.x - 34 + i % 12 * 5.4f + i / 12 * 2.7f, at.z + i / 12 * 7), Quaternion.Euler(0, 180, 0)); w.gameObject.SetActive(true); line.Add((w, w.GetComponent<MechPose>())); }
            void Lit(bool on) { foreach (var (w, _) in line) { w.Show(on ? w.Lit : w.Dark); w.Glow.enabled = on; w.Glow.intensity = 2.5f; } } foreach (var (w, p) in line) Posed(w.gameObject, q => { q.Aiming = true; q.AimPitch = 0; }); var first = line[0].W.transform.position; Vector3 from = first + new Vector3(-6.5f, 2.6f, -8.5f), to = first + new Vector3(9, 2.6f, 1.5f); Debug.Log($"[CF] 전선 첫 기 {first} 끝 {line[11].W.transform.position}");
            Lit(true); Still("front_0", from, to, 46); Lit(false); Still("front_1", from, to, 46); for (int i = 2; i <= 8; i++) { int n = 0; foreach (var (_, p) in line) { float late = (n++ * 7 % 5) * 0.09f, k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(late, 0.62f + late, (i - 1) / 7f)); p.AimPitch = -52 * k; p.Aiming = true; for (int s = 0; s < 40; s++) p.Step(1 / 30f); } Still(i == 8 ? "front" : "front_" + i, from, to, 46); }
        });
    }
}
