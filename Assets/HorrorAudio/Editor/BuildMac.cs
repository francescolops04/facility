using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class BuildMac
    {
        [MenuItem("Horror Audio/Crea app per Mac")]
        public static void Create()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Fermare Play prima della build.");

            string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds");
            Directory.CreateDirectory(directory);
            PlayerSettings.resizableWindow=true;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=800;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/HorrorAudio/Scenes/Facility.unity" },
                locationPathName = Path.Combine(directory, "HorrorAudio.app"),
                target = BuildTarget.StandaloneOSX
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Build macOS: " + report.summary.result);
#if UNITY_EDITOR_OSX
            // Bundled third-party FMOD plugins can retain signatures invalidated
            // by Unity's copy step. Sign the local build, then verify all nested code.
            Sign("--force --deep --sign -", options.locationPathName);
            Sign("--verify --deep --strict", options.locationPathName);
#endif
        }
#if UNITY_EDITOR_OSX
        static void Sign(string arguments, string app)
        {
            var start = new System.Diagnostics.ProcessStartInfo("/usr/bin/codesign")
            {
                Arguments = arguments + " \"" + Path.GetFullPath(app).Replace("\"", "\\\"") + "\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var process = System.Diagnostics.Process.Start(start))
            {
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0) throw new InvalidOperationException("Firma app Mac: " + error);
            }
        }
#endif
    }
}
// Local macOS signing verified in the release workflow.
