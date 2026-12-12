using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace HorrorAudio.Editor
{
    public static class BuildWindows
    {
        public static void Create()
        {
            string sdk = Environment.GetEnvironmentVariable("FACILITY_META_FMOD_SDK");
            if (string.IsNullOrEmpty(sdk))
                throw new InvalidOperationException("Set FACILITY_META_FMOD_SDK to the extracted Meta XR Audio SDK root.");

            string plugin = Path.Combine(sdk, "FMOD", "x64", "MetaXRAudioFMOD.dll");
            string notices = Path.Combine(sdk, "FMOD", "x64", "THIRD_PARTY_NOTICES_WINDOWS.txt");
            string license = Path.Combine(sdk, "FMOD", "LICENSE.txt");
            foreach (string dependency in new[] { plugin, notices, license })
                if (!File.Exists(dependency))
                    throw new FileNotFoundException("Missing Meta XR Audio SDK dependency.", dependency);

            string output = Path.GetFullPath("Builds/Facility-Windows");
            Directory.CreateDirectory(output);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/HorrorAudio/Scenes/Facility.unity" },
                locationPathName = Path.Combine(output, "Facility.exe"),
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build: " + report.summary.result);

            string plugins = Path.Combine(output, "Facility_Data", "Plugins", "x86_64");
            Directory.CreateDirectory(plugins);
            // FMOD resolves the shared plugin name configured in FMODStudioSettings.
            File.Copy(plugin, Path.Combine(plugins, "libMetaXRAudioFMOD.dll"), true);
            File.Copy(notices, Path.Combine(output, "Meta-XR-Third-Party-Notices.txt"), true);
            File.Copy(license, Path.Combine(output, "Meta-XR-License.txt"), true);
        }
    }
}
