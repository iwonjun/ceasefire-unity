using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>
    /// Blender로 만든 기체(Art/Generated/Mechs_Blender)과 손에 드는 무기 4종(Weapons_Blender)을 읽어 게임 프리팹으로 조립한다.
    /// 모양은 Ceasefire_Mechs_v1의 Mechs_Blender, Mechs_Variants, Weapons_Blender에서 고치고, 여기에서는 관절, 재질, 총구, 피격 상자만 맞춘다.
    /// </summary>
    public static partial class ContentBuilder
    {
        sealed class Piece { public string Name; public Mesh Mesh; public Material[] Materials; public Vector3 Pivot; public List<Piece> Far = new List<Piece>(); }

        // ------------------------------------------------------------ 손에 드는 무기
        static readonly string[] Weapons = { "BeamRifle", "SMG", "Marksman", "BeamSaber", "Blade", "SwarmPod", "SwarmPod_B1", "FlarePod", "FlarePod_B1" };
        static readonly Dictionary<string, List<Piece>> gear = new Dictionary<string, List<Piece>>();
        static void BuildWeapons() { gear.Clear(); foreach (var n in Weapons) gear[n] = LoadMech(n); }
        static Transform Mount(string id, Transform joint, Vector3 at, Quaternion turn)
        {
            var g = new GameObject(id).transform; g.SetParent(joint, false); g.localPosition = at; g.localRotation = turn;
            foreach (var p in gear[id])
            {
                var o = new GameObject(p.Name); o.transform.SetParent(g, false); o.transform.localPosition = p.Pivot; o.AddComponent<MeshFilter>().sharedMesh = p.Mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = p.Materials;
                if (p.Name.EndsWith("_Neon")) r.shadowCastingMode = ShadowCastingMode.Off; else Levels(o, p); // 빛나는 날은 켜고 끄며 크기를 바꾸므로 단계를 두지 않는다
            }
            return g;
        }

        // ------------------------------------------------------------ 기체
        static void BuildMechs()
        {
            var rx02 = LoadMech("RX-02"); var b1 = LoadMech("B1"); var r21 = LoadMech("R-21"); var r22 = LoadMech("R-22");
            BuildMech("RX02", rx02, true, "BeamRifle", "BeamSaber", new Vector3(-0.06f, -0.84f, -0.10f));
            BuildMech("R21", r21, true, null, "Blade", new Vector3(-0.05f, -0.82f, -0.08f)); // 산탄은 오른 팔뚝의 쌍열포에서 나간다
            BuildMech("R22", r22, true, null, null, new Vector3(-0.10f, -0.95f, -0.10f));    // 포탄은 오른 어깨 개틀링, 유도탄은 왼 어깨에서 나간다
            BuildMech("B1", b1, false, "Marksman", null, new Vector3(-0.08f, -0.95f, -0.10f));
            BuildMech("B1_Repair", b1, false, null, null, new Vector3(-0.08f, -0.95f, -0.10f), true); // 다리가 분해된 카야의 B1
            BuildVariants(rx02, b1); BuildFortress(); BuildPaints(rx02, b1);
        }

        // ------------------------------------------------------------ GLB 읽기
        static string Key(string id) => (Weapons.Contains(id) ? "W_" : "Mech_") + id;
        /// <summary>기체나 무기 하나와, 멀리 있을 때 쓰는 가벼운 모양 두 단계(_LOD1, _LOD2)를 읽는다</summary>
        static List<Piece> LoadMech(string id)
        {
            string path = $"{Root}/Meshes/{Key(id)}.asset"; var lib = AssetDatabase.LoadAssetAtPath<MeshLibrary>(path);
            if (!lib) { lib = ScriptableObject.CreateInstance<MeshLibrary>(); AssetDatabase.CreateAsset(lib, path); }
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name); var mats = new Dictionary<string, Material>(); var all = new List<Mesh>(); var counts = new List<string>(); List<Piece> body = null;
            foreach (var level in new[] { "", "_LOD1", "_LOD2" })
            {
                var parts = ReadMech(id, level, mats);
                foreach (var p in parts)
                {
                    // 같은 이름의 메시는 내용만 바꿔 프리팹의 연결을 지킨다
                    if (old.TryGetValue(p.Mesh.name, out var had)) { string n = p.Mesh.name; EditorUtility.CopySerialized(p.Mesh, had); had.name = n; p.Mesh = had; old.Remove(n); } else AssetDatabase.AddObjectToAsset(p.Mesh, lib);
                    all.Add(p.Mesh);
                }
                if (body == null) body = parts; else foreach (var p in parts) body.First(b => b.Name == p.Name).Far.Add(p);
                counts.Add(parts.Sum(p => Triangles(p.Mesh)).ToString("N0"));
            }
            foreach (var o in old.Values) Object.DestroyImmediate(o, true);
            lib.Meshes = all.ToArray(); EditorUtility.SetDirty(lib); Debug.Log($"[CF] {(Weapons.Contains(id) ? "무기" : "기체")} {id}: 부품 {body.Count}, 삼각형 {string.Join(" → ", counts)}"); return body;
        }
        public static long Triangles(Mesh m) { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s) / 3; return n; }

        static List<Piece> ReadMech(string id, string level, Dictionary<string, Material> mats)
        {
            var bytes = File.ReadAllBytes(Art($"{(Weapons.Contains(id) ? "Weapons" : "Mechs")}_Blender/{id}{level}.glb")); int jsonLength = BitConverter.ToInt32(bytes, 12), bin = 20 + jsonLength + 8;
            var json = JObject.Parse(Encoding.UTF8.GetString(bytes, 20, jsonLength)); var views = (JArray)json["bufferViews"]; var accessors = (JArray)json["accessors"];
            byte[] Image(JToken texture)
            {
                var view = views[(int)json["images"][(int)json["textures"][(int)texture["index"]]["source"]]["bufferView"]]; var data = new byte[(int)view["byteLength"]];
                Buffer.BlockCopy(bytes, bin + (int)(view["byteOffset"] ?? 0), data, 0, data.Length); return data;
            }
            if (level == "") foreach (var m in json["materials"]) mats[(string)m["name"]] = MechMaterial(id, m, Image); // 가벼운 모양은 원본의 재질을 이름으로 찾아 쓴다

            float[] Floats(JToken index, int size)
            {
                var a = accessors[(int)index]; var view = views[(int)a["bufferView"]]; int stride = (int)(view["byteStride"] ?? 0), at = bin + (int)(view["byteOffset"] ?? 0) + (int)(a["byteOffset"] ?? 0), n = (int)a["count"]; if (stride == 0) stride = size * 4;
                var r = new float[n * size]; for (int i = 0; i < n; i++) Buffer.BlockCopy(bytes, at + i * stride, r, i * size * 4, size * 4); return r;
            }
            var result = new List<Piece>();
            foreach (var node in json["nodes"])
            {
                if (node["mesh"] == null) continue; string name = (string)node["name"]; if (node["rotation"] != null || node["scale"] != null || node["children"] != null) throw new Exception($"{id} {name}: 이동만 있는 부품이어야 한다");
                var ps = new List<Vector3>(); var ns = new List<Vector3>(); var ts = new List<Vector4>(); var uv = new List<Vector2>(); var subs = new List<int[]>(); var use = new List<Material>(); bool tangents = true;
                foreach (var prim in json["meshes"][(int)node["mesh"]]["primitives"])
                {
                    var at = prim["attributes"]; var p = Floats(at["POSITION"], 3); var n = Floats(at["NORMAL"], 3); var u = Floats(at["TEXCOORD_0"], 2); var t = at["TANGENT"] != null ? Floats(at["TANGENT"], 4) : null; int first = ps.Count, count = p.Length / 3; string material = (string)json["materials"][(int)prim["material"]]["name"]; if (t == null && material == id) tangents = false;
                    for (int i = 0; i < count; i++)
                    {
                        ps.Add(Rbx.Point(p[i * 3], p[i * 3 + 1], p[i * 3 + 2])); ns.Add(Rbx.Dir(n[i * 3], n[i * 3 + 1], n[i * 3 + 2])); uv.Add(new Vector2(u[i * 2], 1 - u[i * 2 + 1]));
                        ts.Add(t == null ? new Vector4(1, 0, 0, 1) : new Vector4(t[i * 4], t[i * 4 + 1], -t[i * 4 + 2], -t[i * 4 + 3])); // Z를 뒤집으면 접선의 손 방향도 바뀐다
                    }
                    var a = accessors[(int)prim["indices"]]; var view = views[(int)a["bufferView"]]; int start = bin + (int)(view["byteOffset"] ?? 0) + (int)(a["byteOffset"] ?? 0), kind = (int)a["componentType"], total = (int)a["count"]; if (kind != 5123 && kind != 5125) throw new Exception("모르는 색인 형식 " + kind);
                    int At(int i) => first + (kind == 5123 ? BitConverter.ToUInt16(bytes, start + i * 2) : (int)BitConverter.ToUInt32(bytes, start + i * 4));
                    var tris = new int[total]; for (int i = 0; i < total; i += 3) { tris[i] = At(i); tris[i + 1] = At(i + 2); tris[i + 2] = At(i + 1); }
                    subs.Add(tris); use.Add(mats[material]);
                }
                var mesh = new Mesh { name = name + level, indexFormat = ps.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = subs.Count };
                mesh.SetVertices(ps); mesh.SetNormals(ns); mesh.SetTangents(ts); mesh.SetUVs(0, uv); for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i); if (!tangents) mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var pivot = node["translation"]; result.Add(new Piece { Name = name, Mesh = mesh, Materials = use.ToArray(), Pivot = pivot == null ? Vector3.zero : Rbx.Point((float)pivot[0], (float)pivot[1], (float)pivot[2]) });
            }
            return result;
        }

        // ------------------------------------------------------------ 재질
        static Material MechMaterial(string id, JToken m, Func<JToken, byte[]> image)
        {
            string name = (string)m["name"], key = name == id ? Key(id) : $"{Key(id)}_{name}"; var pbr = m["pbrMetallicRoughness"];
            Color Factor(JToken f) => f == null ? Color.white : new Color((float)f[0], (float)f[1], (float)f[2]);
            if (pbr["baseColorTexture"] != null)
            {
                var color = MechTexture(id + "_BaseColor", image(pbr["baseColorTexture"]), "color", 4096); var bump = MechTexture(id + "_Normal", image(m["normalTexture"]), "normal", 4096); var mask = MechTexture(id + "_Mask", image(pbr["metallicRoughnessTexture"]), "mask", 2048);
                return Make(key, "Universal Render Pipeline/Lit", x =>
                {
                    x.SetTexture("_BaseMap", color); x.SetColor("_BaseColor", Color.white); x.SetTexture("_BumpMap", bump); x.SetFloat("_BumpScale", 1); x.EnableKeyword("_NORMALMAP");
                    x.SetTexture("_MetallicGlossMap", mask); x.SetFloat("_Metallic", 1); x.SetFloat("_Smoothness", 0.92f); x.EnableKeyword("_METALLICSPECGLOSSMAP"); x.SetTexture("_OcclusionMap", mask); x.SetFloat("_OcclusionStrength", 1); x.EnableKeyword("_OCCLUSIONMAP");
                });
            }
            if (name == "Glow_Haze") return Make(key, "Ceasefire/FxBlade", x => x.SetColor("_BaseColor", Factor(m["emissiveFactor"]) * 1.5f)); // 빔 날을 감싸는 빛
            bool lens = name == "Lens"; var glow = m["emissiveTexture"] != null ? MechTexture($"{id}_{name}", image(m["emissiveTexture"]), "glow", 512) : null; var light = Factor(m["emissiveFactor"]) * (lens ? 0.6f : name == "Glow_Core" ? 2.6f : name == "Glow_Orange" && id == "Blade" ? 1.9f : 3.2f); // 달아오른 날은 너무 밝으면 노랗게 뜬다
            return Make(key, "Universal Render Pipeline/Lit", x =>
            {
                x.SetColor("_BaseColor", Factor(pbr["baseColorFactor"]).gamma); x.SetFloat("_Metallic", lens ? 0.2f : 0); x.SetFloat("_Smoothness", lens ? 0.95f : 0.7f); x.EnableKeyword("_EMISSION"); x.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; x.SetTexture("_EmissionMap", glow); x.SetColor("_EmissionColor", light);
            });
        }
        /// <summary>내용과 설정이 그대로면 다시 압축하지 않는다. 4096 그림은 한 장에 십여 초가 걸린다</summary>
        static Texture2D MechTexture(string name, byte[] png, string kind, int size)
        {
            string path = $"{Root}/Textures/{name}.png", mark; using (var md5 = MD5.Create()) mark = $"{kind} {size} {BitConverter.ToString(md5.ComputeHash(png)).Replace("-", "")}";
            var im = AssetImporter.GetAtPath(path) as TextureImporter; if (im && im.userData == mark && File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (kind == "mask") // glTF: 빨강=가림, 초록=거칠기, 파랑=금속. URP: 빨강=금속, 초록=가림, 알파=매끈함
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); t.LoadImage(png); var px = t.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i] = new Color32(px[i].b, px[i].r, 0, (byte)(255 - px[i].g)); t.SetPixels32(px); png = t.EncodeToPNG(); Object.DestroyImmediate(t);
            }
            File.WriteAllBytes(path, png); AssetDatabase.ImportAsset(path); im = (TextureImporter)AssetImporter.GetAtPath(path);
            im.textureType = kind == "normal" ? TextureImporterType.NormalMap : TextureImporterType.Default; im.sRGBTexture = kind == "color" || kind == "glow"; im.wrapMode = TextureWrapMode.Clamp; im.mipmapEnabled = true; im.maxTextureSize = size; im.anisoLevel = 8; im.textureCompression = TextureImporterCompression.CompressedHQ; im.userData = mark; im.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------ 조립
        static readonly string[] Order = { "Core:Root", "Head:Core", "HeadLight:Head", "Legs:Core", "SkirtFL:Legs", "SkirtFR:Legs", "SkirtSL:Legs", "SkirtSR:Legs", "SkirtBL:Legs", "SkirtBR:Legs", "HipL:Legs", "HipR:Legs", "KneeL:HipL", "KneeR:HipR", "AnkleL:KneeL", "AnkleR:KneeR", "ArmL:Core", "ArmR:Core", "ElbowL:ArmL", "ElbowR:ArmR", "WristL:ElbowL", "WristR:ElbowR", "ShoulderL:Core", "ShoulderR:Core", "Back:Core", "VentL:Back", "VentR:Back" };
        static string PartName(string j, bool b2)
        {
            string p = b2 ? "MK2_" : "MK_", h = b2 ? "" : "_Heavy_01";
            if (j == "HeadLight") return b2 ? "MK2_Head_Neon" : "MK_Head_Heavy_01_Neon"; if (j.StartsWith("Vent")) return b2 ? "MK2_Back_" + j : null;
            foreach (var k in new[] { "Skirt", "Hip", "Knee", "Ankle" }) if (j.StartsWith(k)) return p + "Legs" + h + "_" + j;
            foreach (var k in new[] { "Elbow", "Wrist" }) if (j.StartsWith(k)) return p + "Arm" + j.Substring(j.Length - 1) + h + "_" + j; return p + j + h;
        }
        /// <summary>부품에서 그 방향으로 가장 멀리 나온 끝의 가운데. 총구 자리를 모양에서 찾는다</summary>
        static Vector3 Tip(Mesh m, Vector3 dir, float depth = 0.06f)
        {
            var v = m.vertices; float far = v.Max(p => Vector3.Dot(p, dir)); var end = v.Where(p => Vector3.Dot(p, dir) > far - depth).ToArray(); var b = new Bounds(end[0], Vector3.zero); foreach (var p in end) b.Encapsulate(p); return b.center;
        }
        static void BuildMech(string name, List<Piece> parts, bool b2, string right, string left, Vector3 grip, bool stripped = false)
        {
            var go = new GameObject(name); var rig = go.AddComponent<MechRig>(); rig.IsB2 = b2; rig.BarrelAxis = Rbx.Dir(0.13309f, -0.947f, -0.29237f).normalized;
            var by = parts.ToDictionary(p => p.Name); var joints = new Dictionary<string, Transform>(); var world = new Dictionary<string, Vector3>();
            var root = Point("Root", go.transform, Rbx.Point(0, b2 ? 5.5f : 6.4f, 0)); joints["Root"] = root; world["Root"] = root.position;
            foreach (var row in Order)
            {
                var s = row.Split(':'); string part = PartName(s[0], b2); if (part == null) continue; var p = by[part];
                if (stripped && s[0] != "HipL" && (s[0].StartsWith("Hip") || s[0].StartsWith("Knee") || s[0].StartsWith("Ankle"))) continue; // 한쪽 허벅지만 남긴다
                var g = new GameObject(p.Name); g.transform.SetParent(joints[s[1]], false); g.transform.localPosition = p.Pivot - world[s[1]]; g.AddComponent<MeshFilter>().sharedMesh = p.Mesh; g.AddComponent<MeshRenderer>().sharedMaterials = p.Materials; world[s[0]] = p.Pivot; joints[s[0]] = g.transform; Levels(g, p);
            }
            Mesh Shape(string j) => joints[j].GetComponent<MeshFilter>().sharedMesh;

            // 손: 총은 손잡이를 손가락이 감싼 자리에 맞추고 총열을 기본 자세의 축으로 돌린다
            var gripR = Rbx.Point(grip); var gripL = Rbx.Point(new Vector3(-grip.x, grip.y, grip.z)); rig.HandR = Point("HandR", joints["WristR"], gripR); rig.HandL = Point("HandL", joints["WristL"], gripL);
            if (right != null)
            {
                var turn = Quaternion.LookRotation(rig.BarrelAxis, Rbx.Dir(0, 0, -1)); var gun = Mount(right, joints["WristR"], gripR - turn * Rbx.Point(0, -0.70f, 0.78f), turn); rig.Muzzle = Point("Muzzle", gun, Rbx.Point(0, 0.05f, right.StartsWith("BeamRifle") ? -5.6f : -6.35f));
                if (name == "RX02") { var smg = Mount("SMG", joints["WristR"], gripR - turn * Rbx.Point(0, -0.70f, 0.78f), turn); rig.Rifle = gun.gameObject; rig.RifleMuzzle = rig.Muzzle; rig.Smg = smg.gameObject; rig.SmgMuzzle = Point("Muzzle", smg, Rbx.Point(0, 0.05f, -3.65f)); rig.Smg.SetActive(false); } // 카야의 B2: 출격 전에 고른 총만 켠다
                joints["ElbowR"].localRotation = Rbx.Rx(MechPose.CarryElbow); // 편집기 사진과 첫 화면에서도 총이 바닥을 뚫지 않는다
            }
            else if (name == "R24") { rig.BarrelAxis = Rbx.Dir(0.389f, -0.846f, -0.370f).normalized; rig.Muzzle = Point("Muzzle", joints["WristR"], Tip(Shape("WristR"), rig.BarrelAxis, 0.12f)); } // 오른 손목부터가 빔포다
            else if (name == "R21" || name == "R9") { rig.BarrelAxis = Rbx.Dir(0.21f, -0.885f, -0.415f).normalized; rig.Muzzle = Point("Muzzle", joints["ElbowR"], Tip(Shape("ElbowR"), rig.BarrelAxis, 0.12f)); }
            else rig.Muzzle = Point("Muzzle", joints["WristR"], gripR);
            if (left != null)
            {
                var blade = Mount(left, joints["WristL"], gripL, Rbx.Rx(left == "BeamSaber" ? 0.42f : -0.25f));
                if (left == "BeamSaber") { rig.SaberBlade = blade.Find("BeamSaber_Neon").gameObject; rig.SaberBlade.SetActive(false); } else joints["WristL"].localRotation = Rbx.Rx(MechPose.BladeWrist);
            }
            // 어깨 무장은 기체 모양에 들어 있다. 쏘는 자리만 잡는다: 개틀링은 총구, 나머지는 어깨 앞쪽 위
            rig.PodMuzzles = new[] { "ShoulderL", "ShoulderR" }.Select(sh =>
            {
                if (name == "RX02" || name == "B1") // 카야가 모는 두 기체: 왼 어깨 윗면에 다연장 발사관, 오른 어깨 윗면에 채프·플레어 발사기를 얹는다
                {
                    bool l = sh == "ShoulderL"; var s = Shape(sh).bounds; var box = Mount((l ? "SwarmPod" : "FlarePod") + (b2 ? "" : "_B1"), joints[sh], new Vector3(s.center.x, s.max.y + 0.02f, s.center.z), Quaternion.identity); return Point("PodPoint", box, l ? Rbx.Point(0, 0.90f, -1.30f) : Rbx.Point(0.16f, 1.02f, 0.10f));
                }
                var b = Shape(sh).bounds; bool barrel = name == "R22" && sh == "ShoulderR"; return Point("PodPoint", joints[sh], barrel ? Tip(Shape(sh), Vector3.forward) : name == "R22" ? new Vector3(b.center.x, b.max.y, 0) : new Vector3(b.center.x, b.max.y - 0.08f, b.max.z - 0.1f));
            }).ToArray();

            var areas = new List<MechRig.Area>();
            foreach (var row in new[] { "Core:Core", "Back:Core", "Head:Head", "Legs:Legs", "HipL:Legs", "HipR:Legs", "KneeL:Legs", "KneeR:Legs", "AnkleL:Legs", "AnkleR:Legs", "ShoulderL:ArmL", "ArmL:ArmL", "ElbowL:ArmL", "ShoulderR:ArmR", "ArmR:ArmR", "ElbowR:ArmR" })
            {
                var s = row.Split(':'); if (!joints.TryGetValue(s[0], out var j)) continue; var b = Shape(s[0]).bounds; var h = new GameObject("Hit_" + s[0]); h.layer = Layers.HitZone; h.transform.SetParent(j, false);
                // 방패와 긴 총열은 피격 상자에서 뺀다. 예전 기체와 맞기 쉬운 정도가 비슷해야 한다
                if (s[0].StartsWith("Elbow")) b = Clip(b, new Vector3(-0.42f, -0.95f, -0.42f), new Vector3(0.42f, 0.25f, 0.42f)); else if (name == "R22" && s[0].StartsWith("Shoulder")) b = Clip(b, Vector3.one * -9, new Vector3(9, 9, 0.75f)); else if (name == "B1_S" && s[0] == "ShoulderL") b = Clip(b, new Vector3(-0.95f, -0.6f, -0.6f), Vector3.one * 9); else if (name == "B1_S" && s[0] == "Back") b = Clip(b, Vector3.one * -9, new Vector3(9, 0.75f, 9));
                var c = h.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size * (s[0] == "Head" ? 1.15f : 1); areas.Add(new MechRig.Area { Zone = (Zone)Enum.Parse(typeof(Zone), s[1]), Box = c });
            }
            rig.Areas = areas.ToArray(); rig.Joints = joints.Select(j => new MechRig.Joint { Name = j.Key, At = j.Value }).ToArray();
            if (!stripped)
            {
                go.AddComponent<MechPose>(); var cc = go.AddComponent<CharacterController>(); cc.radius = 1.05f; cc.height = b2 ? 4.6f : 5f; cc.center = new Vector3(0, cc.height / 2 + 0.06f, 0); cc.stepOffset = 0.55f; cc.slopeLimit = 40; cc.skinWidth = 0.06f; go.layer = Layers.Mech;
            }
            foreach (var p in parts) if (p.Name.StartsWith("WingPlate")) { var g = new GameObject(p.Name); g.transform.SetParent(joints["ShoulderL"], false); g.transform.localPosition = p.Pivot - world["ShoulderL"]; g.AddComponent<MeshFilter>().sharedMesh = p.Mesh; g.AddComponent<MeshRenderer>().sharedMaterials = p.Materials; Levels(g, p); } // R-9의 겹판. 뿌리의 핀을 축으로 벌어진다
            if (name == "RX02" || name == "B1" || name == "B1_Repair" || name == "B1_End") MarkSpots(rig); Save(go, name);
        }
        /// <summary>부품마다 단계를 두되 기준 크기를 같게 해 한 기체가 한꺼번에 바뀐다. 떨어져 나간 팔도 그대로 이어받는다</summary>
        static void Levels(GameObject g, Piece p)
        {
            var steps = new List<LOD> { new LOD(0.40f, new Renderer[] { g.GetComponent<MeshRenderer>() }) }; // 품질 설정의 lodBias가 2라서 화면 높이의 20%, 약 22m
            for (int i = 0; i < p.Far.Count; i++) { var f = new GameObject("LOD" + (i + 1)); f.transform.SetParent(g.transform, false); f.AddComponent<MeshFilter>().sharedMesh = p.Far[i].Mesh; var r = f.AddComponent<MeshRenderer>(); r.sharedMaterials = p.Far[i].Materials; steps.Add(new LOD(i == 0 ? 0.14f : 0, new Renderer[] { r })); }
            var group = g.AddComponent<LODGroup>(); group.SetLODs(steps.ToArray()); group.localReferencePoint = Vector3.zero; group.size = 5;
        }
        static Bounds Clip(Bounds b, Vector3 min, Vector3 max) { var r = new Bounds(); r.SetMinMax(Vector3.Max(b.min, min), Vector3.Min(b.max, max)); return r; }
    }
}
