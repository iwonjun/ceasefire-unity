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
    /// <summary>6번 미션에 필요한 것: 아직 모델이 없는 기체 두 대의 임시 모습(색만 바꾼 것)과, 도시 장면에 놓는 임무 물건.</summary>
    public static partial class ContentBuilder
    {
        // ------------------------------------------------------------ 임시 기체. 진짜 모델이 오면 BuildMechs에서 바꾸고 여기를 지운다
        static void BuildStandIns(List<Piece> rx02, List<Piece> r21, List<Piece> r22, List<Piece> b1)
        {
            gear["Blade_R9"] = Dye(gear["Blade"], "R-9", "bone", Bone, new Color(1f, 0.5f, 0.2f)); BuildMech("R9", Dye(r21, "R-9", "bone", Bone, new Color(1f, 0.5f, 0.2f)), true, null, "Blade_R9", new Vector3(-0.05f, -0.82f, -0.08f)); // R-21의 뼈대에 뼈빛 회색과 어깨 겹판
            // R-24: B2의 몸에 볼렌 색을 입힌다. 머리는 R-22 것을 써서 B2와 헷갈리지 않게 한다
            var body = rx02.Where(p => !p.Name.StartsWith("MK2_Head")).Concat(r22.Where(p => p.Name.StartsWith("MK2_Head"))).ToList();
            gear["BeamRifle_R24"] = Dye(gear["BeamRifle"], "R-24", "volen", Volen, new Color(1f, 0.42f, 0.1f)); BuildMech("R24", Dye(body, "R-24", "volen", Volen, new Color(1f, 0.42f, 0.1f)), true, "BeamRifle_R24", null, new Vector3(-0.06f, -0.84f, -0.10f));
            BuildMech("RX02_0", Dye(rx02, "RX02_0", "plain", c => c, new Color(1f, 0.1f, 0.06f)), true, "BeamRifle", null, new Vector3(-0.06f, -0.84f, -0.10f)); // 4번의 화물: 아직 07소대의 번호를 받지 않았다
            // 같은 하르벤의 다른 부대: 05소대는 올리브색, 확인반은 표식 없는 짙은 남색
            foreach (var (id, key, change, glow) in new (string, string, Func<Color, Color>, Color)[] { ("B1_05", "five", Five, new Color(0.9f, 0.75f, 0.35f)), ("B1I", "inspect", Navy, new Color(0.75f, 0.12f, 0.1f)) }) { gear["Marksman_" + id] = Dye(gear["Marksman"], id, key, change, glow); BuildMech(id, Dye(b1, id, key, change, glow), false, "Marksman_" + id, null, new Vector3(-0.08f, -0.95f, -0.10f)); }
            BuildMech("B1_End", b1, false, null, null, new Vector3(-0.08f, -0.95f, -0.10f)); Rig13(); // 총을 떼고 크레인과 발전기를 단 카야의 B1
            BuildMech("Walker_Old", Dye(b1, "Walker", "rescue2", Rescue, new Color(0.02f, 0.02f, 0.02f)), false, null, null, new Vector3(-0.08f, -0.95f, -0.10f));
        }
        static Color Five(Color c) { Color.RGBToHSV(c, out _, out float s, out float v); return s > 0.35f && v > 0.25f ? Color.HSVToRGB(0.13f, 0.5f, Mathf.Clamp01(v * 0.9f)) : Color.HSVToRGB(0.2f, 0.3f, Mathf.Clamp01(0.05f + v * 0.8f)); }
        static Color Navy(Color c) { Color.RGBToHSV(c, out _, out _, out float v); return Color.HSVToRGB(0.61f, 0.42f, Mathf.Clamp01(0.03f + v * 0.36f)); }
        // 진홍은 황토로, 검은 장갑은 회청색으로
        static Color Volen(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v); bool red = (h > 0.9f || h < 0.06f) && s > 0.35f; return red ? Color.HSVToRGB(0.1f, 0.62f, Mathf.Clamp01(v * 1.05f)) : Color.HSVToRGB(0.57f, Mathf.Clamp01(s * 0.4f + 0.13f), Mathf.Clamp01(0.1f + v * 0.95f));
        }
        // 큰 장갑은 바랜 공사 장비의 노랑으로, 어두운 골격은 그대로. 위에 먼지를 얹는다
        static Color Rescue(Color c)
        {
            Color.RGBToHSV(c, out _, out _, out float v); v = Mathf.Min(v, 0.6f); var paint = Color.HSVToRGB(0.115f, 0.74f, Mathf.Clamp01(0.16f + v * 0.86f)); var dust = new Color(0.56f, 0.53f, 0.47f) * Mathf.Lerp(0.5f, 1.05f, v); return Color.Lerp(Color.Lerp(c * 0.8f, paint, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.42f, v))), dust, 0.24f);
        }
        /// <summary>07소대의 흰 번호와 글씨를 옆 장갑과 같은 색으로 덧칠한다. 볼렌과 복구반의 기체이기 때문이다. 번호는 장갑 위에 얹힌 얇고 흰 면이라, 이어진 면 묶음의 색과 평평한 정도로 찾는다</summary>
        static void Hide(List<Piece> parts, Texture map, Color32[] px, int w, int h)
        {
            int marks = 0, blind = 0; int At(Vector2 q) => Mathf.Clamp((int)(q.y * h), 0, h - 1) * w + Mathf.Clamp((int)(q.x * w), 0, w - 1); var from = (Color32[])px.Clone();
            foreach (var p in parts)
            {
                var v = p.Mesh.vertices; var uv = p.Mesh.uv; var up = Enumerable.Range(0, v.Length).ToArray(); int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; } var weld = new Dictionary<Vector3Int, int>();
                for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 20000); if (weld.TryGetValue(k, out int j)) up[Top(i)] = Top(j); else weld[k] = i; }
                var f = Enumerable.Range(0, p.Mesh.subMeshCount).Where(s => p.Materials[s].HasProperty("_BaseMap") && p.Materials[s].GetTexture("_BaseMap") == map).SelectMany(s => p.Mesh.GetTriangles(s)).ToArray(); for (int i = 0; i < f.Length; i += 3) { up[Top(f[i])] = Top(f[i + 1]); up[Top(f[i + 1])] = Top(f[i + 2]); }
                foreach (var g in Enumerable.Range(0, f.Length / 3).GroupBy(t => Top(f[t * 3])).ToList())
                {
                    Vector3 face = default, color = default, mid = default; float area = 0;
                    foreach (int t in g) { int a = f[t * 3], b = f[t * 3 + 1], c = f[t * 3 + 2]; var n = Vector3.Cross(v[b] - v[a], v[c] - v[a]); float m = n.magnitude; face += n; area += m; mid += (v[a] + v[b] + v[c]) / 3 * m; var x = from[At((uv[a] + uv[b] + uv[c]) / 3)]; color += new Vector3(x.r, x.g, x.b) / 255f * m; }
                    if (area <= 0 || face.magnitude < area * 0.85f) continue; color /= area; mid /= area; face.Normalize(); Color.RGBToHSV(new Color(color.x, color.y, color.z), out _, out float sat, out float val); if (val < 0.6f || sat > 0.16f) continue;
                    // 글자 둘레에서 안쪽으로 선을 쏘아 밑에 있는 장갑의 색을 읽는다
                    var mine = new HashSet<int>(g); float r = g.Max(t => Mathf.Max((v[f[t * 3]] - mid).magnitude, (v[f[t * 3 + 1]] - mid).magnitude, (v[f[t * 3 + 2]] - mid).magnitude)); var side = Vector3.Cross(face, Mathf.Abs(face.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var seen = new List<Color32>();
                    foreach (float far in new[] { 1.12f, 1.35f, 0.6f }) { if (seen.Count >= 4) break; for (int d = 0; d < 8; d++) { var o = mid + Quaternion.AngleAxis(d * 45, face) * side * (r * far) + face * 0.02f; float best = 0.06f; int hit = -1; Vector2 q = default; for (int t = 0; t < f.Length / 3; t++) { if (mine.Contains(t)) continue; var a = v[f[t * 3]]; var e1 = v[f[t * 3 + 1]] - a; var e2 = v[f[t * 3 + 2]] - a; var c = Vector3.Cross(-face, e2); float det = Vector3.Dot(e1, c); if (det < 1e-10f) continue; var s0 = o - a; float y = Vector3.Dot(s0, c) / det; if (y < 0 || y > 1) continue; var c2 = Vector3.Cross(s0, e1); float z = Vector3.Dot(-face, c2) / det; if (z < 0 || y + z > 1) continue; float l = Vector3.Dot(e2, c2) / det; if (l > 0 && l < best) { best = l; hit = t; q = uv[f[t * 3]] * (1 - y - z) + uv[f[t * 3 + 1]] * y + uv[f[t * 3 + 2]] * z; } } if (hit < 0) continue; var x = from[At(q)]; Color.RGBToHSV(x, out _, out float s2, out float v2); if (v2 < 0.6f || s2 > 0.16f) seen.Add(x); } }
                    marks++; if (seen.Count == 0) { blind++; seen.Add(new Color32(70, 80, 62, 255)); } seen.Sort((l, o) => (l.r + l.g + l.b).CompareTo(o.r + o.g + o.b)); var paint = seen[seen.Count / 2]; var cells = new HashSet<int>();
                    foreach (int t in g)
                    {
                        Vector2 a = uv[f[t * 3]] * new Vector2(w, h), b = uv[f[t * 3 + 1]] * new Vector2(w, h), c = uv[f[t * 3 + 2]] * new Vector2(w, h); float det = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y); cells.Add(At((uv[f[t * 3]] + uv[f[t * 3 + 1]] + uv[f[t * 3 + 2]]) / 3)); if (Mathf.Abs(det) < 1e-6f) continue;
                        for (int y = (int)Mathf.Min(a.y, b.y, c.y); y <= Mathf.Max(a.y, b.y, c.y); y++) for (int x = (int)Mathf.Min(a.x, b.x, c.x); x <= Mathf.Max(a.x, b.x, c.x); x++) { var q = new Vector2(x + 0.5f, y + 0.5f); float s = ((q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y)) / det, z = ((b.x - a.x) * (q.y - a.y) - (q.x - a.x) * (b.y - a.y)) / det; if (s > -0.05f && z > -0.05f && s + z < 1.05f && x >= 0 && y >= 0 && x < w && y < h) cells.Add(y * w + x); }
                    }
                    for (int k = 0; k < 6; k++) foreach (int i in cells.ToArray()) foreach (int j in new[] { i - 1, i + 1, i - w, i + w }) if (j >= 0 && j < px.Length && !cells.Contains(j) && Mathf.Min(from[j].r, from[j].g, from[j].b) > 105) cells.Add(j); // 둘레의 여백까지. 흐려진 먼 그림에 흰색이 배지 않게 한다
                    foreach (int i in cells) { float k = Mathf.Clamp(Mathf.Max(from[i].r, from[i].g, from[i].b) / (255 * val), 0.8f, 1.08f); px[i] = new Color32((byte)Mathf.Min(255, paint.r * k), (byte)Mathf.Min(255, paint.g * k), (byte)Mathf.Min(255, paint.b * k), from[i].a); }
                }
            }
            Debug.Log($"[CF] 번호 덧칠 {map.name}: {marks}곳, 밑색을 못 찾은 곳 {blind}");
        }
        /// <summary>모양은 같이 쓰고 색과 빛만 다른 부품 목록을 만든다</summary>
        static List<Piece> Dye(List<Piece> parts, string to, string rule, Func<Color, Color> change, Color glow)
        {
            var made = new Dictionary<Material, Material>();
            Material Swap(Material m)
            {
                if (made.TryGetValue(m, out var have)) return have; var map = m.GetTexture("_BaseMap"); string key = $"{m.name}__{to}"; var dyed = map ? DyeTexture(AssetDatabase.GetAssetPath(map), $"{map.name}__{to}", rule, change, (px, w, h) => Hide(parts, map, px, w, h)) : null;
                return made[m] = Make(key, m.shader.name, x => { x.CopyPropertiesFromMaterial(m); x.globalIlluminationFlags = m.globalIlluminationFlags; if (dyed) x.SetTexture("_BaseMap", dyed); else if (m.name.Contains("Glow")) { x.SetColor("_EmissionColor", glow * 3.2f); x.SetTexture("_EmissionMap", null); x.SetColor("_BaseColor", glow * 0.5f); } });
            }
            return parts.Select(p => new Piece { Name = p.Name, Mesh = p.Mesh, Pivot = p.Pivot, Materials = p.Materials.Select(Swap).ToArray(), Far = p.Far.Select(f => new Piece { Name = f.Name, Mesh = f.Mesh, Pivot = f.Pivot, Materials = f.Materials.Select(Swap).ToArray() }).ToList() }).ToList();
        }
        static Texture2D DyeTexture(string from, string name, string rule, Func<Color, Color> change, Action<Color32[], int, int> first)
        {
            string path = $"{Root}/Textures/{name}.png", mark; var png = File.ReadAllBytes(from); using (var md5 = MD5.Create()) mark = $"dye 3 {rule} {BitConverter.ToString(md5.ComputeHash(png)).Replace("-", "")}";
            var im = AssetImporter.GetAtPath(path) as TextureImporter; if (im && im.userData == mark && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(png); var px = t.GetPixels32(); first(px, t.width, t.height); var seen = new Dictionary<int, Color32>();
            for (int i = 0; i < px.Length; i++) { int k = px[i].r >> 1 << 16 | px[i].g >> 1 << 8 | px[i].b >> 1; if (!seen.TryGetValue(k, out var c)) seen[k] = c = change(px[i]); c.a = px[i].a; px[i] = c; }
            t.SetPixels32(px); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path); im.sRGBTexture = true; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.maxTextureSize = 2048; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.userData = mark; im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------ 도시
        /// <summary>충돌 상자가 겉모양보다 작아 카메라를 가릴 수 있는 도시 구조물</summary>
        static readonly string[] CityOpen = { "CTY_Deck_", "CTY_OnRamp", "CTY_BusStop", "CTY_Kiosk", "CTY_SiteFrame", "CTY_Gantry", "CTY_FallenSign" };
        /// <summary>그 자리에 있는 모형과 충돌 상자를 함께 옮긴다. 맵이 바뀌어 못 찾으면 만들기를 멈춘다</summary>
        static void Shift(Transform root, string mesh, Vector3 from, Vector3 to, int least)
        {
            int moved = 0; foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.parent && t.parent.parent == root && new Vector2(t.position.x - from.x, t.position.z - from.z).magnitude < 0.3f && (t.name.StartsWith(mesh) || t.GetComponent<Collider>())) { t.position += to - from; moved++; }
            if (moved < least) throw new Exception($"도시: {mesh}를 {from}에서 못 찾았다 ({moved}개)");
        }
        static void CityMission(Transform root)
        {
            // 12.6m 버스가 시계탑을 돌아 나가려면 서북쪽 매점 자리가 비고 동북쪽 방벽이 비켜야 한다. 뒤 버스는 앞의 모래주머니를 돌 거리가 있어야 한다. 배치표(Tools/MapBuilder)는 그대로 두고 이 임무에서만 옮긴다
            Shift(root, "CTY_Kiosk", Rbx.Point(-18, 0, -14), new Vector3(-8.4f, 0, -31), 3); Shift(root, "CTY_Barrier", Rbx.Point(20, 0, -16), new Vector3(10.4f, 0, 10.6f), 2); root.Find("Movers/bus2").position += new Vector3(4, 0, 2.2f);
            var spots = root.GetComponent<MapMarkers>(); var m = new GameObject("Mission").AddComponent<Mission06>(); var kaya = spots.One("kaya"); var hold = spots.All("hold")[1];
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (CityOpen.Any(f.name.StartsWith) && !f.name.Contains("_Neon") && (!f.name.Contains("_Glass") || f.name.StartsWith("CTY_BusStop"))) { var s = new GameObject("Sight"); s.layer = Layers.Sight; s.transform.SetParent(f.transform, false); s.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
            var walker = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/Walker_Old.prefab")); walker.name = "Walker_Old"; walker.transform.SetPositionAndRotation(kaya.At, kaya.Look); walker.GetComponent<CharacterController>().enabled = false; walker.AddComponent<OldWalker>(); m.Walker = walker;
            var block = new GameObject("Block"); block.layer = Layers.World; block.transform.SetParent(walker.transform, false); var box = block.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.9f, 0.1f); box.size = new Vector3(3, 3.8f, 3.2f);
            // 마르타가 내려놓은 수리 상자와 초록 원
            var supply = new GameObject("Supply").transform; supply.position = new Vector3(hold.At.x, hold.At.y + 0.03f, hold.At.z); supply.gameObject.AddComponent<RepairZone>().Radius = 5.6f; m.Supply = supply.gameObject; var camp = FieldLibrary("Mission05/Mission05.glb");
            foreach (var p in camp.Where(p => p.Name.StartsWith("CMP_RepairZone"))) { var ring = Place(p, supply, Vector3.zero); ring.transform.localScale = Vector3.one * 0.68f; }
            foreach (var (part, at, yaw) in new[] { ("CMP_ContainerA", new Vector3(5.4f, 0, 2.2f), 78f), ("CMP_ContainerB", new Vector3(5.9f, 0, -2.4f), 96f) })
            {
                var g = new GameObject("Crate").transform; g.SetParent(supply, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, yaw, 0); foreach (var p in camp.Where(p => p.Name == part || p.Name.StartsWith(part + "_"))) Place(p, g, Vector3.zero); g.localScale = Vector3.one * 0.42f; g.gameObject.layer = Layers.World; var c = g.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, 1.8f, 0); c.size = new Vector3(8.2f, 3.6f, 3.6f);
            }
            var lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(supply, false); lamp.transform.localPosition = new Vector3(3.8f, 2.6f, 0); lamp.type = LightType.Point; lamp.color = new Color(0.5f, 1f, 0.85f); lamp.intensity = 14; lamp.range = 11; supply.gameObject.SetActive(false);
        }
    }
}
