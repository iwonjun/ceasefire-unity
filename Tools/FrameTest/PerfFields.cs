using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ceasefire
{
    /// <summary>
    /// 전장 맵 13개를 잰다. 임무 자리 여러 곳에서 여섯 방향을 둘러보고, 만들 때 정한 시점도 함께 훑어 가장 느린 방향을 찾는다.
    /// 화면에는 늘 기체 다섯 대를 세우고, 차례로 켜지는 등은 모두 켠 채(가장 무거운 상태)로 잰다. 느린 맵이면 이어서 항목별로 비교한다.
    /// </summary>
    public sealed partial class PerfRun
    {
        const float Eye = 4.4f;
#if UNITY_EDITOR
        const float Slow = 0; // 미리 돌릴 때는 비교 부분도 지나가 본다
#else
        const float Slow = 12;
#endif
        struct Pose { public string Name; public Vector3 At; public Quaternion Look; public float Fov, Gpu; }

        IEnumerator Fields()
        {
            var a = Environment.GetCommandLineArgs(); int m = Array.IndexOf(a, "-maps"); var views = File.ReadAllLines(Path.Combine(Application.dataPath, Application.isEditor ? "../../Build/Perf/views.csv" : "../views.csv")).Select(l => l.Split(';')).Where(v => m < 0 || a[m + 1].Split(',').Contains(v[0])).ToList(); foreach (var map in views.Select(v => v[0]).Distinct()) yield return Quietly(map, () => Field(map, views.Where(v => v[0] == map).ToList()));
        }
        IEnumerator Field(string map, List<string[]> views)
        {
            Time.timeScale = 1; float t0 = Time.realtimeSinceStartup; var load = SceneManager.LoadSceneAsync(map); if (load == null) { Debug.LogError("[CF] 장면이 빌드에 없다: " + map); yield break; } while (!load.isDone) yield return null; float took = Time.realtimeSinceStartup - t0; yield return null;
            var row = FindFirstObjectByType<LampRow>(); if (row) foreach (var l in row.Lamps) { if (l.Light) l.Light.enabled = true; if (l.Glow) l.Glow.SetActive(true); }
            var mechs = new[] { "RX02", "R21", "B1", "R22", "R21" }.Select(n => { var g = Instantiate(GameAssets.Prefab(n)); g.SetActive(true); return g; }).ToList(); foreach (var c in mechs.SelectMany(m => m.GetComponentsInChildren<Collider>())) c.enabled = false; Physics.SyncTransforms(); var cam = Camera.main; float fov = 57;
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); var poses = new List<Pose>(); foreach (var v in views) if (!v[1].Contains("over")) { Vector3 a = Rbx.Point(N(v[2]), N(v[3]), N(v[4])), b = Rbx.Point(N(v[5]), N(v[6]), N(v[7])); poses.Add(new Pose { Name = v[1], At = a, Look = Quaternion.LookRotation(b - a), Fov = N(v[8]) }); }
            // 임무 자리 가운데 서로 멀리 떨어진 일곱 곳
            var spots = FindFirstObjectByType<MapMarkers>().Spots.ToList(); var picked = new List<MapMarkers.Spot>(); while (picked.Count < 7 && spots.Count > 0) { var next = picked.Count == 0 ? spots[0] : spots.OrderByDescending(s => picked.Min(p => Vector3.Distance(p.At, s.At))).First(); spots.Remove(next); if (picked.Count > 0 && picked.Min(p => Vector3.Distance(p.At, next.At)) < 12) break; var at = next.At + Vector3.up * Eye; if (!Physics.CheckSphere(at, 0.6f, Layers.WorldMask)) picked.Add(next); }
            int k = 0; foreach (var s in picked) { k++; for (int y = 0; y < 360; y += 60) poses.Add(new Pose { Name = $"{s.Name}{k}_{y}", At = s.At + Vector3.up * Eye, Look = Quaternion.Euler(3, y, 0), Fov = fov }); }
            void Go(Pose p)
            {
                cam.transform.SetPositionAndRotation(p.At, p.Look); cam.fieldOfView = p.Fov; Vector3 d = Vector3.ProjectOnPlane(p.Look * Vector3.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, d); var spread = new[] { new Vector2(-2.6f, 9), new Vector2(3.5f, 22), new Vector2(-7, 28), new Vector2(10, 38), new Vector2(-1, 46) };
                for (int i = 0; i < mechs.Count; i++) { var at = p.At + r * spread[i].x + d * spread[i].y; at.y = Physics.Raycast(at + Vector3.up * 2, Vector3.down, out var hit, 40, Layers.WorldMask) ? hit.point.y : p.At.y - Eye; mechs[i].transform.SetPositionAndRotation(at, Quaternion.LookRotation(i == 0 ? d : -d)); }
            }
            yield return new WaitForSecondsRealtime(1.5f);
            for (int i = 0; i < poses.Count; i++) { var p = poses[i]; Go(p); for (int f = 0; f < 7; f++) yield return null; var g = new List<float>(); float end = Time.realtimeSinceStartup + 0.14f; while (Time.realtimeSinceStartup < end || g.Count < 6) { yield return null; g.Add(Now().Gpu); } p.Gpu = Part(g, 0.5f); poses[i] = p; }
            var order = poses.OrderByDescending(p => p.Gpu).ToList(); Pose worst = order[0]; float most = 0; foreach (var p in order.Take(3)) { Go(p); yield return Measure(map, p.Name, "base", 0.35f, 0.8f); if (last > most) { most = last; worst = p; } }
            Go(worst); yield return null; yield return Shot($"{map}_worst"); var l2 = poses.Select(p => p.Gpu).ToList(); Debug.Log(FormattableString.Invariant($"[CF] 맵 {map}: 읽기 {took:0.0}초, 방향 {poses.Count}개, GPU 가운데 {Part(l2, 0.5f):0.0}ms, 가장 무거운 곳 {worst.Name} {worst.At} {most:0.0}ms, 등 {(row ? row.Lamps.Length : 0)}")); rows.AppendLine(FormattableString.Invariant($"{map},all,typical,{poses.Count},{took:0.00},0,0,{Part(l2, 0.5f):0.00},{Part(l2, 0.95f):0.00},0,0"));
            if (most > Slow) { Time.timeScale = 0; yield return Compare(map, worst.Name, Main); Time.timeScale = 1; } foreach (var m in mechs) Destroy(m);
        }
    }
}
