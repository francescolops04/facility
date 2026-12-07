using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    static class MenuSmoke
    {
        const string StateKey="MenuSmoke";
        static double next,deadline;
        static FacilityGame previous;
        static Keyboard keyboard;
        static float beforePause;
        static Vector3 position;
        static float oldSensitivity;
        static bool oldBob;
        static string report;
        static MenuSmoke(){EditorApplication.update+=Tick;}
        public static void Start()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play");
            FacilityBuilder.Open();SessionState.SetInt(StateKey,1);
            File.WriteAllText("Automation/menu-smoke.txt","RUNNING\n");
            EditorApplication.isPlaying=true;
        }
        static void Check(bool ok,string label){if(!ok)throw new Exception(label);report+="PASS "+label+"\n";}
        static void Shot(string name){ScreenCapture.CaptureScreenshot("Automation/menu-"+name+".png");}
        static void Wait(int stage,double seconds=.3){SessionState.SetInt(StateKey,stage);next=EditorApplication.timeSinceStartup+seconds;}
        static void Tick()
        {
            int stage=SessionState.GetInt(StateKey,0);
            if(stage==0 || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
                if(!game || game.study==null)return;
                game.TestMode=true;Application.runInBackground=true;
                if(stage==1)
                {
                    deadline=EditorApplication.timeSinceStartup+35;report=DateTime.Now.ToString("O")+"\n";
                    oldSensitivity=game.player.sensitivity;oldBob=game.player.ViewBob;
                    keyboard=InputSystem.AddDevice<Keyboard>("MenuSmokeKeyboard");Wait(2);return;
                }
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Menu oltre 35 secondi");
                if(EditorApplication.timeSinceStartup<next)return;
                if(stage==2)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Menu && game.player.frozen && Time.timeScale==0,"Avvio al menu con gioco fermo");
                    Check(Array.TrueForAll(game.devices,d=>!d.SignalActive),"Nessun dispositivo avviato prima di Gioca");
                    Check(!UnityEngine.Object.FindAnyObjectByType<GameplayRecorder>(),"Nessuna raccolta prima della scelta");
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master);master.getPaused(out bool paused);
                    Check(paused,"Audio fermo al menu");Shot("principale");Wait(3);return;
                }
                if(stage==3){game.OpenSettings();Wait(4);return;}
                if(stage==4)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Settings && Time.timeScale==0,"Impostazioni dal menu senza avviare il livello");
                    game.player.SetPreferences(.12f,!oldBob);game.CloseSettings();
                    Check(game.Screen==FacilityGame.ScreenState.Menu && Mathf.Approximately(game.player.sensitivity,.12f),"Ritorno al menu e applicazione preferenze");
                    game.OpenPlay();Wait(5);return;
                }
                if(stage==5)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Sharing,"Gioca apre la scelta della condivisione");
                    Shot("condivisione");Wait(6);return;
                }
                if(stage==6){game.Choose(false);Wait(7);return;}
                if(stage==7)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Controls && Time.timeScale==0,"Scelta seguita dalla sola schermata comandi");
                    Check(!UnityEngine.Object.FindAnyObjectByType<GameplayRecorder>() && !game.devices[0].SignalActive,"Nessuna raccolta o partita avviata durante i comandi");
                    Shot("comandi");Wait(8);return;
                }
                if(stage==8){game.DismissControls();Wait(9,.6);return;}
                if(stage==9)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Playing && Time.timeScale==1 && !game.player.frozen,"Ingresso in partita e controllo attivo");
                    Check(game.devices[0].SignalActive && !UnityEngine.Object.FindAnyObjectByType<GameplayRecorder>(),"Segnale attivo e nessun invio per gioco senza condivisione");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));Wait(10);return;
                }
                if(stage==10)
                {
                    Check(!PumpStudy.Active,"T non avvia più la prova sperimentale");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));Wait(11);return;
                }
                if(stage==11)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Check(game.Screen==FacilityGame.ScreenState.Paused && Time.timeScale==0,"Esc apre la pausa");
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master);master.getPaused(out bool paused);
                    FMODUnity.RuntimeManager.StudioSystem.getBus("bus:/",out var bus);bus.getPaused(out bool busPaused);
                    Check(paused && busPaused,"Pausa audio sia Studio sia Core");
                    beforePause=Time.time;position=game.player.transform.position;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));Shot("pausa");Wait(12,.6);return;
                }
                if(stage==12)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Check(Time.time==beforePause && game.player.transform.position==position,"Tempo e movimento restano fermi in pausa");
                    game.OpenSettings();Wait(13);return;
                }
                if(stage==13)
                {
                    Check(game.Screen==FacilityGame.ScreenState.Settings && Time.timeScale==0,"Impostazioni dalla pausa mantengono il gioco fermo");
                    Shot("impostazioni");Wait(14);return;
                }
                if(stage==14)
                {
                    game.CloseSettings();Check(game.Screen==FacilityGame.ScreenState.Paused,"Indietro dalle impostazioni torna alla pausa");
                    game.Resume();Shot("gioco");Wait(15);return;
                }
                if(stage==15)
                {
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master);master.getPaused(out bool paused);
                    Check(game.Screen==FacilityGame.ScreenState.Playing && Time.timeScale==1 && !paused,"Ripresa di movimento, tempo e audio");
                    game.TestMode=false;game.HandleFocus(false);
                    Check(game.Screen==FacilityGame.ScreenState.Paused,"Perdita del focus mette in pausa");
                    game.TestMode=true;game.player.SetPreferences(oldSensitivity,oldBob);PlayerPrefs.Save();
                    previous=game;game.ReturnToMenu();Wait(16,.6);return;
                }
                if(stage==16)
                {
                    Check(game!=previous && game.Screen==FacilityGame.ScreenState.Menu && Time.timeScale==0,"Ritorno al menu con scena e progressione ripristinate");
                    Check(game.ActivatedCount==0 && !game.Completed && !game.devices[0].SignalActive,"Nuova partita pulita e non ancora avviata");
                    game.OpenPlay();Check(game.Screen==FacilityGame.ScreenState.Sharing,"Nuovo Gioca ripropone la scelta della condivisione");
                    game.SetScreen(FacilityGame.ScreenState.Menu);
                    Finish(true);return;
                }
            }
            catch(Exception e){report+="FAIL "+e+"\n";Finish(false);}
        }
        static void Finish(bool success)
        {
            if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}
            SessionState.SetInt(StateKey,0);File.WriteAllText("Automation/menu-smoke.txt",(success?"SUCCESS\n":"FAILED\n")+report);
            EditorApplication.isPlaying=false;
        }
    }
}
