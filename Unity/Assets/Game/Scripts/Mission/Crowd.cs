using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>등불을 들고 줄지어 걷는 사람들. 사람은 그리지 않고 등불만 보인다. 걸을 때는 손 높이에서 흔들리고, 멈추면 바닥에 내려놓는다. 맨 앞은 낡은 복구 보행기다.</summary>
    public sealed class Crowd : MonoBehaviour
    {
        public Transform[] People; public const float Gap = 2.3f, Speed = 3, First = 4; /* 사람 사이, 걷는 빠르기, 맨 앞과의 간격 */ readonly List<Vector3> route = new List<Vector3>(); readonly List<float> at = new List<float>();
        /// <summary>맨 앞이 지나온 거리(m)</summary>
        public float Head; public bool Go, Down; public float Length => at[at.Count - 1]; public float Size => First + People.Length * Gap; float lie; Vector3 last;
        public int Inside { get; private set; }

        public void Begin(List<Vector3> path, float head)
        {
            route.Clear(); at.Clear(); float sum = 0; for (int i = 0; i < path.Count; i++) { if (i > 0) sum += Vector3.Distance(path[i], path[i - 1]); route.Add(path[i]); at.Add(sum); } Head = head; for (int i = 0; i < People.Length; i++) People[i].position = Ground(Place(i));
        }
        /// <summary>길을 따라 s미터 간 자리</summary>
        public Vector3 On(float s) => On(s, out _);
        public Vector3 On(float s, out Vector3 dir)
        {
            s = Mathf.Clamp(s, 0, Length); int i = 1; while (i < at.Count - 1 && at[i] < s) i++; dir = (route[i] - route[i - 1]).normalized; return Vector3.Lerp(route[i - 1], route[i], Mathf.InverseLerp(at[i - 1], at[i], s));
        }
        // 아직 길에 오르지 않은 사람은 천막 앞에 모여 있다
        Vector3 Place(int i)
        {
            float s = Head - First - i * Gap; if (s <= 0) { float a = i * 2.4f, r = 1.2f + 0.42f * i; return route[0] + new Vector3(Mathf.Cos(a) * r * 0.7f, 0, Mathf.Sin(a) * r); } var p = On(s, out var d); return p + new Vector3(d.z, 0, -d.x) * ((i * 7 % 5 - 2) * 0.55f);
        }
        /// <summary>들고 가는 등불은 손 높이에서 걸음에 맞춰 흔들리고, 멈추면 내려놓는다</summary>
        public static void Carry(Transform person, bool moving, float dt, float seed = 0)
        {
            var l = person.GetChild(0); var at = l.localPosition; at.y = Mathf.MoveTowards(at.y, moving ? 0.58f : 0, dt * 1.1f); l.localPosition = at; float k = at.y / 0.58f, t = Time.time * 6 + seed * 1.7f; l.localRotation = Quaternion.Euler(Mathf.Sin(t) * 9 * k, 0, Mathf.Cos(t * 0.5f) * 5 * k);
        }
        static Vector3 Ground(Vector3 p) => Physics.Raycast(new Vector3(p.x, 3, p.z), Vector3.down, out var h, 6, Layers.WorldMask) ? h.point : new Vector3(p.x, 0, p.z);
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0 || at.Count == 0) return; if (Go) Head = Mathf.Min(Head + Speed * dt, Length + Size + 2); lie = Mathf.MoveTowards(lie, Down ? 1 : 0, dt * (Down ? 2.2f : 0.8f)); var kaya = Mission.I ? Mission.I.Kaya : null;
            for (int i = 0; i < People.Length; i++)
            {
                var p = People[i]; if (!p.gameObject.activeSelf) continue; if (Head - First - i * Gap >= Length) { p.gameObject.SetActive(false); Inside++; continue; } // 문 안으로 들어갔다
                var to = Place(i); if (kaya) { var off = to - kaya.transform.position; off.y = 0; if (off.magnitude < 2.6f) to += (off.sqrMagnitude > 0.01f ? off.normalized : Vector3.right) * (2.6f - off.magnitude); } // 기체의 발을 비킨다
                var was = p.position; to.y = was.y; var next = lie > 0.3f ? was : Vector3.MoveTowards(was, to, Speed * 1.35f * dt); bool moving = (next - was).sqrMagnitude > 1e-6f; p.position = moving ? Ground(next) : was; float face = p.eulerAngles.y; if (moving) face = Mathf.MoveTowardsAngle(face, Quaternion.LookRotation(next - was).eulerAngles.y, 200 * dt); p.rotation = Quaternion.Euler(0, face, 0); Carry(p, moving, dt, i);
            }
        }
    }
}
