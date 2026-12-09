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
            var device = game.devices[index];
            Vector3 position;
            switch (index)
            {
                case 0: position = new Vector3(0,.05f,-2); break;     // Starting control room.
                case 1: position = new Vector3(0,.05f,5.25f); break; // Just beyond the pump door.
                default: position = new Vector3(4.7f,.05f,0); break; // Generator entrance.
            }
            BeginCheckpoint(game,device,position,10);
        }

        static void BeginCheckpoint(FacilityGame game,DeviceBeacon device,Vector3 position,int stage)
        {
            Place(game,position,device.SourceTransform.position);
            FMODUnity.RuntimeManager.StudioSystem.flushCommands();
            checkpointGuide = OutputMeter(device.AudioEvent);
            checkpointAir = OutputMeter("event:/ambience-air");
            checkpointPower = OutputMeter("event:/ambience-power");
            checkpointSignalRms = checkpointBedRms = 0;
            checkpointSettled = EditorApplication.timeSinceStartup + 1.4;
            next = checkpointSettled + 8.2;
            SessionState.SetInt(Key,stage);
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
                    deadline=EditorApplication.timeSinceStartup+120;index=0;
                    FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var group);group.getDSP(0,out meter);meter.setMeteringEnabled(false,true);
                    next=EditorApplication.timeSinceStartup+1;SessionState.SetInt(Key,2);return;
                }
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("Collaudo oltre 120 secondi");
                if(meter.hasHandle())
                {
                    meter.getMeteringInfo(IntPtr.Zero,out FMOD.DSP_METERING_INFO info);
                    for(int i=0;i<info.numchannels;i++)peak=Mathf.Max(peak,info.peaklevel[i]);
                }
                if ((stage == 10 || stage == 12) && EditorApplication.timeSinceStartup >= checkpointSettled)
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
                if (stage == 12)
                {
                    Check(checkpointSignalRms > .007f && checkpointSignalRms > checkpointBedRms*.72f,
                        FormattableString.Invariant($"Guasto udibile all’ingresso dell’officina: guida {checkpointSignalRms:F4} RMS, fondo {checkpointBedRms:F4} RMS"));
                    var device = game.devices[0];
                    FMODUnity.RuntimeManager.StudioSystem.getEvent(device.AudioEvent,out var beacon);
                    beacon.getInstanceList(out var voices);
                    Check(voices.Length == 1 && voices[0].get3DAttributes(out var attributes) == FMOD.RESULT.OK &&
                        Vector3.Distance(new Vector3(attributes.position.x,attributes.position.y,attributes.position.z),
                            game.ventFaultOrigin.position) < .02f,"FMOD rende il suono del guasto dalla nicchia in officina");
                    Place(game,VentServiceApproach(game),game.ventHatch.position);
                    Check(game.TryServiceVent() && game.VentHatchOpen && game.ventFilter.gameObject.activeSelf,
                        "Lo sportello in officina si apre lasciando il filtro nella nicchia");
                    Check(!game.TryServiceVent(),"Il filtro resta protetto durante l'apertura");
                    next = EditorApplication.timeSinceStartup + .7f;
                    SessionState.SetInt(Key,9);
                    return;
                }
                if(stage==2)
                {
                    Check(game.ActivatedCount==0 && !game.Completed,"Inizio con zero sistemi attivi");
                    Check(game.CurrentObjective()=="Find the ventilation control.","Obiettivo iniziale in inglese");
                    Check(!FacilitySoundscape.Current.FinaleMusicPlaying && !FacilitySoundscape.Current.BlackoutCuePlaying,
                        "Audio del finale inattivo all’avvio");
                    Place(game,Approach(game.devices[0]),game.devices[0].transform.position+Vector3.up*1.1f);
                    Check(game.InteractionHint()=="Hold E to start the turbine.","Comando inglese accanto al mirino");
                    Check(GameObject.Find("Postazione radio"),"Il blocco del disimpegno è una postazione radio");
                    var elbow = GameObject.Find("Gomito curvo");
                    Check(elbow && elbow.GetComponent<MeshFilter>().sharedMesh.vertexCount>300 &&
                        elbow.GetComponent<MeshRenderer>().bounds.max.z>3.85f && !GameObject.Find("Plenum del varco"),
                        "Gomito continuo raccordato alla parete");

                    Check(game.entryGates[0].FullyOpen && !game.entryGates[1].IsOpen && !game.entryGates[2].IsOpen && !game.exitGate.IsOpen,"Accessi iniziali corretti");
                    Check(!RouteExists(game,Approach(game.devices[1])) && !RouteExists(game,Approach(game.devices[2])),"I reparti bloccati non sono raggiungibili");
                    Check(!RouteExists(game,new Vector3(0,.05f,-7)),"Uscita fisicamente bloccata");
                    Place(game,Approach(game.devices[1]),game.devices[1].transform.position+Vector3.up*1.1f);
                    Check(!game.TryActivate() && game.ActivatedCount==0,"Dispositivo fuori sequenza non attivabile");
                    Check(RouteExists(game,new Vector3(-6f,0,-8.5f)), "Officina raggiungibile dalla guardiola");
                    CheckRoomFinishes(game);
                    CheckWorkshopRoutes(game);
                    if (GameObject.Find(FacilityLabyrinthLayout.RootName))
                        CheckVentilationLabyrinth(game);
                    Check(RouteExists(game,Approach(game.devices[0]), true), "Ventilazione raggiungibile passando per officina con accesso diretto escluso");
                    Check(RouteExists(game,Approach(game.devices[0])),"Percorso fisico al primo dispositivo libero");
                    var ventApproach = VentServiceApproach(game);
                    Check(game.ventHatch.position.z < -8f && game.ventFaultOrigin.position.z < -8f &&
                        RouteExists(game,ventApproach,true,Approach(game.devices[0])),
                        "La nicchia è sul fondo dell’officina e si raggiunge dalla ventilazione passando per l’officina");
                    Check(UnityEngine.Object.FindObjectsByType<PowerGate>(FindObjectsSortMode.None).Length == 4,
                        "Tre accessi ai reparti e una sola uscita");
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
                        Check(!game.exitPresence || !game.exitPresence.Active,"Nessuna presenza durante la ventilazione");
                        Check(game.TurbineStarted && game.ActivatedCount == 0 && !game.entryGates[1].Ajar && !game.entryGates[1].IsOpen,
                            "Avviare la turbina non sblocca le pompe con il filtro ostruito");
                        Check(d.SourceTransform == game.ventFaultOrigin && game.ventFaultLight.activeSelf,
                            "Il guasto sposta il segnale alla nicchia e accende la spia ambra");
                        Check(!game.TryActivate(),"Il quadro non può saltare la riparazione");
                        Check(Vector3.Distance(game.view.transform.position,game.ventHatch.position) > game.interactionDistance &&
                            !game.TryServiceVent(),"Il filtro non si può aprire dal quadro della turbina");
                        BeginCheckpoint(game,d,new Vector3(-9.60f,.05f,-5.35f),12);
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
                    Check(game.exitGuideLights.Length == 3 && game.exitGuideLights[0].activeSelf &&
                        !game.exitGuideLights[1].activeSelf && !game.exitGuideLights[2].activeSelf,
                        "Il generatore accende la prima luce di esodo e avvia la sequenza");
                    Check(game.Blackout && game.emergencyLighting.activeSelf &&
                        RenderSettings.ambientLight.maxColorComponent < .02f && RenderSettings.ambientIntensity < .07f &&
                        game.emergencyLighting.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile
                            .TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var darkness) &&
                        Mathf.Approximately(darkness.postExposure.value, FacilityGame.BlackoutExposure) &&
                        Array.TrueForAll(game.mainsLights,light => !light.enabled) &&
                        Array.TrueForAll(game.emergencyLighting.GetComponentsInChildren<Light>(), light => light.intensity <= .7f) &&
                        game.exitPresence.Active,"Blackout effettivo con soli segnalatori deboli e presenza attiva");
                    Check(game.CurrentObjective()=="Follow the emergency lights to the exit.","Obiettivo del finale nel blackout");
                    Check(FacilitySoundscape.Current.BlackoutCuePlaying && FacilitySoundscape.Current.FinaleMusicPlaying &&
                        FacilitySoundscape.Current.FinaleMusicLevel<.01f,"Stacco elettrico al blackout e ingresso graduale della musica");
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
                        if (index == 1 && GameObject.Find(FacilityLabyrinthLayout.RootName))
                            CheckGeneratorLabyrinth(game);
                        index++;ListenFromApproach(game);return;
                    }
                    Check(game.exitGate.FullyOpen && RouteExists(game,game.finalExitZone.bounds.center),
                        "Uscita finale raggiungibile dopo tre attivazioni");
                    var audio=FacilitySoundscape.Current;
                    Check(audio.FinaleMusicPlaying && audio.FinaleMusicLevel>.05f &&
                        audio.FinaleMusicLevel<=FacilitySoundscape.FinaleMusicVolume,
                        "Sottofondo in loop a volume contenuto durante la fuga");
                    CheckLoadingAlternatives(game);
                    Check(Array.TrueForAll(game.exitGuideLights,light => light.activeSelf),"Tutte le luci di esodo si accendono");
                    Check(!game.Completed,"Tre attivazioni da sole non completano la partita");
                    Place(game,new Vector3(0,.05f,-7),new Vector3(0,1.6f,-9));
                    next=EditorApplication.timeSinceStartup+.45;SessionState.SetInt(Key,15);return;
                }
                if (stage == 15)
                {
                    Check(!game.Completed,"Il vecchio corridoio non conclude il gioco prima dell’area di carico");
                    CheckFinaleStealth(game);
                    next=EditorApplication.timeSinceStartup+1.2;SessionState.SetInt(Key,17);return;
                }
                if(stage==5)
                {
                    Check(game.Completed && game.Screen == FacilityGame.ScreenState.Complete,
                        "Attraversamento uscita apre la schermata finale");
                    Check(!FacilitySoundscape.Current.FinaleMusicPlaying,"Il sottofondo si ferma all’uscita");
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
                    Check(game.entryGates[0].FullyOpen && !game.entryGates[1].IsOpen && !game.exitGate.IsOpen,"Riavvio ripristina accessi e uscita");
                    Check(!game.Blackout && !game.emergencyLighting.activeSelf && !game.exitPresence.Active &&
                        Array.Exists(game.mainsLights,light=>light.enabled),
                        "Ricomincia ripristina le luci principali e disattiva la presenza");
                    Finish(true);return;
                }
                if (stage == 17)
                {
                    Check(game.Screen == FacilityGame.ScreenState.Playing && game.exitPresence.ReactionWindow,
                        "Il primo rumore avvisa e lascia tempo per reagire");
                    Check(FacilitySoundscape.Current.FinaleMusicPlaying &&
                        FacilitySoundscape.Current.FinaleMusicLevel<FacilitySoundscape.FinaleMusicVolume*.65f,
                        "Il sottofondo lascia spazio agli avvisi sonori della presenza");
                    Place(game,new Vector3(0,.05f,-7),new Vector3(0,1.6f,-9));
                    next=EditorApplication.timeSinceStartup+5.4;SessionState.SetInt(Key,18);return;
                }
                if (stage == 18)
                {
                    Check(game.Screen == FacilityGame.ScreenState.Playing && !game.exitPresence.Investigating,
                        "Allontanarsi dal rumore interrompe la ricerca senza perdere");
                    CheckFinaleStealth(game);
                    next=EditorApplication.timeSinceStartup+4.2;SessionState.SetInt(Key,13);return;
                }
                if (stage == 13)
                {
                    Check(game.Screen == FacilityGame.ScreenState.Failed && !game.Completed,
                        "La presenza segue il rumore e fa perdere quando raggiunge il giocatore");
                    Check(!FacilitySoundscape.Current.FinaleMusicPlaying,"Il sottofondo si ferma alla sconfitta");
                    game.RetryExit();
                    next=EditorApplication.timeSinceStartup+1.9;SessionState.SetInt(Key,14);return;
                }
                if (stage == 14)
                {
                    Check(game.Screen == FacilityGame.ScreenState.Playing && game.Blackout && game.exitPresence.Active &&
                        !game.exitPresence.Investigating && game.ActivatedCount == game.devices.Length &&
                        Vector3.Distance(game.player.transform.position,Approach(game.devices[2])) < .08f &&
                        !game.ventFilter.gameObject.activeSelf && game.installedFuse.activeSelf && !game.player.Crouching,
                        "Riprova riparte dal generatore con riparazioni già completate e blackout attivo");
                    Check(FacilitySoundscape.Current.FinaleMusicPlaying && !FacilitySoundscape.Current.BlackoutCuePlaying,
                        "Il tentativo riprende la musica senza ripetere lo stacco elettrico");
                    var exitPoint = game.finalExitZone.bounds.center;
                    exitPoint.y = .05f;
                    Check(RouteExists(game,exitPoint),"Il percorso resta aperto dopo il tentativo");
                    Place(game,exitPoint,exitPoint+Vector3.back);
                    next=EditorApplication.timeSinceStartup+.5;SessionState.SetInt(Key,5);return;
                }
            }
            catch(Exception e)
            {
                SessionState.SetString(Key+"Report",SessionState.GetString(Key+"Report","")+"FAIL "+e+"\n");Finish(false);Debug.LogException(e);
            }
        }
        internal static Vector3 VentServiceApproach(FacilityGame game)
        {
            var mount = game.ventHatch.parent;
            var at = mount.position - mount.forward*1.25f + mount.right*.15f;
            at.y = .05f;
            return at;
        }

        static void CheckFinaleStealth(FacilityGame game)
        {
            deadline=EditorApplication.timeSinceStartup+25;
            var presence = game.exitPresence;
            var agent = presence.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Check(presence.Active && agent.isOnNavMesh && agent.Warp(FacilityPresence.SpawnPoint),
                "Presenza attivata sulla rete dell’area di carico");

            var at = new Vector3(11.15f,.05f,-12.52f);
            Place(game,at,FacilityPresence.SpawnPoint+Vector3.up*1.3f);
            var player = game.player;
            var controller = player.GetComponent<CharacterController>();
            float standing = controller.height, eye = game.view.transform.localPosition.y;
            player.SetCrouch(true);
            player.Advance(Vector2.zero,.4f);
            Check(player.Crouching && controller.height < standing && game.view.transform.localPosition.y < eye-.4f &&
                !player.Running && player.FootstepVolume < .35f,"Crouch: sagoma, visuale e volume dei passi più bassi");
            Check(FacilitySoundscape.Current.PlayFootstep() && !presence.Investigating,
                "Un passo accovacciato nello stesso punto non attira la presenza");
            player.SetCrouch(false);
            player.Advance(Vector2.zero,.4f);
            Check(!player.Crouching && Mathf.Approximately(controller.height,standing),"Il rilascio rialza la sagoma in spazio libero");
            Check(FacilityPresence.HearingDistance(false,true,true) > FacilityPresence.HearingDistance(false,true,false),
                "La corsa sulla griglia si sente da più lontano");
            Check(FacilitySoundscape.Current.PlayFootstep() && presence.Investigating &&
                Vector3.Distance(presence.NoiseTarget,game.player.transform.position)<.02f,
                "Il passo in piedi attira la presenza verso il punto del rumore");
        }

        static void UseValve(FacilityGame game,int index)
        {
            var wheel = game.pumpValveWheels[index];
            var position = new Vector3(index == 0 ? -2.35f : 2.35f,.05f,wheel.position.z);
            Check(RouteExists(game,position),"Valvola raggiungibile nel ramo " + index);
            Place(game,position,wheel.position);
            Check(game.TryTurnPumpValve(),"Interazione con la valvola del ramo " + index);
        }

        static void CheckActivation(FacilityGame game)
        {
            Check(game.ActivatedCount==index+1,"Progressione aggiornata");
            Check(!game.TryActivate(),"Nessun doppio conteggio del sistema "+(index+1));
            next=EditorApplication.timeSinceStartup+3;
            SessionState.SetInt(Key,4);
        }

        static void CheckRoomFinishes(FacilityGame game)
        {
            var wall = game.entryGates[0].transform.Find("Parete sinistra").GetComponent<BoxCollider>();
            Check(wall.enabled && wall.gameObject.activeInHierarchy && wall.bounds.size.y >= 3.59f &&
                !GameObject.Find("Montante finestra"),"Parete piena tra guardiola e ventilazione");
            var rotor = GameObject.Find("Rotore Ventilazione");
            var housing = GameObject.Find("Incasso turbina");
            var block = GameObject.Find("Ventilatore").GetComponent<BoxCollider>().bounds;
            var flange = housing.transform.Find("Flangia turbina").GetComponent<MeshRenderer>().bounds;
            Check(rotor.transform.localScale.x < .6f && flange.min.y > block.min.y &&
                flange.max.y < block.max.y && flange.min.x < block.max.x &&
                !GameObject.Find("Griglia ventola"),"Ventola compatta integrata nel basamento");
            const string materials="Assets/HorrorAudio/Materials/";
            var concrete = AssetDatabase.LoadAssetAtPath<Material>(materials+"Floor.mat");
            var plate = AssetDatabase.LoadAssetAtPath<Material>(materials+"Lamiera officina.mat");
            var grate = AssetDatabase.LoadAssetAtPath<Material>(materials+"Griglia pavimento.mat");
            var floors = new List<Bounds>();
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.name != "Pavimento" && renderer.name != "Pavimento officina") continue;
                string room = renderer.transform.parent.name;
                Material expected = room=="02 - Pompe" ? grate :
                    room=="Officina di manutenzione" || room=="Area di carico" ? plate : concrete;
                Check(expected && renderer.sharedMaterial==expected,"Superficie corretta in "+room);
                floors.Add(renderer.bounds);
            }
            Check(floors.Count==9 && !GameObject.Find("Linea di sicurezza") && !GameObject.Find("Giunto") &&
                !GameObject.Find("Listello grigliato") && !GameObject.Find("Listello passerella"),
                "Nessuna striscia o listello decorativo sui pavimenti");
            for (int i=0;i<floors.Count;i++)
                for (int j=i+1;j<floors.Count;j++)
                {
                    var first=floors[i];
                    var second=floors[j];
                    float width=Mathf.Min(first.max.x,second.max.x)-Mathf.Max(first.min.x,second.min.x);
                    float depth=Mathf.Min(first.max.z,second.max.z)-Mathf.Max(first.min.z,second.min.z);
                    if (width>.001f && depth>.001f)
                        throw new Exception("Due pavimenti si sovrappongono alle soglie.");
                }
            Check(true,"Soglie dei pavimenti senza superfici sovrapposte");

            var cabinet = GameObject.Find("Armadio convertitori").GetComponent<BoxCollider>().bounds;
            var separator = GameObject.Find("Separatore filtri").GetComponent<BoxCollider>().bounds;
            Check(cabinet.max.x < separator.min.x,"Armadio e separatore distanziati in officina");
            var soundscape = FacilitySoundscape.Current;
            CheckGrating(soundscape.workshopGrate);
            CheckGrating(soundscape.loadingGrate);
            Check(soundscape.SurfaceAt(new Vector3(0,0,0))==FacilitySoundscape.FootstepSurface.Concrete &&
                soundscape.SurfaceAt(new Vector3(0,0,8))==FacilitySoundscape.FootstepSurface.Grate &&
                soundscape.SurfaceAt(new Vector3(-6,0,-8))==FacilitySoundscape.FootstepSurface.Plate,
                "Timbro dei passi coerente con cemento, griglia e lamiera");

            void CheckGrating(BoxCollider zone)
            {
                var finish=zone.transform.Find("Griglia a filo pavimento");
                Check(zone.isTrigger && finish && finish.GetComponent<MeshRenderer>().sharedMaterial==grate &&
                    !finish.GetComponent<Collider>() &&
                    soundscape.SurfaceAt(zone.bounds.center)==FacilitySoundscape.FootstepSurface.Grate,
                    "Passerella visibile e timbro grigliato nella stessa zona");
            }
        }

        static void CheckWorkshopRoutes(FacilityGame game)
        {
            var workshop = Rect.MinMaxRect(-12.85f,-11.85f,-1.55f,-4.15f);
            var fromVent = new Vector3(-9.95f,0,-4.75f);
            var towardPumps = new Vector3(-2.65f,0,-4.75f);
            var alcove = new Vector3(-6f,0,-8.5f);
            bool InsideWorkshop(Vector3 p) => workshop.Contains(new Vector2(p.x,p.z));
            bool CrossesMiddle(Vector3 p) => Mathf.Abs(p.x+6.5f) < .26f;

            float shortcut = RouteDistance(game,towardPumps,false,fromVent,
                p => InsideWorkshop(p) && (!CrossesMiddle(p) || p.z > -6.10f));
            float detour = RouteDistance(game,towardPumps,false,fromVent,
                p => InsideWorkshop(p) && (!CrossesMiddle(p) || p.z < -7.75f));
            Check(shortcut > 0 && detour >= shortcut+2f,
                FormattableString.Invariant($"Vie distinte fino alla sala controllo: griglia {shortcut:F1} m, giro {detour:F1} m"));
            Check(RouteDistance(game,alcove,false,fromVent,p => InsideWorkshop(p) &&
                (!CrossesMiddle(p) || p.z < -7.75f)) > 0,"Nicchia raggiungibile dalla via lunga");
            Check(RouteDistance(game,towardPumps,false,fromVent,p => InsideWorkshop(p) &&
                (!CrossesMiddle(p) || (p.z >= -7.73f && p.z <= -6.10f))) < 0,
                "I macchinari impediscono di attraversare direttamente il centro");

            var soundscape = FacilitySoundscape.Current;
            Check(soundscape && soundscape.workshopGrate &&
                soundscape.UsesGrateSurface(new Vector3(-6.5f,0,-5.15f)) &&
                !soundscape.UsesGrateSurface(alcove), "La passerella usa il timbro della griglia e la nicchia quello della lamiera");
        }

        static void CheckLoadingAlternatives(FacilityGame game)
        {
            var approach = new Vector3(0,0,-10.50f);
            var exit = game.finalExitZone.bounds.center;
            bool InLoading(Vector3 p) => p.z < -10.15f && p.x > -1.32f && p.x < 12.72f;
            bool CrossesNorthRow(Vector3 p) => Mathf.Abs(p.z+12.5f)<.26f;
            var middle = RouteDistance(game,exit,false,approach,
                p => InLoading(p) && (!CrossesNorthRow(p) || (p.x > 3.74f && p.x < 4.77f)));
            var east = RouteDistance(game,exit,false,approach,
                p => InLoading(p) && (!CrossesNorthRow(p) || p.x > 9.35f));
            Check(middle >= 20f && east >= 25f,
                FormattableString.Invariant($"Due vie nel labirinto di carico: corsia centrale {middle:F1} m, giro est {east:F1} m"));

            var shipping = new Vector3(11.13f,0,-14.02f);
            var towardDeadEnd = RouteDistance(game,exit,false,shipping,p => InLoading(p) &&
                (Mathf.Abs(p.z+15.5f)>.26f || p.x > 10.3f));
            Check(towardDeadEnd < 0 && RouteDistance(game,exit,false,shipping,InLoading) > 0,
                "Il lato sbagliato finisce al banco spedizioni e obbliga a tornare al bivio");
        }

        static void CheckVentilationLabyrinth(FacilityGame game)
        {
            Check(!GameObject.Find("Galleria di ispezione") && GameObject.Find("Ovest esterno") &&
                GameObject.Find("Raccordo condotta al varco"),
                "Ventilazione senza stanzetta posteriore e condotta raccordata al varco");
            Check(UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0,
                "Nessuna scritta nella scena");
            var entry = new Vector3(-4.5f,0,0);
            var controller = RouteDistance(game,Approach(game.devices[0]),false,entry,
                p => p.x < -4.15f && p.z > -3.85f && p.z < 3.85f);
            Check(controller >= 6f,FormattableString.Invariant($"Il quadro della turbina si raggiunge passando accanto agli impianti ({controller:F1} m)"));
        }

        static void CheckGeneratorLabyrinth(FacilityGame game)
        {
            var from = new Vector3(4.5f,0,0);
            var to = Approach(game.devices[2]);
            bool InsideGenerator(Vector3 p) => p.x > 4.1f && p.z > -3.76f && p.z < 3.76f;
            float approach = RouteDistance(game,to,false,from,InsideGenerator);
            Check(approach >= 13f,FormattableString.Invariant($"Il quadro è oltre la sala trasformatori ampliata ({approach:F1} m)"));
            float north = RouteDistance(game,to,false,from,p => InsideGenerator(p) &&
                (Mathf.Abs(p.x-16.5f)>.26f || p.z>1.30f));
            float south = RouteDistance(game,to,false,from,p => InsideGenerator(p) &&
                (Mathf.Abs(p.x-16.5f)>.26f || p.z< -1.30f));
            Check(north > 0 && south > 0,"Due percorsi praticabili intorno ai trasformatori");
        }

        // Flood-fill a physical clearance grid using actual scene colliders and floor support.
        // This catches sealed doorways or disconnected rooms that a teleport-only test would miss.
        static bool RouteExists(FacilityGame game,Vector3 target,bool excludeDirect=false,Vector3? origin=null) =>
            RouteDistance(game,target,excludeDirect,origin ?? Vector3.zero) >= 0;

        static float RouteDistance(FacilityGame game,Vector3 target,bool excludeDirect,Vector3 from,
            Func<Vector3,bool> allowed=null)
        {
            var start = new Vector2Int(Mathf.RoundToInt(from.x*2),Mathf.RoundToInt(from.z*2));
            var end = new Vector2Int(Mathf.RoundToInt(target.x*2),Mathf.RoundToInt(target.z*2));
            var queue=new Queue<(Vector2Int point,int steps)>();
            var seen=new HashSet<Vector2Int>();
            queue.Enqueue((start,0));seen.Add(start);
            Vector2Int[] directions={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
            var own=game.player.GetComponent<CharacterController>();
            while(queue.Count>0)
            {
                var (p,steps)=queue.Dequeue();if(p==end)return steps*.5f;
                foreach(var dir in directions)
                {
                    var n=p+dir;if(n.x < -29 || n.x > 42 || n.y < -45 || n.y > 27 || !seen.Add(n))continue;
                    var pos=new Vector3(n.x*.5f,0,n.y*.5f);
                    if (allowed != null && !allowed(pos)) continue;
                    if(excludeDirect && Mathf.Abs(pos.x+4)<.51f && Mathf.Abs(pos.z)<4)continue;
                    if(!Physics.Raycast(pos+Vector3.up*.15f,Vector3.down,.3f))continue;
                    bool blocked=false;
                    foreach(var c in Physics.OverlapCapsule(pos+Vector3.up*.4f,pos+Vector3.up*1.5f,.31f,~0,QueryTriggerInteraction.Ignore))if(c!=own){blocked=true;break;}
                    if(!blocked)queue.Enqueue((n,steps+1));
                }
            }
            return -1f;
        }
        static void Finish(bool success)
        {
            SessionState.SetInt(Key,0);meter.clearHandle();
            File.WriteAllText("Automation/facility-smoke.txt",(success?"SUCCESS\n":"FAILED\n")+SessionState.GetString(Key+"Report",""));EditorApplication.isPlaying=false;
        }
    }
}
