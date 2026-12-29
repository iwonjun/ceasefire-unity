using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ceasefire.EditorTools
{
    /// <summary>
    /// 소품 전용 그림 장의 시범. 야전 트럭 거점을 열어 같은 자리, 같은 빛에서 지금 모습과 새 그림을 찍는다.
    /// 장면과 자산은 저장하지 않는다. 그림은 Art/Generated/Field/Props의 {판}_Color, _Normal, _Rough, _Metal.png를 읽는다.
    /// CF_PROPS="PRP,PRP_AI"로 찍을 판을 고른다. 결과는 Captures/editor/props_*.png
    /// </summary>
    public static partial class Snapshot
    {
        public static void Props()
        {
            try
            {
                Prepare(); string from = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Art/Generated/Field/Props"));
                EditorSceneManager.OpenScene("Assets/Game/Scenes/Field/Camp_Base.unity"); Object.FindFirstObjectByType<MapWeather>().Apply(); Air.Use("Camp_Base"); Probe(); var parts = GlbFile.Read(Path.Combine(from, "Props.glb")).Parts.ToDictionary(p => p.Name, p => p.Mesh); // 장면을 연 뒤에 읽어야 비워지지 않는다
                var old = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && r.GetComponent<MeshFilter>().sharedMesh.name == "HGR_Crates").OrderBy(r => r.transform.position.x).ToArray(); if (old.Length != 3) throw new System.Exception("상자 묶음이 세 개가 아니다: " + old.Length);
                var plain = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Generated/Materials/Srf.mat") ?? old[0].sharedMaterial; var row = new GameObject("Row"); row.transform.position = Scenes.P(new Newtonsoft.Json.Linq.JArray(3, 0, 3.6)); row.transform.rotation = old[0].transform.rotation * Quaternion.Inverse(old[0].transform.rotation);
                Renderer Put(string mesh, Transform at, Material m) { var g = new GameObject(mesh); g.transform.SetPositionAndRotation(at.position, at.rotation); g.AddComponent<MeshFilter>().sharedMesh = parts[mesh]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return r; }
                void Views(string tag, bool line)
                {
                    foreach (var r in old.Select((r, i) => (r, i))) { var b = r.r.bounds; var eye = b.center + new Vector3(new[] { 3.1f, 2.6f, -3.2f }[r.i], 1.35f, new[] { -2.4f, -3.4f, -2.2f }[r.i]); Shoot($"props_{tag}_spot{r.i}", eye, b.center + Vector3.down * 0.15f, 46); }
                    var o = row.transform.position; Shoot($"props_{tag}_row", o + new Vector3(0.6f, 2.6f, -6.2f), o + new Vector3(0.4f, 0.35f, 0), 52); Shoot($"props_{tag}_rowL", o + new Vector3(-2.6f, 1.5f, -2.9f), o + new Vector3(-2.7f, 0.4f, 0), 50); Shoot($"props_{tag}_rowR", o + new Vector3(2.4f, 1.7f, -3.6f), o + new Vector3(2.2f, 0.4f, 0), 50);
                    Shoot($"props_{tag}_near", o + new Vector3(-1.9f, 1.25f, -2.55f), o + new Vector3(-2.35f, 0.45f, -1.2f), 42); Shoot($"props_{tag}_back", o + new Vector3(2.2f, 1.7f, 4.2f), o + new Vector3(2.0f, 0.4f, 0), 50);
                }
                var now = Put("OLD_Row", row.transform, plain); Views("now", true); Object.DestroyImmediate(now.gameObject);
                foreach (string id in (System.Environment.GetEnvironmentVariable("CF_PROPS") ?? "PRP").Split(','))
                {
                    byte[] Raw(string k) => File.ReadAllBytes($"{from}/{id}_{k}.png"); Texture2D Read(string k, bool linear, bool keep) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, keep, linear); t.LoadImage(Raw(k)); return t; }
                    var A = Read("Color", false, true); var n = Read("Normal", true, true); var q = Read("Rough", true, false); var w = Read("Metal", true, false); var a = n.GetPixels32(); var b = q.GetPixels32(); var c = w.GetPixels32(); for (int i = 0; i < a.Length; i++) a[i] = new Color32(a[i].r, a[i].g, b[i].r, c[i].r); n.SetPixels32(a); n.Apply(true);
                    foreach (var t in new[] { A, n }) { EditorUtility.CompressTexture(t, TextureFormat.BC7, TextureCompressionQuality.Fast); t.anisoLevel = 8; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; }
                    var m = new Material(plain) { name = "Srf_" + id }; m.SetTexture("_Atlas", A); m.SetTexture("_AtlasB", n); var made = new List<Renderer>(); for (int i = 0; i < 3; i++) { old[i].enabled = false; made.Add(Put("PRP_Set" + i, old[i].transform, m)); } made.Add(Put("PRP_Row", row.transform, m)); Views(id, true);
                    foreach (var r in made) Object.DestroyImmediate(r.gameObject); foreach (var r in old) r.enabled = true; Object.DestroyImmediate(q); Object.DestroyImmediate(w); Object.DestroyImmediate(A); Object.DestroyImmediate(n); Debug.Log("[CF] 소품 판을 찍었다: " + id);
                }
                EditorApplication.Exit(0);
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(2); }
        }
    }
}
