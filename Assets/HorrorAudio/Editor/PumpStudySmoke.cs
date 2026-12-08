using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using FMODUnity;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    static class PumpStudySmoke
    {
        const string Key = "PumpStudySmoke";
        static FacilityGame lastGame;
        static double deadline, listenUntil, sampleAfter;
        static int completed;
        static float peak;
        static double energyLeft, energyRight;
        static int samples;
        static readonly double[,,] levels = new double[2, 2, 2];
        static FMOD.DSP roomOutput;
        static FMOD.DSP meter;
        static PumpStudySmoke() { EditorApplication.update += Tick; }
        public static void Start()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play");
            ValidateSchedules();
            FacilityBuilder.Open();
            ExportMap();
            File.WriteAllText("Automation/pump-smoke.txt", "RUNNING\n");
            SessionState.SetInt(Key, 1);
            EditorApplication.isPlaying = true;
        }

        [Serializable] sealed class Map
        {
            public float cellSize = .125f;
            public float left = -4f, bottom = 2.5f, right = 4f, top = 12.5f;
            public Vector2 start = new Vector2(0, 2.8f);
            public Vector2 fork = new Vector2(0, 7.3f);
            public Vector2 leftTarget = new Vector2(-2.8f, 11.45f);
            public Vector2 rightTarget = new Vector2(2.8f, 11.45f);
            public Vector2 pipe = new Vector2(3.65f, 7.5f);
            public List<Vector2> walls = new List<Vector2>();
        }

        static void ExportMap()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
            var map = new Map();
            Physics.SyncTransforms();
            for (float x = map.left + map.cellSize / 2; x < map.right; x += map.cellSize)
            for (float z = map.bottom + map.cellSize / 2; z < map.top; z += map.cellSize)
            {
                var cell = Physics.OverlapBox(new Vector3(x, 1.15f, z), Vector3.one * (map.cellSize / 2),
                    Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                if (Array.Exists(cell, collider =>
                    !collider.transform.IsChildOf(game.entryGates[1].panel) &&
                    (!game.pumpControls || !collider.transform.IsChildOf(game.pumpControls.transform)) &&
                    !collider.transform.IsChildOf(game.devices[1].transform)))
                    map.walls.Add(new Vector2(x, z));
            }
            File.WriteAllText("Automation/pump-map.json", JsonUtility.ToJson(map));
        }

        static void ValidateSchedules()
        {
            var positions = new int[8,8];
            var pairs = new int[8,8];
            for (int order=0; order<8; order++)
            {
                var seen = new bool[8];
                int run=0, previousSide=0;
                for (int trial=0; trial<8; trial++)
                {
                    int id=PumpSchedule.Condition(order,trial);
                    if (seen[id]) throw new Exception("Condizione duplicata");
                    seen[id]=true;
                    positions[trial,id]++;
                    if (trial>0) pairs[PumpSchedule.Condition(order,trial-1),id]++;
                    int side=PumpSchedule.Side(id);
                    run=side==previousSide ? run+1 : 1; previousSide=side;
                    if (run>2) throw new Exception("Sequenza lati prevedibile");
                }
            }
            for (int a=0;a<8;a++) for (int b=0;b<8;b++)
                if (positions[a,b]!=1 || pairs[a,b]!=(a==b?0:1)) throw new Exception("Bilanciamento ordini errato");
        }

        static void Tick()
        {
            if (SessionState.GetInt(Key, 0) == 0 || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                var game = UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
                if (!game || game.study == null) return;
                if (SessionState.GetInt(Key, 0) == 1)
                {
                    Application.runInBackground = true;
                    PumpStudy.TestFolder = Path.Combine(Path.GetTempPath(), "pump-check-" + Guid.NewGuid().ToString("N"));
                    completed = 0;
                    deadline = EditorApplication.timeSinceStartup + 240;
                    lastGame = game;
                    PumpStudy.Begin(game);
                    SessionState.SetInt(Key, 2);
                    return;
                }
                if (!PumpStudy.Active) throw new Exception("Sessione persa: ricompilazione durante il collaudo. Ripetere dopo importazione completa.");
                if (game.pumpControls && game.pumpControls.activeInHierarchy)
                    throw new Exception("Le valvole della partita non devono comparire nelle prove di ascolto.");
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException();
                if (game != lastGame)
                {
                    lastGame = game;
                    game.TestMode=true;
                    game.player.frozen = true;
                    game.player.Capture(false);
                    var pump = game.devices[1];
                    if (!pump.RoomReady) throw new Exception(pump.AudioIssue ?? "Riverbero assente");
                    var origin = new Vector3(0, 1.62f, 6);
                    var delta = pump.SourceTransform.position - origin;
                    if (!Physics.Raycast(origin, delta.normalized, out var hit, delta.magnitude) ||
                        hit.transform.name != "Pompa centrale") throw new Exception("Bersaglio visibile alla partenza");
                    foreach (var x in new[] { -2.8f, 2.8f })
                    {
                        Vector3 start = new Vector3(x, .9f, 6);
                        if (Physics.SphereCast(start, .3f, Vector3.forward, out _, 4.5f)) throw new Exception("Ramo bloccato");
                    }
                    if (PumpStudy.HasDistractor)
                    {
                        var cc = game.player.GetComponent<CharacterController>();
                        cc.enabled = false;
                        game.player.transform.position = new Vector3(0, .05f, 6);
                        cc.enabled = true;
                        Physics.SyncTransforms();
                    }
                    RuntimeManager.StudioSystem.getEvent(pump.AudioEvent, out var desc);
                    desc.getInstanceList(out var voices);
                    if (voices.Length != 1 || voices[0].getChannelGroup(out var group) != FMOD.RESULT.OK ||
                        group.getDSP(FMOD.CHANNELCONTROL_DSP_INDEX.FADER, out meter) != FMOD.RESULT.OK) throw new Exception("Mixer pompa assente");
                    meter.setMeteringEnabled(false, true);
                    BeaconAcoustics.Check(group.getDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD, out roomOutput));
                    BeaconAcoustics.Check(roomOutput.setMeteringEnabled(false, true));
                    energyLeft = energyRight = 0;
                    samples = 0;
                    peak = 0;
                    sampleAfter = EditorApplication.timeSinceStartup + 2;
                    listenUntil = sampleAfter + 16.4;
                    return;
                }
                if (!meter.hasHandle()) return;
                meter.getMeteringInfo(IntPtr.Zero, out FMOD.DSP_METERING_INFO info);
                for (int c = 0; c < info.numchannels; c++) peak = Mathf.Max(peak, info.peaklevel[c]);
                roomOutput.getMeteringInfo(IntPtr.Zero, out FMOD.DSP_METERING_INFO roomInfo);
                if (roomInfo.numchannels >= 2 && EditorApplication.timeSinceStartup >= sampleAfter)
                {
                    energyLeft += roomInfo.rmslevel[0] * roomInfo.rmslevel[0];
                    energyRight += roomInfo.rmslevel[1] * roomInfo.rmslevel[1];
                    samples++;
                }
                if (EditorApplication.timeSinceStartup < listenUntil) return;
                if (peak < .000001f)
                {
                    RuntimeManager.StudioSystem.getEvent(game.devices[1].AudioEvent, out var desc);
                    desc.getInstanceList(out var voices);
                    voices[0].getPlaybackState(out var state);
                    voices[0].getPaused(out bool paused);
                    voices[0].getTimelinePosition(out int ms);
                    throw new Exception("Pompa silenziosa: " + state + ", paused=" + paused + ", ms=" + ms);
                }
                var device = game.devices[1];
                game.study.Measure(3f, true);
                var controller = game.player.GetComponent<CharacterController>();
                controller.enabled = false;
                var target = device.transform.position;
                game.player.transform.position = new Vector3(0, .05f, PumpStudy.PipeTriggerZ + .1f);
                game.study.Measure(.2f, false);
                game.player.transform.position = new Vector3(target.x, .05f, 8.4f);
                game.study.Measure(.2f, false);
                game.player.transform.position = target + new Vector3(0, .05f, -1.55f);
                controller.enabled = true;
                game.view.transform.LookAt(device.SourceTransform);
                Physics.SyncTransforms();
                game.study.Measure(.2f, true);
                if (!game.study.Finished) throw new Exception("Ricerca incompleta");
                game.study.Hear(2);
                game.study.ReportOtherSound(PumpStudy.HasDistractor ? 3 : 1);
                if (Directory.GetFiles(PumpStudy.Folder, "*-ascolto-*.json").Length != completed + 1)
                    throw new Exception("Risposta al distrattore non salvata");
                var dir = Path.Combine(PumpStudy.Folder, "Monitoraggio");
                var lines = File.ReadAllLines(Directory.GetFiles(dir, "*-cronologia.csv")[0]);
                bool metered = Array.Exists(lines, line => line.Contains(",campione,") && !line.EndsWith(","));
                if (!metered || !lines[lines.Length-1].Contains("risposta_ascolto,sentito_con_difficolta"))
                    throw new Exception("Monitoraggio incompleto");
                completed++;
                string file = Directory.GetFiles(PumpStudy.Folder, "*-" + completed + ".json")[0];
                var row = JsonUtility.FromJson<CheckRow>(File.ReadAllText(file));
                if (row.outcome != "found" || row.firstSide != PumpStudy.Side || row.targetSide != row.firstSide ||
                    row.rendering != (PumpStudy.Stereo ? "stereo-pan" : "meta-hrtf") ||
                    row.protocol != PumpSchedule.Protocol || row.condition != PumpStudy.Condition ||
                    row.distractorPlanned != PumpStudy.HasDistractor ||
                    (PumpStudy.HasDistractor ? row.pipeHitSeconds < 3 || !row.pipeBeforeFirstSide || row.pipePosition != FacilitySoundscape.PipePosition(1) : row.pipeHitSeconds != -1 || row.pipeBeforeFirstSide) || row.failedAttempts < 1 || row.meters < 4 || row.trajectory.Length < 3) throw new Exception("Dati prova incoerenti");
                File.AppendAllText("Automation/pump-smoke.txt", "PASS " + row.rendering + " lato " + row.targetSide + " colpo " + row.distractorPlanned + " picco " + peak.ToString("G4") + "\n");
                double leftMinusRight = 10 * Math.Log10(energyLeft / energyRight);
                double level = 10 * Math.Log10((energyLeft + energyRight) / (2 * samples));
                File.AppendAllText("Automation/pump-smoke.txt", FormattableString.Invariant($"  {(PumpStudy.HasDistractor ? "Bivio" : "Partenza")}: RMS {level:F2} dBFS; sinistra meno destra {leftMinusRight:F2} dB\n"));
                if (samples == 0 || double.IsNaN(leftMinusRight) || leftMinusRight * PumpStudy.Side >= 0)
                    throw new Exception("Direzione del segnale incoerente");
                levels[PumpStudy.Stereo ? 1 : 0, PumpStudy.Side < 0 ? 0 : 1, PumpStudy.HasDistractor ? 1 : 0] = level;
                meter = default;
                if (completed < PumpStudy.TrialCount) game.study.Next();
                else
                {
                    for (int side = 0; side < 2; side++)
                    for (int hit = 0; hit < 2; hit++)
                        if (Math.Abs(levels[0, side, hit] - levels[1, side, hit]) > 1.5)
                            throw new Exception("Livelli non confrontabili alla partenza o al bivio");
                    foreach (int rating in new[] { 1, 2, 3, 4 }) game.study.Rate(rating);
                    var survey = Directory.GetFiles(PumpStudy.Folder, "*-questionario.json");
                    if (survey.Length != 1 || !File.ReadAllText(survey[0]).Contains("\"involvement\":4"))
                        throw new Exception("Questionario non salvato");
                    File.WriteAllText("Automation/pump-smoke.txt", "SUCCESS otto prove simulate; nessun dato utente\nDati sintetici: " + PumpStudy.Folder + "\n" + File.ReadAllText("Automation/pump-smoke.txt").Replace("RUNNING\n", ""));
                    game.study.Leave();
                    End();
                }
            }
            catch (Exception e) { File.AppendAllText("Automation/pump-smoke.txt", "ERROR " + e + "\n"); End(); }
        }

        [Serializable] sealed class CheckRow {
            public string outcome, rendering, protocol;
            public int condition;
            public bool distractorPlanned, pipeBeforeFirstSide;
            public int targetSide, firstSide, failedAttempts;
            public float meters, pipeHitSeconds;
            public Vector3 pipePosition;
            public Vector3[] trajectory;
        }

        static void End()
        {
            SessionState.SetInt(Key, 0);
            EditorApplication.isPlaying = false;
        }
    }
}
