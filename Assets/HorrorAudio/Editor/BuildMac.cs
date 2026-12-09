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
            SignBuild(options.locationPathName);
#endif
        }
#if UNITY_EDITOR_OSX
        static void SignBuild(string app)
        {
            // A Documents folder managed by Finder can put FinderInfo on newly built bundles.
            // Sign a clean copy outside that folder, then copy its signed contents back.
            string directory = Path.Combine(Path.GetTempPath(), "facility-sign-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string stagedApp = Path.Combine(directory, Path.GetFileName(app));
                RunMacTool("/usr/bin/ditto", "--norsrc", "--noextattr", app, stagedApp);
                RunMacTool("/usr/bin/codesign", "--force", "--deep", "--sign", "-", stagedApp);
                RunMacTool("/usr/bin/codesign", "--verify", "--deep", "--strict", stagedApp);
                RunMacTool("/usr/bin/ditto", "--norsrc", "--noextattr", stagedApp, app);
            }
            finally
            {
                Directory.Delete(directory,true);
            }
        }

        static void RunMacTool(string executable,params string[] arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo(executable)
            {
                Arguments = string.Join(" ",Array.ConvertAll(arguments,Quote)),
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (var process = System.Diagnostics.Process.Start(start))
            {
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(Path.GetFileName(executable) + ": " + error);
            }
        }
        static string Quote(string value) => "\"" + value.Replace("\"","\\\"") + "\"";
#endif
    }
}
// Local macOS signing verified in the release workflow.
