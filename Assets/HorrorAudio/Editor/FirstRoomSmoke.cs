using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    public static class FirstRoomSmoke
    {
        static double next;
        static FMOD.DSP meter;
        static float maximumOutput;
        static FirstRoomSmoke() { EditorApplication.update += Tick; }
        public static void Start()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play prima del collaudo");
            SessionState.SetInt("HorrorAudioSmoke", 1);
            SessionState.SetString("HorrorAudioSmokeReport", "");
            FirstRoomBuilder.Open();
            EditorApplication.isPlaying = true;
        }
        static void Pass(string text)
        {
            SessionState.SetString("HorrorAudioSmokeReport", SessionState.GetString("HorrorAudioSmokeReport", "") + "PASS " + text + "\n");
        }
        static void Require(bool ok, string text) { if (!ok) throw new Exception(text); Pass(text); }
        static void Place(FirstRoomGame game, Vector3 position, Vector3 lookAt)
        {
            var controller = game.player.GetComponent<CharacterController>();
            controller.enabled = false;
            game.player.transform.position = position;
            controller.enabled = true;
            game.view.transform.LookAt(lookAt);
            Physics.SyncTransforms();
        }
        static void Tick()
        {
            int stage = SessionState.GetInt("HorrorAudioSmoke", 0);
            if (stage == 0 || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (meter.hasHandle())
            {
                meter.getMeteringInfo(IntPtr.Zero, out FMOD.DSP_METERING_INFO info);
                for (int i = 0; i < info.numchannels; i++) maximumOutput = Mathf.Max(maximumOutput, info.peaklevel[i]);
            }
            if (EditorApplication.timeSinceStartup < next) return;
            try
            {
                var game = UnityEngine.Object.FindAnyObjectByType<FirstRoomGame>();
                if (!game) return;
                game.player.frozen = true;
                game.player.Capture(false);
                if (stage == 1)
                {
                    Application.runInBackground=true;
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master);
                    master.getDSP(0, out meter);
                    meter.setMeteringEnabled(false, true);
                    maximumOutput = 0;
                    next = EditorApplication.timeSinceStartup + 5;
                    SessionState.SetInt("HorrorAudioSmoke", 2); return;
                }
                if (stage == 2)
                {
                    Require(game.device.AudioReady, "Evento FMOD avviato senza errori: " + game.device.AudioIssue);
                    Require(maximumOutput > 0.00001f, "Uscita audio contiene un segnale: picco " + maximumOutput.ToString("G4"));
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(DeviceBeacon.EventPath, out var desc);
                    desc.getInstanceList(out var instances);
                    Require(instances.Length == 1, "Una sola istanza del segnale");
                    instances[0].getPlaybackState(out var playback);
                    Require(playback == FMOD.Studio.PLAYBACK_STATE.PLAYING, "Segnale ancora in riproduzione dopo un ciclo completo");
                    instances[0].get3DAttributes(out var attributes);
                    Require(Mathf.Abs(attributes.position.x - game.device.transform.position.x) < .01f, "Posizione 3D iniziale aggiornata");
                    game.device.transform.position += Vector3.right * .5f;
                    next = EditorApplication.timeSinceStartup + 1;
                    SessionState.SetInt("HorrorAudioSmoke", 3); return;
                }
                if (stage == 3)
                {
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(DeviceBeacon.EventPath, out var desc);
                    desc.getInstanceList(out var instances);
                    instances[0].get3DAttributes(out var attributes);
                    Require(Mathf.Abs(attributes.position.x - game.device.transform.position.x) < .01f, "Posizione FMOD segue la sorgente durante Play");
                    game.device.transform.position -= Vector3.right * .5f;
                    Require(!game.TryActivate(), "Interazione da lontano respinta");
                    Place(game, new Vector3(-5, .05f, -4), new Vector3(-6, 1.6f, -4));
                    game.player.GetComponent<CharacterController>().Move(Vector3.left * 2);
                    Require(game.player.transform.position.x > -5.6f, "Collisione con parete impedisce di uscire dalla stanza");
                    Place(game, new Vector3(-3.8f, .05f, .8f), new Vector3(-3.8f, 1.65f, -4));
                    Require(!game.TryActivate(), "Interazione senza guardare il dispositivo respinta");
                    game.view.transform.LookAt(game.device.transform.position + Vector3.up * .4f);
                    Physics.SyncTransforms();
                    Require(game.TryActivate(), "Interazione ravvicinata attiva il dispositivo");
                    Require(!game.TryActivate(), "Attivazione ripetuta respinta");
                    next = EditorApplication.timeSinceStartup + 3;
                    SessionState.SetInt("HorrorAudioSmoke", 4); return;
                }
                if (stage == 4)
                {
                    FMODUnity.RuntimeManager.StudioSystem.getListenerAttributes(0, out var listener);
                    Require(Vector3.Distance(new Vector3(listener.position.x, listener.position.y, listener.position.z), game.view.transform.position) < .02f, "Listener FMOD segue la camera durante il movimento");
                    Require(game.door.position.y > 4.5f, "Porta completamente aperta");
                    Require(!Physics.Raycast(new Vector3(0, 1.6f, 5), Vector3.forward, 2), "Passaggio della porta libero");
                    Place(game, new Vector3(0, .05f, 7.3f), new Vector3(0, 1.6f, 10));
                    next = EditorApplication.timeSinceStartup + .5;
                    SessionState.SetInt("HorrorAudioSmoke", 5); return;
                }
                if (stage == 5)
                {
                    Require(game.Completed, "Attraversamento dell'uscita completa l'obiettivo");
                    game.Restart();
                    next = EditorApplication.timeSinceStartup + 2;
                    SessionState.SetInt("HorrorAudioSmoke", 6); return;
                }
                if (stage == 6)
                {
                    Require(!game.Completed && !game.device.Activated && game.door.position.y < 2, "Riavvio ripristina obiettivo, dispositivo e porta");
                    Require(game.device.AudioReady, "Audio FMOD riparte dopo il riavvio");
                    Finish(true);
                }
            }
            catch (Exception e)
            {
                SessionState.SetString("HorrorAudioSmokeReport", SessionState.GetString("HorrorAudioSmokeReport", "") + "FAIL " + e + "\n");
                Finish(false);
                Debug.LogException(e);
            }
        }
        static void Finish(bool success)
        {
            meter.clearHandle();
            SessionState.SetInt("HorrorAudioSmoke", 0);
            File.WriteAllText("Automation/smoke-result.txt", (success ? "SUCCESS\n" : "FAILED\n") + SessionState.GetString("HorrorAudioSmokeReport", ""));
            EditorApplication.isPlaying = false;
        }
    }
}
