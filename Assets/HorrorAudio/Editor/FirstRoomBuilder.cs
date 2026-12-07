using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorAudio.Editor
{
    public static class FirstRoomBuilder
    {
        public const string ScenePath = "Assets/HorrorAudio/Scenes/FirstRoom.unity";
        const string Materials = "Assets/HorrorAudio/Materials";
        [MenuItem("Horror Audio/Apri prima stanza")]
        public static void Open()
        {
            if (!File.Exists(ScenePath)) Create();
            else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("Horror Audio/Crea prima stanza")]
        public static void Create()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play prima di creare la scena.");
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/HorrorAudio/Scenes");
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.13f, 0.17f, 0.19f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.025f, 0.045f, 0.05f);
            RenderSettings.fogDensity = 0.025f;
            var concrete = Mat("Concrete", new Color(0.19f, 0.23f, 0.24f));
            var floor = Mat("Floor", new Color(0.09f, 0.12f, 0.13f));
            var metal = Mat("Metal", new Color(0.11f, 0.15f, 0.17f), 0.65f);
            var amber = Mat("Amber", new Color(0.9f, 0.4f, 0.09f), 0, new Color(1.4f, 0.38f, 0.04f));
            var pale = Mat("Pale", new Color(0.65f, 0.72f, 0.69f));
            var red = Mat("Signal", new Color(0.85f, 0.14f, 0.05f), 0, new Color(1.6f, 0.12f, 0.03f));
            var room = new GameObject("01 - Sala tecnica").transform;
            Box("Pavimento", new Vector3(0, -0.15f, 2), new Vector3(12, .3f, 18), floor, room);
            Box("Parete ovest", new Vector3(-6, 1.8f, 0), new Vector3(.3f, 3.6f, 14), concrete, room);
            Box("Parete est", new Vector3(6, 1.8f, 0), new Vector3(.3f, 3.6f, 14), concrete, room);
            Box("Parete ingresso", new Vector3(0, 1.8f, -7), new Vector3(12, 3.6f, .3f), concrete, room);
            Box("Soffitto", new Vector3(0, 3.65f, 0), new Vector3(12, .2f, 14), concrete, room);
            Box("Uscita sinistra", new Vector3(-3.6f, 1.8f, 6), new Vector3(4.8f, 3.6f, .35f), concrete, room);
            Box("Uscita destra", new Vector3(3.6f, 1.8f, 6), new Vector3(4.8f, 3.6f, .35f), concrete, room);
            Box("Architrave", new Vector3(0, 3.35f, 6), new Vector3(2.4f, .5f, .4f), metal, room);
            var door = Box("Porta alimentazione", new Vector3(0, 1.5f, 6), new Vector3(2.35f, 3, .22f), metal, room);
            for (int i = 0; i < 5; i++)
                Box("Rilievo porta " + i, new Vector3(0, .5f + i * .48f, 5.86f), new Vector3(2.15f, .04f, .03f), concrete, door.transform);
            Box("Corridoio ovest", new Vector3(-1.4f, 1.8f, 8.5f), new Vector3(.3f, 3.6f, 5), concrete, room);
            Box("Corridoio est", new Vector3(1.4f, 1.8f, 8.5f), new Vector3(.3f, 3.6f, 5), concrete, room);
            Box("Corridoio fondo", new Vector3(0, 1.8f, 11), new Vector3(3.1f, 3.6f, .3f), concrete, room);
            // Low machinery leaves sight lines readable and paths around both sides.
            Box("Macchinario centrale", new Vector3(.7f, .65f, .4f), new Vector3(2, 1.3f, 2.2f), metal, room);
            for (int i = 0; i < 3; i++)
                Box("Scaffale tecnico " + i, new Vector3(5.3f, .9f, -1 + i * 1.7f), new Vector3(.8f, 1.8f, 1.2f), metal, room);
            for (int i = 0; i < 7; i++)
            {
                Box("Giunto pavimento " + i, new Vector3(0, .008f, -5.5f + i * 1.7f), new Vector3(11.6f, .012f, .022f), concrete, room);
                Box("Profilo parete " + i, new Vector3(-5.81f, 1.7f, -5.5f + i * 1.7f), new Vector3(.05f, 3.4f, .07f), metal, room);
            }
            var deviceObject = Box("Dispositivo sonoro", new Vector3(-3.8f, .9f, 2.8f), new Vector3(.9f, 1.8f, .7f), metal, room);
            var device = deviceObject.AddComponent<DeviceBeacon>();
            var indicator = Box("Indicatore", new Vector3(-3.8f, 1.45f, 2.435f), new Vector3(.55f, .16f, .04f), red, deviceObject.transform);
            device.indicator = indicator.GetComponent<Renderer>();
            Box("Pannello", new Vector3(-3.8f, 1.05f, 2.435f), new Vector3(.6f, .35f, .04f), concrete, deviceObject.transform);
            Label("ALIMENTAZIONE\nUNITA 01", new Vector3(-3.8f, 1.08f, 2.4f), 0.018f, pale.color, deviceObject.transform);
            Box("Lampada ovest", new Vector3(-5.78f, 2.8f, -.4f), new Vector3(.07f, .12f, 2.2f), amber, room);
            Box("Lampada est", new Vector3(5.78f, 2.8f, 2.5f), new Vector3(.07f, .12f, 2.2f), amber, room);
            Lamp("Luce ovest", new Vector3(-4.3f, 2.7f, -.5f), new Color(1, .63f, .33f), 3, 10, room);
            Lamp("Luce est", new Vector3(4, 2.7f, 2.4f), new Color(.45f, .7f, .8f), 2.5f, 10, room);
            Lamp("Luce ingresso", new Vector3(0, 2.8f, -4.8f), new Color(.5f, .7f, .75f), 1.7f, 8, room);
            var exitLight = Lamp("Luce uscita", new Vector3(0, 2.8f, 5.4f), new Color(.85f, .2f, .05f), 2, 7, room);
            Label("USCITA", new Vector3(0, 3.12f, 5.76f), .045f, new Color(.7f, .85f, .77f), room);
            var playerObject = new GameObject("Giocatore");
            playerObject.transform.position = new Vector3(0, .05f, -5);
            var controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.radius = .3f; controller.center = new Vector3(0, .9f, 0);
            controller.stepOffset = .25f;
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(playerObject.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.62f, 0);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 72; camera.nearClipPlane = .05f; camera.farClipPlane = 60;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = RenderSettings.fogColor;
            cameraObject.AddComponent<FMODUnity.StudioListener>();
            var player = playerObject.AddComponent<FirstRoomPlayer>(); player.view = cameraObject.transform;
            var game = new GameObject("Prima stanza - obiettivo").AddComponent<FirstRoomGame>();
            game.player = player; game.view = camera; game.device = device; game.door = door.transform; game.exitLight = exitLight;
            EditorSceneManager.SaveScene(scene, ScenePath);
            var oldScenes = EditorBuildSettings.scenes;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var old in oldScenes) if (old.path != ScenePath) scenes.Add(old);
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("HORROR_AUDIO_FIRST_ROOM_CREATED " + ScenePath);
            Validate();
        }
        public static void Polish()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play");
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>())
                light.shadows = light.name == "Luce ovest" ? LightShadows.Soft : LightShadows.None;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Plugins/FMOD/Resources/FMODStudioSettings.asset"))
            {
                if (!(asset is FMODUnity.PlatformPlayInEditor)) continue;
                var serialized = new SerializedObject(asset);
                serialized.FindProperty("Properties.Overlay.Value").intValue = 0;
                serialized.FindProperty("Properties.Overlay.HasValue").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }
        internal static Material Mat(string name, Color color, float metallic = 0, Color emission = default)
        {
            string path = Materials + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = name; mat.color = color; mat.SetFloat("_Metallic", metallic); mat.SetFloat("_Smoothness", .28f);
            if (emission.maxColorComponent > 0) { mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", emission); }
            AssetDatabase.CreateAsset(mat, path); return mat;
        }
        internal static GameObject Box(string name, Vector3 position, Vector3 scale, Material mat, Transform parent)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
            box.transform.position = position; box.transform.localScale = scale;
            box.transform.SetParent(parent, true); box.GetComponent<Renderer>().sharedMaterial = mat;
            return box;
        }
        internal static Light Lamp(string name, Vector3 position, Color color, float intensity, float range, Transform parent)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent); obj.transform.position = position;
            var light = obj.AddComponent<Light>(); light.type = LightType.Point; light.color = color;
            light.intensity = intensity; light.range = range; light.shadows = LightShadows.Soft; return light;
        }
        internal static void Label(string text, Vector3 position, float size, Color color, Transform parent)
        {
            var obj = new GameObject(text); obj.transform.SetParent(parent); obj.transform.position = position;
            var label = obj.AddComponent<TextMesh>(); label.text = text; label.characterSize = size;
            label.fontSize = 64; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = color;
        }
        [MenuItem("Horror Audio/Verifica prima stanza")]
        public static void Validate()
        {
            if (UnityEngine.Object.FindObjectsByType<FirstRoomGame>().Length != 1) throw new Exception("Obiettivo stanza assente o duplicato");
            var game = UnityEngine.Object.FindAnyObjectByType<FirstRoomGame>();
            if (!game.player || !game.view || !game.device || !game.door || !game.exitLight) throw new Exception("Riferimenti incompleti");
            if (!game.view.GetComponent<FMODUnity.StudioListener>()) throw new Exception("Listener FMOD assente");
            if (UnityEngine.Object.FindObjectsByType<AudioListener>().Length > 0) throw new Exception("Listener Unity inatteso");
            Directory.CreateDirectory("Automation");
            File.WriteAllText("Automation/validation.txt", "PASS: scena, controller, dispositivo, porta, riferimenti e listener FMOD.\nAudio runtime e ascolto ancora da verificare.\n");
            Debug.Log("HORROR_AUDIO_SCENE_VALIDATION_PASS");
        }
    }
}
