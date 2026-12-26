using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>정비고 이야기로 열리는 도색 6종. 기체의 펼친 그림 위에 부품의 실제 위치(m)를 그려 놓고 눈금, 등고선, 연필 자국을 그 위치에 칠한다</summary>
    public static partial class ContentBuilder
    {
        struct Spot { public Vector3 At, Face; public string Part; }
        delegate Color Brush(Color was, Spot at);
        sealed class Job { public string Id, Mech, Mark; public Func<Color, Color> All; public Brush At; }
        static void BuildPaints(List<Piece> rx02, List<Piece> b1)
        {
            Directory.CreateDirectory("Assets/Game/Resources/Paints"); var pencil = Drawing("pencil"); var number = Drawing("number");
            var jobs = new[]
            {
                new Job { Id = "nor", Mech = "RX-02", All = Water, At = (c, s) => Scale(c, s) }, // 노르 댐: 물빛 회색에 흰 눈금
                new Job { Id = "contour", Mech = "RX-02", All = Night, At = (c, s) => Contour(c, s) }, // 등고선: 검은 바탕에 가는 높이선
                new Job { Id = "minutes", Mech = "RX-02", All = c => c, At = (c, s) => Inside(c, s, number) }, // 네 시간 십일 분: 방열판 안쪽에만 숫자
                new Job { Id = "plates", Mech = "RX-02", All = Bone, At = (c, s) => s.Part.EndsWith("ShoulderL") ? Crimson(c) : c }, // 겹판: 뼈빛 회색에 왼쪽 어깨만 진홍색
                new Job { Id = "pencil", Mech = "B1", All = Primer, At = (c, s) => Notes(c, s, pencil) }, // 붉은 연필: 정비 표시가 그대로 남은 칠
                new Job { Id = "first", Mech = "B1", All = Yellow, At = (c, s) => c }, // 처음 칠: 복구공사의 노란색
            };
            var bases = new Dictionary<string, Color>(); int Hash(string f) => BitConverter.ToInt32(MD5.Create().ComputeHash(File.ReadAllBytes(f)), 0); string code = Hash("Assets/Game/Editor/PaintJobs.cs") + " " + Hash("Assets/Game/Editor/Missions.cs") + " " + Hash(PaintArt("pencil")) + " " + Hash(PaintArt("number"));
            foreach (var g in jobs.GroupBy(j => j.Mech))
            {
                var parts = g.Key == "B1" ? b1 : rx02; var plain = materials["Mech_" + g.Key]; string from = AssetDatabase.GetAssetPath(plain.GetTexture("_BaseMap")), mark = $"paint {code} {Hash(from)}"; Color32[] px = null; Spot[] spots = null; int w = 0, h = 0;
                foreach (var j in g)
                {
                    string path = $"{Root}/Textures/{g.Key}_BaseColor__{j.Id}.png"; var im = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (!im || im.userData != mark || !File.Exists(path))
                    {
                        if (px == null) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(from)); px = t.GetPixels32(); w = t.width; h = t.height; Object.DestroyImmediate(t); spots = Unwrap(parts, plain, w, h); var vent = spots.Where(s => s.Part != null && s.Part.EndsWith("VentL") && s.Face.z > 0.9f).Select(s => s.At).ToArray(); if (vent.Length > 0) inside = vent.Aggregate(Vector3.zero, (a, p) => a + p) / vent.Length; }
                        var made = new Color32[px.Length]; var seen = new Dictionary<int, Color>(); for (int i = 0; i < px.Length; i++) { int k = px[i].r << 16 | px[i].g << 8 | px[i].b; if (!seen.TryGetValue(k, out var c)) seen[k] = c = j.All(px[i]); if (spots[i].Part != null) c = j.At(c, spots[i]); Color32 o = c; o.a = px[i].a; made[i] = o; }
                        var to = new Texture2D(w, h, TextureFormat.RGBA32, false); to.SetPixels32(made); File.WriteAllBytes(path, to.EncodeToPNG()); Object.DestroyImmediate(to); AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path); im.sRGBTexture = true; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.maxTextureSize = 4096; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.userData = mark; im.SaveAndReimport();
                    }
                    var m = Saved($"Assets/Game/Resources/Paints/{j.Id}.mat", plain.shader); m.CopyPropertiesFromMaterial(plain); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path)); EditorUtility.SetDirty(m);
                }
            }
            // 마크: 장갑에 붙인 반투명 그림
            var b = Saved("Assets/Game/Resources/Paints/mark.mat", Shader.Find("Universal Render Pipeline/Lit")); b.SetFloat("_Surface", 1); b.SetFloat("_Blend", 0); b.SetFloat("_SrcBlend", 5); b.SetFloat("_DstBlend", 10); b.SetFloat("_SrcBlendAlpha", 1); b.SetFloat("_DstBlendAlpha", 10); b.SetFloat("_ZWrite", 0); b.SetFloat("_Smoothness", 0.35f); b.SetFloat("_Metallic", 0); b.SetOverrideTag("RenderType", "Transparent"); b.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); b.renderQueue = 2990; b.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Resources/Marks/bull.png")); EditorUtility.SetDirty(b);
            Debug.Log("[CF] 도색 " + jobs.Length);
        }
        static Material Saved(string path, Shader s) { var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; return m; }
        static string PaintArt(string name) => Path.GetFullPath(Path.Combine(Application.dataPath, $"../../Art/Paints/{name}.png"));
        sealed class Sheet { public Color32[] Px; public int W, H; public Color At(float u, float v) { int x = (int)(u * W), y = (int)(v * H); return x < 0 || y < 0 || x >= W || y >= H ? Color.clear : (Color)Px[y * W + x]; } }
        static Sheet Drawing(string name) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(PaintArt(name))); var s = new Sheet { Px = t.GetPixels32(), W = t.width, H = t.height }; Object.DestroyImmediate(t); return s; }

        /// <summary>펼친 그림의 칸마다 기체의 어느 자리인지 적는다. 부품 사이의 여백 두 칸까지 채워 먼 그림에 옛 색이 배지 않게 한다</summary>
        static Spot[] Unwrap(List<Piece> parts, Material plain, int w, int h)
        {
            var r = new Spot[w * h]; var tris = new List<(Vector2 a, Vector2 b, Vector2 c, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 na, Vector3 nb, Vector3 nc, string part)>();
            foreach (var p in parts) { var v = p.Mesh.vertices; var n = p.Mesh.normals; var uv = p.Mesh.uv; for (int s = 0; s < p.Mesh.subMeshCount; s++) if (p.Materials[s] == plain) { var f = p.Mesh.GetTriangles(s); for (int i = 0; i < f.Length; i += 3) { int a = f[i], b = f[i + 1], c = f[i + 2]; tris.Add((uv[a] * new Vector2(w, h), uv[b] * new Vector2(w, h), uv[c] * new Vector2(w, h), v[a] + p.Pivot, v[b] + p.Pivot, v[c] + p.Pivot, n[a], n[b], n[c], p.Name)); } } }
            foreach (float pad in new[] { 0f, 2.2f }) foreach (var t in tris)
            {
                float det = (t.b.x - t.a.x) * (t.c.y - t.a.y) - (t.c.x - t.a.x) * (t.b.y - t.a.y); if (Mathf.Abs(det) < 1e-6f) continue; float e1 = pad * (t.c - t.a).magnitude / Mathf.Abs(det), e2 = pad * (t.b - t.a).magnitude / Mathf.Abs(det), e3 = pad * (t.c - t.b).magnitude / Mathf.Abs(det);
                int x0 = Mathf.Max(0, (int)(Mathf.Min(t.a.x, t.b.x, t.c.x) - pad)), x1 = Mathf.Min(w - 1, (int)(Mathf.Max(t.a.x, t.b.x, t.c.x) + pad)), y0 = Mathf.Max(0, (int)(Mathf.Min(t.a.y, t.b.y, t.c.y) - pad)), y1 = Mathf.Min(h - 1, (int)(Mathf.Max(t.a.y, t.b.y, t.c.y) + pad));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    int i = y * w + x; if (r[i].Part != null) continue; float qx = x + 0.5f - t.a.x, qy = y + 0.5f - t.a.y, s = (qx * (t.c.y - t.a.y) - (t.c.x - t.a.x) * qy) / det, z = ((t.b.x - t.a.x) * qy - qx * (t.b.y - t.a.y)) / det; if (s < -e1 - 1e-4f || z < -e2 - 1e-4f || s + z > 1 + e3 + 1e-4f) continue; float o = 1 - s - z;
                    r[i] = new Spot { At = t.pa * o + t.pb * s + t.pc * z, Face = (t.na * o + t.nb * s + t.nc * z).normalized, Part = t.part };
                }
            }
            return r;
        }
        // ---- 색
        static bool Reddish(Color c, out float v) { Color.RGBToHSV(c, out float h, out float s, out v); return (h > 0.9f || h < 0.06f) && s > 0.35f; }
        static Color Water(Color c) { bool red = Reddish(c, out float v); if (red) return Color.HSVToRGB(0.55f, 0.07f, Mathf.Clamp01(0.42f + v * 0.62f)); Color.RGBToHSV(c, out _, out float s, out _); return s > 0.6f ? c : Color.HSVToRGB(0.555f, 0.26f, Mathf.Clamp01(0.11f + v * 1.02f)); }
        static Color Night(Color c) { bool red = Reddish(c, out float v); Color.RGBToHSV(c, out _, out float s, out _); return !red && s > 0.6f ? c * 0.7f : Color.HSVToRGB(0.6f, 0.18f, Mathf.Clamp01(red ? 0.03f + v * 0.34f : v > 0.7f ? v : 0.012f + v * 0.3f)); }
        static Color Crimson(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); return Color.HSVToRGB(0.985f, 0.8f, Mathf.Clamp01(0.06f + v * 0.72f)); }
        static Color Primer(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return s > 0.6f || v < 0.12f ? c : Color.Lerp(c, Color.HSVToRGB(0.22f, 0.1f, Mathf.Clamp01(0.2f + v * 1.05f)), 0.72f); }
        static Color Yellow(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); if (v > 0.62f && s < 0.16f) return new Color(0.09f, 0.09f, 0.09f); /* 흰 글씨는 검은 글씨로 */ var paint = Color.HSVToRGB(0.122f, 0.86f, Mathf.Clamp01(0.3f + v * 1.05f)); return Color.Lerp(c * 0.85f, paint, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.17f, 0.3f, v))); }
        // ---- 무늬
        static float Line(float x, float step, float half, float soft = 0.0012f) { float d = Mathf.Abs(Mathf.Repeat(x + step / 2, step) - step / 2); return Mathf.Clamp01((half + soft - d) / soft); }
        /// <summary>댐 벽의 수위 눈금: 앞뒤와 옆을 보는 면의 가운데에 5cm마다 짧게, 25cm마다 길게</summary>
        static Color Scale(Color c, Spot s)
        {
            bool shin = s.Part.Contains("Knee"), body = s.Part.EndsWith("Core"), arm = s.Part.Contains("Shoulder"), back = s.Part.EndsWith("Back"); if (!(shin || body || arm || back) || Mathf.Abs(s.Face.y) > 0.45f) return c;
            float u; if (Mathf.Abs(s.Face.z) > 0.7f) u = shin ? Mathf.Abs(s.At.x) - 0.6f : arm ? Mathf.Abs(s.At.x) - 0.98f : Mathf.Abs(s.At.x) - 0.13f; else if (Mathf.Abs(s.Face.x) > 0.7f) u = s.At.z - (shin ? -0.1f : -0.16f); else return c;
            if (u < 0) return c; bool big = Line(s.At.y, 0.25f, 0.03f) > 0; float k = Mathf.Max(u < (big ? 0.15f : 0.08f) ? Line(s.At.y, 0.05f, big && Line(s.At.y, 0.25f, 0.011f) > 0 ? 0.007f : 0.0036f) : 0, Mathf.Clamp01((0.007f - u) / 0.0015f)); return Color.Lerp(c, new Color(0.9f, 0.94f, 0.95f), k * 0.94f);
        }
        static float Hill(Vector3 p) { float N(float a, float b) => Mathf.PerlinNoise(a + 40, b + 40) - 0.5f; return p.y + 0.34f * (N(p.x * 1.5f, p.y * 1.3f) + N(p.z * 1.6f + 9, p.y * 1.2f) + 0.6f * N(p.x * 2.6f, p.z * 2.6f)) + 0.12f * N(p.y * 3.1f + 5, p.x * 3f + p.z * 2.4f); }
        static Color Contour(Color c, Spot s) { float h = Hill(s.At); bool fifth = Mathf.RoundToInt(h / 0.045f) % 5 == 0; float k = Line(h, 0.045f, fifth ? 0.0026f : 0.0012f, 0.001f); return Color.Lerp(c, fifth ? new Color(0.72f, 0.82f, 0.8f) : new Color(0.4f, 0.5f, 0.5f), k * (fifth ? 0.95f : 0.8f)); }
        static Color Inside(Color c, Spot s, Sheet n)
        {
            if (!s.Part.EndsWith("VentL") || s.Face.z < 0.6f) return c; // 안쪽 면의 가운데는 Unwrap 뒤에 잰다
            float turn = -Balance.VentOpen * Mathf.Deg2Rad; var d = s.At - inside; float x = d.x * Mathf.Cos(turn) + d.y * Mathf.Sin(turn), y = -d.x * Mathf.Sin(turn) + d.y * Mathf.Cos(turn); const float wide = 0.3f; var p = n.At(0.5f - x / wide, 0.5f + y / (wide / 2)); return Color.Lerp(c, new Color(p.r, p.g, p.b), p.a * 0.92f);
        }
        static Vector3 inside;
        static Color Notes(Color c, Spot s, Sheet n)
        {
            float u; int cell; var f = s.Face; if (Mathf.Abs(f.y) > 0.62f) return c; if (Mathf.Abs(f.z) >= Mathf.Abs(f.x)) { cell = f.z > 0 ? 0 : 1; u = 0.5f + (f.z > 0 ? -1 : 1) * s.At.x / 4; } else { cell = f.x < 0 ? 2 : 3; u = 0.5f + (f.x < 0 ? -1 : 1) * s.At.z / 4; }
            float v = s.At.y / 4; if (u <= 0 || u >= 1 || v <= 0 || v >= 1) return c; var p = n.At((cell % 2 + u) / 2, (1 - cell / 2 + v) / 2); return Color.Lerp(c, new Color(p.r, p.g, p.b), p.a);
        }

        // ---- 마크 자리: 양 어깨의 바깥면과 등의 뒷면에서 가장 고른 정사각형을 찾아, 장갑의 굴곡을 따라가는 얇은 막을 만든다
        static void MarkSpots(MechRig rig)
        {
            foreach (var (joint, look) in new[] { ("ShoulderL", Vector3.left), ("ShoulderR", Vector3.right), ("Back", Vector3.back) })
            {
                var at = rig[joint]; if (!at) continue; var mesh = at.GetComponent<MeshFilter>().sharedMesh; var o = new GameObject("probe"); o.transform.position = new Vector3(0, -500, 0); var col = o.AddComponent<MeshCollider>(); col.sharedMesh = mesh; Physics.SyncTransforms();
                var b = mesh.bounds; const float step = 0.02f; var right = Vector3.Cross(Vector3.up, -look); float wide = Mathf.Abs(Vector3.Dot(b.size, right)), tall = b.size.y, far = Mathf.Abs(Vector3.Dot(b.extents, look)) + 1; int nx = (int)(wide / step), ny = (int)(tall / step); var deep = new float[nx, ny];
                bool Hit(float u, float v, out RaycastHit hit) => col.Raycast(new Ray(o.transform.position + b.center + right * u + Vector3.up * v + look * far, -look), out hit, far * 2); // u, v는 가운데에서 잰 자리
                for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) deep[i, j] = Hit((i + 0.5f) * step - wide / 2, (j + 0.5f) * step - tall / 2, out var h) && Vector3.Dot(h.normal, look) > 0.7f ? h.distance : -1;
                float best = 0, size = 0, bu = 0, bv = 0, bd = 0;
                foreach (float want in new[] { 0.56f, 0.48f, 0.4f, 0.32f })
                {
                    int n = Mathf.RoundToInt(want / step); for (int i = 0; i + n <= nx; i += 2) for (int j = 0; j + n <= ny; j += 2)
                    {
                        var d = new List<float>(); for (int x = i; x < i + n; x++) for (int y = j; y < j + n; y++) if (deep[x, y] > 0) d.Add(deep[x, y]); if (d.Count < n * n / 2) continue; d.Sort(); float mid = d[d.Count / 2]; float score = d.Count(q => Mathf.Abs(q - mid) < 0.03f) / (float)(n * n) + want * 0.5f - (mid - (far - Mathf.Abs(Vector3.Dot(b.extents, look)))) * 0.4f; // 바깥으로 나온 넓은 면이 먼저다
                        if (score > best) { best = score; size = want; bu = (i + n / 2f) * step - wide / 2; bv = (j + n / 2f) * step - tall / 2; bd = mid; }
                    }
                }
                if (size == 0) { Debug.LogError($"[CF] 마크 자리가 없다: {rig.name} {joint}"); Object.DestroyImmediate(o); continue; }
                const int G = 56; var vs = new Vector3[(G + 1) * (G + 1)]; var ns = new Vector3[vs.Length]; var uv = new Vector2[vs.Length]; var ok = new bool[vs.Length]; var f = new List<int>(); int full = 0;
                for (int y = 0; y <= G; y++) for (int x = 0; x <= G; x++) { int k = y * (G + 1) + x; float u = (x / (float)G - 0.5f) * size, v = (y / (float)G - 0.5f) * size; uv[k] = new Vector2(x / (float)G, y / (float)G); ok[k] = Hit(bu + u, bv + v, out var h) && Mathf.Abs(h.distance - bd) < 0.07f; vs[k] = h.point - o.transform.position + h.normal * 0.004f; ns[k] = h.normal; }
                for (int y = 0; y < G; y++) for (int x = 0; x < G; x++) { int a = y * (G + 1) + x, c = a + 1, d = a + G + 1, e = d + 1; if (!ok[a] || !ok[c] || !ok[d] || !ok[e] || (vs[a] - vs[e]).magnitude > size / G * 3.4f || (vs[c] - vs[d]).magnitude > size / G * 3.4f) continue; f.AddRange(new[] { a, d, e, a, e, c }); full++; }
                Object.DestroyImmediate(o); string path = $"{Root}/Meshes/Mark_{rig.name}_{joint}.asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!m) { m = new Mesh(); AssetDatabase.CreateAsset(m, path); } m.Clear(); m.vertices = vs.Select((q, k) => ok[k] ? q : Vector3.zero).ToArray(); m.normals = ns; m.uv = uv; m.triangles = f.ToArray(); m.bounds = new Bounds(b.center, b.size * 1.1f); EditorUtility.SetDirty(m);
                var g = new GameObject("MarkSpot"); g.transform.SetParent(at, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = Resources.Load<Material>("Paints/mark"); r.enabled = false; Debug.Log($"[CF] 마크 자리 {rig.name} {joint}: {size:0.00}m, 덮은 넓이 {100 * full / (G * G)}%");
            }
        }
    }
}
