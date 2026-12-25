using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire.Tests
{
    /// <summary>맵의 걸을 수 있는 자리마다 열두 방향으로 카메라를 놓아 보고, 눈에 보이는 벽이 기체를 가리는지 센다. 게임은 실행하지 않는다.</summary>
    public sealed class CameraTests
    {
        const int Seen = 31; NavMeshDataInstance nav;
        [TearDown] public void Clean() => nav.Remove();

        [Test] public void 벽이_기체를_가리지_않는다()
        {
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Camp07.unity"); var look = GameObject.Find("Map").transform.Find("Look");
            foreach (var f in look.GetComponentsInChildren<MeshFilter>()) { if (f.name.Contains("Decal") || f.name.StartsWith("ENV_") || f.name.Contains("Mark")) continue; var go = new GameObject(f.name) { layer = Seen }; go.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation); go.transform.localScale = f.transform.lossyScale; go.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
            Physics.SyncTransforms(); nav = NavMesh.AddNavMeshData(Nav.Make(new Bounds(new Vector3(0, 10, 60), new Vector3(200, 60, 300)), 1.5f, 4.6f));
            var spots = new List<Vector3>(); for (float x = -60; x <= 60; x += 3) for (float z = -60; z <= 180; z += 3) if (NavMesh.SamplePosition(new Vector3(x, 0, z), out var h, 1, NavMesh.AllAreas)) spots.Add(h.position);
            // 플레이어만 막는 벽 너머는 갈 수 없는 곳이다. 기지 한가운데에서 이어지는 자리만 남긴다
            var open = new List<Vector3> { spots.OrderBy(p => (p - new Vector3(0, 0, 40)).sqrMagnitude).First() }; var rest = new HashSet<Vector3>(spots); rest.Remove(open[0]);
            for (int i = 0; i < open.Count; i++) foreach (var p in rest.Where(p => (p - open[i]).magnitude < 4.6f && !Physics.Linecast(open[i] + Vector3.up * 2, p + Vector3.up * 2, Layers.WorldMask | 1 << Layers.PlayerWall)).ToArray()) { open.Add(p); rest.Remove(p); }
            Debug.Log($"[CF] 걸을 수 있는 자리 {spots.Count}, 플레이어가 갈 수 있는 자리 {open.Count}, 북쪽 끝 {open.Max(p => p.z):0}"); spots = open;
            foreach (float drag in new[] { 0f, 2.2f })
            {
                int all = 0, hidden = 0, tight = 0, aim = 0; var who = new Dictionary<string, int>(); var aims = new Dictionary<string, int>(); var where = new Dictionary<string, string>();
                foreach (var at in spots) for (int k = 0; k < 12; k++) foreach (float pitch in new[] { -4f, 20f })
                {
                    var q = Quaternion.Euler(-pitch, k * 30, 0); var body = at + Vector3.up * 3; var focus = body - Quaternion.Euler(0, k * 30, 0) * Vector3.forward * drag; var side = CameraRig.Fit(body, focus, q, out float back); var eye = side + q * Vector3.back * back; all++;
                    if ((eye - body).magnitude < 2) tight++; int block = 0; string by = null; int mid = 0; for (int i = -2; i <= 2; i++) { var a = side + q * new Vector3(i * 0.45f, 0, 0); var b = a + q * Vector3.back * back; if (Physics.Linecast(a, b, out var m, 1 << Seen) || Physics.Linecast(b, a, out m, 1 << Seen)) { mid++; by = m.collider.name; } } if (mid >= 2) { aim++; aims.TryGetValue(by, out int c); aims[by] = c + 1; where["조준 " + by] = $"{at} {k * 30}도 {back:0.0}m"; }
                    foreach (var p in new[] { new Vector3(0, 2.6f, 0), new Vector3(0, 4.2f, 0), new Vector3(0, 1.2f, 0), new Vector3(1.1f, 2.6f, 0), new Vector3(-1.1f, 2.6f, 0) }) { var to = at + Quaternion.Euler(0, k * 30, 0) * p; if (Physics.Linecast(to, eye, out var hit, 1 << Seen) || Physics.Linecast(eye, to, out hit, 1 << Seen)) { block++; by = hit.collider.name; } }
                    if (block < 4) continue; hidden++; who.TryGetValue(by, out int n); who[by] = n + 1; where[by] = $"{at} {k * 30}도";
                }
                Debug.Log($"[CF] 카메라 뒤처짐 {drag}: 자리 {spots.Count}, 화면 {all}, 가려짐 {hidden} ({100f * hidden / all:0.0}%), 조준점 가림 {aim} ({100f * aim / all:0.0}%), 너무 가까움 {tight} | " + string.Join(", ", who.OrderByDescending(w => w.Value).Take(14).Select(w => $"{w.Key} {w.Value} @{where[w.Key]}")) + " | 조준 " + string.Join(", ", aims.OrderByDescending(w => w.Value).Take(10).Select(w => $"{w.Key} {w.Value} @{where["조준 " + w.Key]}")));
                Assert.Less(100f * hidden / all, 0.5f, "벽에 가린 화면(%)"); Assert.Less(100f * aim / all, 0.5f, "조준점이 벽에 가린 화면(%)"); // 고치기 전에는 뒤처질 때 8.3%였다
            }
        }
    }
}
