using System.Collections.Generic;
using UnityEngine;

namespace Ceasefire
{
    /// <summary>수송차의 화물에 씌운 덮개. 안에서 밀면 부풀고, 찢어지면 가운데가 갈라져 양옆으로 흘러내린다. 자리는 수송차 기준이고 앞이 +z다</summary>
    public sealed class Tarp : MonoBehaviour
    {
        const float Wide = 2.05f, Sill = 2.7f, Tall = 2.75f, Back = -5.75f, Front = 1.55f; const int Across = 14, Along = 40;
        sealed class Half { public Mesh Mesh; public float Side; public Vector3[] At; }
        readonly List<Half> halves = new List<Half>(); readonly List<GameObject> straps = new List<GameObject>(); float push, tear = -1, seed; bool dirty; Material look;

        /// <summary>안에서 미는 정도(0~1)</summary>
        public float Push { set { push = value; dirty = true; } }

        public static Tarp Cover(Transform truck)
        {
            var t = new GameObject("Tarp").AddComponent<Tarp>(); t.transform.SetParent(truck, false); t.seed = 3.7f; var look = t.look = new Material(Resources.Load<Material>("Fx/Tarp")); look.color = new Color(0.17f, 0.19f, 0.2f); /* 비에 젖은 검은 덮개 */ foreach (float side in new[] { -1f, 1f }) t.halves.Add(t.Sheet(side, look)); t.Shape();
            foreach (float z in new[] { -4.7f, -2.9f, -1.1f, 0.7f }) t.straps.Add(t.Strap(z, look)); return t;
        }
        public void Tear() { tear = 0; push = 0; foreach (var s in straps) s.SetActive(false); }

