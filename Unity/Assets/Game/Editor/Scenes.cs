using System;
using System.Collections.Generic;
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
    /// <summary>생성기의 배치 파일로 장면을 만든다.</summary>
    public static class Scenes
    {
        internal static Vector3 P(JToken t) => Rbx.Point((float)t[0], (float)t[1], (float)t[2]);
        internal static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }

        /// <summary>충돌 상자가 겉모양보다 작아 카메라를 가릴 수 있는 구조물. 겉모양을 카메라만 보는 층에 둔다</summary>
        static readonly string[] Open = { "TRN_Platform", "TRN_Berm", "TRN_RepairBay", "TRN_BlastDoor", "TRN_AmmoRack", "TRN_Launch", "CMP_Generator", "CMP_Gate", "CMP_Barrier", "CMP_Container", "CMP_Truck" };
        static Transform Common(JObject layout, Dictionary<string, ContentBuilder.Part> parts, Func<string, Material> mat, Func<string, string, Material> swap)
        {
            var root = new GameObject("Map").transform; var look = Group("Look", root); var solids = Group("Solids", root); var lights = Group("Lights", root);
            var placed = new List<(string, JToken)>(); foreach (var n in layout["nodes"])
            {
                string name = (string)n["mesh"]; placed.Add((name, n)); for (int k = 2; parts.ContainsKey(name + "_part" + k); k++) placed.Add((name + "_part" + k, n)); // 정점이 많아 나뉜 메시
            }
            foreach (var (name, n) in placed)
            {
                if (!parts.TryGetValue(name, out var p)) throw new Exception("모듈이 없다: " + name);
                var go = new GameObject(name); go.transform.SetParent(look, false); go.transform.SetPositionAndRotation(P(n["pos"]), Rbx.Yaw((float)n["yaw"]));
                go.AddComponent<MeshFilter>().sharedMesh = p.Mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = swap?.Invoke(name, p.Material.name) ?? p.Material;
                if (name.EndsWith("_Neon") || name.EndsWith("_Mark") || name.Contains("Decal") || name.StartsWith("ENV_") || name.Contains("RepairZone")) r.shadowCastingMode = ShadowCastingMode.Off;
                if (Open.Any(name.StartsWith) && !name.EndsWith("_Neon") && !name.EndsWith("_Mark")) { var sight = new GameObject("Sight") { layer = Layers.Sight }; sight.transform.SetParent(go.transform, false); sight.AddComponent<MeshCollider>().sharedMesh = p.Mesh; }
                if (name.StartsWith("WIR_") && !name.StartsWith("WIR_Bay")) continue; // 배선 장면에서 움직이는 것
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
            foreach (var n in layout["solids"])
            {
                string kind = (string)n["kind"]; var go = new GameObject(kind == "generator" ? "Generator" : (string)n["name"]); go.transform.SetParent(solids, false); go.layer = kind == "player" ? Layers.PlayerWall : Layers.World;
                go.transform.SetPositionAndRotation(P(n["pos"]), Rbx.Yaw((float)n["yaw"])); var s = n["size"]; go.AddComponent<BoxCollider>().size = new Vector3((float)s[0], (float)s[1], (float)s[2]) * Rbx.Unit;
            }
            foreach (var n in layout["lights"])
            {
                var go = new GameObject((string)n["kind"]); go.transform.SetParent(lights, false); go.transform.position = P(n["pos"]); var l = go.AddComponent<Light>(); bool spot = (string)n["kind"] == "spot"; l.type = spot ? LightType.Spot : LightType.Point;
                l.color = Hex((string)n["color"]); l.intensity = (float)n["power"]; l.range = (float)n["range"] * Rbx.Unit; l.shadows = (bool)n["shadow"] ? LightShadows.Soft : LightShadows.None;
                if (!spot) continue; go.transform.rotation = Quaternion.LookRotation(P(n["aim"]) - go.transform.position); l.spotAngle = (float)n["angle"]; l.innerSpotAngle = l.spotAngle * 0.45f; l.shadowStrength = 0.85f;
            }
            var spots = new List<MapMarkers.Spot>();
            foreach (var g in ((JObject)layout["points"]).Properties()) foreach (var n in g.Value) spots.Add(new MapMarkers.Spot { Name = g.Name, At = P(n["pos"]), Yaw = -(float)n["yaw"] });
            root.gameObject.AddComponent<MapMarkers>().Spots = spots.ToArray(); return root;
        }
        internal static Transform Group(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
        internal static Camera MainCamera(float far)
        {
            var go = new GameObject("Camera") { tag = "MainCamera" }; var c = go.AddComponent<Camera>(); c.nearClipPlane = 0.15f; c.farClipPlane = far; c.allowHDR = true; go.AddComponent<AudioListener>(); var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High; return c;
        }
        internal static void VolumeOf(string profile) { var v = new GameObject("Look").AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"Assets/Game/Generated/{profile}.asset"); }
        static readonly List<string> toMirror = new List<string>();
        /// <summary>장면을 저장하고, 반사를 구울 목록에 올린다. 굽기는 장면을 모두 만든 뒤 Mirrors가 한다</summary>
        internal static void SaveWithMirror(UnityEngine.SceneManagement.Scene scene, string path, string name) { EditorSceneManager.SaveScene(scene, path); toMirror.Add(path); }
        /// <summary>목록의 장면을 새로 열어 반사를 굽고 장면과 함께 저장한다. 만드는 도중에 구우면 방금 고친 메시의 옛 모양이나 덜 준비된 셰이더가 찍히므로 따로 한다. 게임 중에 다시 찍지 않아 편집기 사진과 게임이 같다</summary>
        internal static void Mirrors()
        {
            if (toMirror.Count == 0) return; bool wait = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = false; System.IO.Directory.CreateDirectory("Assets/Game/Generated/Mirrors");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); AssetDatabase.SaveAssets(); foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (AssetDatabase.Contains(m) && AssetDatabase.GetAssetPath(m).StartsWith("Assets/Game")) Resources.UnloadAsset(m);
            foreach (string path in toMirror)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); string name = System.IO.Path.GetFileNameWithoutExtension(path); int i = 0; foreach (var w in Object.FindObjectsByType<MapWeather>(FindObjectsSortMode.None)) w.Apply();
                var mode = RenderSettings.defaultReflectionMode; var old = RenderSettings.customReflectionTexture; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                foreach (var p in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.InstanceID))
                {
                    // 첫 번째는 검은 배경에서, 두 번째는 첫 번째 그림을 비추며 찍는다. 그래야 그림 속의 금속도 제 색이 된다
                    string file = $"Assets/Game/Generated/Mirrors/{name}{(i++ == 0 ? "" : "_" + i)}.exr"; p.mode = ReflectionProbeMode.Custom; p.renderDynamicObjects = true; p.customBakedTexture = null; RenderSettings.customReflectionTexture = null;
                    for (int pass = 0; pass < 2; pass++) { if (!Lightmapping.BakeReflectionProbe(p, file)) throw new Exception("반사를 굽지 못했다: " + name); AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate); RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Texture>(file); }
                    p.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(file); EditorUtility.SetDirty(p);
                }
                RenderSettings.defaultReflectionMode = mode; RenderSettings.customReflectionTexture = old; EditorSceneManager.SaveScene(scene, path);
            }
            Debug.Log($"[CF] 반사 {toMirror.Count}장면"); toMirror.Clear(); ShaderUtil.allowAsyncCompilation = wait;
        }
        static void Mirror(Vector3 at, Vector3 size, float power)
        {
            var p = new GameObject("Reflection").AddComponent<ReflectionProbe>(); p.transform.position = at; p.size = size; p.mode = ReflectionProbeMode.Custom; p.resolution = 256; p.hdr = true; p.boxProjection = true; p.intensity = power; p.farClipPlane = 400; p.nearClipPlane = 0.2f;
        }

        static Material CampSky(Light moon)
        {
            const string path = "Assets/Game/Generated/Materials/Camp07_Sky.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Ceasefire/MapSky")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_High", new Color(0.105f, 0.13f, 0.18f)); m.SetColor("_Low", new Color(0.27f, 0.31f, 0.38f)); m.SetColor("_Ground", new Color(0.12f, 0.14f, 0.17f)); m.SetColor("_Glow", new Color(0.62f, 0.44f, 0.30f)); m.SetColor("_Cloud", new Color(0.20f, 0.235f, 0.295f)); m.SetColor("_Disc", moon.color);
            m.SetVector("_GlowDir", new Vector4(0.25f, 0, 1, 0)); m.SetVector("_SunDir", -moon.transform.forward); m.SetFloat("_GlowPower", 0.28f); m.SetFloat("_Clouds", 0.97f); m.SetFloat("_Stars", 0); m.SetFloat("_SunSize", 0); EditorUtility.SetDirty(m); return m;
        }

        public static void Camp(JObject layout, Dictionary<string, ContentBuilder.Part> parts, Func<string, Material> mat, Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = Common(layout, parts, mat, null);
            var moon = new GameObject("Moon").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = new Color(0.62f, 0.74f, 1f); moon.intensity = 0.95f; moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.75f; moon.transform.rotation = Quaternion.Euler(52, 148, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.34f, 0.41f, 0.54f); RenderSettings.ambientEquatorColor = new Color(0.25f, 0.29f, 0.36f); RenderSettings.ambientGroundColor = new Color(0.12f, 0.13f, 0.15f);
            RenderSettings.skybox = CampSky(moon); RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0072f; RenderSettings.fogColor = new Color(0.13f, 0.16f, 0.215f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.sun = moon; MainCamera(900); VolumeOf("BattleLook"); Mirror(new Vector3(0, 9, 60), new Vector3(200, 60, 320), 0.8f);
            // 젖은 바닥. 비를 내리는 것은 Mission05가 한다
            var w = root.gameObject.AddComponent<MapWeather>(); w.Wet = 0.95f; w.Falling = MapWeather.Kind.None; w.Top = ContentBuilder.TopMap("Camp07", root.GetComponentsInChildren<MeshFilter>().Where(f => !f.name.StartsWith("ENV_") && f.GetComponent<MeshRenderer>()).Select(f => (f.sharedMesh, f.transform.localToWorldMatrix)).ToList(), out var area); w.Area = area; w.Apply();
            new GameObject("Mission").AddComponent<Mission05>(); SaveWithMirror(scene, "Assets/Game/Scenes/Camp07.unity", "Camp07");
        }
        public static void Hangar(JObject layout, Dictionary<string, ContentBuilder.Part> parts, Func<string, Material> mat, Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var root = Common(layout, parts, mat, (name, m) => name == "HGR_Terminal_Pal_Neon" ? ContentBuilder.Surface("Srf_Soft") : null);
            var marks = root.GetComponent<MapMarkers>(); foreach (var pair in new[] { ("b2", "RX02"), ("b1a", "B1_Repair"), ("b1b", "B1") })
            {
                var s = marks.Spots.First(x => x.Name == pair.Item1); var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[pair.Item2]); go.name = pair.Item2; go.transform.SetPositionAndRotation(s.At, s.Look); var cc = go.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.32f, 0.35f, 0.42f); RenderSettings.ambientEquatorColor = new Color(0.26f, 0.26f, 0.28f); RenderSettings.ambientGroundColor = new Color(0.15f, 0.14f, 0.13f); RenderSettings.skybox = mat("NightSky");
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.009f; RenderSettings.fogColor = new Color(0.1f, 0.11f, 0.135f);
            MainCamera(300); VolumeOf("HangarLook"); Mirror(new Vector3(0, 5, 0), new Vector3(48, 22, 42), 0.8f); new GameObject("Stage").AddComponent<HangarStage>(); SaveWithMirror(scene, "Assets/Game/Scenes/Hangar.unity", "Hangar");
        }

        public static VolumeProfile Look(string name, bool battle)
        {
            string path = $"Assets/Game/Generated/{name}.asset"; AssetDatabase.DeleteAsset(path); var v = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(v, path);
            T Add<T>(Action<T> set) where T : VolumeComponent { var c = v.Add<T>(true); c.name = typeof(T).Name; set(c); AssetDatabase.AddObjectToAsset(c, v); return c; }
            Add<Tonemapping>(c => c.mode.Override(TonemappingMode.ACES)); Add<Bloom>(c => { c.threshold.Override(1.05f); c.intensity.Override(battle ? 0.55f : 0.4f); c.scatter.Override(0.62f); });
            Add<ColorAdjustments>(c => { c.postExposure.Override(battle ? 0.7f : 0.6f); c.contrast.Override(9); c.saturation.Override(-14); c.colorFilter.Override(battle ? new Color(0.96f, 0.98f, 1f) : new Color(1f, 0.985f, 0.96f)); });
            Add<Vignette>(c => { c.intensity.Override(0.27f); c.smoothness.Override(0.5f); }); Add<FilmGrain>(c => { c.type.Override(FilmGrainLookup.Thin1); c.intensity.Override(0.18f); });
            EditorUtility.SetDirty(v); return v;
        }
    }
}
