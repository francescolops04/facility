using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    public static class AudioSmoke
    {
        const string StateKey="AudioSmoke";
        static double next,deadline;
        static Keyboard keyboard;
        static FMOD.DSP meter;
        static float peak;
        static int count;
        static AudioSmoke(){EditorApplication.update+=Tick;}
        public static void Start()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play");
            FacilityBuilder.Open();SessionState.SetInt(StateKey,1);SessionState.SetString(StateKey+"Report",DateTime.Now.ToString("O")+"\n");
            File.WriteAllText("Automation/audio-smoke.txt","RUNNING\n");EditorApplication.isPlaying=true;
        }
        static void Check(bool ok,string text)
        {
            if(!ok)throw new Exception(text);
            SessionState.SetString(StateKey+"Report",SessionState.GetString(StateKey+"Report","")+"PASS "+text+"\n");
        }
        static void Place(FacilityGame game,Vector3 pos,Vector3 target)
        {
            var cc=game.player.GetComponent<CharacterController>();cc.enabled=false;game.player.transform.position=pos;cc.enabled=true;game.view.transform.LookAt(target);Physics.SyncTransforms();
        }
        static void Wait(int stage,double seconds){SessionState.SetInt(StateKey,stage);next=EditorApplication.timeSinceStartup+seconds;}
        static FMOD.Studio.EventInstance Instance(string path)
        {
            FMODUnity.RuntimeManager.StudioSystem.getEvent(path,out var description);description.getInstanceList(out var instances);
            Check(instances.Length==1,"Una sola istanza "+path);return instances[0];
        }
        static int lastMoveFrame = -1;
        static void Tick()
        {
            int stage=SessionState.GetInt(StateKey,0);
            if(stage==0 || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();var audio=FacilitySoundscape.Current;
                if(!game || !audio)return;Application.runInBackground=true;
                if(stage==1)
                {
                    game.TestMode=true;
                    game.Choose(false);
                    game.DismissControls();
                    deadline=EditorApplication.timeSinceStartup+65;peak=0;
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master);master.getDSP(0,out meter);meter.setMeteringEnabled(false,true);
                    game.player.frozen=true;game.player.Capture(false);Wait(2,1);return;
                }
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Collaudo audio oltre 65 secondi");
                if(meter.hasHandle())
                {
                    meter.getMeteringInfo(IntPtr.Zero,out FMOD.DSP_METERING_INFO info);
                    for(int i=0;i<info.numchannels;i++)peak=Mathf.Max(peak,info.peaklevel[i]);
                }
                // A headless Editor has no focused Game view. Drive the same collider through the scene.
                if (Application.isBatchMode && (stage == 3 || stage == 5) && lastMoveFrame != Time.frameCount)
                {
                    lastMoveFrame = Time.frameCount;
                    game.player.Advance(Vector2.up, 1f / 30f);
                    if (stage == 3 && audio.FootstepsPlayed == count && EditorApplication.timeSinceStartup < deadline - 5) return;
                }
                if(EditorApplication.timeSinceStartup<next)return;
                if(stage==2)
                {
                    Check(audio.Ready && string.IsNullOrEmpty(audio.Issue),"Due layer ambientali inizializzati");
                    Instance("event:/ambience-air");Instance("event:/ambience-power");
                    var bag=new SampleShuffle(8,789);int last=-1;
                    for(int cycle=0;cycle<12;cycle++)
                    {
                        var unique=new HashSet<int>();
                        for(int i=0;i<8;i++){int sample=bag.Next();if(sample==last)throw new Exception("Ripetizione immediata");unique.Add(sample);last=sample;}
                        if(unique.Count!=8)throw new Exception("Campioni mancanti nel ciclo shuffle");
                    }
                    Check(true,"Shuffle: ogni gruppo completo contiene otto campioni, nessuna ripetizione immediata per dodici cicli");
                    foreach(string path in new[]{"event:/gate-open","event:/power-on","event:/relay-click","event:/step-01","event:/step-08"})
                        Check(FMODUnity.RuntimeManager.StudioSystem.getEvent(path,out var unused)==FMOD.RESULT.OK,"Evento presente "+path);
                    keyboard=InputSystem.AddDevice<Keyboard>("AudioSmokeKeyboard");
                    Place(game,new Vector3(0,.05f,-2),new Vector3(0,1.67f,3));game.player.transform.rotation=Quaternion.identity;
                    game.player.view.localRotation=Quaternion.identity;game.player.frozen=false;game.player.Capture(true);count=audio.FootstepsPlayed;
                    if (!Application.isBatchMode) InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));Wait(3,1.3);return;
                }
                if(stage==3)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Check(audio.FootstepsPlayed>count,"Movimento del controller genera passi (z=" + game.player.transform.position.z + ")");
                    game.player.frozen=true;game.player.Capture(false);count=audio.FootstepsPlayed;Wait(4,.7);return;
                }
                if(stage==4)
                {
                    Check(audio.FootstepsPlayed==count,"Nessun passo quando il giocatore è fermo");
                    Place(game,new Vector3(0,.05f,3.52f),new Vector3(0,1.67f,6));game.player.transform.rotation=Quaternion.identity;game.player.view.localRotation=Quaternion.identity;
                    game.player.frozen=false;game.player.Capture(true);if (!Application.isBatchMode) InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));count=audio.FootstepsPlayed;Wait(5,1.1);return;
                }
                if(stage==5)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Check(audio.FootstepsPlayed==count,"Spingere contro una porta chiusa non genera passi");
                    game.player.frozen=true;game.player.Capture(false);
                    var d=game.devices[0];Place(game,d.transform.TransformPoint(new Vector3(0,.05f,-1.65f)),d.SourceTransform.position);Wait(6,.7);return;
                }
                if(stage==6)
                {
                    var d=game.devices[0];
                    Check(!d.Obstructed() && d.Occlusion<.05f,"Linea libera: occlusione assente");
                    var instance=Instance(d.AudioEvent);instance.getParameterByName("Occlusion",out float value,out float final);
                    Check(final<.05f,"FMOD riceve Occlusion=0");
                    Place(game,new Vector3(3,.05f,3),d.SourceTransform.position);Wait(7,.7);return;
                }
                if(stage==7)
                {
                    var d=game.devices[0];
                    Check(d.Obstructed() && d.Occlusion>.95f,"Parete interposta: occlusione completa");
                    var instance=Instance(d.AudioEvent);instance.getParameterByName("Occlusion",out float value,out float final);
                    Check(final>.95f,"FMOD riceve Occlusion=1 per filtro e attenuazione");
                    Place(game,d.transform.TransformPoint(new Vector3(0,.05f,-1.65f)),d.transform.position+Vector3.up*1.1f);
                    Check(game.AdvanceVentilation(true,2),"Avvio della turbina");
                    Place(game,FacilitySmoke.VentServiceApproach(game),game.ventHatch.position);
                    Check(game.TryServiceVent(),"Apertura dello sportello del filtro");
                    Wait(9,.65);
                    return;
                }
                if (stage == 9)
                {
                    Place(game,FacilitySmoke.VentServiceApproach(game),game.ventFilter.position);
                    Check(game.TryServiceVent(),"Riattivazione con feedback sonoro dopo la rimozione del filtro");
                    FMODUnity.RuntimeManager.StudioSystem.flushCommands();
                    FMODUnity.RuntimeManager.StudioSystem.getEvent("event:/gate-open",out var gate);gate.getInstanceCount(out int gateCount);
                    FMODUnity.RuntimeManager.StudioSystem.getEvent("event:/power-on",out var activation);activation.getInstanceCount(out int activationCount);
                    Check(gateCount>0 && activationCount>0,"Porta e dispositivo avviano le proprie voci FMOD");Wait(8,1.2);return;
                }
                if(stage==8)
                {
                    var power=Instance("event:/ambience-power");power.getParameterByName("Progress",out float progress,out float final);
                    Check(progress>.95f && progress<1.05f,"Progress aggiorna il layer elettrico dopo l'attivazione");
                    Check(string.IsNullOrEmpty(audio.Issue),"Nessun errore di riproduzione del paesaggio sonoro");
                    Check(peak>0.00001f && peak<.98f,"Mix con segnale e margine sotto il clipping: picco "+peak.ToString("G4"));
                    Finish(true);
                }
            }
            catch(Exception e){SessionState.SetString(StateKey+"Report",SessionState.GetString(StateKey+"Report","")+"FAIL "+e+"\n");Finish(false);Debug.LogException(e);}
        }
        static void Finish(bool success)
        {
            if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}
            meter.clearHandle();SessionState.SetInt(StateKey,0);
            File.WriteAllText("Automation/audio-smoke.txt",(success?"SUCCESS\n":"FAILED\n")+SessionState.GetString(StateKey+"Report",""));EditorApplication.isPlaying=false;
        }
    }
}
