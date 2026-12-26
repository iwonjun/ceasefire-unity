using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ceasefire.Tests
{
    /// <summary>6번 미션의 버스가 C-7을 실제로 지나갈 수 있는지 본다. 맵을 고치면 함께 돌린다.</summary>
    public sealed class CityTests
    {
        static Collider[] boxes; static Road road; static Mission06 mission;
        static void Open()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/City_M06.unity"); mission = Object.FindFirstObjectByType<Mission06>(); Assert.IsNotNull(mission); mission.Supply.SetActive(true); boxes = new[] { "bus", "bus2" }.SelectMany(n => GameObject.Find("Map").transform.Find("Movers/" + n).GetComponentsInChildren<Collider>()).ToArray(); Assert.AreEqual(2, boxes.Length); foreach (var b in boxes) b.enabled = false; Physics.SyncTransforms(); road = new Road(Mission06.Street, 0);
        }
        static (Bus, Bus) Buses() { var a = Bus.Take("bus", "앞"); var b = Bus.Take("bus2", "뒤"); Assert.IsTrue(a.Route(road, Mission06.GoalFront)); Assert.IsTrue(b.Route(road, Mission06.GoalBack)); return (a, b); }
        // 차체 상자를 길을 따라 옮기며 벽에 닿는 곳을 센다
        static List<string> Scrapes(Track t, float from, float slack)
        {
            var r = new List<string>(); for (float s = from; s <= t.Length; s += 0.5f)
            {
                var (f, b) = Bus.Axles(t, s); f.y = b.y = 0; foreach (var c in Physics.OverlapBox((f + b) / 2 + Vector3.up * 2.2f, new Vector3(Bus.HalfWidth - slack, 1.5f, Bus.HalfLength - slack), Quaternion.LookRotation(f - b), 1 << Layers.World)) r.Add($"{s:0.0}m {(f + b) / 2} {c.name}");
            }
            return r;
        }
        [Test] public void 버스_두_대가_벽에_닿지_않고_끝까지_간다()
        {
            Open(); var (a, b) = Buses(); foreach (var bus in new[] { a, b }) { var hit = Scrapes(bus.Track, bus.At, 0.05f); Assert.Greater(bus.Margin, 0.2f); Debug.Log($"[CF] {bus.Label} 버스 길이 {bus.Track.Length - bus.At:0}m, 여유 {bus.Margin:0.00}m, 닿는 곳 {hit.Count}: {string.Join(" / ", hit.Take(12))}"); Assert.IsEmpty(hit); Assert.Greater(bus.Track.Length - bus.At, 230); Assert.Less(bus.Track.Length - bus.At, 340); }
        }
        [Test] public void 버스가_서는_자리가_정한_곳이다()
        {
            Open(); var (a, b) = Buses(); foreach (float x in new[] { Mission06.East, Mission06.Stop, Mission06.West }) { a.Place(x); Assert.AreEqual(x, a.transform.position.x, 2.2f); b.Place(x + Mission06.Behind); Assert.Greater(Vector3.Distance(a.transform.position, b.transform.position), 2 * Bus.HalfLength + 2, "두 버스가 겹치지 않는다"); Assert.Greater(Vector3.Dot(a.transform.forward, Vector3.left), 0.7f, "서쪽을 본다"); }
            a.Place(-999); b.Place(-999); Assert.Less(Vector3.Distance(a.transform.position, Mission06.GoalFront), 6); Assert.Greater(Mathf.Abs(a.transform.position.z - b.transform.position.z), 2 * Bus.HalfWidth, "집결소에서는 나란히 선다");
        }
        [Test] public void 길을_막은_기체를_돌아간다()
        {
            foreach (float ahead in new[] { 30f, 16f }) // 달리다 멀리서 막힌 경우와 가까이에서 막힌 경우. 그보다 가까우면 버스가 서서 옆으로 민다
            {
                Open(); var (a, _) = Buses(); a.Place(70); var on = a.Track.Point(a.At + ahead); road.Block(on, 1.6f); Assert.IsTrue(a.Route(road, Mission06.GoalFront), $"{ahead}m 앞"); float gap = a.Track.Gap(on, a.At); var hit = Scrapes(a.Track, a.At, 0.05f); Debug.Log($"[CF] {ahead}m 앞이 막힘: 비켜 간 거리 {gap:0.0}m, 여유 {a.Margin:0.00}m, 닿는 곳 {string.Join(" / ", hit.Take(6))}"); Assert.Greater(gap, Bus.HalfWidth + 1.6f, $"{ahead}m 앞"); Assert.IsEmpty(hit);
            }
        }
        [Test] public void 광장의_물건이_제자리에_있다()
        {
            Open(); var w = mission.Walker.transform; Assert.AreEqual(MapMarkers(mission).One("kaya").At.x, w.position.x, 0.1f); var front = w.position + w.forward * 6.5f + Vector3.up * 2.4f; Assert.IsFalse(Physics.CheckCapsule(front - Vector3.up * 1.1f, front + Vector3.up * 1.4f, 1.05f, 1 << Layers.World), "보행기 앞에 B2가 설 자리가 있다"); Assert.IsFalse(Physics.Linecast(front, w.position + w.forward * 2 + Vector3.up * 2.4f, 1 << Layers.World)); var zone = mission.Supply.GetComponent<RepairZone>(); Assert.Greater(zone.Radius, 4); Assert.IsFalse(Physics.CheckSphere(zone.transform.position + Vector3.up * 2, 1.4f, 1 << Layers.World));
        }
        static MapMarkers MapMarkers(Mission06 _) => Object.FindFirstObjectByType<MapMarkers>();
    }

    /// <summary>7번 미션: 표지판을 치우면 버스가 동쪽 변전소까지 가고, 카야가 걸어갈 자리와 벽 뒤가 비어 있는지 본다.</summary>
    public sealed class OctoberTests
    {
        static Mission07 mission; static Road road; static Bus bus; static Vector3 signAt; static Quaternion signTurn;
        static void Open(bool clear)
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/City_M07.unity"); mission = Object.FindFirstObjectByType<Mission07>(); Assert.IsNotNull(mission); signAt = mission.Sign.position; signTurn = mission.Sign.rotation; if (clear) Put(1); var own = GameObject.Find("Map").transform.Find("Movers/bus").GetComponentsInChildren<Collider>(); Assert.AreEqual(1, own.Length); foreach (var c in own) c.enabled = false; Physics.SyncTransforms(); road = new Road(Mission07.Street, 0); bus = Bus.Take("bus", "버스", Vector3.right);
        }
        static void Put(float k) { var (p, q) = Mission07.SignPose(signAt, signTurn, k); mission.Sign.SetPositionAndRotation(p, q); }
        static MapMarkers.Spot Spot(string n) => Object.FindFirstObjectByType<MapMarkers>().Spots.First(s => s.Name == n);
        [Test] public void 버스가_동쪽_변전소_앞까지_닿지_않고_간다()
        {
            Open(true); Assert.IsTrue(bus.Route(road, Mission07.BusGoal)); var hit = new List<string>(); for (float s = bus.At; s <= bus.Track.Length; s += 0.5f) { var (f, b) = Bus.Axles(bus.Track, s); f.y = b.y = 0; foreach (var c in Physics.OverlapBox((f + b) / 2 + Vector3.up * 2.2f, new Vector3(Bus.HalfWidth - 0.05f, 1.5f, Bus.HalfLength - 0.05f), Quaternion.LookRotation(f - b), 1 << Layers.World)) hit.Add($"{s:0}m {(f + b) / 2} {c.name}"); }
            Debug.Log($"[CF] 7번 버스 길이 {bus.Track.Length - bus.At:0}m, 여유 {bus.Margin:0.00}m, 닿는 곳 {string.Join(" / ", hit.Take(8))}"); Assert.IsEmpty(hit); Assert.Greater(bus.Margin, 0.3f); foreach (float x in new[] { Mission07.Before, Mission07.Past, Mission07.Corner }) { bus.Place(x); Assert.AreEqual(x, bus.transform.position.x, 2.2f); Assert.Greater(Vector3.Dot(bus.transform.forward, Vector3.right), 0.7f, "동쪽을 본다"); }
        }
        [Test] public void 표지판을_치우기_전에는_버스가_못_지나간다() { Open(false); Assert.IsFalse(bus.Route(road, Mission07.BusGoal)); }
        [Test] public void 카야가_설_자리가_비어_있다()
        {
            Open(true); var stand = Mission07.SwitchSpot; foreach (var p in new[] { Spot("start").At, Mission07.SignSpot, Mission07.Aside, Mission07.Yard, stand, Mission07.Behind, new Vector3(127.2f, 0.3f, -2.6f), new Vector3(116, 0.5f, -2) }) { Assert.IsTrue(Physics.Raycast(p + Vector3.up * 2.5f, Vector3.down, out var h, 6, Layers.WorldMask), $"{p}: 바닥이 없다"); var o = Physics.OverlapCapsule(h.point + Vector3.up * 1.7f, h.point + Vector3.up * 3.6f, 1.1f, Layers.WorldMask); Assert.IsEmpty(o.Select(c => c.name), $"{p}"); }
            Put(0); Physics.SyncTransforms(); Assert.IsEmpty(Physics.OverlapSphere(Mission07.SignSpot + Vector3.up * 2.4f, 1.2f, Layers.WorldMask), "표지판 앞에 설 수 있다");
            var nav = UnityEngine.AI.NavMesh.AddNavMeshData(Nav.Make(new Bounds(new Vector3(0, 12, 0), new Vector3(300, 60, 212)))); try { string Walk(Vector3 a, Vector3 b) { UnityEngine.AI.NavMesh.SamplePosition(a, out var x, 3, -1); UnityEngine.AI.NavMesh.SamplePosition(b, out var y, 3, -1); var p = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(x.position, y.position, -1, p); return p.status.ToString(); } Assert.AreEqual("PathComplete", Walk(Spot("start").At, Mission07.SignSpot)); Assert.AreEqual("PathComplete", Walk(Mission07.Yard, stand)); } finally { nav.Remove(); }
        }
        [Test] public void 스위치_앞에서는_파수가_보이고_벽_뒤에서는_안_보인다()
        {
            Open(true); var dome = mission.Pasu.Glow.transform.position; var block = mission.Pasu.GetComponentsInChildren<Collider>(); foreach (var c in block) c.enabled = false; Physics.SyncTransforms(); var eye = Vector3.up * 3.3f; Assert.IsFalse(Physics.Linecast(Mission07.SwitchSpot + eye, dome, out var h, Layers.WorldMask), h.collider ? h.collider.name + h.point : ""); foreach (float side in new[] { -1.2f, 1.2f }) { Assert.IsTrue(Physics.Raycast(Mission07.Behind + eye + Vector3.forward * side, Vector3.left, out var w, 4, Layers.WorldMask), "벽이 바로 앞에 있다"); Assert.AreEqual("slitwall", w.collider.name); } Assert.IsTrue(Physics.Linecast(Mission07.Behind + eye, dome, Layers.WorldMask), "벽이 카야를 가린다"); Assert.IsFalse(Physics.Linecast(Mission07.Behind + eye, Mission07.Behind + eye + Vector3.left * 6, out var g, Layers.WorldMask), "벽 틈이 눈앞에 있다 " + (g.collider ? g.collider.name + g.point : "")); Assert.AreEqual(25, mission.Pasu.Plates.Length, "켜지는 판의 수는 B1-P 모델의 머리에서 정해진다");
        }
        [Test] public void 임무_물건이_이어져_있다()
        {
            Open(false); foreach (var o in new Object[] { mission.Cab, mission.Cab.Lamp, mission.Cab.Boom, mission.Cab.Cable, mission.Cab.Note, mission.MateLamp, mission.Pasu, mission.Sign, mission.Lever, mission.Hand, mission.Alarm }) Assert.IsNotNull(o); Assert.AreEqual(2, mission.Cab.Lamp.Lights.Length); Assert.Greater(Quaternion.Angle(mission.Sign.rotation, Mission07.SignPose(signAt, signTurn, 1).Turn), 85); Assert.AreEqual(12, Object.FindFirstObjectByType<LampRow>().Steps("street"));
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) Assert.IsNotNull(m, r.name);
        }
    }
}
