using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>1번부터 4번까지의 미션에 필요한 것을 맵에 놓는다</summary>
    public static partial class ContentBuilder
    {
        /// <summary>1번: 나무 표적 셋과 수리 구역</summary>
        static void FirstMission(Transform root)
        {
            var m = new GameObject("Mission").AddComponent<Mission01>(); var marks = Object.FindFirstObjectByType<MapMarkers>(); Circle(marks.One("repair").At + Vector3.up * 0.04f, 7.2f); Material wood = StageMat("Range_Wood", new Color(0.36f, 0.25f, 0.15f), 0.12f, 0), post = StageMat("Range_Post", new Color(0.2f, 0.15f, 0.1f), 0.1f, 0), white = StageMat("Range_White", new Color(0.78f, 0.76f, 0.7f), 0.12f, 0), red = StageMat("Range_Red", new Color(0.62f, 0.1f, 0.07f), 0.15f, 0);
            m.Boards = marks.All("target").Select((s, i) =>
            {
                var g = new GameObject("Board" + (i + 1)); g.transform.SetParent(m.transform, false); g.transform.position = s.At; var b = new GameObject("Panel").transform; b.SetParent(g.transform, false); b.gameObject.layer = Layers.World; void P(string n, float x, float y, float z, float w, float h, float d, Material k, float roll = 0) => Shape(PrimitiveType.Cube, n, b, new Vector3(x, y, z), new Vector3(w, h, d), k, Quaternion.Euler(0, 0, roll));
                foreach (int side in new[] { -1, 1 }) { P("Post", side * 0.95f, 2, 0.1f, 0.2f, 4, 0.2f, post); P("Foot", side * 0.95f, 0.1f, 0.1f, 0.3f, 0.2f, 1.6f, post); P("Arm", side * 1.75f, 2.7f, 0, 0.55f, 2, 0.1f, wood); P("Leg", side * 0.6f, 0.95f, 0, 0.75f, 1.6f, 0.1f, wood); } for (int k = 0; k < 5; k++) P("Plank", 0, 1.95f + k * 0.42f, 0, 2.7f, 0.38f, 0.1f, wood); P("Head", 0, 4.4f, 0, 0.95f, 0.8f, 0.1f, wood); // 기체 모양으로 자른 판자
                float[] size = { 2, 1.4f, 0.8f, 0.3f }; for (int k = 0; k < 4; k++) Shape(PrimitiveType.Cylinder, "Ring", b, new Vector3(0, 2.9f, -0.06f - k * 0.012f), new Vector3(size[k], 0.01f, size[k]), k % 2 == 0 ? white : red, Quaternion.Euler(90, 0, 0), false);
                var box = b.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 2.4f, 0); box.size = new Vector3(4, 4.8f, 0.5f); var w = g.AddComponent<Board>(); g.SetActive(false); return w;
            }).ToArray();
        }
        /// <summary>3번: 탑 옆의 작업대(철골)와 볼렌 조종사</summary>
        static void RidgeMission(Transform root)
        {
            var m = new GameObject("Mission").AddComponent<Mission03>(); Circle(new Vector3(-9, 12.03f, 0), 4.2f); Material steel = StageMat("Scaffold_Steel", new Color(0.3f, 0.17f, 0.1f), 0.3f, 0.5f), yellow = StageMat("Cab_Yellow", new Color(0.52f, 0.36f, 0.08f), 0.32f, 0.2f), wood = StageMat("Range_Wood", new Color(0.36f, 0.25f, 0.15f), 0.12f, 0);
            var s = new GameObject("Scaffold").transform; s.SetParent(m.transform, false); s.position = Mission03.Hinge; m.Scaffold = s; void B(string n, Vector3 a, Vector3 b, float thick, Material k) { var d = b - a; Shape(PrimitiveType.Cube, n, s, (a + b) / 2, new Vector3(thick, thick, d.magnitude + thick * 0.5f), k, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.9f ? Vector3.right : Vector3.up)); }
            const float W = 0.95f, D = 2.5f, H = 11; foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) B("Post", new Vector3(x * W, 0, z * D), new Vector3(x * W, H, z * D), 0.26f, steel);
            for (int i = 0; i <= 4; i++) { float y = 0.3f + i * 2.6f; foreach (int x in new[] { -1, 1 }) B("Rail", new Vector3(x * W, y, -D), new Vector3(x * W, y, D), 0.2f, i == 4 ? yellow : steel); foreach (int z in new[] { -1, 1 }) B("Rung", new Vector3(-W, y, z * D), new Vector3(W, y, z * D), 0.2f, steel); if (i > 0) for (int k = 0; k < 3; k++) Shape(PrimitiveType.Cube, "Deck", s, new Vector3(-0.6f + k * 0.6f, y + 0.14f, 0), new Vector3(0.5f, 0.07f, D * 2), wood); if (i < 4) foreach (int x in new[] { -1, 1 }) B("Brace", new Vector3(x * W, y, i % 2 == 0 ? -D : D), new Vector3(x * W, y + 2.6f, i % 2 == 0 ? D : -D), 0.14f, steel); }
            s.gameObject.layer = Layers.World; var box = s.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, H / 2, 0); box.size = new Vector3(2.2f, H, D * 2 + 0.3f);
            Material frame = StageMat("Cab_Frame", new Color(0.075f, 0.08f, 0.085f), 0.42f, 0.6f), lit = StageMat("Lamp_On", new Color(1, 0.92f, 0.76f), 0.5f, 0, 5); m.Crawler = new GameObject("Torch").transform; m.Crawler.SetParent(m.transform, false); Shape(PrimitiveType.Cylinder, "Tube", m.Crawler, new Vector3(0, 0.07f, 0), new Vector3(0.1f, 0.16f, 0.1f), frame, Quaternion.Euler(90, 0, 0)); Shape(PrimitiveType.Cylinder, "Lens", m.Crawler, new Vector3(0, 0.07f, 0.17f), new Vector3(0.13f, 0.02f, 0.13f), lit, Quaternion.Euler(90, 0, 0), false); // 조종사는 보이지 않고 손에 쥔 손전등만 보인다
            var ray = Beam(m.Crawler, new Vector3(0, 0.16f, 0.24f), 4, 0, 74, false); ray.range = 9; ray.intensity = 14; var near = new GameObject("Glow").AddComponent<Light>(); near.transform.SetParent(m.Crawler, false); near.transform.localPosition = new Vector3(0, 0.5f, 0.3f); near.type = LightType.Point; near.color = new Color(1, 0.82f, 0.56f); near.range = 4; near.intensity = 3; m.Crawler.gameObject.SetActive(false);
        }
    }

    public static partial class Snapshot
    {
        /// <summary>-field 이름으로 고른 앞쪽 미션 하나의 장면과 장소 그림을 찍는다</summary>
        public static void Early()
        {
            string field = ContentBuilder.FieldFilter(); Run(field, () =>
            {
                GameObject Stand(string n, Vector3 at, float yaw, Action<MechPose> set = null) { var g = Put(n, at, yaw); Posed(g, set ?? (p => { })); return g; } var marks = Object.FindFirstObjectByType<MapMarkers>();
                if (field == "Camp_M01")
                {
                    Still("m01_gate", new Vector3(7, 2.4f, 180), new Vector3(-1, 8, 137), 52); foreach (var b in Object.FindFirstObjectByType<Mission01>().Boards) b.gameObject.SetActive(true); Stand("B1", marks.One("boost").At, 0); Shoot("m01_range", new Vector3(3, 4.6f, 58), new Vector3(0, 2.6f, 116), 52); Shoot("m01_board", new Vector3(3, 2.4f, 104), new Vector3(0, 2.6f, 120), 40); Shoot("m01_circle", new Vector3(-16, 6, 48), new Vector3(-34, 1, 56), 55); Shoot("m01_climb", new Vector3(5, 3, 52), new Vector3(24, 7, 66), 60);
                    Stand("R21", marks.All("hold")[0].At, 180); Stand("R21", marks.All("hold")[1].At, 190); Shoot("m01_raid", new Vector3(4, 4.6f, 6), new Vector3(-1, 3, 75), 50); Shoot("m01_door", new Vector3(8, 5, 30), new Vector3(0, 6, -9), 58);
                }
                if (field == "Factory_M02")
                {
                    var t = GameObject.Find("Map").transform.Find("Movers"); for (int i = 1; i <= 3; i++) Shoot("m02_truck" + i, t.Find("truck" + i).position + new Vector3(14, 5, 9), t.Find("truck" + i).position + Vector3.up * 2, 55); var me = Stand("B1", new Vector3(-66, 0.05f, 5), 90); Still("m02_gate", new Vector3(-54, 2.2f, 7), new Vector3(-84, 3.6f, -1), 50); Object.DestroyImmediate(me); { var lame = t.Find("truck1"); lame.SetPositionAndRotation(new Vector3(30, -0.1f, 0.6f), Quaternion.Euler(0, 78, -5.5f)); var a = Stand("B1", new Vector3(22.5f, 0.05f, -4.5f), 60, p => p.Kneeling = true); Still("m02_road", new Vector3(38.5f, 1.7f, -7.2f), new Vector3(28, 2.4f, -0.6f), 52); Object.DestroyImmediate(a); }
                    var one = t.Find("truck2"); one.SetPositionAndRotation(new Vector3(103, 0.3f, 6), Quaternion.Euler(0, 180, 0)); me = Stand("B1", new Vector3(98, 0.35f, -4), 60); RenderSettings.ambientIntensity = 0.35f; foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.intensity *= 0.25f; for (int i = 0; i < 3; i++) { var l = new GameObject("Work").AddComponent<Light>(); l.type = LightType.Spot; l.transform.SetPositionAndRotation(new Vector3(104 + i * 4, 7.5f, 10 - i * 8), Quaternion.Euler(90, 0, 0)); l.spotAngle = 95; l.range = 16; l.intensity = 260; l.color = new Color(1, 0.84f, 0.6f); } foreach (var c in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (c.name == "Work") c.intensity = 700; Still("m02_depot", new Vector3(93.5f, 2, 12), new Vector3(106, 3, -2), 58);
                }
                if (field == "Ridge_M03")
                {
                    var g = Stand("B1", marks.One("start").At, 90); Still("m03_ridge", new Vector3(-121, 2.2f, -5.5f), new Vector3(-60, 9.5f, 3), 48); Object.DestroyImmediate(g); var m = Object.FindFirstObjectByType<Mission03>(); Shoot("m03_scaffold", new Vector3(20, 15, 9), new Vector3(34, 16, 0), 58); foreach (var x in LampRowOn()) { } Stand("R21", Mission03.Down, 200, p => p.Stopped = true); m.Scaffold.localRotation = Mission03.Tilt(Mission03.Lean); Stand("B1", Mission03.Under, 90); m.Crawler.gameObject.SetActive(true); m.Crawler.SetPositionAndRotation(Mission03.Down + new Vector3(-2.5f, 0.05f, 4), Quaternion.Euler(0, 330, 0)); Shoot("m03_lift", new Vector3(26, 15.2f, 13), new Vector3(30, 14.6f, 0), 58); Shoot("m03_push", new Vector3(21, 16.6f, 0.6f), new Vector3(31, 15, 0), 62);
                    m.Scaffold.localRotation = Mission03.Tilt(79); Stand("R9", new Vector3(-24, 12, 0), 90); Shoot("m03_rival", new Vector3(-10, 14.4f, 3), new Vector3(-24, 15, 0), 48); Shoot("m03_foot", new Vector3(-14, 16, -8), new Vector3(1, 14.6f, 6), 62);
                }
                if (field == "Ridge_M04")
                {
                    foreach (var x in LampRowOn()) { } var me = Stand("B1", new Vector3(-42, 12, -3), 180); Still("m04_road", new Vector3(-36, 14.4f, 4.5f), new Vector3(-46, 7, -40), 58); Object.DestroyImmediate(me); var t = GameObject.Find("Map").transform.Find("Movers"); for (int i = 1; i <= 4; i++) t.Find("truck" + i).SetPositionAndRotation(new Vector3(-14 - (i - 1) * 15.5f, 0, -48.4f - (i - 1) * 1.4f), Quaternion.Euler(0, 95, 0)); var bed = t.Find("truck4"); Stand("RX02_0", bed.position - bed.forward * 1.5f + Vector3.up * 1.1f, 0, p => p.Kneeling = true); Shoot("m04_rise", bed.position + new Vector3(5, 1.8f, 13), bed.position + Vector3.up * 2.6f, 48);
                    me = Stand("B1", Mission04.KayaAt, 0, p => p.Kneeling = true); var cargo = Stand("RX02_0", Mission04.CargoAt, 180, p => p.Kneeling = true); Mission04.Lamps04(); foreach (var s in Mission04.Shots04(cargo.transform, me.transform, bed)) Shoot("m04_" + s.Key, s.Value.From, s.Value.To, s.Value.Fov); Shoot("m04_wait", new Vector3(-38, 17, 4), new Vector3(-30, 2, -48), 62);
                }
            });
        }
        static LampRow[] LampRowOn() { var r = Object.FindFirstObjectByType<LampRow>(); if (r) foreach (var l in r.Lamps) { if (l.Light) l.Light.enabled = true; if (l.Glow) l.Glow.SetActive(true); } return new LampRow[0]; }
    }
}
