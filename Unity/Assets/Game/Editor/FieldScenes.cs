using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>
    /// 전장 맵(Art/Generated/Field)의 장면을 만든다. JSON 하나가 장면 하나이고, 이름 앞부분이 메시 모음(City_M07 → City.glb)이다.
    /// 임무 스크립트가 생길 때까지 빌드 목록에는 꺼진 상태로 넣는다.
    /// </summary>
    public static partial class ContentBuilder
    {
        const string FieldRoot = "Assets/Game/Scenes/Field"; static readonly string[] Movable = { "sign", "lever", "shutter", "gate", "dish", "bus", "bus2" }; // 임무 중에 움직이는 것. 정적으로 묶지 않는다
        static readonly Dictionary<string, List<Part>> fieldParts = new Dictionary<string, List<Part>>();
        public static string[] FieldNames(string only = null) => Directory.Exists(Art("Field")) ? Directory.GetFiles(Art("Field"), "*.json").Select(Path.GetFileNameWithoutExtension).Where(n => string.IsNullOrEmpty(only) || only.Split(',').Any(o => n.StartsWith(o))).OrderBy(n => n).ToArray() : Array.Empty<string>();
        public static string FieldFilter() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-field"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        public static JObject FieldLayout(string name) => JObject.Parse(File.ReadAllText(Art($"Field/{name}.json")));

        [MenuItem("Ceasefire/전장 맵만 다시 만들기")]
        public static void Fields() { BuildFields(FieldFilter()); Scenes.Mirrors(); AssetDatabase.SaveAssets(); }
        /// <summary>메시 몇 개만 바꿔 넣는다. 장면과 프리팹은 그대로 둔다. CF_MESH="Field/Plant.glb|Field_Plant|PLT_SnowField,…"</summary>
        public static void OneMesh()
        {
            var a = Environment.GetEnvironmentVariable("CF_MESH").Split('|'); var names = a[2].Split(','); string path = $"{Root}/Meshes/{a[1]}.asset"; var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Where(m => names.Contains(m.name)).ToDictionary(m => m.name); int n = 0;
            foreach (var p in GlbFile.Read(Art(a[0]), Repaint).Parts.Where(p => names.Contains(p.Name))) { var mesh = old[p.Name]; EditorUtility.CopySerialized(p.Mesh, mesh); mesh.name = p.Name; mesh.MarkModified(); mesh.UploadMeshData(false); EditorUtility.SetDirty(mesh); n++; } AssetDatabase.SaveAssets(); Debug.Log($"[CF] 메시 {n}개를 바꿨다: {a[2]}"); EditorApplication.Exit(n == names.Length ? 0 : 2);
        }
        static void BuildFields(string only = null)
        {
            foreach (var d in new[] { "/Meshes", "/Textures", "/Materials", "/Fields" }) Directory.CreateDirectory(Root + d); Directory.CreateDirectory(FieldRoot); fieldParts.Clear(); WeatherMaterial(); var made = FieldNames(only); var t = System.Diagnostics.Stopwatch.StartNew();
            foreach (var name in made)
            {
                var layout = FieldLayout(name); var parts = new Dictionary<string, Part>();
                foreach (var lib in layout["libraries"]?.Select(x => (string)x) ?? new[] { $"Field/{name.Split('_')[0]}.glb" }) foreach (var p in FieldLibrary(lib)) parts[p.Name] = p;
                FieldScene(name, layout, parts); Debug.Log($"[CF] 전장 {name} {t.ElapsedMilliseconds / 1000f:0.0}초");
            }
            var keep = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(FieldRoot)).ToList(); keep.AddRange(FieldNames().Select(n => new EditorBuildSettingsScene($"{FieldRoot}/{n}.unity", MissionSpec.All.Any(m => m.Scene == n))).Where(s => File.Exists(s.path))); EditorBuildSettings.scenes = keep.ToArray();
        }
        static List<Part> FieldLibrary(string file)
        {
            if (fieldParts.TryGetValue(file, out var list)) return list; string id = Path.GetFileNameWithoutExtension(file);
            if (file.StartsWith("Field/")) return fieldParts[file] = Load(file, "Field_" + id, FieldMaterial);
            // CAMP 07의 모듈은 이미 만든 메시를 그대로 쓴다
            var lib = AssetDatabase.LoadAllAssetsAtPath($"{Root}/Meshes/{id}.asset").OfType<Mesh>().ToDictionary(m => m.name);
            return fieldParts[file] = GlbFile.Read(Art(file)).Parts.Select(p => new Part { Name = p.Name, Mesh = lib[p.Name], Material = LookSetup.Coated(p.Name, FieldMaterial(p.Material.Replace("Palette", "Paint").Replace("Equipment", "Paint"))), Pivot = p.Pivot }).ToList();
        }

        // ------------------------------------------------------------ 재질
        static readonly Dictionary<string, Material> fieldMats = new Dictionary<string, Material>();
        static Material FieldMaterial(string name)
        {
            if (name.StartsWith("Srf")) return Surface(name); if (fieldMats.TryGetValue(name, out var have) && have) return have; bool neon = name.EndsWith("_Neon"), glass = name.EndsWith("_Glass"); string id = name.Replace("_Neon", "").Replace("_Glass", ""); bool shared = id == "TRM" || id == "ATL" || id == "Paint"; if (!shared) FieldTexture(id);
            var m = Make("Map_" + name, "Ceasefire/MapLit", k =>
            {
                k.SetTexture("_BaseMap", Tex(id)); k.SetColor("_BaseColor", glass ? new Color(0.35f, 0.45f, 0.5f) : Color.white); k.enableInstancing = true; bool maps = id != "Paint" && !neon && !glass; k.SetFloat("_Smoothness", maps ? 0.85f : glass ? 0.92f : 0.35f); k.SetFloat("_Metallic", maps ? 1 : glass ? 0.3f : 0);
                if (maps) { k.SetTexture("_BumpMap", Tex(id + "_Normal")); k.SetFloat("_BumpScale", 1); k.EnableKeyword("_NORMALMAP"); k.SetTexture("_MetallicGlossMap", Tex(id + "_Metal")); k.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                if (neon) { k.EnableKeyword("_EMISSION"); k.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; k.SetTexture("_EmissionMap", Tex(id)); k.SetColor("_EmissionColor", Color.white * 3.2f); }
            });
            materials.Remove("Map_" + name); return fieldMats[name] = m;
        }
        static void FieldTexture(string id)
        {
            string from = Art($"Field/Textures/{id}_"); bool repeat = id.EndsWith("_T"); FieldImport(File.ReadAllBytes(from + "Color.png"), id, true, false, repeat); FieldImport(File.ReadAllBytes(from + "Normal.png"), id + "_Normal", false, true, repeat);
            Texture2D Read(string k) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes(from + k + ".png")); return t; }
            var r = Read("Rough"); var m = Read("Metal"); var a = r.GetPixels32(); var b = m.GetPixels32(); for (int i = 0; i < a.Length; i++) { byte g = b[i].r; a[i] = new Color32(g, g, g, (byte)(255 - a[i].r)); } // URP는 빨강=금속, 알파=매끈함
            r.SetPixels32(a); FieldImport(r.EncodeToPNG(), id + "_Metal", false, false, repeat); Object.DestroyImmediate(r); Object.DestroyImmediate(m);
        }
        static void FieldImport(byte[] png, string name, bool color, bool normal, bool repeat)
        {
            string path = $"{Root}/Textures/{name}.png"; bool same = File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(png); if (!same) File.WriteAllBytes(path, png); if (!same || !(AssetImporter.GetAtPath(path) is TextureImporter)) AssetDatabase.ImportAsset(path);
            var im = (TextureImporter)AssetImporter.GetAtPath(path); var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; if (same && im.textureType == type && im.sRGBTexture == color && im.wrapMode == wrap && im.anisoLevel == 8) return;
            im.textureType = type; im.sRGBTexture = color; im.wrapMode = wrap; im.mipmapEnabled = true; im.maxTextureSize = 4096; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SaveAndReimport();
        }

        /// <summary>비와 눈. 지붕 밑에서는 그리지 않는다</summary>
        static void WeatherMaterial() => Make("FxRain", "Ceasefire/FxWeather", m => m.SetColor("_BaseColor", Color.white));

        // ------------------------------------------------------------ 충돌 모양
        static readonly Dictionary<string, Mesh> units = new Dictionary<string, Mesh>();
        static Mesh Unit(string kind)
        {
            string path = $"{Root}/Meshes/Collider_{kind}.asset"; if (units.TryGetValue(kind, out var m)) return m; m = new Mesh { name = "Collider_" + kind }; var v = new List<Vector3>(); var f = new List<int>();
            if (kind == "Wedge")
            {
                foreach (var p in new[] { (-.5f, -.5f, -.5f), (.5f, -.5f, -.5f), (.5f, -.5f, .5f), (-.5f, -.5f, .5f), (.5f, .5f, .5f), (-.5f, .5f, .5f) }) v.Add(Rbx.Dir(p.Item1, p.Item2, p.Item3)); // +Z(로블록스) 쪽이 높다
                f.AddRange(new[] { 0, 2, 1, 0, 3, 2, 3, 4, 2, 3, 5, 4, 0, 4, 5, 0, 1, 4, 1, 2, 4, 0, 5, 3 }); // 면 방향이 뒤집히면 길찾기가 경사로를 바닥으로 보지 않는다
            }
            else { const int n = 20; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(new Vector3(Mathf.Cos(a) * .5f, -.5f, Mathf.Sin(a) * .5f)); v.Add(new Vector3(Mathf.Cos(a) * .5f, .5f, Mathf.Sin(a) * .5f)); } for (int i = 0; i < n; i++) { int a = i * 2, b = (i + 1) % n * 2; f.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 }); if (i > 1) f.AddRange(new[] { 0, (i - 1) * 2, i * 2, 1, i * 2 + 1, i * 2 - 1 }); } }
            m.SetVertices(v); m.SetTriangles(f, 0); m.RecalculateNormals(); m.RecalculateBounds(); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old) { EditorUtility.CopySerialized(m, old); m = old; } else AssetDatabase.CreateAsset(m, path); return units[kind] = m;
        }
        static void Solid(JToken n, Transform parent)
        {
            string kind = (string)n["kind"], shape = (string)n["shape"] ?? "B"; var go = new GameObject((string)n["name"]); go.transform.SetParent(parent, false); go.layer = kind == "player" ? Layers.PlayerWall : Layers.World; var turn = Rbx.Yaw((float)n["yaw"]); var s = n["size"]; var size = new Vector3((float)s[0], (float)s[1], (float)s[2]) * Rbx.Unit; go.transform.SetPositionAndRotation(Scenes.P(n["pos"]), turn);
            if (shape == "B") { go.AddComponent<BoxCollider>().size = size; return; }
            if (shape == "CX") { go.transform.rotation = turn * Quaternion.Euler(0, 0, 90); size = new Vector3(size.y, size.x, size.z); }
            go.transform.localScale = size; var c = go.AddComponent<MeshCollider>(); c.sharedMesh = Unit(shape == "W" ? "Wedge" : "Cylinder"); c.convex = true;
        }

        // ------------------------------------------------------------ 하늘이 보이는 자리
        internal static Texture2D TopMap(string name, List<(Mesh mesh, Matrix4x4 at)> placed, out Rect area)
        {
            const int N = 1024; var lo = new Vector2(1e9f, 1e9f); var hi = -lo; foreach (var (mesh, at) in placed) { var b = mesh.bounds; for (int i = 0; i < 8; i++) { var p = at.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(i & 1, i >> 1 & 1, i >> 2) * 2 - Vector3.one)); lo = Vector2.Min(lo, new Vector2(p.x, p.z)); hi = Vector2.Max(hi, new Vector2(p.x, p.z)); } }
            lo = Vector2.Max(lo, new Vector2(-190, -190)); hi = Vector2.Min(hi, new Vector2(190, 190)); area = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y); var h = Enumerable.Repeat(-100f, N * N).ToArray(); float kx = N / area.width, kz = N / area.height;
            foreach (var (mesh, at) in placed)
            {
                var v = mesh.vertices.Select(p => { var q = at.MultiplyPoint3x4(p); return new Vector3((q.x - lo.x) * kx - 0.5f, q.y, (q.z - lo.y) * kz - 0.5f); }).ToArray(); var f = mesh.triangles;
                for (int i = 0; i < f.Length; i += 3)
                {
                    Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]]; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-6f) continue;
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), x1 = Mathf.Min(N - 1, Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)))), z0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)))), z1 = Mathf.Min(N - 1, Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z))));
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, w = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, t = 1 - u - w; if (u < -1e-4f || w < -1e-4f || t < -1e-4f) continue; float y = u * a.y + w * b.y + t * c.y; if (y > h[z * N + x]) h[z * N + x] = y; }
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RHalf, false, true) { name = name + "_Top", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point }; tex.SetPixelData(h.Select(Mathf.FloatToHalf).ToArray(), 0); tex.Apply(false, false); return Keep(tex, $"{Root}/Fields/{name}_Top.asset");
        }
        static T Keep<T>(T made, string path) where T : Object { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(made, path); return made; }

        // ------------------------------------------------------------ 장면
        static float F(JToken t, string k, float or) => t?[k] == null ? or : (float)t[k];
        static Color C(JToken t, string k, string or) => Scenes.Hex((string)t?[k] ?? or);
        static Vector3 Toward(float pitch, float yaw) => Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward; // 방위: 0 북, 90 동. 북(로블록스 -Z)이 유니티 +Z다
        static Light LightOf(JToken n, Transform parent)
        {
            var go = new GameObject((string)n["kind"]); go.transform.SetParent(parent, false); go.transform.position = Scenes.P(n["pos"]); var l = go.AddComponent<Light>(); bool spot = (string)n["kind"] == "spot"; l.type = spot ? LightType.Spot : LightType.Point; l.color = Scenes.Hex((string)n["color"]); l.intensity = (float)n["power"]; l.range = (float)n["range"] * Rbx.Unit; l.shadows = (bool)n["shadow"] ? LightShadows.Soft : LightShadows.None;
            if (spot) { var dir = Scenes.P(n["aim"]) - go.transform.position; go.transform.rotation = Quaternion.LookRotation(dir, Mathf.Abs(dir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up); l.spotAngle = (float)n["angle"]; l.innerSpotAngle = l.spotAngle * 0.45f; l.shadowStrength = 0.85f; } return l;
        }
        static void FieldScene(string name, JObject layout, Dictionary<string, Part> parts)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var root = new GameObject("Map").transform; Transform look = Scenes.Group("Look", root), solids = Scenes.Group("Solids", root), lights = Scenes.Group("Lights", root), lampRoot = Scenes.Group("Lamps", root); var L = layout["look"]; var movers = new Dictionary<string, Transform>(); Transform moverRoot = null; Transform Movers() => moverRoot ? moverRoot : moverRoot = Scenes.Group("Movers", root); Transform Mover(string tag, JToken n) { if (!movers.TryGetValue(tag, out var m)) { m = movers[tag] = Scenes.Group(tag, Movers()); m.position = Scenes.P(n["pos"]); } return m; } var top = new List<(Mesh, Matrix4x4)>();
            GameObject Node(string part, JToken n, Transform parent, bool fixedInPlace) { if (!parts.TryGetValue(part, out var p)) throw new Exception($"{name}: 모듈이 없다 {part}"); var go = new GameObject(part); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(Scenes.P(n["pos"]), Rbx.Yaw((float)n["yaw"])); go.AddComponent<MeshFilter>().sharedMesh = p.Mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = p.Material; if (part.Contains("_Neon") || part.Contains("_Mark") || part.Contains("Decal") || part.Contains("_Far")) r.shadowCastingMode = ShadowCastingMode.Off; if (fixedInPlace) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); return go; }
            IEnumerable<string> Pieces(string mesh) { yield return mesh; for (int k = 2; parts.ContainsKey(mesh + "_part" + k); k++) yield return mesh + "_part" + k; }
            foreach (var n in layout["nodes"])
            {
                string mesh = (string)n["mesh"], tag = (string)n["tag"]; bool moves = tag != null && Movable.Contains(tag); var parent = moves ? Mover(tag, n) : look;
                foreach (var part in Pieces(mesh)) { var go = Node(part, n, parent, !moves); if (!moves && !System.Text.RegularExpressions.Regex.IsMatch(part, "Neon|Fence|Cable|Wire|Lamp|Far|Rebar|Antenna")) top.Add((parts[part].Mesh, go.transform.localToWorldMatrix)); }
            }
            // 이름이 같은 충돌은 그 물건과 같이 움직인다
            foreach (var n in layout["solids"]) { string tag = (string)n["name"]; Solid(n, movers.ContainsKey(tag) ? movers[tag] : solids); }
            foreach (var n in layout["lights"]) LightOf(n, lights);
            var lamps = new List<LampRow.Lamp>(); foreach (var n in layout["lamps"]) { var l = LightOf(n["light"], lampRoot); var glow = new GameObject("Glow"); glow.transform.SetParent(l.transform, true); foreach (var part in Pieces((string)n["mesh"])) Node(part, n, glow.transform, false); bool on = (bool)n["on"]; l.enabled = on; glow.SetActive(on); l.name = $"{n["group"]}_{n["order"]}"; lamps.Add(new LampRow.Lamp { Group = (string)n["group"], Order = (int)n["order"], Light = l, Glow = glow }); }
            if (lamps.Count > 0) root.gameObject.AddComponent<LampRow>().Lamps = lamps.ToArray();
            var spots = new List<MapMarkers.Spot>(); foreach (var g in ((JObject)layout["points"]).Properties()) foreach (var n in g.Value) spots.Add(new MapMarkers.Spot { Name = g.Name, At = Scenes.P(n["pos"]), Yaw = -(float)n["yaw"] }); root.gameObject.AddComponent<MapMarkers>().Spots = spots.ToArray();

            // 하늘과 빛
            var S = L["sky"]; var U = L["sun"]; float sunPower = F(U, "power", 1); bool night = sunPower < 1; var toSun = Toward(F(U, "pitch", 40), F(U, "yaw", 180)); var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = C(U, "color", "#FFFFFF"); sun.intensity = sunPower; sun.shadows = LightShadows.Soft; sun.shadowStrength = F(U, "shadow", 0.85f); sun.transform.rotation = Quaternion.LookRotation(-toSun);
            var sky = new Material(Shader.Find("Ceasefire/MapSky")) { name = name + "_Sky" }; foreach (var (p, k) in new[] { ("_High", "high"), ("_Low", "low"), ("_Ground", "ground"), ("_Glow", "glow"), ("_Cloud", "cloudColor") }) sky.SetColor(p, C(S, k, "#808080")); sky.SetColor("_Disc", sun.color); sky.SetVector("_GlowDir", Toward(0, F(S, "glowYaw", 0))); sky.SetVector("_SunDir", toSun); sky.SetFloat("_GlowPower", F(S, "glowPower", 0)); sky.SetFloat("_Clouds", F(S, "clouds", 0.4f)); sky.SetFloat("_Stars", F(S, "stars", 0)); sky.SetFloat("_SunSize", F(S, "sunSize", 1)); Keep(sky, $"{Root}/Fields/{name}_Sky.mat");
            RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; var A = L["ambient"]; RenderSettings.ambientSkyColor = Scenes.Hex((string)A[0]); RenderSettings.ambientEquatorColor = Scenes.Hex((string)A[1]); RenderSettings.ambientGroundColor = Scenes.Hex((string)A[2]);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = C(L["fog"], "color", "#808080"); RenderSettings.fogDensity = F(L["fog"], "density", 0.004f); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            var probe = new GameObject("Reflection").AddComponent<ReflectionProbe>(); probe.transform.position = new Vector3(0, 9, 0); probe.size = new Vector3(400, 120, 400); probe.mode = ReflectionProbeMode.Custom; probe.resolution = 256; probe.hdr = true; probe.intensity = 0.8f; probe.farClipPlane = 500; probe.nearClipPlane = 0.2f;
            var w = root.gameObject.AddComponent<MapWeather>(); w.Snow = F(L, "snow", 0); w.Wet = F(L, "wet", 0); string weather = (string)L["weather"] ?? "none"; w.Falling = weather == "rain" ? MapWeather.Kind.Rain : weather == "snow" ? MapWeather.Kind.Snow : MapWeather.Kind.None; if (w.Snow > 0.15f || w.Wet > 0.15f) { w.Top = TopMap(name, top, out var area); w.Area = area; } w.Apply();
            Material fx(string n) => AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/{n}.mat"); var fire = Scenes.Group("Fires", root); foreach (var s in spots) if (s.Name == "smoke") MapSmoke.Column(fire, s.At, fx("FxSmoke"), night); else if (s.Name == "fire") MapSmoke.Fire(fire, s.At, fx("FxFire"), fx("FxSmoke")); else if (s.Name == "stove") MapSmoke.Fire(fire, s.At, fx("FxFire"), fx("FxSmoke"), 0.4f); else if (s.Name == "steam") MapSmoke.Steam(fire, s.At, fx("FxSmoke"), night);
            void Same(string what, int made, int planned) { if (made != planned) throw new Exception($"{name}: {what} {made}개, 배치표는 {planned}개"); } Same("상시 등", lights.childCount, layout["lights"].Count()); Same("차례 등", lamps.Count, layout["lamps"].Count()); Same("충돌", root.GetComponentsInChildren<Collider>(true).Length, layout["solids"].Count());
            // 호위하거나 습격할 화물차. 앞이 북쪽인 뿌리 하나로 묶어 임무가 몰고 다닌다
            var trucks = spots.Where(s => s.Name == "truck" || s.Name == "convoy").ToList(); if (trucks.Count > 0) { var cargo = FieldLibrary("Mission05/Mission05.glb").Where(p => p.Name.StartsWith("CMP_Truck")).ToList(); int k = 0; foreach (var s in trucks) { var t = Scenes.Group("truck" + ++k, Movers()); t.SetPositionAndRotation(s.At, Quaternion.Euler(0, s.Yaw, 0)); foreach (var p in cargo) Place(p, t, Vector3.zero); var c = t.gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0, 2.25f, 0); c.size = new Vector3(4, 4.5f, 11.8f); t.gameObject.layer = Layers.World; } }
            if (name == "Camp_M01") FirstMission(root); if (name == "Factory_M02") new GameObject("Mission").AddComponent<Mission02>(); if (name == "Ridge_M03") RidgeMission(root); if (name == "Ridge_M04") new GameObject("Mission").AddComponent<Mission04>(); if (name == "City_M06") CityMission(root); if (name == "City_M07") OctoberMission(root); if (name == "Factory_M08") FactoryMission(root); if (name == "Plant_M09") PlantMission(root); if (name == "Camp_M10") CampMission(root); if (name == "City_End") EndMission(root); if (name == "Ridge_M11") RelayMission(root); if (name == "Plant_M12") DarkMission(root); // 임무에만 쓰는 것은 배치표와 개수를 맞춘 뒤에 놓는다
            FieldLook(name, L); Scenes.MainCamera(1100); var v = new GameObject("PostLook").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Root}/Fields/{name}_Look.asset"); Scenes.SaveWithMirror(scene, $"{FieldRoot}/{name}.unity", name);
        }
        static void FieldLook(string name, JToken L)
        {
            string path = $"{Root}/Fields/{name}_Look.asset"; AssetDatabase.DeleteAsset(path); var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, path);
            void Add<T>(Action<T> set) where T : VolumeComponent { var c = v.Add<T>(true); c.name = typeof(T).Name; set(c); AssetDatabase.AddObjectToAsset(c, v); }
            Add<Tonemapping>(c => c.mode.Override(TonemappingMode.ACES)); Add<Bloom>(c => { c.threshold.Override(1.05f); c.intensity.Override(F(L, "bloom", 0.4f)); c.scatter.Override(0.62f); }); Add<ColorAdjustments>(c => { c.postExposure.Override(F(L, "exposure", 0.4f)); c.contrast.Override(F(L, "contrast", 9)); c.saturation.Override(F(L, "saturation", -10)); c.colorFilter.Override(C(L, "tint", "#FFFFFF")); });
            Add<Vignette>(c => { c.intensity.Override(0.25f); c.smoothness.Override(0.5f); }); Add<FilmGrain>(c => { c.type.Override(FilmGrainLookup.Thin1); c.intensity.Override(0.16f); }); EditorUtility.SetDirty(v);
        }
    }

    public static partial class Snapshot
    {
        /// <summary>전장 맵을 생성기가 적어 둔 시점에서 찍는다. -field City_M07처럼 이름을 주면 그것만 찍는다.</summary>
        public static void Fields() { try { Prepare(); foreach (var n in ContentBuilder.FieldNames(ContentBuilder.FieldFilter())) Field(n); EditorApplication.Exit(0); } catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        public static void FreshFields() { try { ContentBuilder.Fields(); Fields(); } catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        // CF_VIEW로 볼 자리를 바꾼다: "맵:이름,x,y,z,보는x,y,z;..." 단위는 스터드
        static Newtonsoft.Json.Linq.JToken Extra(string name)
        {
            var env = System.Environment.GetEnvironmentVariable("CF_VIEW"); if (string.IsNullOrEmpty(env)) return null; var list = new Newtonsoft.Json.Linq.JArray();
            foreach (var e in env.Split(';').Where(e => e.StartsWith(name + ":"))) { var q = e.Substring(name.Length + 1).Split(','); var n = q.Skip(1).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); list.Add(new Newtonsoft.Json.Linq.JObject { ["name"] = q[0], ["from"] = new Newtonsoft.Json.Linq.JArray(n.Take(3)), ["to"] = new Newtonsoft.Json.Linq.JArray(n.Skip(3).Take(3)) }); }
            return list;
        }
        static void Field(string name)
        {
            EditorSceneManager.OpenScene($"Assets/Game/Scenes/Field/{name}.unity"); var weather = Object.FindFirstObjectByType<MapWeather>(); weather.Apply(); Air.Use(name); Probe(); foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) p.Simulate(18, false, true); var views = ContentBuilder.FieldLayout(name)["look"]["views"]; views = Extra(name) ?? views; if (views == null) return; var row = Object.FindFirstObjectByType<LampRow>(); bool dark = row && row.Lamps.Any(l => !l.Light.enabled);
            void View(Newtonsoft.Json.Linq.JToken v, string tail)
            {
                Vector3 a = Scenes.P(v["from"]), b = Scenes.P(v["to"]); GameObject fall = null; Camera.main.transform.SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
                if (weather.Falling == MapWeather.Kind.Snow) fall = Snowfall.Begin(Camera.main.transform).gameObject; else if (weather.Falling == MapWeather.Kind.Rain) { fall = Rain.Begin(Camera.main.transform).gameObject; var ps = fall.GetComponentInChildren<ParticleSystem>(); ps.transform.position = a + Vector3.ProjectOnPlane(b - a, Vector3.up).normalized * 12 + Vector3.up * 13; ps.Simulate(1, false, true); }
                Shoot($"field_{name}_{v["name"]}{tail}", a, b, v["fov"] == null ? 65 : (float)v["fov"]); if (fall) Object.DestroyImmediate(fall);
            }
            if (System.Environment.GetEnvironmentVariable("CF_MECH") != null) { Together(name, views, View); return; }
            foreach (var v in views) View(v, ""); if (!dark) return; foreach (var l in row.Lamps) { l.Light.enabled = true; l.Glow.SetActive(true); } int i = 0; foreach (var v in views) if (i++ < 4) View(v, "_lit");
        }
        /// <summary>CF_MECH가 있으면 앞의 두 시점에 기체 둘을 세워 배경과 어울리는지 함께 찍는다</summary>
        static void Together(string name, Newtonsoft.Json.Linq.JToken views, System.Action<Newtonsoft.Json.Linq.JToken, string> view)
        {
            Physics.SyncTransforms(); int k = 0; var pair = new[] { "RX02", "R21", "B1", "R22" };
            foreach (var v in views)
            {
                if (k >= 2) return; Vector3 a = Scenes.P(v["from"]), d = Vector3.ProjectOnPlane(Scenes.P(v["to"]) - a, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, d); var made = new System.Collections.Generic.List<GameObject>();
                for (int i = 0; i < 2; i++) { var at = a + d * (i == 0 ? 8.5f : 17) + r * (i == 0 ? 2.6f : -3.6f); at.y = Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var hit, 20, Layers.World == 0 ? ~0 : 1 << Layers.World) ? hit.point.y : 0; made.Add(Put(pair[(k * 2 + i) % 4], at, Quaternion.LookRotation(d).eulerAngles.y + (i == 0 ? 205 : 150))); }
                view(v, "_mech"); foreach (var g in made) Object.DestroyImmediate(g); k++;
            }
        }
    }
}
