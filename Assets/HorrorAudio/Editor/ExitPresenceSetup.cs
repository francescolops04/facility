using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace HorrorAudio.Editor
{
    static class ExitPresenceSetup
    {
        const string NavAsset = "Assets/HorrorAudio/Scenes/LoadingNavigation.asset";

        [MenuItem("Horror Audio/Configura presenza all’uscita")]
        public static void Install()
        {
            FacilityLabyrinthLayout.Install();
            var game = Object.FindAnyObjectByType<FacilityGame>();
            if (!game) throw new InvalidOperationException("Facility non aperta.");
            var old = GameObject.Find("Presenza officina");
            if (old) Object.DestroyImmediate(old);
            const string oldAsset = "Assets/HorrorAudio/Scenes/WorkshopNavigation.asset";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(oldAsset) && !AssetDatabase.LoadAssetAtPath<NavMeshData>(NavAsset))
            {
                string error = AssetDatabase.MoveAsset(oldAsset,NavAsset);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }

            var loading = FacilityLabyrinthLayout.LoadingRoom;
            var bounds = new Bounds(new Vector3(loading.center.x,1.06f,loading.center.y),
                new Vector3(loading.width+.05f,2.62f,loading.height+.03f));
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds,~0,NavMeshCollectGeometry.PhysicsColliders,0,
                new List<NavMeshBuildMarkup>(),sources);
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentHeight = 1.65f;
            settings.agentRadius = .28f;
            settings.agentClimb = .20f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = .06f;
            var navigation = NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if (!navigation) throw new InvalidOperationException("Rete di navigazione dell’area di carico non generata.");
            navigation.name = "Navigazione area di carico";
            AssetDatabase.CreateAsset(navigation,NavAsset);
            AssetDatabase.SaveAssets();

            var presence = game.exitPresence;
            if (!presence)
            {
                var root = new GameObject("Presenza all’uscita");
                root.transform.position = FacilityPresence.SpawnPoint;
                var agent = root.AddComponent<NavMeshAgent>();
                agent.agentTypeID = settings.agentTypeID;
                agent.radius = settings.agentRadius;
                agent.height = settings.agentHeight;
                agent.acceleration = 8f;
                agent.angularSpeed = 360f;
                agent.stoppingDistance = .12f;
                agent.enabled = false;
                presence = root.AddComponent<FacilityPresence>();
                presence.game = game;
                presence.body = CreateBody(root.transform);
                game.exitPresence = presence;
            }
            presence.transform.position = FacilityPresence.SpawnPoint;
            presence.navigation = navigation;
            EditorUtility.SetDirty(presence);
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            if (!EditorSceneManager.SaveScene(game.gameObject.scene))
                throw new InvalidOperationException("Salvataggio presenza fallito.");
        }

        static GameObject CreateBody(Transform parent)
        {
            var body = new GameObject("Sagoma");
            body.transform.SetParent(parent,false);
            var steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/HorrorAudio/Materials/Metal.mat");
            var red = AssetDatabase.LoadAssetAtPath<Material>("Assets/HorrorAudio/Materials/Signal.mat");
            Piece("Torace",new Vector3(0,1.19f,0),new Vector3(.38f,.51f,.28f),steel);
            Piece("Testa",new Vector3(0,1.62f,0),new Vector3(.22f,.27f,.24f),steel);
            Piece("Spia visiera",new Vector3(0,1.64f,.124f),new Vector3(.09f,.018f,.018f),red);
            foreach (int side in new[] {-1,1})
            {
                Piece("Braccio",new Vector3(side*.244f,1.09f,0),new Vector3(.10f,.58f,.135f),steel);
                Piece("Gamba",new Vector3(side*.115f,.51f,0),new Vector3(.13f,.90f,.17f),steel);
            }
            body.SetActive(false);
            return body;

            void Piece(string name,Vector3 position,Vector3 scale,Material material)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name = name;
                part.transform.SetParent(body.transform,false);
                part.transform.localPosition = position;
                part.transform.localScale = scale;
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }
        }
    }
}
