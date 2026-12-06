using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AyazAta.EditorTools
{
    // Сборки для сдачи: WebGL (для GitHub Pages) и Windows .exe (для демо по Zoom).
    // Меню Ayaz Ata → Build WebGL / Build Windows. Результат — в папке Builds/ (её нет в git).
    public static class AyazBuild
    {
        const string Scene = "Assets/Ayaz/Scenes/Skeleton.unity";

        static void CommonSettings()
        {
            PlayerSettings.productName = "Ayaz Ata";
            PlayerSettings.companyName = "Ayaz Team";
            PlayerSettings.runInBackground = true;
        }

        [MenuItem("Ayaz Ata/Build WebGL")]
        public static void BuildWebGL()
        {
            CommonSettings();
            // Без сжатия: GitHub Pages не умеет отдавать .br/.gz с нужными заголовками.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            Build(BuildTarget.WebGL, "Builds/WebGL");
        }

        [MenuItem("Ayaz Ata/Build Windows")]
        public static void BuildWindows()
        {
            CommonSettings();
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/AyazAta.exe");
        }

        static void Build(BuildTarget target, string path)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[Ayaz] Stop Play mode first.");
                return;
            }
            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Ayaz] Build {target} OK: {Path.GetFullPath(path)}  size {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:F0} s");
                EditorUtility.RevealInFinder(path);
            }
            else
            {
                Debug.LogError($"[Ayaz] Build {target} FAILED: {s.result}, errors {s.totalErrors}");
            }
        }
    }
}
