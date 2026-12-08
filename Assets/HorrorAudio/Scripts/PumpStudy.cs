using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace HorrorAudio
{
    internal sealed class PumpStudy
    {
        [Serializable] struct Sample { public float seconds, x, z, yaw; }
        [Serializable] sealed class Trial
        {
            public string session, rendering, outcome, build;
            public bool simulated;
            public string protocol = PumpSchedule.Protocol;
            public int schemaVersion = 2, expectedTrials = PumpSchedule.TrialCount, condition;
            public int[] assignedOrder;
            public bool distractorPlanned, pipeBeforeFirstSide;
            public int pipeSide;
            public string pipeTargetRelation;
            public float firstSideSeconds = -1;
            public int number, schedule, targetSide, firstSide, failedAttempts;
            public float seconds, meters;
            public float pipeHitSeconds = -1;
            public Vector3 pipePosition;
            public List<Sample> trajectory = new List<Sample>();
        }
        [Serializable] sealed class Survey
        {
            public string session;
            public string protocol = PumpSchedule.Protocol;
            public int schemaVersion = 2, expectedTrials = PumpSchedule.TrialCount, schedule;
            public int[] assignedOrder;
            public int directionClarity, distanceClarity, roomDifference, involvement;
        }

        [Serializable] sealed class ListeningResponse
        {
            public string session, heardGuide;
            public int number, heardOtherSound;
        }

        internal const int TrialCount = PumpSchedule.TrialCount;
        static string session;
        internal static string TestFolder;
        internal bool Finished => finished;
        static int index, schedule;
        static bool share;
        static bool Practice => index < 0;
        static readonly string[] Questions = {
            "How clear was the direction of the pump?",
            "How easy was it to tell you were getting closer?",
            "How noticeable was the change in sound when you entered the room?",
            "How engaged did you feel during the search?"
        };
        static readonly int[] ratings = new int[4];
        readonly FacilityGame game;
        Trial trial;
        Vector3 previous;
        float nextSample;
        bool finished;
        int question;
        string issue;
        int perception, otherSound, validMeterSamples;
        float maximumRms;
        StreamWriter journal;
        bool paused;
        static readonly string[] Heard = {"non_risposto", "non_sentito", "sentito_con_difficolta", "sentito_chiaramente"};
        string MonitoringFolder => Path.Combine(Folder, "Monitoraggio");
        static string Db(float amplitude) => (20 * Mathf.Log10(Mathf.Max(amplitude, .0000001f))).ToString("F1", CultureInfo.InvariantCulture);

        void OpenJournal()
        {
            try
            {
                Directory.CreateDirectory(MonitoringFolder);
                var path = Path.Combine(MonitoringFolder, trial.session + "-cronologia.csv");
                var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
                journal = new StreamWriter(stream) { AutoFlush = true };
                if (stream.Length == 0) journal.WriteLine("utc,prova,rendering,lato_pompa,secondi_attivi,evento,dettaglio,x,z,yaw_gradi,metri,occlusione,RMS_sx_dBFS,RMS_dx_dBFS,condizione,colpo_previsto,lato_colpo");
            }
            catch (Exception e) { issue = "Session log unavailable: " + e.Message; }
        }

        void Log(string evento, string detail = "", bool meter = false)
        {
            if (journal == null) return;
            try
            {
                var pos = game.player ? game.player.transform.position : previous;
                var yaw = game.view ? game.view.transform.eulerAngles.y : 0;
                string l = "", r = "";
                var device = game.devices[1];
                if (meter && device && device.ReadSignal(out float left, out float right))
                {
                    l = Db(left); r = Db(right);
                    validMeterSamples++;
                    maximumRms = Mathf.Max(maximumRms, Mathf.Max(left, right));
                }
                journal.WriteLine(FormattableString.Invariant($"{DateTime.UtcNow:O},{trial.number},{trial.rendering},{trial.targetSide},{trial.seconds:F3},{evento},{detail},{pos.x:F3},{pos.z:F3},{yaw:F1},{trial.meters:F3},{(device ? device.Occlusion : 0):F2},{l},{r},{trial.condition},{(trial.distractorPlanned ? 1 : 0)},{trial.pipeSide}"));
            }
            catch (Exception e) { issue = "Could not write the session log: " + e.Message; CloseJournal(); }
        }

        internal void CloseJournal() { journal?.Dispose(); journal = null; }

        internal void Hear(int value)
        {
            if (!finished || perception != 0 || value < 1 || value > 3) return;
            perception = value;
            Log("risposta_ascolto", Heard[value]);
            SaveSummary();
        }

        void SaveSummary()
        {
            try
            {
                var path = Path.Combine(MonitoringFolder, trial.session + "-riepilogo.csv");
                using var file = new StreamWriter(path, true);
                if (file.BaseStream.Length == 0) file.WriteLine("prova,modalita,lato_pompa,prima_svolta,esito,secondi,metri,errori_interazione,campioni_audio_validi,massimo_RMS_dBFS,ascolto_dichiarato,condizione,colpo_previsto,lato_colpo");
                string max = validMeterSamples == 0 ? "" : Db(maximumRms);
                file.WriteLine(FormattableString.Invariant($"{trial.number},{trial.rendering},{trial.targetSide},{trial.firstSide},{trial.outcome},{trial.seconds:F2},{trial.meters:F2},{trial.failedAttempts},{validMeterSamples},{max},{Heard[perception]},{trial.condition},{(trial.distractorPlanned ? 1 : 0)},{trial.pipeSide}"));
            }
            catch (Exception e) { issue = "Could not save the summary: " + e.Message; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { session = null; TestFolder = null; }

        internal static bool Active => session != null;
        internal static void CancelSession() { session=null; }
        internal static string Folder => TestFolder ?? Path.Combine(Application.persistentDataPath, "ProvePompa");
        internal static int Condition => Practice ? PumpSchedule.Side(PumpSchedule.Condition(schedule, 0)) < 0 ? 3 : 1 : PumpSchedule.Condition(schedule, index);
        internal static bool Stereo => PumpSchedule.Stereo(Condition);
        internal static int Side => PumpSchedule.Side(Condition);
        internal static bool HasDistractor => PumpSchedule.Distractor(Condition);
        internal const float PipeTriggerZ = 5.5f;

        internal PumpStudy(FacilityGame game) { this.game = game; }

        internal static void Begin(FacilityGame game, int order = 0, bool send = false)
        {
            if (order < 0 || order >= PumpSchedule.OrderCount) throw new ArgumentOutOfRangeException(nameof(order));
            schedule = order;
            share = send && TestFolder == null;
            index = TestFolder == null ? -1 : 0;
            session = Guid.NewGuid().ToString("N");
            Array.Clear(ratings, 0, ratings.Length);
            game.Restart();
        }

        internal void PrepareRoom()
        {
            var pump = game.devices[1];
            int side = Active ? Side : UnityEngine.Random.value < .5f ? -1 : 1;
            pump.transform.position = new Vector3(2.8f * side, 0, 11.45f);
            // Both branches end at visually identical controls. Only one emits sound.
            var other = UnityEngine.Object.Instantiate(pump.gameObject, pump.transform.parent);
            other.name = "Quadro di riserva";
            other.transform.position = new Vector3(-2.8f * side, 0, 11.45f);
            other.GetComponent<DeviceBeacon>().enabled = false;
            Physics.SyncTransforms();
        }

        internal void StartTrial()
        {
            var pump = game.devices[1];
            var controller = game.player.GetComponent<CharacterController>();
            game.entryGates[1].Open();
            controller.enabled = false;
            game.player.transform.SetPositionAndRotation(new Vector3(0, .05f, 2.8f), Quaternion.identity);
            game.view.transform.localRotation = Quaternion.identity;
            controller.enabled = true;
            previous = game.player.transform.position;
            trial = new Trial { session = session, number = index + 1, schedule = schedule, build = Application.version, simulated = TestFolder != null,
                targetSide = Side, rendering = Stereo ? "stereo-pan" : "meta-hrtf",
                condition = Condition, assignedOrder = PumpSchedule.Sequence(schedule),
                distractorPlanned = HasDistractor, pipeSide = HasDistractor ? 1 : 0,
                pipeTargetRelation = !HasDistractor ? "none" : Side == 1 ? "same" : "opposite" };
            if (!Practice) OpenJournal();
            Log("inizio");
            SamplePosition(previous);
            pump.studyRendering = true;
            pump.stereoRendering = Stereo;
            pump.BeginSignal();
            if (!pump.RoomReady) Finish("audio_error");
            else if (issue != null) Finish("interrupted");
        }

        void SamplePosition(Vector3 position)
        {
            trial.trajectory.Add(new Sample { seconds = trial.seconds, x = position.x, z = position.z, yaw = game.view.transform.eulerAngles.y });
        }

        internal void Tick()
        {
            var keys = Keyboard.current;
            if (finished)
            {
                if (keys == null) return;
                if (issue != null) { if (keys.rKey.wasPressedThisFrame) Leave(); return; }
                if (Practice)
                {
                    if (keys.rKey.wasPressedThisFrame) Leave();
                    else if (keys.spaceKey.wasPressedThisFrame && trial.outcome != "audio_error") Next();
                    return;
                }
                if (perception == 0 && (trial.outcome == "found" || trial.outcome == "timeout"))
                {
                    for (int i = 0; i < 3; i++)
                        if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Hear(i + 1); break; }
                    if (keys.rKey.wasPressedThisFrame) Leave();
                    return;
                }
                if (otherSound == 0 && perception > 0)
                {
                    if (keys.rKey.wasPressedThisFrame) { Leave(); return; }
                    for (int i = 0; i < 3; i++)
                        if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { ReportOtherSound(i + 1); break; }
                    return;
                }
                if (index == TrialCount - 1 && trial.outcome != "audio_error")
                {
                    for (int i = 0; i < 5 && question < Questions.Length; i++)
                    {
                        if (!keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) continue;
                        Rate(i + 1);
                        break;
                    }
                }
                if (keys.rKey.wasPressedThisFrame) Leave();
                else if (keys.spaceKey.wasPressedThisFrame && trial.outcome != "audio_error")
                {
                    if (index < TrialCount - 1) Next();
                    else if (question == Questions.Length) game.SetScreen(FacilityGame.ScreenState.StudyDone);
                }
                return;
            }
            if (keys != null && keys.rKey.wasPressedThisFrame) { Finish("interrupted"); if (issue == null) Leave(); return; }
            if (!game.devices[1].RoomReady) { Finish("audio_error"); return; }
            bool nowPaused = Cursor.lockState != CursorLockMode.Locked || !Application.isFocused;
            if (nowPaused != paused) { paused = nowPaused; Log(paused ? "pausa" : "ripresa"); }
            if (paused) return;
            Measure(Time.unscaledDeltaTime, keys != null && keys.eKey.wasPressedThisFrame);
        }

        internal void Rate(int value)
        {
            if (!finished || index != TrialCount - 1 || question >= Questions.Length || value < 1 || value > 5) return;
            ratings[question++] = value;
            if (question == Questions.Length)
                Save("questionario", 9, "survey", new Survey { session=session, schedule=schedule, assignedOrder=PumpSchedule.Sequence(schedule), directionClarity=ratings[0],
                    distanceClarity=ratings[1], roomDifference=ratings[2], involvement=ratings[3] });
        }

        internal void ReportOtherSound(int value)
        {
            if (!finished || Practice || perception == 0 || otherSound != 0 || value < 1 || value > 3) return;
            otherSound = value;
            Save("ascolto-" + trial.number, 10 + trial.number, "listening", new ListeningResponse
            {
                session = session, number = trial.number, heardGuide = Heard[perception], heardOtherSound = value
            });
        }

        internal string CompletionCode => session?.Substring(0, 8).ToUpperInvariant();

        internal string CompletionMessage => share
            ? "Your results were saved on this Mac and queued for sending. Leave the game open briefly to allow delivery. If offline, sending will resume the next time Facility is opened."
            : "Your results were saved on this Mac in the ProvePompa folder.";

        internal void Next() { index++; game.Restart(); }

        internal void Measure(float deltaTime, bool interact)
        {
            if (finished) return;
            Vector3 position = game.player.transform.position;
            trial.seconds += deltaTime;
            if (trial.distractorPlanned && trial.pipeHitSeconds < 0 && position.z >= PipeTriggerZ)
            {
                const int section = 1;
                if (!FacilitySoundscape.Current.PlayPipe(section)) { Finish("audio_error"); return; }
                Log("colpo_tubatura");
                trial.pipeHitSeconds = trial.seconds;
                trial.pipePosition = FacilitySoundscape.PipePosition(section);
            }
            trial.meters += Vector2.Distance(new Vector2(previous.x, previous.z), new Vector2(position.x, position.z));
            previous = position;
            if (trial.seconds >= nextSample) { SamplePosition(position); Log("campione", meter:true); nextSample = trial.seconds + .1f; }
            if (trial.firstSide == 0 && position.z >= 7.3f && Mathf.Abs(position.x) > 1.75f)
            {
                trial.firstSide = position.x < 0 ? -1 : 1;
                trial.firstSideSeconds = trial.seconds;
                trial.pipeBeforeFirstSide = trial.pipeHitSeconds >= 0 && trial.pipeHitSeconds < trial.firstSideSeconds;
                Log("prima_svolta", trial.firstSide == trial.targetSide ? "corretta" : "errata");
            }
            if (interact)
            {
                if (game.IsAimingAt(game.devices[1])) Finish("found");
                else { trial.failedAttempts++; Log("interazione_fallita"); }
            }
            if (!finished && trial.seconds >= 90) Finish("timeout");
        }

        void Save<T>(string suffix, int sequence, string kind, T data)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, session + "-" + suffix + ".json");
                string json = JsonUtility.ToJson(data);
                File.WriteAllText(path + ".tmp", json);
                File.Move(path + ".tmp", path);
                if (share) GameplayRecorder.QueueStudy(session, sequence, kind, json);
            }
            catch (Exception error) { issue = "Could not save: " + error.Message; Debug.LogError(issue); }
        }

        internal void Finish(string outcome)
        {
            if (trial == null || finished) return;
            finished = true;
            trial.outcome = outcome;
            SamplePosition(game.player ? game.player.transform.position : previous);
            Log("fine", outcome);
            if (!Practice) Save(trial.number.ToString(), trial.number, "trial", trial);
            if (outcome == "interrupted") return;
            game.devices[1].Activate();
            game.player.frozen = true;
            game.player.Capture(false);
        }

        internal void EndLogging()
        {
            if (journal == null) return;
            if (finished && perception == 0) SaveSummary();
            CloseJournal();
        }
        internal void Leave() => game.ReturnToMenu();

        internal void Draw(float w, float h, GUIStyle style)
        {
            string phase = Practice ? "Practice" : "Trial " + (index + 1) + " / " + TrialCount;
            string message = phase + ". Listen for the pump. Aim at the control panel and press E.\nWASD and mouse to move. R to exit.";
            if (finished)
            {
                if (issue != null) message = issue + "\nPress R to exit.";
                else if (trial.outcome == "audio_error") message = "Audio error. The trial ended early. Press R to exit.";
                else if (Practice) message = "Practice ended. Press Space to start the study, or R to exit.";
                else if (perception == 0) message = "Did you hear the pump signal during the search?\n1  Not at all       2  Barely       3  Clearly";
                else if (otherSound == 0) message = "Did you hear a brief sound other than the pump?\n1  No       2  Unsure       3  Yes";
                else if (index < TrialCount - 1) message = "Trial saved. Press Space for the next search.";
                else if (question < Questions.Length) message = Questions[question] + "\nPress a number from 1 (not at all) to 5 (very).";
                else message = "Session saved. Press Space to finish.";
            }
            else if (Cursor.lockState != CursorLockMode.Locked) message += "\nClick to resume.";
            GUI.Box(new Rect(20, 20, Mathf.Min(720, w - 40), 130), "");
            GUI.Label(new Rect(35, 31, Mathf.Min(690, w - 70), 115), message, style);
            if (!finished) GUI.Label(new Rect(w / 2 - 5, h / 2 - 12, 24, 30), "+", style);
        }
    }
}
