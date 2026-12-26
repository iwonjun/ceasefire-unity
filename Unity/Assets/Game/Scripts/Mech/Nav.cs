using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Ceasefire
{
    /// <summary>싸움터의 충돌 상자로 길찾기 바닥을 시작할 때 한 번 만든다.</summary>
    public static class Nav
    {
        static NavMeshDataInstance instance;
        public static void Build(Bounds area) { instance.Remove(); instance = NavMesh.AddNavMeshData(Make(area)); }
        /// <summary>충돌만 보고 바닥을 만든다. 기본값은 일반 기체 크기</summary>
        public static NavMeshData Make(Bounds area, float radius = 1.5f, float height = 4.6f, float climb = 0.5f)
        {
            var sources = new List<NavMeshBuildSource>(); NavMeshBuilder.CollectSources(area, Layers.WorldMask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var s = NavMesh.GetSettingsByIndex(0); s.agentRadius = radius; s.agentHeight = height; s.agentClimb = climb; s.agentSlope = 35; s.overrideVoxelSize = true; s.voxelSize = Mathf.Min(0.5f, radius / 3); // P-6 북쪽 경사로가 31도다
            return NavMeshBuilder.BuildNavMeshData(s, sources, area, Vector3.zero, Quaternion.identity);
        }
        /// <summary>가장 가까운 바닥. 벽에 붙어 서면 머리 위의 지붕이 먼저 잡히므로 발밑 가까이부터 찾는다</summary>
        public static bool Snap(Vector3 p, out Vector3 on, float reach = 12) { bool ok = NavMesh.SamplePosition(p, out var h, Mathf.Min(2.5f, reach), NavMesh.AllAreas) || NavMesh.SamplePosition(p, out h, reach, NavMesh.AllAreas); on = ok ? h.position : p; return ok; }
    }

    /// <summary>목적지까지 가는 길을 가끔만 다시 찾아 다음에 갈 방향을 준다.</summary>
    public sealed class PathFollower
    {
        NavMeshPath path; Vector3[] corners = System.Array.Empty<Vector3>(); int at; float next; Vector3 goal; Vector3 lastPos; float stuck;
        public bool HasPath => corners.Length > 0;
        public Vector3 Direction(Vector3 from, Vector3 to, out float left)
        {
            if (Time.time > next || (to - goal).sqrMagnitude > 9)
            {
                next = Time.time + Random.Range(0.35f, 0.6f); goal = to; path ??= new NavMeshPath(); // 필드에서 만들면 컴포넌트가 생길 때 오류가 난다
                if (Nav.Snap(from, out var a) && Nav.Snap(to, out var b) && NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path)) { corners = path.corners; at = 1; }
            }
            left = Vector3.Distance(from, to);
            while (at < corners.Length - 1 && Flat(corners[at] - from).magnitude < 1.6f) at++;
            var d = at < corners.Length ? Flat(corners[at] - from) : Flat(to - from);
            if ((from - lastPos).sqrMagnitude < 0.0004f) stuck += Time.deltaTime; else stuck = 0; lastPos = from;
            return d.sqrMagnitude < 0.04f ? Vector3.zero : d.normalized;
        }
        /// <summary>벽에 걸려 못 움직인 시간(초)</summary>
        public float Stuck => stuck;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