        /// <param name="a">가로로 -1(왼쪽 널)에서 1(오른쪽 널)</param> <param name="z">수송차의 앞뒤</param>
        Vector3 Rest(float a, float z, float lift)
        {
            float b = Mathf.Clamp((z - (Back + Front) / 2) / ((Front - Back) / 2), -1, 1), end = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(b), 6)), 0.42f), turn = a * Mathf.PI / 2, s = Mathf.Sin(turn), c = Mathf.Cos(turn); float x = Wide * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.6f), y = Mathf.Pow(Mathf.Max(0, c), 0.5f);
            // 안에 든 것의 어깨와 등. 천은 그 사이에서 처지고 옆에는 세로 주름이 진다
            float load = 0.78f + 0.24f * Mathf.Exp(-Mathf.Pow((z + 2.5f) / 1.5f, 2)) + 0.16f * (Mathf.PerlinNoise(x * 0.55f + seed, z * 0.6f + seed) - 0.5f); float fold = 0.07f * Mathf.Sin(z * 5.2f + 3 * Mathf.PerlinNoise(z * 0.7f, a + seed)) * Mathf.Pow(Mathf.Abs(s), 3);
            float bulge = push * (Mathf.Exp(-(Mathf.Pow((z + 3.3f) / 0.9f, 2) + Mathf.Pow((x - 0.5f) / 0.9f, 2))) + 0.8f * Mathf.Exp(-(Mathf.Pow((z + 1.5f) / 0.8f, 2) + Mathf.Pow((x + 0.6f) / 0.8f, 2)))); return new Vector3(x * (0.93f + 0.07f * end) + Mathf.Sign(x) * (fold + 0.18f * push * end * y), Sill + (Tall * load * y + 0.9f * bulge) * end, z) + Vector3.up * lift;
        }
        /// <summary>양옆 널에 걸려 늘어지고 끝은 땅에 끌린다</summary>
        Vector3 Fallen(float a, float z)
        {
            float d = (1 - Mathf.Abs(a)) * 4.4f, over = Mathf.Max(0, d - Sill + 0.05f), wave = 0.16f * Mathf.Sin(z * 3.1f + d) + 0.1f * Mathf.Sin(z * 7.3f); return new Vector3(Mathf.Sign(a) * (Wide + 0.16f + wave * Mathf.Min(1, d) + over * 0.85f), Mathf.Max(0.06f + 0.08f * Mathf.Abs(wave) * 4, Sill - d), z * (1 - 0.05f * d) - 0.1f * d);
        }
        Half Sheet(float side, Material look)
        {
            var h = new Half { Side = side, Mesh = new Mesh { name = "Tarp" }, At = new Vector3[2 * (Across + 1) * (Along + 1)] }; h.Mesh.MarkDynamic(); int n = (Across + 1) * (Along + 1); var uv = new Vector2[2 * n]; var tri = new List<int>();
            for (int i = 0; i <= Across; i++) for (int j = 0; j <= Along; j++)
            {
                int k = i * (Along + 1) + j; uv[k] = uv[n + k] = new Vector2(i / (float)Across * 1.7f, Z(j) * 0.42f); if (i == Across || j == Along) continue; int p = k, q = k + 1, r = k + Along + 1, s = r + 1; tri.AddRange(new[] { p, q, r, r, q, s, n + p, n + r, n + q, n + r, n + s, n + q }); // 앞면과 뒷면
            }
            h.Mesh.vertices = h.At; h.Mesh.uv = uv; h.Mesh.SetTriangles(tri, 0); var g = new GameObject(side < 0 ? "Left" : "Right"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = h.Mesh; g.AddComponent<MeshRenderer>().sharedMaterial = look; return h;
        }
        static float Z(int j) => Mathf.Lerp(Back, Front, 0.5f + 0.5f * Mathf.Sin((j / (float)Along - 0.5f) * Mathf.PI)); // 양 끝을 촘촘하게
        GameObject Strap(float z, Material look)
        {
            const int n = 30; var at = new Vector3[2 * (n + 1)]; var uv = new Vector2[at.Length]; var tri = new List<int>(); for (int i = 0; i <= n; i++) for (int e = 0; e < 2; e++) { int k = 2 * i + e; var p = Rest(Mathf.Lerp(-1, 1, i / (float)n), z + (e - 0.5f) * 0.16f, 0.03f); p.x *= 1.02f; at[k] = p; uv[k] = new Vector2(e * 0.1f, i * 0.2f); if (i < n && e == 0) tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3, k, k + 2, k + 1, k + 2, k + 3, k + 1 }); }
            var m = new Mesh { name = "Strap", vertices = at, uv = uv }; m.SetTriangles(tri, 0); m.RecalculateNormals(); var ns = new Vector3[at.Length]; for (int i = 0; i < ns.Length; i++) ns[i] = new Vector3(at[i].x * 0.5f, 1, 0).normalized; m.normals = ns; m.RecalculateBounds(); var g = new GameObject("Strap"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = look; var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", new Color(0.5f, 0.4f, 0.24f)); r.SetPropertyBlock(b); return g;
        }
        void Shape()
        {
            int n = (Across + 1) * (Along + 1); foreach (var h in halves)
            {
                for (int i = 0; i <= Across; i++) for (int j = 0; j <= Along; j++)
                {
                    float a = h.Side * i / Across, z = Z(j); if (a == 0) a = h.Side * 1e-4f; var p = Rest(a, z, 0);
                    if (tear >= 0) // 널의 윗모서리를 축으로 바깥으로 넘어간다. 가운데가 먼저 열린다
                    {
                        float k = Mathf.Clamp01(tear * 1.5f - 0.5f * Mathf.Abs(z + 2.2f) / 4); k = k * k * (3 - 2 * k); var hinge = new Vector3(h.Side * Wide, Sill, 0); Vector3 u = p - hinge, w = Fallen(a, z) - hinge; float from = Mathf.Atan2(u.y, u.x * h.Side), to = Mathf.Atan2(w.y, w.x * h.Side), far = Mathf.Lerp(new Vector2(u.x, u.y).magnitude, new Vector2(w.x, w.y).magnitude, k), turn = Mathf.Lerp(from, to, k) + 0.12f * Mathf.Sin(z * 4 + tear * 9) * k * (1 - k) * 4; p = new Vector3(hinge.x + h.Side * Mathf.Cos(turn) * far, hinge.y + Mathf.Sin(turn) * far, Mathf.Lerp(p.z, w.z, k));
                    }
                    int q = i * (Along + 1) + j; h.At[q] = h.At[n + q] = p;
                }
                h.Mesh.vertices = h.At; h.Mesh.RecalculateNormals(); h.Mesh.RecalculateTangents(); h.Mesh.RecalculateBounds();
            }
        }
        void Update()
        {
            if (tear >= 0 && tear < 1) { tear = Mathf.Min(1, tear + Time.deltaTime / 0.8f); dirty = true; } if (dirty) { dirty = false; Shape(); }
        }
        void OnDestroy() { Destroy(look); foreach (var h in halves) Destroy(h.Mesh); foreach (var s in straps) if (s) Destroy(s.GetComponent<MeshFilter>().sharedMesh); }
    }
}
