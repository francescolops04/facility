using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    public static class FacilitySmoke
    {
        const string Key="FacilitySmoke";
        static double next,deadline;
        static int index;
        static FMOD.DSP meter;
        static float peak;
        static bool verifyService;
        static FMOD.DSP checkpointGuide,checkpointAir,checkpointPower;
        static float checkpointSignalRms,checkpointBedRms;
        static double checkpointSettled;
        static FacilitySmoke(){EditorApplication.update+=Tick;}
        public static void Start()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play prima del collaudo");
            FacilityBuilder.Open();
            SessionState.SetString(Key+"Report",DateTime.Now.ToString("O")+"\n");
            SessionState.SetInt(Key,1);File.WriteAllText("Automation/facility-smoke.txt","RUNNING\n");
            EditorApplication.isPlaying=true;
        }
        static void Check(bool ok,string label)
        {
            if(!ok)throw new Exception(label);
            SessionState.SetString(Key+"Report",SessionState.GetString(Key+"Report","")+"PASS "+label+"\n");
        }
        static void Place(FacilityGame game,Vector3 position,Vector3 target)
        {
            var cc=game.player.GetComponent<CharacterController>();cc.enabled=false;game.player.transform.position=position;cc.enabled=true;
            game.view.transform.LookAt(target);Physics.SyncTransforms();
        }
        static Vector3 Approach(DeviceBeacon device){return device.transform.TransformPoint(new Vector3(0,.05f,-1.65f));}
        static void ListenFromApproach(FacilityGame game)
        {
            if (verifyService)
            {
                Listen(game);
                SessionState.SetInt(Key,3);
                return;
            }
            var device = game.devices[index];
            Vector3 position;
            switch (index)
            {
                case 0: position = new Vector3(0,.05f,-2); break;     // Starting control room.
                case 1: position = new Vector3(0,.05f,5.25f); break; // Just beyond the pump door.
                default: position = new Vector3(4.7f,.05f,0); break; // Generator entrance.
            }
            Place(game,position,device.SourceTransform.position);
            FMODUnity.RuntimeManager.StudioSystem.flushCommands();
            checkpointGuide = OutputMeter(device.AudioEvent);
            checkpointAir = OutputMeter("event:/ambience-air");
            checkpointPower = OutputMeter("event:/ambience-power");
            checkpointSignalRms = checkpointBedRms = 0;
            checkpointSettled = EditorApplication.timeSinceStartup + 1.4;
            next = checkpointSettled + 8.2;
            SessionState.SetInt(Key,10);
        }

        static FMOD.DSP OutputMeter(string path)
        {
            FMODUnity.RuntimeManager.StudioSystem.getEvent(path,out var description);
            description.getInstanceList(out var voices);
            if (voices.Length != 1 || voices[0].getChannelGroup(out var group) != FMOD.RESULT.OK ||
                group.getDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD,out var output) != FMOD.RESULT.OK ||
                output.setMeteringEnabled(false,true) != FMOD.RESULT.OK)
                throw new Exception("Mixer di uscita non disponibile: " + path);
            return output;
        }

        static float OutputRms(FMOD.DSP output)
        {
            if (output.getMeteringInfo(IntPtr.Zero,out var info) != FMOD.RESULT.OK || info.numchannels == 0) return 0f;
            float power = 0;
            for (int i = 0; i < info.numchannels; i++) power += info.rmslevel[i] * info.rmslevel[i];
            return Mathf.Sqrt(power/info.numchannels);
        }

        static void Listen(FacilityGame game)
        {
            if (index == 2)
            {
                var fuse = game.spareFuse.position;
                Place(game, new Vector3(fuse.x,.05f,fuse.z-1.25f), game.fuseSignalOrigin.position);
            }
            else
                Place(game,Approach(game.devices[index]),game.devices[index].transform.position+Vector3.up*1.1f);
            FMODUnity.RuntimeManager.StudioSystem.flushCommands();
            FMODUnity.RuntimeManager.StudioSystem.getEvent(game.devices[index].AudioEvent,out var description);
            description.getInstanceList(out var voices);
            if(voices.Length!=1 || voices[0].getChannelGroup(out var group)!=FMOD.RESULT.OK || group.getDSP(FMOD.CHANNELCONTROL_DSP_INDEX.FADER,out meter)!=FMOD.RESULT.OK)
                throw new Exception("Mixer del segnale non disponibile");
            meter.setMeteringEnabled(false,true);
            peak=0;next=EditorApplication.timeSinceStartup+8.5;
        }
        static void Tick()
        {
            int stage=SessionState.GetInt(Key,0);
            if(stage==0 || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();if(!game)return;
                game.player.frozen=true;game.player.Capture(false);Application.runInBackground=true;
                if(stage==1)
                {
                    game.TestMode=true;
                    game.Choose(false);
                    game.DismissControls();
                    deadline=EditorApplication.timeSinceStartup+120;index=0;verifyService=false;
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var group);group.getDSP(0,out meter);meter.setMeteringEnabled(false,true);
                    next=EditorApplication.timeSinceStartup+1;SessionState.SetInt(Key,2);return;
                }
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Collaudo oltre 120 secondi");
                if(meter.hasHandle())
                {
                    meter.getMeteringInfo(IntPtr.Zero,out FMOD.DSP_METERING_INFO info);
                    for(int i=0;i<info.numchannels;i++)peak=Mathf.Max(peak,info.peaklevel[i]);
                }
                if (stage == 10 && EditorApplication.timeSinceStartup >= checkpointSettled)
                {
                    checkpointSignalRms = Mathf.Max(checkpointSignalRms,OutputRms(checkpointGuide));
                    float air = OutputRms(checkpointAir), power = OutputRms(checkpointPower);
                    checkpointBedRms = Mathf.Max(checkpointBedRms,Mathf.Sqrt(air*air+power*power));
                }
                if(EditorApplication.timeSinceStartup<next)return;
                if (stage == 10)
                {
                    string checkpoint = new[] {"sala iniziale","ingresso pompe","ingresso generatore"}[index];
                    Check(checkpointSignalRms > .007f && checkpointSignalRms > checkpointBedRms*.72f,
                        FormattableString.Invariant($"Segnale udibile da {checkpoint}: guida {checkpointSignalRms:F4} RMS, fondo {checkpointBedRms:F4} RMS"));
                    Listen(game);SessionState.SetInt(Key,3);return;
                }
                if(stage==2)
                {
                    Check(game.ActivatedCount==0 && !game.Completed,"Inizio con zero sistemi attivi");
                    Check(game.entryGates[0].FullyOpen && !game.entryGates[1].IsOpen && !game.entryGates[2].IsOpen && !game.exitGate.IsOpen,"Accessi iniziali corretti");
                    Check(!RouteExists(game,Approach(game.devices[1])) && !RouteExists(game,Approach(game.devices[2])),"I reparti bloccati non sono raggiungibili");
                    Check(!RouteExists(game,new Vector3(0,.05f,-7)),"Uscita fisicamente bloccata");
                    Check(game.SelectedExitRoute == FacilityGame.ExitRoute.None && !game.serviceEntry.IsOpen &&
                        !game.serviceJunction.IsOpen && !RouteExists(game,new Vector3(6.5f,.05f,-6.5f)),
                        "Passaggio di servizio fisicamente bloccato all’inizio");
                    Place(game,Approach(game.devices[1]),game.devices[1].transform.position+Vector3.up*1.1f);
                    Check(!game.TryActivate() && game.ActivatedCount==0,"Dispositivo fuori sequenza non attivabile");
                    Check(RouteExists(game,new Vector3(-6,0,-8)), "Officina raggiungibile dalla guardiola");
                    Check(RouteExists(game,Approach(game.devices[0]), true), "Ventilazione raggiungibile passando per officina con accesso diretto escluso");
                    Check(RouteExists(game,Approach(game.devices[0])),"Percorso fisico al primo dispositivo libero");
                    var ventApproach = VentServiceApproach(game);
                    Check(RouteExists(game,ventApproach),"Nicchia filtro raggiungibile");
                    Place(game,ventApproach,game.ventHatch.position);
                    Check(!game.TryServiceVent(),"Lo sportello richiede la turbina in moto");
                    ListenFromApproach(game);return;
                }
                if(stage==3)
                {
                    var d=game.devices[index];
                    Check(d.AudioReady,"Segnale "+(index+1)+" inizializzato: "+d.AudioIssue);
                    Check(d.SignalActive,"Segnale "+(index+1)+" attivo");
                    Check(peak>0.00001f,"Segnale "+(index+1)+" udibile al mixer dedicato dopo un ciclo, picco "+peak.ToString("G4"));
                    for(int j=0;j<3;j++)Check(game.devices[j].SignalActive==(j==index),"Stato emettitore "+(j+1)+" durante fase "+(index+1));
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(d.AudioEvent,out var description);description.getInstanceList(out var instances);
                    Check(instances.Length==1,"Una sola istanza FMOD del segnale "+(index+1));
                    instances[0].getPlaybackState(out var state);Check(state==FMOD.Studio.PLAYBACK_STATE.PLAYING,"Loop "+(index+1)+" ancora attivo");
                    instances[0].get3DAttributes(out var attributes);
                    Check(Vector3.Distance(new Vector3(attributes.position.x,attributes.position.y,attributes.position.z),d.SourceTransform.position)<.02f,"Origine 3D corretta per segnale "+(index+1));
                    if (index == 2)
                    {
                        Check(d.SourceTransform == game.fuseSignalOrigin && d.Obstructed() && d.Occlusion > .95f,
                            "Sportello chiuso: segnale nel deposito e occlusione completa");
                        instances[0].getParameterByName("Occlusion", out var occlusion, out _);
                        Check(occlusion > .95f, "FMOD riceve l’occlusione dello sportello chiuso");
                        Check(!game.TryTakeFuse(), "Lo sportello chiuso impedisce di prendere il fusibile");
                        Check(game.TryOpenFuseCabinet(), "Lo sportello si apre mirando e interagendo");
                        next=EditorApplication.timeSinceStartup+2;SessionState.SetInt(Key,7);return;
                    }
                    Place(game,Approach(d),Approach(d)-d.transform.forward*3+Vector3.up*1.5f);
                    Check(!game.TryActivate(),"Nessuna interazione senza mira nella fase "+(index+1));
                    Place(game,Approach(d),d.transform.position+Vector3.up*1.1f);
                    if (index == 0)
                    {
                        var turbine = Array.Find(UnityEngine.Object.FindObjectsByType<PlantMachine>(FindObjectsSortMode.None),
                            machine => machine.device == d);
                        Check(turbine != null, "Turbina collegata al quadro");
                        Check(!game.TryActivate(), "Turbina: una pressione breve non avvia il motore");
                        Check(!game.AdvanceVentilation(true,.4f), "Turbina: attesa durante l’avvio");
                        turbine.UpdateLoop(.4f);
                        Check(turbine.ReadLoop(out var lowVolume,out var lowPitch) && lowVolume > 0,
                            "Il loop del motore parte prima del ripristino");
                        Check(!game.AdvanceVentilation(true,.4f), "La carica parziale non completa il ripristino");
                        turbine.UpdateLoop(.4f);
                        Check(turbine.ReadLoop(out var highVolume,out var highPitch) && highVolume > lowVolume && highPitch > lowPitch,
                            "Intensità e pitch crescono con la carica");
                        game.AdvanceVentilation(false,0);
                        turbine.UpdateLoop(.1f);
                        Check(turbine.ReadLoop(out var fadingVolume,out var fallingPitch) && fadingVolume < highVolume && fallingPitch < highPitch,
                            "Al rilascio intensità e pitch scendono");
                        turbine.UpdateLoop(1);
                        Check(!turbine.ReadLoop(out _,out _), "Dopo l’arresto il loop si ferma");
                        Check(!game.AdvanceVentilation(true,.9f), "Turbina: rilascio azzera la carica");
                        Check(game.AdvanceVentilation(true,.9f), "Turbina: avvio tenendo premuto E");
                        turbine.UpdateLoop(3);
                        Check(turbine.ReadLoop(out var fullVolume,out var fullPitch) && fullVolume > highVolume && fullPitch >= .99f,
                            "Turbina a regime: loop stabile");
                        Check(game.TurbineStarted && game.ActivatedCount == 0 && !game.entryGates[1].Ajar && !game.entryGates[1].IsOpen,
                            "Avviare la turbina non sblocca le pompe con il filtro ostruito");
                        Check(d.SourceTransform == game.ventFaultOrigin && game.ventFaultLight.activeSelf,
                            "Il guasto sposta il segnale alla nicchia e accende la spia ambra");
                        Check(!game.TryActivate(),"Il quadro non può saltare la riparazione");
                        Place(game,VentServiceApproach(game),game.ventHatch.position);
                        Check(game.TryServiceVent() && game.VentHatchOpen && game.ventFilter.gameObject.activeSelf,
                            "Lo sportello si apre lasciando il filtro nella nicchia");
                        Check(!game.TryServiceVent(),"Il filtro resta protetto durante l'apertura");
                        next = EditorApplication.timeSinceStartup + .7f;
                        SessionState.SetInt(Key,9);
                        return;
                    }
                    else
                    {
                        Check(game.pumpControls && game.pumpValveWheels.Length == 2, "Due valvole nel reparto pompe");
                        Check(!game.TryActivate(), "Pressione alta: quadro pompe bloccato");
                        int correct = d.transform.position.x < 0 ? 0 : 1;
                        UseValve(game,1-correct);
                        Check(!game.PumpPressureReleased && game.DisplayedPumpPressure >= .99f,
                            "Valvola errata: pressione alta e riparazione incompleta");
                        Place(game,Approach(d),d.transform.position+Vector3.up*1.1f);
                        Check(!game.TryActivate(), "Valvola errata: quadro ancora bloccato");
                        UseValve(game,correct);
                        Check(game.PumpPressureReleased,"Valvola corretta: scarico avviato");
                        next = EditorApplication.timeSinceStartup + .7f;
                        SessionState.SetInt(Key,8);
                        return;
                    }
                }
                if (stage == 9)
                {
                    Place(game,VentServiceApproach(game),game.ventFilter.position);
                    Check(game.TryServiceVent() && !game.ventFilter.gameObject.activeSelf,
                        "Il filtro ostruito si rimuove dalla nicchia aperta");
                    Check(game.ActivatedCount == 1 && game.entryGates[1].Ajar &&
                        game.ventClearLight.activeSelf && !game.ventFaultLight.activeSelf,
                        "Ventilazione ripristinata: spia verde e accesso alle pompe");
                    Check(!game.TryServiceVent(),"Il filtro non si può rimuovere due volte");
                    CheckActivation(game);
                    return;
                }
                if (stage == 8)
                {
                    Check(game.DisplayedPumpPressure < .05f,"Manometri: lancette scese dopo lo scarico");
                    var pump = game.devices[1];
                    Place(game,Approach(pump),pump.transform.position+Vector3.up*1.1f);
                    Check(game.TryActivate(),"Quadro pompe utilizzabile dopo lo scarico");
                    CheckActivation(game);
                    return;
                }
                if(stage==7)
                {
                    var d=game.devices[2];
                    Check(game.FuseCabinetOpen && !d.Obstructed() && d.Occlusion < .05f,
                        "Sportello aperto: il segnale non è più occluso nella stessa posizione");
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(d.AudioEvent,out var beacon);
                    beacon.getInstanceList(out var voices);
                    Check(voices.Length==1 && voices[0].getParameterByName("Occlusion",out var occlusion,out _) == FMOD.RESULT.OK &&
                        occlusion < .05f, "FMOD riceve il parametro di passaggio libero");
                    Place(game,Approach(d),d.transform.position+Vector3.up*1.1f);
                    Check(!game.TryActivate(), "Generatore: il quadro richiede il fusibile");
                    var fuse=game.spareFuse.position;
                    var approach=new Vector3(fuse.x,.05f,fuse.z-1.25f);
                    Check(RouteExists(game, approach), "Ricambio raggiungibile attraverso il deposito");
                    Place(game,approach,fuse);
                    Check(game.TryTakeFuse() && game.HasFuse, "Ricambio raccolto mirando e interagendo");
                    Check(!game.TryTakeFuse(), "Ricambio raccolto una volta");
                    Check(d.SourceTransform != game.fuseSignalOrigin, "Dopo la raccolta il segnale torna al quadro");
                    Place(game,Approach(d),d.transform.position+Vector3.up*1.1f);
                    Check(game.TryActivate(), "Attivazione generatore");
                    Check(game.installedFuse.activeInHierarchy, "Fusibile visibile nel quadro");
                    Check(!game.exitGate.IsOpen && !game.serviceEntry.IsOpen && !game.serviceJunction.IsOpen &&
                        !RouteExists(game,new Vector3(0,.05f,-8.8f)), "Generatore attivo: nessuna uscita prima della scelta");
                    Check(!game.TrySelectExitRoute(),"La scelta richiede di mirare a un interruttore");
                    var selected = verifyService ? game.serviceRouteSwitch : game.mainRouteSwitch;
                    var other = verifyService ? game.mainRouteSwitch : game.serviceRouteSwitch;
                    AimAtExitSwitch(game,selected);
                    Check(game.TrySelectExitRoute() && game.SelectedExitRoute ==
                        (verifyService ? FacilityGame.ExitRoute.Service : FacilityGame.ExitRoute.Main),
                        "L’interruttore seleziona il percorso atteso");
                    AimAtExitSwitch(game,other);
                    Check(!game.TrySelectExitRoute(),"La corrente non può alimentare entrambi i percorsi");
                    if (!verifyService)
                        Check(game.exitGuideLights[0].activeSelf && !game.exitGuideLights[1].activeSelf &&
                            !game.exitGuideLights[2].activeSelf,"Il percorso principale accende le luci in sequenza");
                    CheckActivation(game);
                    return;
                }
                if(stage==4)
                {
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(game.devices[index].AudioEvent,out var previous);previous.getInstanceList(out var instances);
                    foreach(var instance in instances){instance.getPlaybackState(out var state);Check(state==FMOD.Studio.PLAYBACK_STATE.STOPPED,"Segnale precedente fermato");}
                    if(index<2)
                    {
                        if (index == 0) Check(Quaternion.Angle(game.ventAirVane.localRotation,Quaternion.Euler(-53,0,0)) < 1f,
                            "L'aumento del flusso apre l'aletta della griglia");
                        if (index==0 && !game.entryGates[1].IsOpen) { Check(game.entryGates[1].Ajar,"Porta pompe socchiusa"); game.entryGates[1].Open(); next=EditorApplication.timeSinceStartup+3; return; }
                        Check(game.entryGates[index+1].FullyOpen,"Accesso successivo completamente aperto");
                        Check(RouteExists(game,Approach(game.devices[index+1])),"Percorso fisico al sistema successivo libero");
                        Check(!game.exitGate.IsOpen,"Uscita resta bloccata prima del terzo sistema");
                        index++;ListenFromApproach(game);return;
                    }
                    if (verifyService)
                    {
                        Check(game.serviceEntry.FullyOpen && game.serviceJunction.FullyOpen && !game.exitGate.IsOpen &&
                            game.serviceRouteIndicator.activeSelf && !game.mainRouteIndicator.activeSelf,
                            "Servizio: si aprono le due serrande di servizio e resta chiuso l’ingresso principale");
                        Check(RouteExists(game,new Vector3(6.5f,.05f,-6.5f)), "La scorciatoia è percorribile");
                        Check(Array.TrueForAll(game.exitGuideLights,light => !light.activeSelf),"Nel percorso di servizio restano spente le luci verdi");
                    }
                    else
                    {
                        Check(game.exitGate.FullyOpen && !game.serviceEntry.IsOpen && !game.serviceJunction.IsOpen &&
                            game.mainRouteIndicator.activeSelf && !game.serviceRouteIndicator.activeSelf,
                            "Principale: si apre l’uscita illuminata e resta chiuso il passaggio di servizio");
                        Check(!RouteExists(game,new Vector3(6.5f,.05f,-6.5f)), "Il percorso principale non apre la scorciatoia");
                        Check(Array.TrueForAll(game.exitGuideLights,light => light.activeSelf),"Tutte le luci di esodo si accendono");
                    }
                    Check(RouteExists(game,new Vector3(0,.05f,-8.8f)), "Il percorso aperto raggiunge l’uscita");
                    Place(game,new Vector3(0,.05f,-7.5f),new Vector3(0,1.6f,-9));
                    next=EditorApplication.timeSinceStartup+.4;SessionState.SetInt(Key,11);return;
                }
                if (stage == 11)
                {
                    Check(!game.Completed,"Il raccordo non conclude la partita prima del fondo del corridoio");
                    Place(game,new Vector3(0,.05f,-8.8f),new Vector3(0,1.6f,-9.6f));
                    next=EditorApplication.timeSinceStartup+.4;SessionState.SetInt(Key,5);return;
                }
                if(stage==5)
                {
                    Check(game.Completed && game.Screen == FacilityGame.ScreenState.Complete,
                        "Attraversamento uscita apre la schermata finale");
                    game.Restart();next=EditorApplication.timeSinceStartup+2;SessionState.SetInt(Key,6);return;
                }
                if(stage==6)
                {
                    Check(game.ActivatedCount==0 && !game.Completed && !game.HasFuse && !game.FuseCabinetOpen && game.spareFuse.gameObject.activeInHierarchy && !game.installedFuse.activeInHierarchy,"Riavvio azzera progressione, fusibile e finale");
                    Check(!game.TurbineStarted && !game.VentHatchOpen && game.ventFilter.gameObject.activeSelf &&
                        !game.ventFaultLight.activeSelf && !game.ventClearLight.activeSelf,
                        "Riavvio ripristina filtro, sportello e spie");
                    Check(!game.PumpPressureReleased && game.DisplayedPumpPressure >= .99f &&
                        Array.TrueForAll(game.exitGuideLights,light => !light.activeSelf),
                        "Riavvio ripristina pressione e spegne le luci di esodo");
                    if(FacilitySoundscape.Current!=null)
                    {
                        Check(FacilitySoundscape.Current.Ready && string.IsNullOrEmpty(FacilitySoundscape.Current.Issue),"Paesaggio sonoro riparte dopo il riavvio");
                        foreach(string path in new[]{"event:/ambience-air","event:/ambience-power"})
                        {
                            FMODUnity.RuntimeManager.StudioSystem.getEvent(path,out var description);description.getInstanceCount(out int n);
                            Check(n==1,"Nessun duplicato dopo riavvio: "+path);
                        }
                    }
                    Check(game.devices[0].SignalActive && !game.devices[1].SignalActive && !game.devices[2].SignalActive,"Riavvio ripristina solo il primo segnale");
                    Check(game.entryGates[0].FullyOpen && !game.entryGates[1].IsOpen && !game.exitGate.IsOpen &&
                        !game.serviceEntry.IsOpen && !game.serviceJunction.IsOpen && !game.mainRouteIndicator.activeSelf &&
                        !game.serviceRouteIndicator.activeSelf && game.SelectedExitRoute == FacilityGame.ExitRoute.None,
                        "Riavvio ripristina entrambi i percorsi e azzera la scelta");
                    if (verifyService) { Finish(true); return; }
                    verifyService=true;index=0;deadline=EditorApplication.timeSinceStartup+120;
                    next=EditorApplication.timeSinceStartup+.4;SessionState.SetInt(Key,2);return;
                }
            }
            catch(Exception e)
            {
                SessionState.SetString(Key+"Report",SessionState.GetString(Key+"Report","")+"FAIL "+e+"\n");Finish(false);Debug.LogException(e);
            }
        }
        internal static Vector3 VentServiceApproach(FacilityGame game) =>
            game.ventHatch.parent.position + new Vector3(.15f,.05f-game.ventHatch.parent.position.y,-1.2f);

        static void UseValve(FacilityGame game,int index)
        {
            var wheel = game.pumpValveWheels[index];
            var position = new Vector3(index == 0 ? -2.35f : 2.35f,.05f,wheel.position.z);
            Check(RouteExists(game,position),"Valvola raggiungibile nel ramo " + index);
            Place(game,position,wheel.position);
            Check(game.TryTurnPumpValve(),"Interazione con la valvola del ramo " + index);
        }

        static void AimAtExitSwitch(FacilityGame game,Transform panel)
        {
            var approach = panel.position - panel.forward*.92f;
            approach.y = .05f;
            Check(RouteExists(game,approach),"Interruttore raggiungibile " + panel.name);
            Place(game,approach,panel.position);
        }

        static void CheckActivation(FacilityGame game)
        {
            Check(game.ActivatedCount==index+1,"Progressione aggiornata");
            Check(!game.TryActivate(),"Nessun doppio conteggio del sistema "+(index+1));
            next=EditorApplication.timeSinceStartup+3;
            SessionState.SetInt(Key,4);
        }

        // Flood-fill a physical clearance grid using actual scene colliders and floor support.
        // This catches sealed doorways or disconnected rooms that a teleport-only test would miss.
        static bool RouteExists(FacilityGame game,Vector3 target,bool excludeDirect=false)
        {
            Vector2Int start=Vector2Int.zero,end=new Vector2Int(Mathf.RoundToInt(target.x*2),Mathf.RoundToInt(target.z*2));
            var queue=new Queue<Vector2Int>();var seen=new HashSet<Vector2Int>();queue.Enqueue(start);seen.Add(start);
            Vector2Int[] directions={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            var own=game.player.GetComponent<CharacterController>();
            while(queue.Count>0)
            {
                var p=queue.Dequeue();if(p==end)return true;
                foreach(var dir in directions)
                {
                    var n=p+dir;if(n.x < -27 || n.x > 27 || n.y < -24 || n.y > 27 || !seen.Add(n))continue;
                    var pos=new Vector3(n.x*.5f,0,n.y*.5f);
                    if(excludeDirect && Mathf.Abs(pos.x+4)<.51f && Mathf.Abs(pos.z)<4)continue;
                    if(!Physics.Raycast(pos+Vector3.up*.15f,Vector3.down,.3f))continue;
                    bool blocked=false;
                    foreach(var c in Physics.OverlapCapsule(pos+Vector3.up*.4f,pos+Vector3.up*1.5f,.31f,~0,QueryTriggerInteraction.Ignore))if(c!=own){blocked=true;break;}
                    if(!blocked)queue.Enqueue(n);
                }
            }
            return false;
        }
        static void Finish(bool success)
        {
            SessionState.SetInt(Key,0);meter.clearHandle();
            File.WriteAllText("Automation/facility-smoke.txt",(success?"SUCCESS\n":"FAILED\n")+SessionState.GetString(Key+"Report",""));EditorApplication.isPlaying=false;
        }
    }
}
