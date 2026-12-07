using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    // Local editor automation: a small fixed command set, no arbitrary code execution.
    [InitializeOnLoad]
    public static class FirstRoomAutomation
    {
        static double nextCheck;
        static FirstRoomAutomation() { EditorApplication.update += Poll; }
        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextCheck || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextCheck = EditorApplication.timeSinceStartup + 1;
            string root = Path.GetDirectoryName(Application.dataPath);
            string path = Path.Combine(root, "Automation/request.txt");
            if (!File.Exists(path)) return;
            string command = File.ReadAllText(path).Trim();
            File.Delete(path);
            try
            {
                switch (command)
                {
                    case "status": File.WriteAllText(Path.Combine(root,"Automation/status.txt"), "playing=" + EditorApplication.isPlaying + "; compiling=" + EditorApplication.isCompiling + "; updating=" + EditorApplication.isUpdating); break;
                    case "geometry-seals": GeometrySeals.Apply(); break;
                    case "geometry-smoke": GeometrySmoke.Start(); break;
                    case "menu-smoke": MenuSmoke.Start(); break;
                    case "light-surfaces": LightSurfaces.Apply(); break;
                    case "build-mac": BuildMac.Create(); break;
                    case "pump-smoke": PumpStudySmoke.Start(); break;
                    case "audio-smoke": AudioSmoke.Start(); break;
                    case "audio-setup": AudioSetup.Install(); break;
                    case "facility-refine": FacilityBuilder.Refine(); break;
                    case "facility-smoke": FacilitySmoke.Start(); break;
                    case "facility": FacilityBuilder.Create(); break;
                    case "facility-open": FacilityBuilder.Open(); break;
                    case "facility-validate": FacilityBuilder.Validate(); break;
                    case "create": FirstRoomBuilder.Create(); break;
                    case "open": FirstRoomBuilder.Open(); break;
                    case "validate": FirstRoomBuilder.Validate(); break;
                    case "play": EditorApplication.isPlaying = true; break;
                    case "capture":
                        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Avviare Play prima della cattura");
                        ScreenCapture.CaptureScreenshot(Path.Combine(root, "Automation/first-room.png"));
                        break;
                    case "polish": FirstRoomBuilder.Polish(); break;
                    case "smoke": FirstRoomSmoke.Start(); break;
                    case "stop": EditorApplication.isPlaying = false; break;
                    default: throw new InvalidOperationException("Comando non supportato: " + command);
                }
                File.WriteAllText(Path.Combine(root, "Automation/result.txt"), "OK " + command + " " + DateTime.Now.ToString("O"));
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(root, "Automation/result.txt"), "ERROR " + command + "\n" + e);
                Debug.LogException(e);
            }
        }
    }
}
