using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HorrorAudio.Editor.FirstRoomBuilder;

namespace HorrorAudio.Editor
{
    static class FacilityLabyrinthLayout
    {
        internal const string RootName = "Pianta tecnica";
        internal static readonly Rect TransformerRoom = Rect.MinMaxRect(13f,-3.85f,20.4f,3.85f);
        internal static readonly Rect LoadingRoom = Rect.MinMaxRect(-1.4f,-20.60f,12.85f,-10f);
        internal static readonly Rect ExitLanding = Rect.MinMaxRect(10.60f,-22.12f,12.41f,-20.60f);
        internal static readonly Rect[] AddedRooms = {TransformerRoom,LoadingRoom,ExitLanding};
        const string MaterialsPath = "Assets/HorrorAudio/Materials/";

        [MenuItem("Horror Audio/Configura pianta tecnica")]
        static void Rebuild() => Install(true);

        public static void Install(bool replaceExisting = false)
        {
            DepartmentLayout.InstallRepairs();
            var existing = GameObject.Find(RootName);
            if (existing && !replaceExisting && existing.transform.Find("Area di carico/Scaffalature di spedizione")) return;
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var layout = new GameObject(RootName).transform;
            var concrete = Load("Concrete");
            var deck = Load("Lamiera officina");
            var steel = Load("Acciaio brunito");
            var warning = Load("Ocra di sicurezza");
            var amber = Load("Amber");

            var game = UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
            if (!game) throw new InvalidOperationException("Facility non aperta.");
            GameObject.Find("01 - Ventilazione").transform.Find("Ovest esterno").gameObject.SetActive(true);
            DepartmentLayout.AttachPortalDuct();
            BuildTransformerRoom(game,layout,concrete,steel,amber);
            BuildLoading(game,layout,concrete,deck,steel,amber,warning);
            DepartmentLayout.ApplyFloorFinishes();
            DepartmentLayout.RemoveWorldLabels();

            var scene = layout.gameObject.scene;
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Salvataggio pianta tecnica fallito.");
        }

        static void BuildTransformerRoom(FacilityGame game,Transform layout,Material concrete,Material steel,Material amber)
        {
            var room = Group(layout,"Sala trasformatori");
            var east = GameObject.Find("03 - Generatore").transform;
            east.Find("Est esterno").gameObject.SetActive(false);
            AlongZ(room,"Parete est generatore sud",13f,-4f,-2.82f,concrete);
            AlongZ(room,"Parete tra generatori e trasformatori",13f,-.88f,1.02f,concrete);
            AlongZ(room,"Parete est generatore nord",13f,2.90f,4f,concrete);
            TrimOpening(room,13f,-2.82f,-.88f,steel);
            TrimOpening(room,13f,1.02f,2.90f,steel);
            AlongZ(room,"Parete est trasformatori",TransformerRoom.xMax,TransformerRoom.yMin,TransformerRoom.yMax,concrete);
            AlongX(room,"Parete nord trasformatori",13f,TransformerRoom.xMax,TransformerRoom.yMax,concrete);
            AlongX(room,"Parete sud trasformatori",13f,TransformerRoom.xMax,TransformerRoom.yMin,concrete);
            RoomSurfaces(room,TransformerRoom,concrete);

            var device = game.devices[2].transform;
            var at = new Vector3(19.25f,0,-1.78f);
            var socket = GameObject.Find("Portafusibile").transform;
            socket.position += at-device.position;
            device.position = at;
            var engine = east.Find("Generatore");
            var engineAt = new Vector3(16.80f,.9f,0);
            var shift = engineAt-engine.position;
            engine.position = engineAt;
            var workshop = GameObject.Find("Officina di manutenzione").transform;
            foreach (Transform detail in workshop)
                if (detail.name=="Rotore Generatore" || detail.name=="Aletta motore" || detail.name=="Spia generatore")
                    detail.position += shift;
            east.Find("Cabina elettrica").position = new Vector3(14.55f,1.2f,.02f);
            var paint = Load("Smalto macchine");
            Box("Armadio di commutazione",new Vector3(18.64f,1.27f,.12f),new Vector3(.95f,2.54f,1.20f),paint,room);
            Box("Copertura canalina",new Vector3(16.63f,2.35f,.04f),new Vector3(4.78f,.15f,.27f),steel,room);
            foreach (float x in new[] {14.55f,16.80f,18.64f})
                Box("Sostegno canalina",new Vector3(x,2.12f,.04f),new Vector3(.20f,.48f,.22f),steel,room);
            CeilingLight(room,new Vector3(15.1f,3.52f,-2.05f),steel,amber,new Color(.91f,.58f,.33f));
            CeilingLight(room,new Vector3(18.3f,3.52f,2.16f),steel,amber,new Color(.51f,.72f,.81f));
        }

