using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ceasefire.EditorTools
{
    /// <summary>프레임을 잴 실행 파일을 Build/Perf에 만든다. 전장 맵 13개도 넣는다. GPU 시간 기록만 켜고, 끝나면 원래 설정으로 되돌린다.</summary>
    public static class PerfBuild
    {
        /// <summary>창 없는 편집기에서 측정 코드를 한 맵으로 미리 돌려 오류를 찾는다(숫자는 쓰지 않는다). -perfdry -perf 폴더 -what fields,camp -maps Camp_Base</summary>
        public static void Dry()
        {
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Select(s => new EditorBuildSettingsScene(s.path, true)).ToArray(); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Scenes/Hangar.unity"); EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Watch()
        {
            var a = Environment.GetCommandLineArgs(); if (!a.Contains("-perfdry")) return; string done = Path.Combine(a[Array.IndexOf(a, "-perf") + 1], "done.txt"); double began = EditorApplication.timeSinceStartup;
            EditorApplication.update += () => { if (File.Exists(done)) { Debug.Log("[CF] 미리 돌리기 끝"); EditorApplication.Exit(0); } else if (EditorApplication.timeSinceStartup - began > 200) { Debug.Log("[CF] 미리 돌리기 시간 초과"); EditorApplication.Exit(4); } };
        }
        public static void Make()
        {
            bool was = PlayerSettings.enableFrameTimingStats; int code = 2;
            try
            {
                PlayerSettings.enableFrameTimingStats = true; string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build/Perf")); Directory.CreateDirectory(dir);
                var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled || s.path.Contains("/Scenes/Field/")).Select(s => s.path).ToArray(), locationPathName = Path.Combine(dir, "Ceasefire.exe"), target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
                Debug.Log($"[CF] 측정용 빌드 {r.summary.result}, 오류 {r.summary.totalErrors}, {r.summary.totalTime.TotalSeconds:0}초"); code = r.summary.result == BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception e) { Debug.LogException(e); }
            PlayerSettings.enableFrameTimingStats = was; AssetDatabase.SaveAssets(); EditorApplication.Exit(code);
        }
    }
}
