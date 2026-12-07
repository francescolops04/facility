using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static HorrorAudio.Editor.FirstRoomBuilder;

namespace HorrorAudio.Editor
{
    public static class FacilityBuilder
    {
        public const string ScenePath = "Assets/HorrorAudio/Scenes/Facility.unity";
        static Material wall, floor, metal, amber, red, pale;
        [MenuItem("Horror Audio/Apri livello completo")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play");
            if (!File.Exists(ScenePath)) Create();
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Horror Audio/Crea livello completo")]
        public static void Create()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play");
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            wall = Mat("Concrete", new Color(.19f, .23f, .24f));
            floor = Mat("Floor", new Color(.09f, .12f, .13f));
            metal = Mat("Metal", new Color(.11f, .15f, .17f), .65f);
            amber = Mat("Amber", new Color(.9f, .4f, .09f), 0, new Color(1.4f, .38f, .04f));
            red = Mat("Signal", new Color(.85f, .14f, .05f), 0, new Color(1.6f, .12f, .03f));
            pale = Mat("Pale", new Color(.65f, .72f, .69f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.095f, .12f, .14f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.025f, .04f, .045f); RenderSettings.fogDensity = .032f;
            var hub = Room("00 - Sala controllo", Vector3.zero, 8, 8, new Color(.4f, .65f, .73f));
            var west = Room("01 - Ventilazione", new Vector3(-8.5f, 0, 0), 9, 8, new Color(1, .62f, .3f));
            var north = Room("02 - Pompe", new Vector3(0, 0, 8.5f), 8, 9, new Color(.3f, .65f, .8f));
            var east = Room("03 - Generatore", new Vector3(8.5f, 0, 0), 9, 8, new Color(.75f, .42f, .28f));
            var exit = Room("04 - Uscita", new Vector3(0, 0, -7), 2.8f, 6, new Color(.3f, .7f, .5f));
            Wall("Ovest esterno", new Vector3(-13, 1.8f, 0), new Vector3(.3f, 3.6f, 8), west);
            Wall("Ovest nord", new Vector3(-8.5f, 1.8f, 4), new Vector3(9, 3.6f, .3f), west);
            Wall("Ovest sud", new Vector3(-8.5f, 1.8f, -4), new Vector3(9, 3.6f, .3f), west);
            Wall("Est esterno", new Vector3(13, 1.8f, 0), new Vector3(.3f, 3.6f, 8), east);
            Wall("Est nord", new Vector3(8.5f, 1.8f, 4), new Vector3(9, 3.6f, .3f), east);
            Wall("Est sud", new Vector3(8.5f, 1.8f, -4), new Vector3(9, 3.6f, .3f), east);
            Wall("Nord esterno", new Vector3(0, 1.8f, 13), new Vector3(8, 3.6f, .3f), north);
            Wall("Nord ovest", new Vector3(-4, 1.8f, 8.5f), new Vector3(.3f, 3.6f, 9), north);
            Wall("Nord est", new Vector3(4, 1.8f, 8.5f), new Vector3(.3f, 3.6f, 9), north);
            Wall("Corridoio ovest", new Vector3(-1.4f, 1.8f, -7), new Vector3(.3f, 3.6f, 6), exit);
            Wall("Corridoio est", new Vector3(1.4f, 1.8f, -7), new Vector3(.3f, 3.6f, 6), exit);
            Wall("Corridoio fondo", new Vector3(0, 1.8f, -10), new Vector3(3.1f, 3.6f, .3f), exit);
            var gates = new PowerGate[] {
                Gate("01 / VENTILAZIONE", new Vector3(-4,0,0), -90, hub, true),
                Gate("02 / POMPE", new Vector3(0,0,4), 0, hub, false),
                Gate("03 / GENERATORE", new Vector3(4,0,0), 90, hub, false)
            };
            var exitGate = Gate("USCITA", new Vector3(0,0,-4), 180, hub, false);
            var devices = new DeviceBeacon[] {
                Device("Ventilazione", "event:/device-01-vent", new Vector3(-11.3f,0,1.8f), -90, west),
                Device("Pompe", "event:/device-02-pump", new Vector3(2.8f,0,11.45f), 0, north),
                Device("Generatore", "event:/device-03-generator", new Vector3(11.2f,0,-1.8f), 90, east)
            };
            // Machinery shapes create routes while leaving >1 m clearance around them.
            Box("Ventilatore", new Vector3(-8.7f, .85f, .1f), new Vector3(1.7f,1.7f,2.1f), metal, west);
            Box("Armadio filtri", new Vector3(-11.7f,1.2f,-2.7f), new Vector3(1.1f,2.4f,1.5f), metal, west);
            Box("Pompa centrale", new Vector3(0,1.7f,8.8f), new Vector3(3.5f,3.4f,3), metal, north);
            Box("Generatore", new Vector3(8.1f,.9f,-.4f), new Vector3(2,1.8f,2.3f), metal, east);
            Box("Cabina elettrica", new Vector3(11.5f,1.2f,2.7f), new Vector3(1.2f,2.4f,1.4f), metal, east);
            for (int i=0;i<4;i++)
            {
                Box("Tubo ventilazione " + i,new Vector3(-7.5f-i*1.1f,3.18f,3.65f),new Vector3(.65f,.22f,.22f),metal,west);
                Box("Tubo pompe " + i,new Vector3(3.65f,2.9f,6+i*1.5f),new Vector3(.22f,.22f,1.1f),metal,north);
            }
            Box("Console centrale",new Vector3(2.7f,.6f,-2.7f),new Vector3(1.4f,1.2f,.7f),metal,hub);
            var light = Lamp("Luce di servizio",new Vector3(0,2.8f,0),new Color(.45f,.7f,.8f),1.7f,9,hub);
            light.shadows=LightShadows.None;
            var playerObject=new GameObject("Giocatore"); playerObject.transform.position=new Vector3(0,.05f,-2);
            var cc=playerObject.AddComponent<CharacterController>(); cc.height=1.8f;cc.radius=.3f;cc.center=new Vector3(0,.9f,0);cc.stepOffset=.25f;
            var camObject=new GameObject("Main Camera");camObject.tag="MainCamera";camObject.transform.SetParent(playerObject.transform,false);
            camObject.transform.localPosition=new Vector3(0,1.62f,0);
            var cam=camObject.AddComponent<Camera>();cam.fieldOfView=72;cam.nearClipPlane=.05f;cam.farClipPlane=60;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=RenderSettings.fogColor;
            camObject.AddComponent<FMODUnity.StudioListener>();
            var player=playerObject.AddComponent<FirstRoomPlayer>();player.view=camObject.transform;
            var game=new GameObject("Impianto - progressione").AddComponent<FacilityGame>();
            game.player=player;game.view=cam;game.devices=devices;game.entryGates=gates;game.exitGate=exitGate;
            EditorSceneManager.SaveScene(scene,ScenePath);
            var scenes=new System.Collections.Generic.List<EditorBuildSettingsScene>{new EditorBuildSettingsScene(ScenePath,true)};
            foreach(var old in EditorBuildSettings.scenes) if(old.path!=ScenePath) scenes.Add(old);
            EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
            Refine();Validate();Debug.Log("HORROR_AUDIO_FACILITY_CREATED");
        }
        static Transform Room(string name,Vector3 center,float width,float depth,Color color)
        {
            var root=new GameObject(name).transform;
            Box("Pavimento",center+new Vector3(0,-.15f,0),new Vector3(width,.3f,depth),floor,root);
            Box("Soffitto",center+new Vector3(0,3.65f,0),new Vector3(width,.2f,depth),wall,root);
            for(float z=-depth/2+1;z<depth/2;z+=1.7f)
                Box("Giunto",center+new Vector3(0,.007f,z),new Vector3(width-.1f,.012f,.022f),wall,root);
            var lamp=Lamp("Luce reparto",center+new Vector3(0,2.9f,0),color,2.7f,10,root);lamp.shadows=LightShadows.None;
            Box("Plafoniera",center+new Vector3(0,3.5f,0),new Vector3(1.5f,.06f,.16f),amber,root);
            return root;
        }
        static void Wall(string name,Vector3 position,Vector3 size,Transform parent){ Box(name,position,size,wall,parent); }
        static GameObject LocalBox(string name,Transform parent,Vector3 position,Vector3 size,Material material)
        {
            var obj=Box(name,Vector3.zero,size,material,parent);
            obj.transform.localPosition=position;obj.transform.localRotation=Quaternion.identity;obj.transform.localScale=size;return obj;
        }
        static PowerGate Gate(string name,Vector3 position,float yaw,Transform parent,bool open)
        {
            var root=new GameObject(name);root.transform.SetParent(parent);root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,yaw,0);
            LocalBox("Parete sinistra",root.transform,new Vector3(-2.6f,1.8f,0),new Vector3(2.8f,3.6f,.3f),wall);
            LocalBox("Parete destra",root.transform,new Vector3(2.6f,1.8f,0),new Vector3(2.8f,3.6f,.3f),wall);
            LocalBox("Architrave",root.transform,new Vector3(0,3.35f,0),new Vector3(2.4f,.5f,.35f),metal);
            var panel=LocalBox("Serranda",root.transform,new Vector3(0,1.5f,0),new Vector3(2.35f,3,.22f),metal);
            for(int i=0;i<5;i++)
            {
                var ridge=LocalBox("Rilievo",root.transform,new Vector3(0,.5f+i*.48f,-.13f),new Vector3(2.15f,.04f,.03f),wall);
                ridge.transform.SetParent(panel.transform,true);
            }
            Label(name,Vector3.zero,.026f,pale.color,root.transform);
            var label=root.GetComponentInChildren<TextMesh>();label.transform.localPosition=new Vector3(0,3.13f,-.2f);label.transform.localRotation=Quaternion.identity;
            var lamp=Lamp("Stato accesso",position,new Color(.85f,.2f,.05f),1.6f,4,root.transform);lamp.transform.localPosition=new Vector3(0,2.8f,-.6f);lamp.shadows=LightShadows.None;
            var gate=root.AddComponent<PowerGate>();gate.panel=panel.transform;gate.statusLight=lamp;gate.initiallyOpen=open;GeometrySeals.FitGate(gate);return gate;
        }
        static DeviceBeacon Device(string name,string path,Vector3 position,float yaw,Transform parent)
        {
            var root=new GameObject("Dispositivo "+name);root.transform.SetParent(parent);root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,yaw,0);
            LocalBox("Corpo",root.transform,new Vector3(0,.9f,0),new Vector3(.9f,1.8f,.7f),metal);
            var indicator=LocalBox("Indicatore",root.transform,new Vector3(0,1.45f,-.365f),new Vector3(.55f,.16f,.04f),red);
            LocalBox("Pannello",root.transform,new Vector3(0,1.05f,-.365f),new Vector3(.65f,.35f,.04f),wall);
            Label(name.ToUpperInvariant(),Vector3.zero,.017f,pale.color,root.transform);
            var label=root.GetComponentInChildren<TextMesh>();label.transform.localPosition=new Vector3(0,1.05f,-.4f);label.transform.localRotation=Quaternion.identity;
            var device=root.AddComponent<DeviceBeacon>();device.audioEvent=path;device.displayName=name;device.startSilent=true;device.indicator=indicator.GetComponent<Renderer>();
            var origin=new GameObject("Origine suono").transform;origin.SetParent(root.transform,false);origin.localPosition=new Vector3(0,1.4f,0);device.soundOrigin=origin;return device;
        }
        public static void Refine()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play");
            if (!UnityEngine.Object.FindAnyObjectByType<FacilityGame>()) throw new InvalidOperationException("Aprire Facility");
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>())
            {
                var text=label.GetComponent<WorldText>();
                if (!text) text=label.gameObject.AddComponent<WorldText>();
                text.fontShader=Shader.Find("HorrorAudio/WorldText");
                EditorUtility.SetDirty(text);
            }
            UnityEngine.Object.FindAnyObjectByType<FirstRoomPlayer>().transform.rotation=Quaternion.Euler(0,-35,0);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
        public static void Validate()
        {
            var game=UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
            if(!game || !game.player || !game.view || !game.exitGate || game.devices.Length!=3 || game.entryGates.Length!=3)throw new Exception("Riferimenti livello incompleti");
            if(!game.view.GetComponent<FMODUnity.StudioListener>())throw new Exception("Listener FMOD assente");
            var paths=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<3;i++) if(!game.devices[i] || !game.entryGates[i] || !paths.Add(game.devices[i].AudioEvent) || !game.devices[i].startSilent)throw new Exception("Dispositivi o accessi non validi");
            File.WriteAllText("Automation/facility-validation.txt","PASS: tre dispositivi distinti, accessi, uscita, controller e Listener.\n");
        }
    }
}
