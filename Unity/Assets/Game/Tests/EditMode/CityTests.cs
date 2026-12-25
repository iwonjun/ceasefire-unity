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
}
