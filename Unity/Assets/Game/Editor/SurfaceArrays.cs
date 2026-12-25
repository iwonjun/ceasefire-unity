using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>C++ 생성기가 그린 표면 재질(Art/Generated/Surfaces)을 텍스처 배열 두 장으로 묶고, 셰이더가 읽는 층 표를 쓴다.</summary>
    public static class SurfaceArrays
    {
        const string Path_ = "Assets/Game/Generated/Surfaces.asset", Table = "Assets/Game/Shaders/SurfaceLayers.hlsl"; static SurfaceLibrary have;
        static string From => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Art/Generated/Surfaces"));
        static readonly string[] Jointed = { "Brick", "Block", "Paver", "Setts" }; // 가림막이 줄눈을 뜻하는 재질

        /// <summary>층 표만 다시 쓴다. 셰이더보다 먼저 있어야 한다</summary>
        public static void WriteTable()
        {
            if (!File.Exists(From + "/index.csv")) return; var rows = File.ReadAllLines(From + "/index.csv").Skip(1).Where(l => l.Length > 0).Select(l => l.Split(',')).ToArray();
            var s = new StringBuilder("// SurfaceArrays.cs가 만든다. 크기(미터), 금속, 도장이 벗겨지는가, 가림막이 줄눈인가\nstatic const float4 SURFACE_LAYERS[" + rows.Length + "] = {\n"); foreach (var r in rows) s.Append($"    float4({r[2]}, {r[3]}, {(r[1] == "Lane" ? "2" : r[4])}, {(Jointed.Contains(r[1]) ? 1 : 0)}), // {r[0]} {r[1]}\n"); s.Append("};\n");
            if (File.Exists(Table) && File.ReadAllText(Table) == s.ToString()) return; File.WriteAllText(Table, s.ToString()); AssetDatabase.ImportAsset(Table); AssetDatabase.ImportAsset("Assets/Game/Shaders/Surface.shader", ImportAssetOptions.ForceUpdate);
        }
        public static SurfaceLibrary Get()
        {
            WriteTable(); var files = Directory.GetFiles(From, "*.raw").OrderBy(f => f, StringComparer.Ordinal).ToArray(); if (!have) have = AssetDatabase.LoadAssetAtPath<SurfaceLibrary>(Path_);
            string stamp = string.Join("|", files.Select(f => { var i = new FileInfo(f); return i.Name + i.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture); })); if (have && have.A && have.B && (files.Length == 0 || have.Stamp == stamp)) return have;
            if (!have) { have = ScriptableObject.CreateInstance<SurfaceLibrary>(); AssetDatabase.CreateAsset(have, Path_); }
            var t = System.Diagnostics.Stopwatch.StartNew(); Pack(files.Where(f => f.EndsWith("_A.raw")).ToArray(), true, ref have.A, "SurfA"); Pack(files.Where(f => f.EndsWith("_B.raw")).ToArray(), false, ref have.B, "SurfB"); have.Stamp = stamp; EditorUtility.SetDirty(have); AssetDatabase.SaveAssetIfDirty(have); Debug.Log($"[CF] 표면 재질 {files.Length / 2}종 묶음 {t.ElapsedMilliseconds / 1000}초"); return have;
        }
        static void Pack(string[] files, bool color, ref Texture2DArray slot, string name)
        {
            int n = (int)Mathf.Sqrt(new FileInfo(files[0]).Length / 4); var made = new Texture2DArray(n, n, files.Length, TextureFormat.BC7, true, !color) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            for (int k = 0; k < files.Length; k++)
            {
                var one = new Texture2D(n, n, TextureFormat.RGBA32, true, !color); one.SetPixelData(File.ReadAllBytes(files[k]), 0); one.Apply(true, false); EditorUtility.CompressTexture(one, TextureFormat.BC7, UnityEditor.TextureCompressionQuality.Fast);
                for (int m = 0; m < one.mipmapCount; m++) made.SetPixelData(one.GetPixelData<byte>(m), m, k); Object.DestroyImmediate(one);
            }
            made.Apply(false, true); if (slot) { EditorUtility.CopySerialized(made, slot); slot.name = name; Object.DestroyImmediate(made); } else { AssetDatabase.AddObjectToAsset(made, have); slot = made; }
        }
    }
}