        static void BuildLoading(FacilityGame game,Transform layout,Material concrete,Material deck,Material steel,Material amber,Material warning)
        {
            var room = Group(layout,"Area di carico");
            GameObject.Find("04 - Uscita").transform.Find("Corridoio fondo").gameObject.SetActive(false);
            RoomSurfaces(room,LoadingRoom,concrete);
            RoomSurfaces(room,ExitLanding,concrete);
            AlongX(room,"Parete nord area di carico",1.4f,LoadingRoom.xMax,LoadingRoom.yMax,concrete);
            AlongZ(room,"Parete ovest area di carico",LoadingRoom.xMin,LoadingRoom.yMin,LoadingRoom.yMax,concrete);
            AlongZ(room,"Parete est area di carico",LoadingRoom.xMax,LoadingRoom.yMin,LoadingRoom.yMax,concrete);
            AlongX(room,"Parete retro carico ovest",LoadingRoom.xMin,ExitLanding.xMin,LoadingRoom.yMin,concrete);
            AlongX(room,"Parete retro carico est",ExitLanding.xMax,LoadingRoom.xMax,LoadingRoom.yMin,concrete);
            AlongZ(room,"Parete ovest soglia",ExitLanding.xMin,ExitLanding.yMin,ExitLanding.yMax,concrete);
            AlongZ(room,"Parete est soglia",ExitLanding.xMax,ExitLanding.yMin,ExitLanding.yMax,concrete);
            AlongX(room,"Parete fondo soglia",ExitLanding.xMin,ExitLanding.xMax,ExitLanding.yMin,concrete);
            foreach (float x in new[] {ExitLanding.xMin,ExitLanding.xMax}) EndPost(room,x,LoadingRoom.yMin,steel);
            Box("Architrave uscita",new Vector3(ExitLanding.center.x,3.24f,LoadingRoom.yMin),
                new Vector3(ExitLanding.width,.72f,.31f),steel,room);

            var racks = Group(room,"Scaffalature di spedizione");
            var paint = Load("Smalto macchine");
            // Cross-aisles alternate around actual racks, pallet trains and the shipping station.
            Rack(.76f,3.36f,-12.58f);
            Rack(5.15f,8.94f,-12.58f);
            Rack(1.20f,4.76f,-15.52f);
            Rack(6.65f,12.74f,-15.52f);
            Rack(-1.28f,6.53f,-18.18f);
            Rack(8.76f,10.05f,-18.18f);
            Box("Pallet in attesa",new Vector3(9.05f,.12f,-19.67f),new Vector3(1.76f,.24f,1.30f),steel,racks);
            Box("Cassa su pallet",new Vector3(9.05f,.81f,-19.67f),new Vector3(1.62f,1.15f,1.22f),paint,racks);
            Box("Banco di spedizione",new Vector3(11.97f,.61f,-13.76f),new Vector3(1.15f,1.22f,1.11f),steel,room);
            Box("Bilancia da banco",new Vector3(11.94f,1.30f,-13.75f),new Vector3(.38f,.16f,.48f),paint,room);
            Box("Pallet vuoti",new Vector3(.13f,.29f,-19.76f),new Vector3(1.60f,.58f,1.14f),deck,room);

            var soundscape = UnityEngine.Object.FindAnyObjectByType<FacilitySoundscape>();
            soundscape.loadingGrate = DepartmentLayout.FootstepZone(room,"Passerella area di carico",
                new Vector3(2.78f,.012f,-11.03f),new Vector3(4.02f,.026f,.72f));
            EditorUtility.SetDirty(soundscape);
            CeilingLight(room,new Vector3(3.2f,3.52f,-11.2f),steel,amber,new Color(.67f,.77f,.83f));
            CeilingLight(room,new Vector3(6.5f,3.52f,-14.0f),steel,amber,new Color(.71f,.81f,.82f));
            CeilingLight(room,new Vector3(9.85f,3.52f,-17.35f),steel,amber,new Color(.71f,.81f,.82f));

            var finish = Group(room,"Soglia di fine");
            finish.position = new Vector3(ExitLanding.center.x,1f,-21.44f);
            var zone = finish.gameObject.AddComponent<BoxCollider>();
            zone.size = new Vector3(1.39f,2.15f,1.10f);
            zone.isTrigger = true;
            game.finalExitZone = zone;

            var emergency = Group(layout,"Illuminazione di emergenza");
            var green = Load("Verde esodo");
            foreach (var at in new[]
            {
                new Vector3(17.80f,3.52f,-2.18f),new Vector3(13.13f,3.52f,-1.90f),
                new Vector3(8.13f,3.52f,-2.05f),new Vector3(4.40f,3.52f,0),
                new Vector3(.52f,3.52f,-2.32f),new Vector3(0,3.52f,-9.6f)
            })
            {
                Detail(emergency,"Supporto emergenza",at,new Vector3(.52f,.09f,.18f),steel);
                Detail(emergency,"Diffusore emergenza",at+Vector3.down*.050f,new Vector3(.31f,.033f,.085f),amber);
                var light = Lamp("Luce d’emergenza",at+Vector3.down*.56f,new Color(.84f,.42f,.18f),.30f,3.65f,emergency);
                light.shadows = LightShadows.None;
            }

            // Light pools are low, sparse and separated by genuinely unlit aisles.
            Beacon(new Vector3(.16f,.08f,-11.04f),green,.34f);
            Beacon(new Vector3(4.19f,.08f,-12.42f),green,.25f);
            Beacon(new Vector3(5.70f,.08f,-15.01f),green,.28f);
            Beacon(new Vector3(10.86f,.08f,-16.53f),green,.30f);
            Beacon(new Vector3(11.39f,.08f,-19.64f),green,.32f);
            Beacon(new Vector3(-.66f,.08f,-16.3f),amber,.20f);
            var frame = new Vector3(ExitLanding.center.x,2.89f,LoadingRoom.yMin+.17f);
            Detail(emergency,"Supporto soglia",frame,new Vector3(.51f,.11f,.15f),steel);
            Detail(emergency,"Segnale soglia",frame+Vector3.down*.055f,new Vector3(.34f,.038f,.105f),green);
            var exitLight = Lamp("Luce soglia",frame+Vector3.down*.31f,new Color(.27f,.80f,.46f),.64f,3.0f,emergency);
            exitLight.shadows = LightShadows.None;

            foreach (var guide in game.exitGuideLights)
                foreach (var light in guide.GetComponentsInChildren<Light>(true))
                {
                    light.intensity = .43f;
                    light.range = 2.9f;
                }
            emergency.gameObject.SetActive(false);
            game.emergencyLighting = emergency.gameObject;
            game.mainsLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            game.mainsFixtures = System.Array.FindAll(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None),
                r => r.name=="Plafoniera" || r.name=="Luce lineare" || r.name=="Lampada banco" ||
                    r.name=="Diffusore" || r.name=="Lampada paratia");

