using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HorrorAudio.Editor
{
    static class DepartmentLayout
    {
        static readonly string Materials = "Assets/HorrorAudio/Materials/";
        static readonly Vector3 TurnAlongX = new Vector3(0,0,90);

        [MenuItem("Horror Audio/Configura reparti")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Fermare Play.");
            if (SceneManager.GetActiveScene().path != FacilityBuilder.ScenePath) FacilityBuilder.Open();
            var game = Object.FindAnyObjectByType<FacilityGame>();
            if (!game) throw new InvalidOperationException("Facility non aperta.");
            var old = GameObject.Find("Allestimento reparti");
            if (old) Object.DestroyImmediate(old);
            game.exitGuideLights = Array.Empty<GameObject>();
            var layout = new GameObject("Allestimento reparti").transform;
            Undo.RegisterCreatedObjectUndo(layout.gameObject, "Configura reparti");
            var steel = Load("Acciaio brunito");
            var paint = Load("Smalto macchine");
            var warning = Load("Ocra di sicurezza");
            var metal = Load("Metal");
            var amber = Load("Amber");
            var pale = Load("Pale");

            var vent = Group(layout,"Ventilazione — turbine e condotte");
            var ventRoom = GameObject.Find("01 - Ventilazione").transform;
            RemoveLegacyTubes(ventRoom,"Tubo ventilazione ");
            const float ductZ = .60f;
            Shape(vent,"Condotta principale",PrimitiveType.Cylinder,new Vector3(-9.45f,2.96f,ductZ),new Vector3(.84f,3.43f,.84f),paint,TurnAlongX);
            foreach (float x in new[] {-12.83f,-10.65f,-8.70f,-6.10f})
                Shape(vent,"Flangia condotta",PrimitiveType.Cylinder,new Vector3(x,2.96f,ductZ),new Vector3(1.02f,.075f,1.02f),steel,TurnAlongX);
            foreach (float x in new[] {-10.65f,-6.10f})
            {
                Shape(vent,"Staffa a soffitto",PrimitiveType.Cube,new Vector3(x,3.49f,ductZ),new Vector3(.14f,.20f,.16f),steel);
                Shape(vent,"Piastra staffa",PrimitiveType.Cube,new Vector3(x,3.54f,ductZ),new Vector3(.38f,.06f,.34f),steel);
            }
            Shape(vent,"Raccordo turbina",PrimitiveType.Cylinder,new Vector3(-8.7f,2.34f,ductZ),new Vector3(.68f,.68f,.68f),paint);
            Shape(vent,"Collare turbina",PrimitiveType.Cylinder,new Vector3(-8.7f,1.74f,ductZ),new Vector3(.91f,.07f,.91f),steel);

            var pumps = Group(layout,"Pompe — collettore e valvole");
            var pumpRoom = GameObject.Find("02 - Pompe").transform;
            RemoveLegacyTubes(pumpRoom,"Tubo pompe ");
            // Keep the listening lanes symmetric.
            foreach (int side in new[] {-1,1})
            {
                float x = side*1.35f;
                Shape(pumps,"Basamento collettore",PrimitiveType.Cube,new Vector3(x,.21f,7.23f),new Vector3(.69f,.44f,.67f),steel);
                Shape(pumps,"Montante collettore",PrimitiveType.Cylinder,new Vector3(x,1.78f,7.23f),new Vector3(.42f,1.4f,.42f),paint);
                foreach(float y in new[] {.7f,1.66f,2.72f})
                    Shape(pumps,"Flangia collettore",PrimitiveType.Cylinder,new Vector3(x,y,7.23f),new Vector3(.57f,.06f,.57f),steel);
                Shape(pumps,"Valvola collettore",PrimitiveType.Cylinder,new Vector3(x,1.55f,7.01f),new Vector3(.32f,.048f,.32f),warning,new Vector3(90,0,0));
            }
            Shape(pumps,"Collettore trasversale",PrimitiveType.Cylinder,new Vector3(0,3.02f,7.23f),new Vector3(.46f,1.47f,.46f),paint,TurnAlongX);
            Shape(pumps,"Mozzo valvola centrale",PrimitiveType.Cylinder,new Vector3(0,1.60f,7.27f),
                new Vector3(.26f,.09f,.26f),steel,new Vector3(90,0,0));
            foreach (int side in new[] {-1,1})
            {
                float x = side*2.7f;
                Shape(pumps,"Traversa segnaletica",PrimitiveType.Cube,new Vector3(x,2.87f,6.85f),new Vector3(2.34f,.15f,.29f),steel);
                Shape(pumps,"Pendino segnaletica",PrimitiveType.Cube,new Vector3(x,3.24f,6.85f),new Vector3(.12f,.69f,.13f),steel);
            }

            var generator = Group(layout,"Generatore — deposito e quadro");
            // Divides the entry into two lanes; the north lane leads to the fuse.
            Shape(generator,"Schermo rack",PrimitiveType.Cube,new Vector3(6.7f,.85f,-.5f),new Vector3(.25f,1.7f,2.35f),steel,collider:true);
            foreach(float z in new[] {-1.58f,.58f})
                Shape(generator,"Paracolpi rack",PrimitiveType.Cube,new Vector3(6.7f,.89f,z),new Vector3(.30f,1.78f,.10f),warning);
            for (int i=0;i<6;i++)
                Shape(generator,"Feritoia rack",PrimitiveType.Cube,new Vector3(6.55f,1.30f-i*.13f,-.50f),new Vector3(.055f,.034f,1.62f),metal);
            Shape(generator,"Banco ricambi",PrimitiveType.Cube,new Vector3(9.55f,.52f,2.68f),new Vector3(1.15f,1.04f,.66f),paint,collider:true);
            Shape(generator,"Piano banco",PrimitiveType.Cube,new Vector3(9.55f,1.05f,2.68f),new Vector3(1.23f,.08f,.75f),steel);
            Shape(generator,"Staffa lampada ricambi",PrimitiveType.Cube,new Vector3(9.55f,2.12f,3.65f),new Vector3(.24f,.13f,.45f),steel);
            Shape(generator,"Lampada ricambi",PrimitiveType.Cube,new Vector3(9.55f,2.12f,3.45f),new Vector3(1.3f,.23f,.10f),amber);
            Shape(generator,"Vassoio portafusibile",PrimitiveType.Cube,new Vector3(9.55f,1.12f,2.56f),new Vector3(.49f,.07f,.24f),steel);
            var fuse = MakeFuse(generator,new Vector3(9.55f,1.23f,2.56f),pale,warning,true);
            game.spareFuse = fuse;
            BuildFuseCabinet(game, generator, paint, steel, warning);

            var housing = game.devices[2].transform;
            var slot = Group(generator,"Portafusibile");
            slot.SetPositionAndRotation(housing.TransformPoint(new Vector3(0,.70f,-.372f)),housing.rotation);
            Shape(slot,"Sede portafusibile",PrimitiveType.Cube,slot.position,new Vector3(.57f,.28f,.06f),steel,
                slot.eulerAngles);
            var fitted = MakeFuse(slot,slot.position-slot.forward*.101f,pale,warning,false);
            fitted.rotation = slot.rotation;
            fitted.gameObject.SetActive(false);
            game.installedFuse = fitted.gameObject;

            BuildRepairs(game, layout, pumps);
            FitWorkshop(layout, steel);
            AttachPortalDuct();
            DressControlDesk();
            UnifyRoomFinishes(game);
            RemoveWorldLabels();

            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            if (!EditorSceneManager.SaveScene(game.gameObject.scene)) throw new InvalidOperationException("Salvataggio scena fallito.");
        }

        public static void InstallRepairs()
        {
            FacilityBuilder.Open();
            var game = Object.FindAnyObjectByType<FacilityGame>();
            if (!game) throw new InvalidOperationException("Facility non aperta.");
            var soundscape = Object.FindAnyObjectByType<FacilitySoundscape>();
            if (game.pumpControls && game.exitGuideLights.Length > 0 && HasWorkshopFilter(game) &&
                soundscape && soundscape.workshopGrate) return;
            var layout = GameObject.Find("Allestimento reparti").transform;
            BuildRepairs(game, layout, layout.Find("Pompe — collettore e valvole"));
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            if (!EditorSceneManager.SaveScene(game.gameObject.scene))
                throw new InvalidOperationException("Salvataggio scena fallito.");
        }

        static void BuildRepairs(FacilityGame game, Transform layout, Transform pumps)
        {
            var green = FirstRoomBuilder.Mat("Verde esodo",new Color(.14f,.62f,.34f),.10f,new Color(.12f,1.30f,.50f));
            var steel = Load("Acciaio brunito");
            if (!HasWorkshopFilter(game))
            {
                if (game.ventHatch) Object.DestroyImmediate(game.ventHatch.parent.gameObject);
                BuildVentRepair(game,layout.Find("Ventilazione — turbine e condotte"),steel,green);
            }
            if (!game.pumpControls)
                BuildPumpControls(game,pumps,steel,Load("Ocra di sicurezza"),Load("Pale"),green,Load("Signal"));
            if (game.exitGuideLights == null || game.exitGuideLights.Length == 0)
                BuildExitGuides(game,layout,steel,green);
            var soundscape = Object.FindAnyObjectByType<FacilitySoundscape>();
            if (soundscape && !soundscape.workshopGrate)
                BuildWorkshopRoutes(layout,soundscape,steel);
        }

        static void BuildWorkshopRoutes(Transform layout,FacilitySoundscape soundscape,Material steel)
        {
            var routes = Group(layout,"Percorsi officina");
            var paint = Load("Smalto macchine");
            var metal = Load("Metal");
            var amber = Load("Amber");

            // The cabinet bank separates the north shortcut from a winding route by the workbenches.
            Shape(routes,"Compressore",PrimitiveType.Cube,new Vector3(-7.94f,1.12f,-6.92f),
                new Vector3(1.56f,2.24f,1.64f),paint,collider:true);
            Shape(routes,"Armadio convertitori",PrimitiveType.Cube,new Vector3(-6.73f,1.30f,-6.92f),
                new Vector3(.86f,2.60f,1.64f),steel,collider:true);
            Shape(routes,"Separatore filtri",PrimitiveType.Cube,new Vector3(-5.57f,1.02f,-6.92f),
                new Vector3(1.44f,2.04f,1.64f),paint,collider:true);

            foreach (float x in new[] {-8.26f,-7.61f,-5.91f,-5.28f})
            {
                Shape(routes,"Cornice manutenzione",PrimitiveType.Cube,new Vector3(x,1.13f,-6.08f),
                    new Vector3(.43f,1.24f,.07f),metal);
                for (int louver=0;louver<4;louver++)
                    Shape(routes,"Feritoia",PrimitiveType.Cube,new Vector3(x,1.38f-louver*.12f,-6.035f),
                        new Vector3(.35f,.036f,.026f),steel);
            }
            Shape(routes,"Tubo superiore",PrimitiveType.Cylinder,new Vector3(-6.71f,2.43f,-6.87f),
                new Vector3(.22f,1.75f,.22f),metal,TurnAlongX);
            foreach (var joint in new[] {new Vector3(-8.27f,2.30f,-6.87f),new Vector3(-5.30f,2.23f,-6.87f)})
                Shape(routes,"Raccordo quadro",PrimitiveType.Cylinder,joint,new Vector3(.18f,.21f,.18f),steel);

            // The plates flank a sheltered recess without closing the southern way around the bank.
            Shape(routes,"Paratia nicchia lato ovest",PrimitiveType.Cube,new Vector3(-7.58f,1.18f,-8.32f),
                new Vector3(.22f,2.36f,1.32f),steel,collider:true);
            Shape(routes,"Paratia nicchia lato est",PrimitiveType.Cube,new Vector3(-5.08f,1.12f,-8.13f),
                new Vector3(.22f,2.24f,.91f),steel,collider:true);
            Shape(routes,"Staffe lampada nicchia",PrimitiveType.Cube,new Vector3(-6.65f,2.13f,-7.79f),
                new Vector3(.86f,.18f,.16f),metal);
            Shape(routes,"Lampada paratia",PrimitiveType.Cube,new Vector3(-6.65f,2.075f,-7.895f),
                new Vector3(.71f,.065f,.085f),amber);
            var nookLight = FirstRoomBuilder.Lamp("Luce nicchia",new Vector3(-6.65f,1.99f,-8.15f),
                new Color(.90f,.65f,.38f),.75f,2.45f,routes);
            nookLight.shadows = LightShadows.None;

            soundscape.workshopGrate = FootstepZone(routes,"Piano grigliato",
                new Vector3(-6.78f,.006f,-5.12f), new Vector3(3.88f,.016f,1.97f));
            EditorUtility.SetDirty(soundscape);
        }

        static readonly Vector3 WorkshopFilterPosition = new Vector3(-12.25f,1.43f,-10.36f);

        static bool HasWorkshopFilter(FacilityGame game) => game.ventHatch && game.ventFilter &&
            (game.ventHatch.parent.position - WorkshopFilterPosition).sqrMagnitude < .0001f;

        static void BuildVentRepair(FacilityGame game, Transform vent, Material steel, Material green)
        {
            var service = Group(vent,"Manutenzione condotta in officina");
            float workshopEnd = WorkshopFilterPosition.z;
            service.SetPositionAndRotation(WorkshopFilterPosition,Quaternion.Euler(0,-90,0));
            var paint = Load("Smalto macchine");
            var warning = Load("Ocra di sicurezza");
            var metal = Load("Metal");
            var amber = Load("Amber");
            var alongZ = new Vector3(90,0,0);
            const float ductX = -11.25f, ductY = 2.96f, returnX = -12.55f;
            Shape(service,"Diramazione condotta",PrimitiveType.Cylinder,new Vector3(ductX,ductY,-1.69f),
                new Vector3(.56f,2.34f,.56f),paint,alongZ);
            Shape(service,"Condotta in officina",PrimitiveType.Cylinder,new Vector3(ductX,ductY,-7.11f),
                new Vector3(.56f,3.29f,.56f),paint,alongZ);
            foreach (float z in new[] {-3.80f,-4.18f,-6.15f,-8.7f})
                Shape(service,"Flangia condotta officina",PrimitiveType.Cylinder,new Vector3(ductX,ductY,z),
                    new Vector3(.70f,.095f,.70f),steel,alongZ);
            foreach (float z in new[] {-1.35f,-6.15f,-8.7f})
            {
                Shape(service,"Staffa a soffitto",PrimitiveType.Cube,new Vector3(ductX,3.40f,z),
                    new Vector3(.12f,.34f,.14f),steel);
                Shape(service,"Piastra staffa",PrimitiveType.Cube,new Vector3(ductX,3.54f,z),
                    new Vector3(.36f,.06f,.30f),steel);
            }
            Shape(service,"Raccordo a parete",PrimitiveType.Cylinder,new Vector3(-11.90f,ductY,workshopEnd),
                new Vector3(.56f,.76f,.56f),paint,TurnAlongX);
            Shape(service,"Discesa filtro",PrimitiveType.Cylinder,new Vector3(returnX,2.44f,workshopEnd),
                new Vector3(.53f,.62f,.53f),paint);
            Shape(service,"Collare filtro",PrimitiveType.Cylinder,new Vector3(returnX,1.89f,workshopEnd),
                new Vector3(.65f,.095f,.65f),steel);

            PanelPart(service,"Fondo nicchia",PrimitiveType.Cube,new Vector3(0,0,.60f),new Vector3(.92f,.93f,.14f),metal);
            foreach (int side in new[] {-1,1})
                PanelPart(service,"Guida sportello",PrimitiveType.Cube,new Vector3(.45f*side,.42f,0),new Vector3(.085f,1.58f,.24f),steel);
            PanelPart(service,"Base nicchia",PrimitiveType.Cube,new Vector3(0,-.36f,.25f),new Vector3(.91f,.12f,.62f),steel);
            PanelPart(service,"Tetto nicchia",PrimitiveType.Cube,new Vector3(0,.40f,.32f),new Vector3(.91f,.14f,.57f),steel);
            foreach (int side in new[] {-1,1})
                PanelPart(service,"Fianco nicchia",PrimitiveType.Cube,new Vector3(.44f*side,.02f,.30f),new Vector3(.11f,.86f,.63f),paint);

            var hatch = Group(service,"Sportello scorrevole filtro");
            Shape(hatch,"Sportello",PrimitiveType.Cube,hatch.position,new Vector3(.84f,.72f,.075f),steel,hatch.eulerAngles,collider:true);
            PanelPart(hatch,"Maniglia",PrimitiveType.Cube,new Vector3(0,-.15f,-.062f),new Vector3(.36f,.077f,.09f),warning);
            var filter = Group(service,"Filtro ostruito");
            filter.localPosition = new Vector3(0,0,.21f);
            Shape(filter,"Cartuccia",PrimitiveType.Cube,filter.position,new Vector3(.68f,.53f,.22f),metal,filter.eulerAngles,collider:true);
            for (int ridge = 0; ridge < 7; ridge++)
                PanelPart(filter,"Piega filtro",PrimitiveType.Cube,new Vector3(-.25f+ridge*.083f,0,-.122f),
                    new Vector3(.028f,.40f,.046f),warning,new Vector3(0,12,0));

            var outlet = Group(service,"Griglia indicatrice");
            outlet.localPosition = new Vector3(-.92f,.20f,.57f);
            PanelPart(outlet,"Cornice griglia",PrimitiveType.Cube,Vector3.zero,new Vector3(.65f,.50f,.15f),steel);
            var vane = Group(outlet,"Aletta di flusso");
            vane.localPosition = new Vector3(0,.135f,-.12f);
            PanelPart(vane,"Deflettore",PrimitiveType.Cube,new Vector3(0,-.128f,0),new Vector3(.53f,.27f,.048f),paint);
            PanelPart(vane,"Bordo riflettente",PrimitiveType.Cube,new Vector3(0,-.235f,-.034f),new Vector3(.48f,.026f,.018f),warning);


            var signal = Group(service,"Origine guasto filtro");
            signal.localPosition = new Vector3(0,.35f,-.15f);
            var fault = Group(outlet,"Spia guasto");
            PanelPart(fault,"Diffusore ambra",PrimitiveType.Cube,new Vector3(0,-.172f,-.104f),new Vector3(.26f,.052f,.05f),amber);
            fault.gameObject.SetActive(false);
            var clear = Group(outlet,"Spia aria libera");
            PanelPart(clear,"Diffusore verde",PrimitiveType.Cube,new Vector3(0,-.172f,-.104f),new Vector3(.26f,.052f,.05f),green);
            clear.gameObject.SetActive(false);
            game.ventHatch = hatch;
            game.ventFilter = filter;
            game.ventFaultOrigin = signal;
            game.ventAirVane = vane;
            game.ventFaultLight = fault.gameObject;
            game.ventClearLight = clear.gameObject;
        }

        static void BuildPumpControls(FacilityGame game, Transform pumps, Material steel, Material amber,
            Material pale, Material low, Material high)
        {
            var controls = Group(pumps,"Scarico pressione");
            game.pumpControls = controls.gameObject;
            game.pumpValveWheels = new Transform[2];
            game.pumpGaugeNeedles = new Transform[2];
            var faceRotation = new Vector3(90,0,0);

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                string branch = i == 0 ? "S" : "D";
                var panel = Group(controls,"Scarico " + branch);
                panel.SetPositionAndRotation(new Vector3(side*3.85f,1.43f,10.55f),Quaternion.Euler(0,side*90,0));
                PanelPart(panel,"Supporto a parete",PrimitiveType.Cube,new Vector3(0,.27f,-.025f),new Vector3(.66f,.96f,.09f),steel);
                PanelPart(panel,"Corpo valvola",PrimitiveType.Cylinder,new Vector3(0,0,-.09f),new Vector3(.32f,.048f,.32f),steel,faceRotation);
                var wheel = Group(panel,"Volantino " + branch);
                wheel.localPosition = new Vector3(0,0,-.17f);
                var hit = wheel.gameObject.AddComponent<BoxCollider>();
                hit.size = new Vector3(.38f,.38f,.07f);
                hit.isTrigger = true; // Interaction only. It does not obstruct the passage or sound.
                PanelPart(wheel,"Mozzo",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.15f,.045f,.15f),steel,faceRotation);
                for (int spoke = 0; spoke < 6; spoke++)
                {
                    float angle = spoke * 60f;
                    var turn = Quaternion.Euler(0,0,angle);
                    PanelPart(wheel,"Razza",PrimitiveType.Cube,turn*new Vector3(0,.13f,0),new Vector3(.05f,.15f,.045f),amber,new Vector3(0,0,angle));
                }
                game.pumpValveWheels[i] = wheel;

                var gauge = Group(panel,"Manometro");
                gauge.localPosition = new Vector3(0,.48f,-.067f);
                PanelPart(gauge,"Ghiera",PrimitiveType.Cylinder,new Vector3(0,0,-.025f),new Vector3(.46f,.036f,.46f),steel,faceRotation);
                PanelPart(gauge,"Quadrante",PrimitiveType.Cylinder,new Vector3(0,0,-.053f),new Vector3(.40f,.016f,.40f),pale,faceRotation);
                for (int mark = 0; mark < 5; mark++)
                {
                    float angle = Mathf.Lerp(65,-53,mark*.25f);
                    var tick = Quaternion.Euler(0,0,angle)*new Vector3(0,.165f,-.071f);
                    PanelPart(gauge,"Tacca",PrimitiveType.Cube,tick,new Vector3(.023f,.047f,.012f),
                        mark == 0 ? low : mark == 4 ? high : steel,new Vector3(0,0,angle));
                }
                var needle = Group(gauge,"Lancetta");
                needle.localPosition = new Vector3(0,0,-.083f);
                needle.localRotation = Quaternion.Euler(0,0,-53);
                PanelPart(needle,"Indice",PrimitiveType.Cube,new Vector3(0,.067f,0),new Vector3(.023f,.17f,.015f),steel);
                game.pumpGaugeNeedles[i] = needle;
            }
        }

        static void PanelPart(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 size,
            Material material,Vector3 rotation=default)
        {
            Shape(parent,name,type,parent.TransformPoint(position),size,material,
                (parent.rotation*Quaternion.Euler(rotation)).eulerAngles);
        }

        static void BuildExitGuides(FacilityGame game, Transform layout, Material steel, Material green)
        {
            var guides = Group(layout,"Luci di esodo");
            float[] positions = {-4.85f,-6.25f,-7.65f};
            game.exitGuideLights = new GameObject[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var at = new Vector3(0,3.50f,positions[i]);
                Shape(guides,"Custodia plafoniera",PrimitiveType.Cube,at,new Vector3(1.05f,.13f,.24f),steel);
                var powered = Group(guides,"Plafoniera verde");
                Shape(powered,"Diffusore",PrimitiveType.Cube,at+Vector3.down*.068f,new Vector3(.88f,.045f,.16f),green);
                var light = FirstRoomBuilder.Lamp("Luce di esodo",at+Vector3.down*.46f,new Color(.20f,.9f,.55f),2.2f,3.7f,powered);
                light.shadows = LightShadows.None;
                powered.gameObject.SetActive(false);
                game.exitGuideLights[i] = powered.gameObject;
            }
        }

        public static void InstallFuseCabinet()
        {
            FacilityBuilder.Open();
            var game = Object.FindAnyObjectByType<FacilityGame>();
            if (!game || !game.spareFuse) throw new InvalidOperationException("Fusibile di ricambio mancante.");
            if (game.fuseCabinetDoor) return;
            BuildFuseCabinet(game, game.spareFuse.parent, Load("Smalto macchine"),
                Load("Acciaio brunito"), Load("Ocra di sicurezza"));
            EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            if (!EditorSceneManager.SaveScene(game.gameObject.scene))
                throw new InvalidOperationException("Salvataggio scena fallito.");
        }

        static void BuildFuseCabinet(FacilityGame game, Transform parent, Material paint, Material steel, Material warning)
        {
            Vector3 fuse = game.spareFuse.position;
            var cabinet = Group(parent, "Armadietto fusibile");
            Shape(cabinet, "Fondo", PrimitiveType.Cube, fuse + new Vector3(0,.19f,.32f),
                new Vector3(.9f,.67f,.06f), paint, collider:true);
            Shape(cabinet, "Coperchio", PrimitiveType.Cube, fuse + new Vector3(0,.54f,.06f),
                new Vector3(.9f,.06f,.58f), paint, collider:true);
            foreach (float side in new[] {-1f, 1f})
                Shape(cabinet, "Fianco", PrimitiveType.Cube, fuse + new Vector3(.42f*side,.19f,.06f),
                    new Vector3(.06f,.67f,.58f), paint, collider:true);

            var hinge = Group(cabinet, "Cerniera sportello");
            hinge.position = fuse + new Vector3(-.41f,.19f,-.235f);
            Shape(hinge, "Sportello metallico", PrimitiveType.Cube, hinge.position + Vector3.right*.41f,
                new Vector3(.82f,.67f,.05f), steel, collider:true);
            Shape(hinge, "Maniglia", PrimitiveType.Cube, hinge.position + new Vector3(.71f,0,-.045f),
                new Vector3(.055f,.16f,.06f), warning);

            var emitter = Group(cabinet, "Origine segnale ricambi");
            emitter.position = fuse + Vector3.up*.22f;
            game.fuseCabinetDoor = hinge;
            game.fuseSignalOrigin = emitter;
        }

        static Material Load(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
            return material ? material : throw new InvalidOperationException("Materiale mancante: " + name);
        }

        static Transform Group(Transform parent,string name)
        {
            var result = new GameObject(name).transform;
            result.SetParent(parent,false);
            return result;
        }

        static Transform MakeFuse(Transform parent,Vector3 position,Material porcelain,Material brass,bool interactive)
        {
            var fuse = Group(parent,"Fusibile di ricambio");
            fuse.position = position;
            Shape(fuse,"Corpo ceramico",PrimitiveType.Cylinder,position,new Vector3(.16f,.16f,.16f),porcelain,TurnAlongX);
            foreach(int side in new[] {-1,1})
                Shape(fuse,"Contatto",PrimitiveType.Cylinder,position+Vector3.right*(side*.18f),new Vector3(.18f,.035f,.18f),brass,TurnAlongX);
            if(interactive)
            {
                var target = fuse.gameObject.AddComponent<BoxCollider>();
                target.size = new Vector3(.47f,.25f,.25f);
            }
            return fuse;
        }

        static void Shape(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 size,
            Material material,Vector3 rotation=default,bool collider=false)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent,false);
            part.transform.SetPositionAndRotation(position,Quaternion.Euler(rotation));
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if(!collider) Object.DestroyImmediate(part.GetComponent<Collider>());
        }

        static void RemoveLegacyTubes(Transform room,string prefix)
        {
            for (int i=room.childCount-1;i>=0;i--)
            {
                var child=room.GetChild(i);
                if (child.name.StartsWith(prefix,StringComparison.Ordinal)) Object.DestroyImmediate(child.gameObject);
            }
        }

        internal static void RemoveWorldLabels()
        {
            foreach (var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (!label) continue;
                var parent = label.transform.parent;
                var plaque = parent && parent.name.StartsWith("Targa ",StringComparison.Ordinal)
                    ? parent.gameObject : label.gameObject;
                Object.DestroyImmediate(plaque);
            }
            var emptyGroup = GameObject.Find("Targhe porte e quadri");
            if (emptyGroup && emptyGroup.transform.childCount==0) Object.DestroyImmediate(emptyGroup);
        }

        internal static void AttachPortalDuct()
        {
            var vent = GameObject.Find("Ventilazione — turbine e condotte").transform;
            var old = vent.Find("Raccordo condotta al varco");
            if (old && old.Find("Gomito curvo")) return;
            if (old) Object.DestroyImmediate(old.gameObject);
            var fitting = Group(vent,"Raccordo condotta al varco");
            var steel = Load("Acciaio brunito");
            var paint = Load("Smalto macchine");
            const float entryX = -6.13f, bendStartX = -5.72f, radius = .87f, height = 2.96f, inletZ = .60f;
            float outletX = bendStartX+radius, bendEndZ = inletZ+radius;
            var inlet = new Vector3(entryX,height,inletZ);
            var path = new System.Collections.Generic.List<Vector3> {inlet};
            var tangents = new System.Collections.Generic.List<Vector3> {Vector3.right};
            for (int section=0;section<=16;section++)
            {
                float angle = Mathf.Lerp(-Mathf.PI*.5f,0f,section/16f);
                path.Add(new Vector3(bendStartX+radius*Mathf.Cos(angle),height,bendEndZ+radius*Mathf.Sin(angle)));
                tangents.Add(new Vector3(-Mathf.Sin(angle),0f,Mathf.Cos(angle)));
            }
            path.Add(new Vector3(outletX,height,3.94f));
            tangents.Add(Vector3.forward);

            var elbow = Group(fitting,"Gomito curvo");
            elbow.position = inlet;
            elbow.gameObject.AddComponent<MeshFilter>().sharedMesh = SaveDuctMesh(path,tangents);
            elbow.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
            Shape(fitting,"Collare ingresso gomito",PrimitiveType.Cylinder,new Vector3(-5.84f,height,inletZ),
                new Vector3(.94f,.066f,.94f),steel,TurnAlongX);
            Shape(fitting,"Collare a parete",PrimitiveType.Cylinder,new Vector3(outletX,height,3.80f),
                new Vector3(1.00f,.073f,1.00f),steel,new Vector3(90,0,0));
            Shape(fitting,"Staffa a soffitto",PrimitiveType.Cube,new Vector3(outletX,3.46f,2.58f),
                new Vector3(.12f,.25f,.16f),steel);
            Shape(fitting,"Piastra staffa",PrimitiveType.Cube,new Vector3(outletX,3.54f,2.58f),
                new Vector3(.34f,.09f,.29f),steel);
        }

        static Mesh SaveDuctMesh(System.Collections.Generic.List<Vector3> centers,
            System.Collections.Generic.List<Vector3> tangents)
        {
            const string assetPath = "Assets/HorrorAudio/Scenes/VentilationElbow.asset";
            const int sides = 24;
            const float ductRadius = .42f;
            int samples = centers.Count, ring = sides+1;
            var vertices = new Vector3[samples*ring];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(samples-1)*sides*6];
            float distance = 0;
            int triangle = 0;
            for (int i=0;i<samples;i++)
            {
                if (i>0) distance += Vector3.Distance(centers[i],centers[i-1]);
                Vector3 side = Vector3.Cross(tangents[i],Vector3.up);
                for (int j=0;j<=sides;j++)
                {
                    float fraction = (float)j/sides, angle = fraction * 2f*Mathf.PI;
                    int index = i*ring+j;
                    var normal = Vector3.up*Mathf.Cos(angle)+side*Mathf.Sin(angle);
                    vertices[index] = centers[i]-centers[0]+ductRadius*normal;
                    normals[index] = normal;
                    uv[index] = new Vector2(fraction,distance*.50f);
                    if (i==samples-1 || j==sides) continue;
                    triangles[triangle++] = index;
                    triangles[triangle++] = index+1;
                    triangles[triangle++] = index+ring;
                    triangles[triangle++] = index+ring;
                    triangles[triangle++] = index+1;
                    triangles[triangle++] = index+ring+1;
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool alreadySaved = mesh;
            if (!alreadySaved) mesh = new Mesh { name = "Gomito ventilazione" };
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (alreadySaved) EditorUtility.SetDirty(mesh);
            else AssetDatabase.CreateAsset(mesh,assetPath);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        static void DressControlDesk()
        {
            var lobby = GameObject.Find("00 - Sala controllo").transform;
            if (lobby.Find("Postazione radio")) return;
            var terminal = lobby.Find("Console centrale");
            if (!terminal) throw new InvalidOperationException("Console della sala controllo mancante.");
            var desk = Group(lobby,"Postazione radio");
            var steel = Load("Acciaio brunito");
            var metal = Load("Metal");
            var warning = Load("Ocra di sicurezza");
            var amber = Load("Amber");
            var top = terminal.position+Vector3.up*(terminal.localScale.y*.5f);
            Shape(desk,"Piano console",PrimitiveType.Cube,top+Vector3.up*.034f,new Vector3(1.45f,.075f,.75f),steel);
            var radio = top+new Vector3(-.25f,.184f,-.062f);
            Shape(desk,"Ricetrasmettitore",PrimitiveType.Cube,radio,new Vector3(.56f,.23f,.31f),metal);
            Shape(desk,"Quadrante radio",PrimitiveType.Cube,radio+new Vector3(-.124f,.033f,.159f),
                new Vector3(.20f,.052f,.017f),amber);
            Shape(desk,"Manopola",PrimitiveType.Cylinder,radio+new Vector3(.188f,.006f,.169f),
                new Vector3(.077f,.018f,.077f),warning,new Vector3(90,0,0));
            for (int i=0;i<4;i++)
                Shape(desk,"Griglia altoparlante",PrimitiveType.Cube,radio+new Vector3(.040f,-.038f+i*.023f,.159f),
                    new Vector3(.099f,.008f,.014f),steel);
            Shape(desk,"Attacco antenna",PrimitiveType.Cylinder,radio+new Vector3(.212f,.121f,-.092f),
                new Vector3(.046f,.028f,.046f),steel);
            Shape(desk,"Antenna",PrimitiveType.Cylinder,radio+new Vector3(.212f,.275f,-.092f),
                new Vector3(.018f,.152f,.018f),steel);
        }

        public static void RefreshPresentation()
        {
            FacilityBuilder.Open();
            AttachPortalDuct();
            DressControlDesk();
            UnifyRoomFinishes(Object.FindAnyObjectByType<FacilityGame>());
            RemoveWorldLabels();
            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Salvataggio delle finiture fallito.");
        }

        static void FitWorkshop(Transform layout,Material steel)
        {
            var mounts=Group(layout,"Fissaggi officina");
            Shape(mounts,"Architrave passaggio ventilazione",PrimitiveType.Cube,new Vector3(-9.95f,3.25f,-4f),new Vector3(2.26f,.64f,.27f),steel);

            for (int i=0;i<5;i++)
                Shape(mounts,"Profilo fissaggio luce lineare",PrimitiveType.Cube,new Vector3(-12+i*2.35f,3.24f,-8),
                    new Vector3(.10f,.10f,1.74f),steel);
            foreach (float x in new[] {-11f,-8.6f,-6.2f})
            {
                Shape(mounts,"Profilo fissaggio pannello",PrimitiveType.Cube,new Vector3(x,1.80f,-11.88f),new Vector3(1.95f,.80f,.12f),steel);
                Shape(mounts,"Supporto lampada banco",PrimitiveType.Cube,new Vector3(x,2.4f,-11.73f),new Vector3(.34f,.1f,.45f),steel);
                Shape(mounts,"Gamba banco",PrimitiveType.Cube,new Vector3(x+.85f,.46f,-11.25f),new Vector3(.10f,.94f,.65f),steel);
            }

            foreach (float z in new[] {-6.5f,-8.5f})
                foreach (float x in new[] {-12.68f,-11.92f})
                    Shape(mounts,"Montante posteriore scaffale",PrimitiveType.Cube,new Vector3(x,1.1f,z+.91f),new Vector3(.07f,2.2f,.07f),steel);
        }

        internal static BoxCollider FootstepZone(Transform parent,string name,Vector3 position,Vector3 size)
        {
            var zone = Group(parent,name);
            zone.position = position;
            var bounds = zone.gameObject.AddComponent<BoxCollider>();
            bounds.size = size;
            bounds.isTrigger = true;
            return bounds;
        }

        internal static void FitTurbine(Transform rotor,Material steel)
        {
            var group = rotor.parent;
            if (group.Find("Incasso turbina")) return;
            rotor.SetPositionAndRotation(new Vector3(-7.77f,.85f,.1f),Quaternion.Euler(0,90,0));
            rotor.localScale = Vector3.one*.57f;

            var housing = Group(group,"Incasso turbina");
            Shape(housing,"Flangia turbina",PrimitiveType.Cylinder,new Vector3(-7.84f,.85f,.1f),
                new Vector3(1.13f,.043f,1.13f),steel,TurnAlongX);
            var dark = FirstRoomBuilder.Mat("Interno turbina",new Color(.045f,.055f,.06f),.18f);
            Shape(housing,"Vano pale",PrimitiveType.Cylinder,new Vector3(-7.800f,.85f,.1f),
                new Vector3(1.01f,.009f,1.01f),dark,TurnAlongX);
            Shape(rotor,"Mozzo turbina",PrimitiveType.Cylinder,rotor.position+Vector3.right*.022f,
                new Vector3(.26f,.052f,.26f),steel,TurnAlongX);
        }

        static void UnifyRoomFinishes(FacilityGame game)
        {
            var workshop = GameObject.Find("Officina di manutenzione").transform;
            // Restore the original solid wall next to the ventilation entrance.
            game.entryGates[0].transform.Find("Parete sinistra").gameObject.SetActive(true);
            FitTurbine(workshop.Find("Rotore Ventilazione"),Load("Acciaio brunito"));

            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if (!renderer) continue;
                switch (renderer.name)
                {
                    case "Piano grigliato":
                    case "Passerella area di carico":
                        renderer.GetComponent<BoxCollider>().isTrigger = true;
                        var mesh = renderer.GetComponent<MeshFilter>();
                        Object.DestroyImmediate(renderer);
                        Object.DestroyImmediate(mesh);
                        break;
                    case "Davanzale":
                    case "Telaio superiore":
                    case "Montante finestra":
                    case "Griglia ventola":
                    case "Traversa griglia ventola":
                    case "Staffa griglia ventola":
                    case "Montante griglia ventola":
                    case "Anello di protezione":
                    case "Linea di sicurezza":
                    case "Bordo di sicurezza":
                    case "Giunto":
                    case "Giunto lamiera":
                    case "Listello grigliato":
                    case "Listello passerella":
                        Object.DestroyImmediate(renderer.gameObject);
                        break;
                }
            }
            ApplyFloorFinishes();
        }

        internal static void ApplyFloorFinishes()
        {
            var grate = FirstRoomBuilder.Mat("Griglia pavimento", new Color(.57f,.62f,.65f), .23f);
            grate.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Materials+"Foto/Grate.png");
            grate.mainTextureScale = new Vector2(6,4);
            grate.SetFloat("_Metallic",.12f);
            grate.SetFloat("_Smoothness",.08f);
            grate.SetFloat("_SpecularHighlights",0);
            grate.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(grate);
            var plate = Load("Lamiera officina");
            var workshop = GameObject.Find("Officina di manutenzione").transform;
            workshop.Find("Pavimento officina").GetComponent<MeshRenderer>().sharedMaterial = plate;
            GameObject.Find("02 - Pompe").transform.Find("Pavimento").GetComponent<MeshRenderer>().sharedMaterial = grate;

            // Match adjacent slabs exactly so their top faces do not compete at thresholds.
            var transformer = GameObject.Find("Sala trasformatori");
            if (transformer) FitFloor(transformer.transform.Find("Pavimento"),FacilityLabyrinthLayout.TransformerRoom);
            var loading = GameObject.Find("Area di carico");
            if (loading)
            {
                foreach (Transform child in loading.transform)
                {
                    if (child.name!="Pavimento") continue;
                    child.GetComponent<MeshRenderer>().sharedMaterial = plate;
                    FitFloor(child,child.position.z < -20.6f ? FacilityLabyrinthLayout.ExitLanding : FacilityLabyrinthLayout.LoadingRoom);
                }
            }

            var routes = GameObject.Find("Percorsi officina").transform;
            var cabinet = routes.Find("Armadio convertitori");
            var separator = routes.Find("Separatore filtri");
            var size = cabinet.localScale;
            cabinet.localScale = new Vector3(.86f,size.y,size.z);
            size = separator.localScale;
            separator.localScale = new Vector3(1.44f,size.y,size.z);

            var soundscape = Object.FindAnyObjectByType<FacilitySoundscape>();
            Physics.SyncTransforms();
            AddGrateFinish(soundscape.workshopGrate,grate);
            AddGrateFinish(soundscape.loadingGrate,grate);
            AssetDatabase.SaveAssets();
        }

        static void FitFloor(Transform slab,Rect bounds)
        {
            slab.position = new Vector3(bounds.center.x,slab.position.y,bounds.center.y);
            slab.localScale = new Vector3(bounds.width,slab.localScale.y,bounds.height);
        }

        static void AddGrateFinish(BoxCollider zone,Material material)
        {
            if (!zone || zone.transform.Find("Griglia a filo pavimento")) return;
            var bounds = zone.bounds;
            var surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            surface.name = "Griglia a filo pavimento";
            Object.DestroyImmediate(surface.GetComponent<Collider>());
            surface.transform.SetPositionAndRotation(new Vector3(bounds.center.x,.002f,bounds.center.z),Quaternion.Euler(90,0,0));
            surface.transform.localScale = new Vector3(bounds.size.x,bounds.size.z,1);
            surface.transform.SetParent(zone.transform,true);
            surface.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
