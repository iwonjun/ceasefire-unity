using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>
    /// 두 나라의 확성기 방송. 3번에서 되살아난 탑에서 겹쳐 울리기 시작해, 12번에서 스위치를 내릴 때 함께 끊긴다.
    /// 들리는 것은 말의 높낮이뿐이고, 무슨 말인지는 자막이 맡는다. 싸움터에서는 나팔이 있는 자리에서, 대화 화면에서는 평평하게 들린다
    /// </summary>
    public sealed class Broadcast : MonoBehaviour
    {
        sealed class Horn { public AudioSource Air; public string Voice; public float Full; }
        readonly List<Horn> horns = new List<Horn>(); float level, want, rate = 0.8f, pitch = 1; bool cut; static string speaking; static float speakingTo;
        /// <summary>지금 말하고 있는 방송의 목소리. 방송 대사가 아니면 null</summary>
        public static string Voice(string who) => who == "casth" ? "pa_harven" : who == "castv" ? "pa_volen" : null;
        public static Broadcast Here(Transform parent) { var b = new GameObject("Broadcast").AddComponent<Broadcast>(); b.transform.SetParent(parent, false); return b; }
        /// <summary>대화 화면의 방송. 둘 다면 왼쪽이 하르벤, 오른쪽이 볼렌이다</summary>
        public static Broadcast Flat(Transform parent, bool both) { var b = Here(parent); b.Add("pa_harven", 0.5f, both ? -0.55f : 0); if (both) b.Add("pa_volen", 0.5f, 0.55f); return b; }
        void Add(string voice, float full, float pan) { var s = Sound.Loop(voice, transform, 0, true); s.panStereo = pan; s.time = s.clip ? Random.value * s.clip.length * 0.9f : 0; horns.Add(new Horn { Air = s, Voice = voice, Full = full }); }
        /// <summary>나팔을 벽이나 탑에 단다</summary> <param name="at">받침이 붙는 자리</param> <param name="way">나팔이 향하는 쪽</param>
        public Transform Mount(string voice, Vector3 at, Vector3 way, float size = 1)
        {
            var g = new GameObject("Horn_" + voice).transform; g.SetParent(transform, false); g.SetPositionAndRotation(at, Quaternion.LookRotation(way)); g.localScale = Vector3.one * size; Model(g);
            var s = Sound.Loop(voice, g, 0); s.minDistance = 16; s.maxDistance = 240; s.spatialBlend = 0.9f; s.time = s.clip ? Random.value * s.clip.length * 0.9f : 0; horns.Add(new Horn { Air = s, Voice = voice, Full = 0.85f }); return g;
        }
        /// <summary>중계소 R-4의 탑. 첫 층계참 난간의 두 모서리에 하나씩 걸려 있다</summary>
        public static readonly Vector3 TowerHorns = new Vector3(0, 20.1f, 5.4f);
        public static Broadcast Tower(Transform parent) { var b = Here(parent); foreach (int s in new[] { -1, 1 }) { var way = new Vector3(s * 0.6f, -0.22f, -1).normalized; b.Mount(s < 0 ? "pa_harven" : "pa_volen", new Vector3(s * 2.1f, 20.1f, 5.9f) + way * 0.9f, way, 1.7f); } return b; }
        /// <summary>방송의 크기(0~1)를 천천히 바꾼다</summary>
        public void Set(float to, float speed = 0.8f) { want = to; rate = speed; if (to > 0) { cut = false; pitch = 1; } }
        /// <summary>전기가 끊긴다. 목소리가 늘어지며 한꺼번에 멎는다</summary>
        public void Cut() => cut = true; public bool Silent => level <= 0.001f || pitch <= 0.05f;
        /// <summary>방송이 자막의 말을 하는 동안 그 목소리가 앞으로 나온다. 매 프레임 불러도 된다</summary>
        public static void Say(string who, float time = 0.3f) { var v = Voice(who); if (v == null) return; speaking = v; speakingTo = Time.unscaledTime + time; }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; if (Time.unscaledTime > speakingTo) speaking = null; level = Mathf.MoveTowards(level, want, rate * dt); if (cut && (pitch = Mathf.MoveTowards(pitch, 0, dt / 0.55f)) <= 0) level = want = 0;
            foreach (var h in horns) { if (!h.Air) continue; float to = level * h.Full * (speaking == null ? 0.42f : speaking == h.Voice ? 1 : 0.2f) * (cut ? pitch : 1) * Settings.Effects * Sound.Fight; h.Air.volume = Mathf.MoveTowards(h.Air.volume, to, 2.4f * dt); h.Air.pitch = Mathf.Max(0.02f, pitch); }
        }

        // ---- 모양. 바깥 나팔, 안쪽의 되꺾인 나팔, 뒤의 진동판 통, 벽에 거는 받침을 한 번 만들어 함께 쓴다
        static Mesh shell, inside, frame; static Material paint, dark;
        static void Model(Transform to)
        {
            if (!shell)
            {
                var flare = new List<Vector2> { new Vector2(0, -0.34f), new Vector2(0.095f, -0.34f), new Vector2(0.112f, -0.32f), new Vector2(0.112f, -0.15f), new Vector2(0.1f, -0.13f), new Vector2(0.066f, -0.12f) }; for (int i = 0; i <= 12; i++) { float k = i / 12f; flare.Add(new Vector2(0.066f + 0.274f * Mathf.Pow(k, 2.3f), -0.1f + 0.46f * k)); } flare.Add(new Vector2(0.356f, 0.366f)); flare.Add(new Vector2(0.36f, 0.38f)); flare.Add(new Vector2(0.35f, 0.39f)); flare.Add(new Vector2(0.334f, 0.382f)); shell = Lathe(flare);
                var back = new List<Vector2>(); for (int i = 12; i >= 0; i--) { float k = i / 12f; back.Add(new Vector2(0.052f + 0.274f * Mathf.Pow(k, 2.3f), -0.08f + 0.455f * k)); } back.Add(new Vector2(0, -0.08f)); var horn = Lathe(back); var bell = Lathe(new List<Vector2> { new Vector2(0, 0.3f), new Vector2(0.05f, 0.295f), new Vector2(0.088f, 0.265f), new Vector2(0.1f, 0.21f), new Vector2(0.086f, 0.15f), new Vector2(0.05f, 0.05f), new Vector2(0.04f, -0.06f) }, true); inside = Join(horn, bell);
                frame = Join(Box(new Vector3(0, -0.13f, -0.2f), new Vector3(0.3f, 0.02f, 0.07f)), Box(new Vector3(-0.145f, -0.06f, -0.2f), new Vector3(0.016f, 0.14f, 0.06f)), Box(new Vector3(0.145f, -0.06f, -0.2f), new Vector3(0.016f, 0.14f, 0.06f)), Box(new Vector3(0, 0, -0.2f), new Vector3(0.31f, 0.026f, 0.026f)), Box(new Vector3(0, -0.13f, -0.36f), new Vector3(0.06f, 0.06f, 0.3f)), Box(new Vector3(0, -0.13f, -0.51f), new Vector3(0.2f, 0.24f, 0.024f)));
                var m = Resources.Load<Material>("Fx/Horn"); paint = m; dark = new Material(m) { name = "HornInside", color = new Color(0.16f, 0.165f, 0.16f) };
            }
            Part(to, shell, paint); Part(to, inside, dark); Part(to, frame, dark);
        }
        static void Part(Transform to, Mesh mesh, Material look) { var g = new GameObject(mesh.name); g.transform.SetParent(to, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = look; }
        /// <summary>옆모습(반지름, 앞뒤)을 z축 둘레로 돌린다</summary>
        static Mesh Lathe(List<Vector2> side, bool outward = false)
        {
            const int n = 36; var at = new List<Vector3>(); var tri = new List<int>(); for (int i = 0; i < side.Count; i++) for (int k = 0; k <= n; k++) { float a = k * Mathf.PI * 2 / n; at.Add(new Vector3(Mathf.Cos(a) * side[i].x, Mathf.Sin(a) * side[i].x, side[i].y)); }
            for (int i = 0; i + 1 < side.Count; i++) for (int k = 0; k < n; k++) { int a = i * (n + 1) + k, b = a + n + 1; tri.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); } if (outward) tri.Reverse(); var m = new Mesh { name = "Horn" }; m.SetVertices(at); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static Mesh Box(Vector3 at, Vector3 size)
        {
            var p = new List<Vector3>(); var tri = new List<int>(); foreach (var f in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }) { var u = Mathf.Abs(f.y) > 0.5f ? Vector3.forward : Vector3.up; var r = Vector3.Cross(u, f); int s = p.Count; foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) p.Add(at + Vector3.Scale(f + r * x + u * y, size) / 2); tri.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); }
            var m = new Mesh { name = "HornFrame" }; m.SetVertices(p); m.SetTriangles(tri, 0); m.RecalculateNormals(); return m;
        }
        static Mesh Join(params Mesh[] all) { var c = new CombineInstance[all.Length]; for (int i = 0; i < all.Length; i++) c[i] = new CombineInstance { mesh = all[i], transform = Matrix4x4.identity }; var m = new Mesh { name = all[0].name }; m.CombineMeshes(c); return m; }
    }
}