            void Rack(float left,float right,float z)
            {
                float width = right-left, x = (left+right)*.5f;
                Box("Corpo scaffalatura",new Vector3(x,1.05f,z),new Vector3(width,2.10f,1.13f),paint,racks);
                foreach (float y in new[] {.21f,1.18f,2.12f})
                {
                    Detail(racks,"Traversa scaffalatura",new Vector3(x,y,z),new Vector3(width+.06f,.085f,1.18f),steel);
                    Detail(racks,"Fascia carico",new Vector3(x,y,z+.59f),new Vector3(width,.042f,.040f),warning);
                }
                for (float post=left+.04f;post<right;post+=1.69f)
                {
                    Detail(racks,"Montante davanti",new Vector3(post,1.10f,z+.58f),new Vector3(.105f,2.20f,.105f),steel);
                    Detail(racks,"Montante dietro",new Vector3(post,1.10f,z-.58f),new Vector3(.105f,2.20f,.105f),steel);
                }
            }

            void Beacon(Vector3 at,Material glow,float intensity)
            {
                Detail(emergency,"Base di segnalazione",at,new Vector3(.20f,.16f,.23f),steel);
                Detail(emergency,"Spia bassa",at+Vector3.up*.085f,new Vector3(.14f,.038f,.16f),glow);
                var light = Lamp("Luce di passo",at+Vector3.up*.27f,glow==green ? new Color(.26f,.76f,.45f) :
                    new Color(.88f,.40f,.19f),intensity,2.70f,emergency);
                light.shadows = LightShadows.None;
            }
        }

