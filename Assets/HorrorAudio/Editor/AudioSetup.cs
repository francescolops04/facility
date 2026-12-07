using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class AudioSetup
    {
        [MenuItem("Horror Audio/Configura sound design")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play");
            var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
            if(!game)throw new InvalidOperationException("Aprire Facility");
            var director=UnityEngine.Object.FindAnyObjectByType<FacilitySoundscape>();
            if(!director)director=new GameObject("Paesaggio sonoro").AddComponent<FacilitySoundscape>();
            director.game=game;director.player=game.player;
            foreach(var d in game.devices){d.useSimpleOcclusion=true;d.activationAudio=true;d.listener=game.view.transform;EditorUtility.SetDirty(d);}
            foreach(var gate in game.entryGates){gate.openingAudio="event:/gate-open";EditorUtility.SetDirty(gate);}
            game.exitGate.openingAudio="event:/gate-open";EditorUtility.SetDirty(game.exitGate);EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
            File.WriteAllText("Automation/audio-setup.txt","PASS: paesaggio sonoro, passi, feedback porte/dispositivi e occlusione configurati nella scena Facility.\n");
        }
    }
}
