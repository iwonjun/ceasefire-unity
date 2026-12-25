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
        static void BuildStandIns(List<Piece> rx02, List<Piece> r22, List<Piece> b1)
        {
            // R-24: B2의 몸에 볼렌 색을 입힌다. 머리는 R-22 것을 써서 B2와 헷갈리지 않게 한다
            var body = rx02.Where(p => !p.Name.StartsWith("MK2_Head")).Concat(r22.Where(p => p.Name.StartsWith("MK2_Head"))).ToList();
            gear["BeamRifle_R24"] = Dye(gear["BeamRifle"], "R-24", "volen", Volen, new Color(1f, 0.42f, 0.1f)); BuildMech("R24", Dye(body, "R-24", "volen", Volen, new Color(1f, 0.42f, 0.1f)), true, "BeamRifle_R24", null, new Vector3(-0.06f, -0.84f, -0.10f));
            BuildMech("Walker_Old", Dye(b1, "Walker", "rescue", Rescue, new Color(0.02f, 0.02f, 0.02f)), false, null, null, new Vector3(-0.08f, -0.95f, -0.10f));
        }
        // 진홍은 황토로, 검은 장갑은 회청색으로
        static Color Volen(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v); bool red = (h > 0.9f || h < 0.06f) && s > 0.35f; return red ? Color.HSVToRGB(0.1f, 0.62f, Mathf.Clamp01(v * 1.05f)) : Color.HSVToRGB(0.57f, Mathf.Clamp01(s * 0.4f + 0.13f), Mathf.Clamp01(0.1f + v * 0.95f));
        }
        // 큰 장갑은 바랜 공사 장비의 노랑으로, 어두운 골격은 그대로. 위에 먼지를 얹는다
        static Color Rescue(Color c)
        {
            Color.RGBToHSV(c, out _, out _, out float v); var paint = Color.HSVToRGB(0.115f, 0.74f, Mathf.Clamp01(0.16f + v * 0.86f)); var dust = new Color(0.56f, 0.53f, 0.47f) * Mathf.Lerp(0.5f, 1.05f, v); return Color.Lerp(Color.Lerp(c * 0.8f, paint, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.42f, v))), dust, 0.24f);
        }
        /// <summary>모양은 같이 쓰고 색과 빛만 다른 부품 목록을 만든다</summary>
        static List<Piece> Dye(List<Piece> parts, string to, string rule, Func<Color, Color> change, Color glow)
        {
            var made = new Dictionary<Material, Material>();
            Material Swap(Material m)
            {
                if (made.TryGetValue(m, out var have)) return have; var map = m.GetTexture("_BaseMap"); string key = $"{m.name}__{to}"; var dyed = map ? DyeTexture(AssetDatabase.GetAssetPath(map), $"{map.name}__{to}", rule, change) : null;
                return made[m] = Make(key, m.shader.name, x => { x.CopyPropertiesFromMaterial(m); x.globalIlluminationFlags = m.globalIlluminationFlags; if (dyed) x.SetTexture("_BaseMap", dyed); else if (m.name.Contains("Glow")) { x.SetColor("_EmissionColor", glow * 3.2f); x.SetTexture("_EmissionMap", null); x.SetColor("_BaseColor", glow * 0.5f); } });
            }
            return parts.Select(p => new Piece { Name = p.Name, Mesh = p.Mesh, Pivot = p.Pivot, Materials = p.Materials.Select(Swap).ToArray(), Far = p.Far.Select(f => new Piece { Name = f.Name, Mesh = f.Mesh, Pivot = f.Pivot, Materials = f.Materials.Select(Swap).ToArray() }).ToList() }).ToList();
        }
        static Texture2D DyeTexture(string from, string name, string rule, Func<Color, Color> change)
        {
            string path = $"{Root}/Textures/{name}.png", mark; var png = File.ReadAllBytes(from); using (var md5 = MD5.Create()) mark = $"dye 1 {rule} {BitConverter.ToString(md5.ComputeHash(png)).Replace("-", "")}";
            var im = AssetImporter.GetAtPath(path) as TextureImporter; if (im && im.userData == mark && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(png); var px = t.GetPixels32(); var seen = new Dictionary<int, Color32>();
            for (int i = 0; i < px.Length; i++) { int k = px[i].r >> 1 << 16 | px[i].g >> 1 << 8 | px[i].b >> 1; if (!seen.TryGetValue(k, out var c)) seen[k] = c = change(px[i]); c.a = px[i].a; px[i] = c; }
            t.SetPixels32(px); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path); im.sRGBTexture = true; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.maxTextureSize = 2048; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.userData = mark; im.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------ 도시
        /// <summary>충돌 상자가 겉모양보다 작아 카메라를 가릴 수 있는 도시 구조물</summary>
        static readonly string[] CityOpen = { "CTY_Deck_", "CTY_OnRamp", "CTY_BusStop", "CTY_Kiosk", "CTY_SiteFrame", "CTY_Gantry", "CTY_FallenSign" };
        static void CityMission(Transform root)
        {
            var spots = root.GetComponent<MapMarkers>(); var m = new GameObject("Mission").AddComponent<Mission06>(); var kaya = spots.One("kaya"); var hold = spots.All("hold")[1];
            foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (CityOpen.Any(f.name.StartsWith) && !f.name.Contains("_Neon") && !f.name.Contains("_Glass")) { var s = new GameObject("Sight"); s.layer = Layers.Sight; s.transform.SetParent(f.transform, false); s.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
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
