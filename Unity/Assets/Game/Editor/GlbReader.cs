using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ceasefire.EditorTools
{
    /// <summary>MapBuilder가 만든 GLB만 읽는 작은 판독기. 좌우 손 좌표계를 맞추려고 Z를 뒤집고 0.5배 한다.</summary>
    public sealed class GlbFile
    {
        public sealed class Part { public string Name, Material; public Vector3 Pivot; public Mesh Mesh; }
        public readonly List<Part> Parts = new List<Part>();
        public readonly Dictionary<string, byte[]> Images = new Dictionary<string, byte[]>();
        public readonly Dictionary<string, string> MaterialImage = new Dictionary<string, string>();

        /// <param name="recolor">색 조각(팔레트) UV를 공용 팔레트로 옮기는 함수. 필요 없으면 null</param>
        public static GlbFile Read(string path, Func<string, byte[], Func<Vector2, Vector2>> recolor = null)
        {
            var bytes = File.ReadAllBytes(path);
            if (BitConverter.ToUInt32(bytes, 0) != 0x46546c67) throw new InvalidDataException("GLB가 아니다: " + path);
            int jsonLength = BitConverter.ToInt32(bytes, 12);
            var json = JObject.Parse(Encoding.UTF8.GetString(bytes, 20, jsonLength));
            int bin = 20 + jsonLength + 8;
            var views = (JArray)json["bufferViews"];
            var accessors = (JArray)json["accessors"];
            var file = new GlbFile();

            if (json["images"] is JArray images)
                foreach (var image in images)
                {
                    var view = views[(int)image["bufferView"]];
                    var data = new byte[(int)view["byteLength"]];
                    Buffer.BlockCopy(bytes, bin + (int)(view["byteOffset"] ?? 0), data, 0, data.Length);
                    file.Images[(string)image["name"]] = data;
                }
            var materials = (JArray)json["materials"];
            foreach (var m in materials)
            {
                if (m["pbrMetallicRoughness"] == null) continue; // 실사 표면(Srf_*). 그림은 Unity가 따로 읽는다
                int texture = (int)m["pbrMetallicRoughness"]["baseColorTexture"]["index"];
                file.MaterialImage[(string)m["name"]] = (string)json["images"][(int)json["textures"][texture]["source"]]["name"];
            }
            var remap = new Dictionary<string, Func<Vector2, Vector2>>();
            foreach (var pair in file.Images) remap[pair.Key] = recolor?.Invoke(pair.Key, pair.Value);

            foreach (var node in json["nodes"])
            {
                var mesh = json["meshes"][(int)node["mesh"]];
                var primitive = mesh["primitives"][0];
                string material = (string)materials[(int)primitive["material"]]["name"];
                var toUv = file.MaterialImage.TryGetValue(material, out var picture) ? remap[picture] : null;
                var position = accessors[(int)primitive["attributes"]["POSITION"]];
                var normal = accessors[(int)primitive["attributes"]["NORMAL"]];
                var uv = accessors[(int)primitive["attributes"]["TEXCOORD_0"]];
                int count = (int)position["count"];
                var ps = new Vector3[count]; var ns = new Vector3[count]; var ts = new Vector2[count];
                int po = Offset(position, views, bin, out int ps1), no = Offset(normal, views, bin, out int ns1), to = Offset(uv, views, bin, out int ts1);
                for (int i = 0; i < count; i++)
                {
                    ps[i] = Rbx.Point(F(bytes, po + i * ps1), F(bytes, po + i * ps1 + 4), F(bytes, po + i * ps1 + 8));
                    ns[i] = Rbx.Dir(F(bytes, no + i * ns1), F(bytes, no + i * ns1 + 4), F(bytes, no + i * ns1 + 8)).normalized;
                    var t = new Vector2(F(bytes, to + i * ts1), 1 - F(bytes, to + i * ts1 + 4));
                    ts[i] = toUv != null ? toUv(t) : t;
                }
                var index = accessors[(int)primitive["indices"]];
                int io = Offset(index, views, bin, out _), n = (int)index["count"]; bool wide = (int)index["componentType"] == 5125; int I(int k) => wide ? BitConverter.ToInt32(bytes, io + k * 4) : BitConverter.ToUInt16(bytes, io + k * 2);
                var tris = new int[n];
                for (int i = 0; i < n; i += 3) // 뒤집었으므로 감는 방향도 바꾼다
                {
                    tris[i] = I(i);
                    tris[i + 1] = I(i + 2);
                    tris[i + 2] = I(i + 1);
                }
                var result = new Mesh { name = (string)node["name"], indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                result.SetVertices(ps); result.SetNormals(ns); result.SetUVs(0, ts); result.SetTriangles(tris, 0);
                if (primitive["attributes"]["COLOR_0"] is JToken tint) // 실사 표면: 재질 좌표, 바탕색과 닳음, 층·방식·그늘·녹
                {
                    var planar = accessors[(int)primitive["attributes"]["TEXCOORD_1"]]; var kind = accessors[(int)primitive["attributes"]["TEXCOORD_2"]]; var tone = accessors[(int)tint]; int a = Offset(planar, views, bin, out int a1), b = Offset(kind, views, bin, out int b1), c = Offset(tone, views, bin, out int c1);
                    var st = new Vector2[count]; var ex = new Vector4[count]; var col = new Color32[count]; for (int i = 0; i < count; i++) { st[i] = new Vector2(F(bytes, a + i * a1), F(bytes, a + i * a1 + 4)); int e = b + i * b1; ex[i] = new Vector4(F(bytes, e), F(bytes, e + 4), F(bytes, e + 8), F(bytes, e + 12)); int k = c + i * c1; col[i] = new Color32(bytes[k], bytes[k + 1], bytes[k + 2], bytes[k + 3]); }
                    result.SetColors(col); result.SetUVs(3, st); result.SetUVs(4, ex);
                }
                else if (toUv == null) result.RecalculateTangents();
                result.RecalculateBounds();
                var at = node["translation"];
                file.Parts.Add(new Part { Name = result.name, Material = material, Mesh = result, Pivot = at == null ? Vector3.zero : Rbx.Point((float)at[0], (float)at[1], (float)at[2]) });
            }
            return file;
        }

        static float F(byte[] b, int at) => BitConverter.ToSingle(b, at);
        static int Offset(JToken accessor, JArray views, int bin, out int stride)
        {
            var view = views[(int)accessor["bufferView"]];
            stride = (int)(view["byteStride"] ?? 0);
            return bin + (int)(view["byteOffset"] ?? 0) + (int)(accessor["byteOffset"] ?? 0);
        }
    }
}
