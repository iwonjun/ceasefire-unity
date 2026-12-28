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
    /// C++ 생성기의 출력(Art/Generated)에서 재질, 기체, 장면을 모두 만든다. 손으로 고친 장면은 덮어쓰므로 배치는 생성기에서 바꾼다.
    /// </summary>
    public static partial class ContentBuilder
    {
        const string Root = "Assets/Game/Generated";
        static string Repo => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        static string Art(string p) => Path.Combine(Repo, "Art/Generated", p);
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        static readonly Dictionary<int, int> paint = new Dictionary<int, int>(); // 색 → 공용 팔레트 칸
        const int Cells = 32;

        [MenuItem("Ceasefire/모두 다시 만들기")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Root + "/Meshes"); Directory.CreateDirectory(Root + "/Textures"); Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Prefabs"); Directory.CreateDirectory("Assets/Game/Scenes");
            materials.Clear(); prefabs.Clear(); paint.Clear();
            ProjectSetup.Apply();
            Textures(); MakeMaterials(); ProjectSetup.Outline();
            var mission = Load("Mission05/Mission05.glb", "Mission05"); var hangar = Load("Mission05/Hangar.glb", "Hangar");
            BuildWeapons(); BuildMechs(); SavePaint(); BuildRounds();
            var assets = SaveAssets();
            Scenes.Camp(JObject.Parse(File.ReadAllText(Art("Mission05/Camp07.json"))), mission.ToDictionary(p => p.Name), Mat, prefabs);
            Scenes.Hangar(JObject.Parse(File.ReadAllText(Art("Mission05/Hangar.json"))), hangar.ToDictionary(p => p.Name), Mat, prefabs);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Game/Scenes/Hangar.unity", true), new EditorBuildSettingsScene("Assets/Game/Scenes/Camp07.unity", true) };
            BuildFields(); Scenes.Mirrors();
            AssetDatabase.SaveAssets();
            Debug.Log($"[CF] 만들기 끝: 재질 {materials.Count}, 프리팹 {prefabs.Count}, 색 {paint.Count}, 자산 목록 {assets.Prefabs.Length}");
        }

        /// <summary>기체와 무기의 프리팹만 다시 만든다. 장면은 프리팹을 가리키므로 그대로 둔다</summary>
        [MenuItem("Ceasefire/기체만 다시 만들기")]
        public static void Mechs()
        {
            Reload(); ProjectSetup.Apply(); BuildWeapons(); BuildMechs(); SaveAssets(); AssetDatabase.SaveAssets(); Debug.Log($"[CF] 기체 프리팹 {prefabs.Count}");
        }
        static void Reload()
        {
            materials.Clear(); prefabs.Clear(); foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); materials[m.name] = m; }
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs" })) { var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)); prefabs[p.name] = p; }
        }
        /// <summary>5번 미션의 정비고와 CAMP 07 장면만 다시 만든다. 기체와 무기는 이미 만든 것을 쓴다. -field Hangar 또는 Camp07로 하나만 고를 수 있다</summary>
        [MenuItem("Ceasefire/정비고와 CAMP 07만 다시 만들기")]
        public static void Stages()
        {
            materials.Clear(); prefabs.Clear(); ProjectSetup.Apply(); ProjectSetup.Outline(); string only = FieldFilter(); var t = System.Diagnostics.Stopwatch.StartNew(); foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); materials[m.name] = m; }
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/Prefabs" })) { var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)); prefabs[p.name] = p; } MakeLooks();
            if (only == null || only.Contains("Camp07")) Scenes.Camp(JObject.Parse(File.ReadAllText(Art("Mission05/Camp07.json"))), Load("Mission05/Mission05.glb", "Mission05").ToDictionary(p => p.Name), Mat, prefabs);
            if (only == null || only.Contains("Hangar")) Scenes.Hangar(JObject.Parse(File.ReadAllText(Art("Mission05/Hangar.json"))), Load("Mission05/Hangar.glb", "Hangar").ToDictionary(p => p.Name), Mat, prefabs);
            Scenes.Mirrors(); AssetDatabase.SaveAssets(); Debug.Log($"[CF] 정비고와 CAMP 07 {t.ElapsedMilliseconds / 1000f:0.0}초");
        }
        internal static List<Part> Peek(string file, string library)
        {
            materials.Clear(); foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials" })) { var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); materials[m.name] = m; } return Load(file, library, file.StartsWith("Field/") ? FieldMaterial : (Func<string, Material>)null, false);
        }
        static void MakeLooks() { Scenes.Look("BattleLook", true); Scenes.Look("HangarLook", false); }

        // ------------------------------------------------------------ 텍스처와 재질
        static void Textures()
        {
            string data = Path.Combine(Repo, "Tools/MapBuilder/data");
            foreach (var set in new[] { "TRM", "ATL" })
            {
                Import(File.ReadAllBytes($"{data}/training/{set}.png"), set, true, false);
                Import(File.ReadAllBytes($"{data}/training/{set}_Normal.png"), set + "_Normal", false, true);
                // glTF는 초록=거칠기, 파랑=금속. URP는 빨강=금속, 알파=매끈함
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(File.ReadAllBytes($"{data}/training/{set}_MR.png")); var px = t.GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(px[i].b, px[i].b, px[i].b, (byte)(255 - px[i].g));
                t.SetPixels32(px); Import(t.EncodeToPNG(), set + "_Metal", false, false); Object.DestroyImmediate(t);
            }
            foreach (var pal in new[] { "PAL_B1", "PAL_B2" }) Import(File.ReadAllBytes($"{data}/mechs/{pal}.png"), pal, true, false);
            // 볼렌 기체: B2의 진홍을 황토로, 검은 장갑을 밝은 회청색으로 바꿔 한눈에 구분한다
            var enemy = new Texture2D(2, 2, TextureFormat.RGBA32, false); enemy.LoadImage(File.ReadAllBytes($"{data}/mechs/PAL_B2.png")); var c = enemy.GetPixels();
            for (int i = 0; i < c.Length; i++)
            {
                Color.RGBToHSV(c[i], out float h, out float s, out float v);
                bool red = (h > 0.9f || h < 0.06f) && s > 0.4f;
                c[i] = red ? (v > 0.8f ? new Color(1f, 0.55f, 0.18f) : Color.HSVToRGB(0.095f, 0.62f, Mathf.Clamp01(v * 1.25f))) : Color.HSVToRGB(0.56f, Mathf.Clamp01(s * 0.5f + 0.09f), Mathf.Clamp01(0.13f + v * 1.05f));
            }
            enemy.SetPixels(c); Import(enemy.EncodeToPNG(), "PAL_R", true, false); Object.DestroyImmediate(enemy);
        }
        static void Import(byte[] png, string name, bool color, bool normal)
        {
            string path = $"{Root}/Textures/{name}.png"; if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(png)) File.WriteAllBytes(path, png);
            AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path); bool palette = name.StartsWith("PAL") || name == "Paint";
            im.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; im.sRGBTexture = color; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = !palette; im.maxTextureSize = 4096; im.anisoLevel = palette ? 0 : 6;
            im.textureCompression = palette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; im.SaveAndReimport();
        }
        static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{n}.png");
        static Material Mat(string name) => materials.TryGetValue(name, out var m) ? m : throw new Exception("재질이 없다: " + name);
        static Material Make(string name, string shader, Action<Material> set)
        {
            string path = $"{Root}/Materials/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var s = Shader.Find(shader) ?? throw new Exception("셰이더가 없다: " + shader);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; set(m); EditorUtility.SetDirty(m); return materials[name] = m;
        }
        static void Lit(string name, string tex, float smooth, float metal, bool maps = false, float glow = 0, Color? tint = null, bool wet = false) => Make(name, "Universal Render Pipeline/Lit", m =>
        {
            m.SetTexture("_BaseMap", Tex(tex)); m.SetColor("_BaseColor", tint ?? Color.white); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); m.enableInstancing = true;
            if (maps)
            {
                m.SetTexture("_BumpMap", Tex(tex + "_Normal")); m.SetFloat("_BumpScale", 0.9f); m.EnableKeyword("_NORMALMAP");
                if (wet) { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); } else { m.SetTexture("_MetallicGlossMap", Tex(tex + "_Metal")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); } // 젖은 바닥은 고르게 번들거린다
            }
            if (glow > 0) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetTexture("_EmissionMap", Tex(tex)); m.SetColor("_EmissionColor", Color.white * glow); }
        });
        static void Glow(string name, float shape, BlendMode src, BlendMode dst, float power = 1) => Make(name, "Ceasefire/FxGlow", m => { m.SetFloat("_Shape", shape); m.SetFloat("_Src", (float)src); m.SetFloat("_Dst", (float)dst); m.SetColor("_BaseColor", new Color(power, power, power, 1)); });
        static void MakeMaterials()
        {
            Lit("TRM", "TRM", 0.8f, 1, true); Lit("TRM_Wet", "TRM", 0.8f, 0.12f, true, 0, new Color(0.46f, 0.49f, 0.54f), true); Lit("TRM_Neon", "TRM", 0.4f, 0, false, 3.2f); Lit("TRM_Glass", "TRM", 0.92f, 0.3f, false, 0, new Color(0.35f, 0.45f, 0.5f)); Lit("ATL", "ATL", 0.7f, 1, true);
            Lit("PAL_B1", "PAL_B1", 0.42f, 0.35f); Lit("PAL_B1_Neon", "PAL_B1", 0.5f, 0, false, 4); Lit("PAL_B2", "PAL_B2", 0.5f, 0.4f, false, 0, new Color(1.25f, 1.25f, 1.28f)); Lit("PAL_B2_Neon", "PAL_B2", 0.5f, 0, false, 5); Lit("PAL_R", "PAL_R", 0.44f, 0.35f); Lit("PAL_R_Neon", "PAL_R", 0.5f, 0, false, 5);
            File.WriteAllBytes($"{Root}/Textures/Paint.png", new Texture2D(Cells * 4, Cells * 4).EncodeToPNG()); AssetDatabase.ImportAsset($"{Root}/Textures/Paint.png");
            Lit("Paint", "Paint", 0.45f, 0.3f); Lit("Paint_Neon", "Paint", 0.5f, 0, false, 4); Lit("Paint_Soft", "Paint", 0.6f, 0, false, 0.9f); Lit("Paint_Ground", "Paint", 0.12f, 0);
            Glow("FxBeam", 1, BlendMode.SrcAlpha, BlendMode.One, 2.6f); Glow("FxSpark", 0, BlendMode.SrcAlpha, BlendMode.One, 2.2f); Glow("FxFire", 0, BlendMode.SrcAlpha, BlendMode.One, 1.8f); Glow("FxSmoke", 2, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha); Glow("FxFlare", 5, BlendMode.SrcAlpha, BlendMode.One, 1.8f); Glow("FxPuff", 4, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha); Glow("FxChip", 3, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha); WeatherMaterial();
            Make("FxRing", "Ceasefire/FxRing", m => { }); Make("FxCall", "Ceasefire/CallScreen", m => { m.SetFloat("_Power", 1.15f); }); Make("NightSky", "Ceasefire/NightSky", m => { });
        }

        // ------------------------------------------------------------ 실사 표면(맵과 정비고)
        static readonly Dictionary<string, Material> surfaces = new Dictionary<string, Material>();
        /// <summary>Srf[_그림 장][_Neon|_Glass|_Cut]. 재질 배열은 모두가 같이 쓰고 그림 장만 다르다</summary>
        internal static Material Surface(string name)
        {
            if (surfaces.TryGetValue(name, out var have) && have) return have; var lib = SurfaceArrays.Get(); bool soft = name == "Srf_Soft", neon = name.EndsWith("_Neon"), glass = name.EndsWith("_Glass"), cut = name.EndsWith("_Cut"); string id = soft ? "" : name.Substring(3).Replace("_Neon", "").Replace("_Glass", "").Replace("_Cut", "").TrimStart('_'); if (id != "") Atlas(id);
            var made = Make(name, "Ceasefire/Surface", m =>
            {
                m.SetTexture("_SurfA", lib.A); m.SetTexture("_SurfB", lib.B); m.SetTexture("_Atlas", id != "" ? Tex(id + "_A") : null); m.SetTexture("_AtlasB", id != "" ? Tex(id + "_B") : null); m.SetFloat("_Glow", neon ? 3.2f : soft ? 0.9f : 0); m.SetFloat("_Cull", cut ? 0 : 2); m.enableInstancing = true;
                void Key(string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); } Key("_CUT", cut); Key("_GLASS", glass); m.SetFloat("_Src", glass ? (float)BlendMode.SrcAlpha : 1); m.SetFloat("_Dst", glass ? (float)BlendMode.OneMinusSrcAlpha : 0); m.SetFloat("_ZW", glass ? 0 : 1); m.renderQueue = glass ? 3000 : cut ? 2450 : 2000;
            });
            materials.Remove(name); return surfaces[name] = made;
        }
        /// <summary>그림 장: 색 한 장과, 노멀·거칠기·금속을 합친 한 장</summary>
        static void Atlas(string id)
        {
            bool camp = id == "ATL"; string from = camp ? Path.Combine(Repo, "Tools/MapBuilder/data/training/ATL") : Art($"Field/Textures/{id}_"); byte[] Raw(string k) => File.ReadAllBytes(from + k + ".png");
            Texture2D Read(string k) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(Raw(k)); return t; }
            FieldImport(Raw(camp ? "" : "Color"), id + "_A", true, false, false); var n = Read(camp ? "_Normal" : "Normal"); var r = Read(camp ? "_MR" : "Rough"); var m = camp ? r : Read("Metal"); var a = n.GetPixels32(); var b = r.GetPixels32(); var c = m.GetPixels32();
            if (b.Length == a.Length && c.Length == a.Length) for (int i = 0; i < a.Length; i++) a[i] = new Color32(a[i].r, a[i].g, camp ? b[i].g : b[i].r, camp ? c[i].b : c[i].r); else throw new Exception("그림 장의 크기가 다르다: " + id);
            n.SetPixels32(a); FieldImport(n.EncodeToPNG(), id + "_B", false, false, false); Object.DestroyImmediate(n); Object.DestroyImmediate(r); if (m) Object.DestroyImmediate(m);
        }

        // ------------------------------------------------------------ 메시
        static Func<Vector2, Vector2> Repaint(string image, byte[] png)
        {
            if (image != "Palette" && image != "Equipment") return null; // PAL_*, TRM, ATL은 원래 UV를 쓴다
            var t = new Texture2D(2, 2); t.LoadImage(png);
            return uv =>
            {
                var c = (Color32)t.GetPixel(Mathf.Clamp((int)(uv.x * t.width), 0, t.width - 1), Mathf.Clamp((int)(uv.y * t.height), 0, t.height - 1)); int key = c.r << 16 | c.g << 8 | c.b;
                if (!paint.TryGetValue(key, out int id)) paint[key] = id = paint.Count; if (id >= Cells * Cells) throw new Exception("공용 팔레트가 가득 찼다");
                return new Vector2((id % Cells + 0.5f) / Cells, (id / Cells + 0.5f) / Cells);
            };
        }
        static void SavePaint()
        {
            var t = new Texture2D(Cells * 4, Cells * 4); var px = Enumerable.Repeat(Color.magenta, t.width * t.height).ToArray();
            foreach (var p in paint) for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) px[(p.Value / Cells * 4 + y) * t.width + p.Value % Cells * 4 + x] = new Color32((byte)(p.Key >> 16), (byte)(p.Key >> 8), (byte)p.Key, 255);
            t.SetPixels(px); Import(t.EncodeToPNG(), "Paint", true, false);
        }
        public sealed class Part { public string Name; public Mesh Mesh; public Material Material; public Vector3 Pivot; }
        static List<Part> Load(string file, string library, Func<string, Material> make = null, bool keep = true)
        {
            var glb = GlbFile.Read(Art(file), Repaint); if (!keep) return glb.Parts.Select(p => { string m = p.Material.Replace("Palette", "Paint").Replace("Equipment", "Paint"); return new Part { Name = p.Name, Mesh = p.Mesh, Material = m.StartsWith("Srf") ? Surface(m) : (make ?? Mat)(m), Pivot = p.Pivot }; }).ToList(); // 사진만 찍을 때는 자산을 건드리지 않는다
            string path = $"{Root}/Meshes/{library}.asset"; var lib = AssetDatabase.LoadAssetAtPath<MeshLibrary>(path);
            if (!lib) { lib = ScriptableObject.CreateInstance<MeshLibrary>(); AssetDatabase.CreateAsset(lib, path); }
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First()); var result = new List<Part>(); var used = new HashSet<string>();
            foreach (var p in glb.Parts)
            {
                // 같은 이름의 메시는 내용만 바꿔 프리팹의 연결을 지킨다
                if (old.TryGetValue(p.Name, out var mesh)) { EditorUtility.CopySerialized(p.Mesh, mesh); mesh.name = p.Name; mesh.MarkModified(); mesh.UploadMeshData(false); } else { mesh = p.Mesh; AssetDatabase.AddObjectToAsset(mesh, lib); }
                used.Add(p.Name); string m = p.Material.Replace("Palette", "Paint").Replace("Equipment", "Paint"); result.Add(new Part { Name = p.Name, Mesh = mesh, Material = m.StartsWith("Srf") ? LookSetup.Coated(p.Name, Surface(m)) : (make ?? Mat)(m), Pivot = p.Pivot });
            }
            foreach (var o in old) if (!used.Contains(o.Key)) Object.DestroyImmediate(o.Value, true);
            lib.Meshes = result.Select(r => r.Mesh).ToArray(); EditorUtility.SetDirty(lib); return result;
        }
        static GameObject Place(Part p, Transform parent, Vector3 at, Material material = null)
        {
            var go = new GameObject(p.Name); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.AddComponent<MeshFilter>().sharedMesh = p.Mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material ? material : p.Material; return go;
        }
        static GameObject Save(GameObject go, string name) { var p = PrefabUtility.SaveAsPrefabAsset(go, $"{Root}/Prefabs/{name}.prefab"); Object.DestroyImmediate(go); return prefabs[name] = p; }

        // ------------------------------------------------------------ 무기와 기체
        static Transform Point(string name, Transform parent, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = at; return t; }

        static void BuildRounds()
        {
            foreach (var n in new[] { "Shell", "Rocket" })
            {
                var go = new GameObject(n); bool shell = n == "Shell"; var body = GameObject.CreatePrimitive(shell ? PrimitiveType.Sphere : PrimitiveType.Capsule); Object.DestroyImmediate(body.GetComponent<Collider>()); body.transform.SetParent(go.transform, false); body.transform.localRotation = Quaternion.Euler(90, 0, 0); body.transform.localScale = shell ? Vector3.one * 0.3f : new Vector3(0.18f, 0.32f, 0.18f); body.GetComponent<MeshRenderer>().sharedMaterial = Mat("TRM_Neon");
                var tr = new GameObject("Trail").AddComponent<TrailRenderer>(); tr.transform.SetParent(go.transform, false); tr.sharedMaterial = Mat("FxBeam"); tr.time = shell ? 0.16f : 0.45f; tr.startWidth = shell ? 0.34f : 0.26f; tr.endWidth = 0.02f; tr.shadowCastingMode = ShadowCastingMode.Off;
                tr.startColor = shell ? new Color(2.2f, 1.1f, 0.4f, 1) : new Color(1.6f, 0.9f, 0.5f, 0.8f); tr.endColor = new Color(0.8f, 0.25f, 0.1f, 0); Save(go, n);
            }
        }
        /// <summary>긴 음악은 풀지 않고 흘려 읽는다</summary>
        static void MusicImport() { foreach (var path in AssetDatabase.FindAssets("music_ t:AudioClip", new[] { "Assets/Game/Audio" }).Select(AssetDatabase.GUIDToAssetPath)) { var i = (AudioImporter)AssetImporter.GetAtPath(path); var d = i.defaultSampleSettings; if (d.loadType == AudioClipLoadType.Streaming) continue; d.loadType = AudioClipLoadType.Streaming; d.compressionFormat = AudioCompressionFormat.Vorbis; d.quality = 0.75f; i.defaultSampleSettings = d; i.SaveAndReimport(); } }
        static void Clips(GameAssets a) { MusicImport(); a.Clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Game/Audio" }).Select(AssetDatabase.GUIDToAssetPath).Select(p => new GameAssets.NamedClip { Name = Path.GetFileNameWithoutExtension(p), Asset = AssetDatabase.LoadAssetAtPath<AudioClip>(p) }).ToArray(); }
        /// <summary>소리만 다시 넣는다. SoundBuilder나 VoiceBuilder를 돌린 뒤에 쓴다</summary>
        [MenuItem("Ceasefire/소리만 다시 넣기")]
        public static void Sounds() { AssetDatabase.Refresh(); var a = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Game/Resources/GameAssets.asset"); Clips(a); EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); Debug.Log($"[CF] 소리 {a.Clips.Length}개"); }
        static GameAssets SaveAssets()
        {
            const string path = "Assets/Game/Resources/GameAssets.asset"; var a = AssetDatabase.LoadAssetAtPath<GameAssets>(path); if (!a) { a = ScriptableObject.CreateInstance<GameAssets>(); AssetDatabase.CreateAsset(a, path); }
            a.Prefabs = prefabs.Select(p => new GameAssets.NamedPrefab { Name = p.Key, Asset = p.Value }).ToArray(); a.Materials = materials.Where(m => m.Key.StartsWith("Fx")).Select(m => new GameAssets.NamedMaterial { Name = m.Key, Asset = m.Value }).ToArray();
            Clips(a);
            foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Portraits" })) { var im = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(id)); if (im.npotScale == TextureImporterNPOTScale.None && im.alphaIsTransparency) continue; im.npotScale = TextureImporterNPOTScale.None; im.alphaIsTransparency = true; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.maxTextureSize = 4096; im.textureCompression = TextureImporterCompression.CompressedHQ; im.SaveAndReimport(); }
            a.Portraits = Directory.Exists("Assets/Game/Portraits") ? AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Portraits" }).Select(AssetDatabase.GUIDToAssetPath).Select(p => new GameAssets.NamedTexture { Name = Path.GetFileNameWithoutExtension(p), Asset = AssetDatabase.LoadAssetAtPath<Texture2D>(p) }).ToArray() : Array.Empty<GameAssets.NamedTexture>();
            a.BattleLook = Scenes.Look("BattleLook", true); a.HangarLook = Scenes.Look("HangarLook", false); EditorUtility.SetDirty(a); return a;
        }
    }
}
