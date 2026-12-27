using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ceasefire.EditorTools
{
    /// <summary>큰 동작(MechMoves)을 시간 순서로 늘어놓고 찍는다. CF_ONLY로 이름의 앞부분을 고른다. 결과는 Captures/moves</summary>
    public static class MoveShots
    {
        const int Count = 8; const float Gap = 5.6f;
        public static void Run() { try { Shoot(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(2); } }
        static void Shoot()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Captures/moves")); Directory.CreateDirectory(dir); var only = (Environment.GetEnvironmentVariable("CF_ONLY") ?? "").Split(',').Where(x => x != "").ToArray();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .66f, .72f); RenderSettings.ambientEquatorColor = new Color(.45f, .46f, .48f); RenderSettings.ambientGroundColor = new Color(.24f, .23f, .22f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.localScale = Vector3.one * 20; floor.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.36f, .37f, .39f) };
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 2.2f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, 40, 0);
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.60f, .63f, .67f); cam.nearClipPlane = 0.05f;
            var ways = new Dictionary<string, Vector3> { ["Roll"] = Vector3.forward, ["Roll_left"] = Vector3.left, ["Roll_right"] = Vector3.right, ["Roll_back"] = Vector3.back }; // 구르기는 네 방향을 따로 찍는다
            foreach (var name in Move.Names.Where(n => n != "RollR").Concat(ways.Keys.Skip(1)).Where(n => !n.StartsWith("V_") && (only.Length == 0 || only.Any(o => n.StartsWith(o)))).ToArray())
            {
                bool rolls = ways.TryGetValue(name, out var way); var m = Move.Of(rolls ? "Roll" : name); float end = Mathf.Min(m.Length, 2.6f); var foe = Move.Of("V_" + name.Substring(Mathf.Min(2, name.Length))); bool pair = name.StartsWith("X_") && foe != null; bool enemy = name.StartsWith("Hit") || name == "Fall" || name == "Leap" || name == "Tackle" || name == "Kick"; var made = new List<GameObject>();
                for (int i = 0; i < Count; i++)
                {
                    float t = end * (i + 0.6f) / Count; var at = new Vector3((i - (Count - 1) / 2f) * Gap, 0, 0);
                    made.Add(Put(enemy ? "R21" : name == "Stomp" ? "R22" : "RX02", at, Quaternion.Euler(0, 90, 0) * Quaternion.Inverse(rolls ? Quaternion.LookRotation(way) : Quaternion.identity), rolls ? "Roll" : name, t, rolls ? way : (Vector3?)null));
                    if (pair) made.Add(Put("R21", at + Vector3.right * (name == "X_Cross" ? 3.6f : 3.4f) + Vector3.forward * 0, Quaternion.Euler(0, name == "X_Back" ? 90 : -90, 0), "V_" + name.Substring(2), t));
                    if (pair) foreach (var g in made.Skip(made.Count - 2)) g.transform.position += new Vector3(0, 0, i % 2 == 0 ? 0 : 0);
                }
                float gap = pair ? 1.7f : 1; if (pair) for (int i = 0; i < made.Count; i++) made[i].transform.position += Vector3.right * ((i / 2 - (Count - 1) / 2f) * Gap * (gap - 1));
                float wide = Count * Gap * gap; cam.orthographic = true; cam.orthographicSize = wide / 2 * 0.22f + 0.6f; cam.transform.SetPositionAndRotation(new Vector3(pair ? 1.5f : 0, 9, -30), Quaternion.Euler(12, 0, 0)); cam.transform.position = cam.transform.rotation * new Vector3(0, 0, -40) + new Vector3(pair ? 1.5f : 0, 2.3f, 0);
                var rt = new RenderTexture(2400, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(2400, 540, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 2400, 540), 0, 0); tex.Apply(); File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(88)); cam.targetTexture = null; RenderTexture.active = null;
                foreach (var g in made) Object.DestroyImmediate(g);
            }
            Debug.Log("[CF] 동작 사진 저장: " + dir);
        }
        static GameObject Put(string body, Vector3 at, Quaternion look, string move, float t, Vector3? way = null)
        {
            var g = Object.Instantiate(GameAssets.Prefab(body), at, look); g.SetActive(true); var p = g.GetComponent<MechPose>(); foreach (var l in g.GetComponentsInChildren<LODGroup>()) l.ForceLOD(0);
            typeof(MechPose).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p, null); try { typeof(MechPose).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(p, null); } catch (Exception) { }
            for (int i = 0; i < 20; i++) p.Step(0.02f); p.Play(move, 1, way); for (float s = 0; s < t; s += 0.01f) p.Step(0.01f); return g;
        }
    }
}
