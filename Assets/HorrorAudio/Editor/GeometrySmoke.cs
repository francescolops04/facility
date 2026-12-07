using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HorrorAudio.Editor
{
    [InitializeOnLoad]
    static class GeometrySmoke
    {
        const string StateKey="GeometrySmoke";
        static double next,deadline;
        static string report;
        static GeometrySmoke(){EditorApplication.update+=Tick;}
        public static void Start()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play");
            FacilityBuilder.Open();report=DateTime.Now.ToString("O")+"\n";
            SessionState.SetInt(StateKey,1);File.WriteAllText("Automation/geometry-smoke.txt","RUNNING\n");EditorApplication.isPlaying=true;
        }
        static void Check(bool value,string label){if(!value)throw new Exception(label);report+="PASS "+label+"\n";}
        static bool Blocked(PowerGate gate,float x)
        {
            Vector3 bottom=gate.transform.TransformPoint(new Vector3(x,.35f,-.6f));
            return Physics.CapsuleCast(bottom,bottom+Vector3.up*1.1f,.29f,gate.transform.forward,1.2f,~0,QueryTriggerInteraction.Ignore);
        }
        static void Tick()
        {
            int stage=SessionState.GetInt(StateKey,0);
            if(stage==0 || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
            try
            {
                var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();if(!game || game.study==null)return;
                game.TestMode=true;Application.runInBackground=true;
                if(stage==1)
                {
                    deadline=EditorApplication.timeSinceStartup+20;game.Choose(false);game.DismissControls();
                    game.player.frozen=true;game.player.Capture(false);
                    Check(!Blocked(game.entryGates[0],0),"Ventilazione inizialmente aperta e attraversabile");
                    foreach(var gate in new[]{game.entryGates[1],game.entryGates[2],game.exitGate})Check(Blocked(gate,0),"Porta chiusa blocca il corpo: "+gate.name);
                    game.entryGates[1].Crack();next=EditorApplication.timeSinceStartup+1.4;SessionState.SetInt(StateKey,2);return;
                }
                if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException();
                if(EditorApplication.timeSinceStartup<next)return;
                if(stage==2)
                {
                    Check(game.entryGates[1].Ajar && !game.entryGates[1].FullyOpen && Blocked(game.entryGates[1],0),"Pompe socchiusa consente ascolto ma non il passaggio del corpo");
                    foreach(var gate in UnityEngine.Object.FindObjectsByType<PowerGate>(FindObjectsSortMode.None))gate.Open(false);
                    next=EditorApplication.timeSinceStartup+2.6;SessionState.SetInt(StateKey,3);return;
                }
                if(stage==3)
                {
                    foreach(var gate in UnityEngine.Object.FindObjectsByType<PowerGate>(FindObjectsSortMode.None))
                    {
                        Check(gate.FullyOpen,"Corsa completa: "+gate.name);
                        foreach(float x in new[]{-.85f,0,.85f})Check(!Blocked(gate,x),"Passaggio libero x="+x+": "+gate.name);
                    }
                    Finish(true);
                }
            }
            catch(Exception error){report+="FAIL "+error+"\n";Finish(false);}
        }
        static void Finish(bool success)
        {
            SessionState.SetInt(StateKey,0);File.WriteAllText("Automation/geometry-smoke.txt",(success?"SUCCESS\n":"FAILED\n")+report);EditorApplication.isPlaying=false;
        }
    }
}