        static void Detail(Transform parent,string name,Vector3 at,Vector3 size,Material material)
        {
            var detail = Box(name,at,size,material,parent);
            UnityEngine.Object.DestroyImmediate(detail.GetComponent<Collider>());
        }

        static void RoomSurfaces(Transform parent,Rect room,Material concrete)
        {
            Box("Pavimento",new Vector3(room.center.x,-.15f,room.center.y),
                new Vector3(room.width,.30f,room.height),Load("Floor"),parent);
            Box("Soffitto",new Vector3(room.center.x,3.65f,room.center.y),
                new Vector3(room.width+.04f,.20f,room.height+.04f),concrete,parent);
        }

        static Material Load(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+name+".mat");

        static Transform Group(Transform parent,string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent,false);
            return group;
        }

        static void AlongZ(Transform parent,string name,float x,float south,float north,Material material) =>
            Box(name,new Vector3(x,1.80f,(south+north)*.5f),
                new Vector3(.20f,3.63f,north-south+.05f),material,parent);

        static void AlongX(Transform parent,string name,float left,float right,float z,Material material) =>
            Box(name,new Vector3((left+right)*.5f,1.80f,z),
                new Vector3(right-left+.05f,3.63f,.20f),material,parent);

        static void EndPost(Transform parent,float x,float z,Material material) =>
            Box("Montante di bordo",new Vector3(x,1.80f,z),new Vector3(.24f,3.63f,.24f),material,parent);

        static void TrimOpening(Transform parent,float x,float south,float north,Material steel)
        {
            EndPost(parent,x,south,steel);
            EndPost(parent,x,north,steel);
            Box("Architrave varco",new Vector3(x,3.27f,(south+north)*.5f),
                new Vector3(.31f,.66f,north-south),steel,parent);
        }

        static void CeilingLight(Transform parent,Vector3 at,Material steel,Material amber,Color color)
        {
            Box("Custodia luce",at,new Vector3(.82f,.12f,.18f),steel,parent);
            Box("Diffusore",at+Vector3.down*.068f,new Vector3(.68f,.038f,.12f),amber,parent);
            var lamp = Lamp("Luce ispezione",at+Vector3.down*.48f,color,1.25f,3.8f,parent);
            lamp.shadows = LightShadows.None;
        }
    }
}
