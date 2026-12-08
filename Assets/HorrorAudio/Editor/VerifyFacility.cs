using System;
using System.IO;
using UnityEditor;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    public static class VerifyFacility
    {
        const string Key = "VerifyFacilityStage";
        static double limit;
        static VerifyFacility() { EditorApplication.update += Poll; }

        // Unity -batchmode -projectPath ... -executeMethod HorrorAudio.Editor.VerifyFacility.Run
        public static void Run()
        {
            Directory.CreateDirectory("Automation");
            SessionState.SetInt(Key, 1);
            RoomImpulseCheck.Run();
            PumpStudySmoke.Start();
            limit = EditorApplication.timeSinceStartup + 240;
        }

        public static void VerifyExhibition()
        {
            DepartmentLayout.InstallRepairs();
            Run();
        }

        public static void VerifyFinale()
        {
            ExitPresenceSetup.Install();
            if (!GeometrySeals.Inspect("impianto-uscita").Passed)
                throw new InvalidOperationException("Pareti o serrande della nuova pianta da verificare.");
            VerifyPlaythrough();
        }

        public static void VerifyPresentation()
        {
            DepartmentLayout.RefreshPresentation();
            if (!GeometrySeals.Inspect("ritocchi-piantina").Passed)
                throw new InvalidOperationException("Pareti o serrande da verificare.");
            VerifyPlaythrough();
        }

        public static void VerifyDepartments()
        {
            DepartmentLayout.Apply();
            VerifyPlaythrough();
        }

        public static void VerifyPlaythrough()
        {
            Directory.CreateDirectory("Automation");
            SessionState.SetInt(Key, 2);
            limit = EditorApplication.timeSinceStartup + 120;
            FacilitySmoke.Start();
        }

        static void Poll()
        {
            int stage = SessionState.GetInt(Key, 0);
            if (stage == 0 || EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                var path = "Automation/" + new[] { "", "pump-smoke", "facility-smoke", "audio-smoke" }[stage] + ".txt";
                var report = File.ReadAllText(path);
                if (!report.Contains("SUCCESS"))
                {
                    if (report.Trim() == "RUNNING" && EditorApplication.timeSinceStartup < limit) return;
                    throw new Exception(report);
                }
                SessionState.SetInt(Key, stage + 1);
                limit = EditorApplication.timeSinceStartup + 240;
                if (stage == 1) FacilitySmoke.Start();
                else if (stage == 2) AudioSmoke.Start();
                else
                {
                    SessionState.SetInt(Key, 0);
                    BuildMac.Create();
                    File.WriteAllText("Automation/verification.txt", "SUCCESS " + DateTime.Now.ToString("O"));
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception error)
            {
                SessionState.SetInt(Key, 0);
                File.WriteAllText("Automation/verification.txt", "ERROR " + error);
                EditorApplication.Exit(1);
            }
        }
    }
}
