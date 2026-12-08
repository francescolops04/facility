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
        internal static readonly Rect InspectionRoom = Rect.MinMaxRect(-18f,-1.20f,-13f,3.85f);
        const string MaterialsPath = "Assets/HorrorAudio/Materials/";

        [MenuItem("Horror Audio/Configura pianta tecnica")]
        static void Rebuild() => Install(true);

        public static void Install(bool replaceExisting = false)
        {
            DepartmentLayout.InstallRepairs();
            var existing = GameObject.Find(RootName);
            if (existing && !replaceExisting) return;
            if (existing) UnityEngine.Object.DestroyImmediate(existing);

            var layout = new GameObject(RootName).transform;
            var concrete = Load("Concrete");
            var deck = Load("Lamiera officina");
            var steel = Load("Acciaio brunito");
            var warning = Load("Ocra di sicurezza");
            var amber = Load("Amber");

            var workshop = Group(layout,"Celle e passaggi officina");
            AlongZ(workshop,"Parete dei quadri", -8.06f,-5.06f,-4.15f,concrete);
            AlongZ(workshop,"Parete del compressore", -6.08f,-6.17f,-5.16f,concrete);
            AlongZ(workshop,"Parete reparto utensili", -9.82f,-11.89f,-9.73f,concrete);
            AlongZ(workshop,"Parete deposito officina", -3.81f,-10.95f,-8.50f,concrete);
            EndPost(workshop,-8.06f,-5.06f,steel);
            EndPost(workshop,-6.08f,-5.16f,steel);
            EndPost(workshop,-9.82f,-9.73f,steel);
            EndPost(workshop,-3.81f,-8.50f,steel);

            var ventilation = Group(layout,"Compartimenti ventilazione");
            AlongZ(ventilation,"Parete di ingresso ventilazione", -6.05f,-2.13f,3.85f,concrete);
            AlongZ(ventilation,"Parete del ritorno", -10.15f,-3.07f,.12f,concrete);
            AlongX(ventilation,"Parete filtro primario", -10.16f,-7.16f,-1.84f,concrete);
            AlongX(ventilation,"Parete camera ispezione", -13f,-10.97f,1.05f,concrete);
            EndPost(ventilation,-6.05f,-2.13f,steel);
            EndPost(ventilation,-7.16f,-1.84f,steel);
            EndPost(ventilation,-10.97f,1.05f,steel);

            var east = Group(layout,"Celle del generatore");
            AlongZ(east,"Parete ingresso generatore", 6.10f,-3.85f,-.87f,concrete);
            AlongZ(east,"Parete deposito ricambi", 8.50f,1.87f,2.70f,concrete);
            AlongZ(east,"Parete cabina elettrica", 10.63f,-1.0f,2.53f,concrete);
            AlongX(east,"Parete vano cavi", 10.60f,11.86f,.62f,concrete);
            EndPost(east,6.10f,-.87f,steel);
            EndPost(east,8.50f,1.87f,steel);
            EndPost(east,8.50f,2.70f,steel);
            EndPost(east,10.63f,-1.0f,steel);
            EndPost(east,10.63f,2.53f,steel);
            EndPost(east,11.86f,.62f,steel);
            GameObject.Find("03 - Generatore").transform.Find("Cabina elettrica").localPosition =
                new Vector3(11.53f,1.2f,1.98f);

            var annex = Group(layout,"Galleria di ispezione");
            var west = GameObject.Find("01 - Ventilazione").transform;
            west.Find("Ovest esterno").gameObject.SetActive(false);
            AlongZ(annex,"Parete ovest ventilazione", -13f,-4f,-.97f,concrete);
            AlongZ(annex,"Parete tra i varchi", -13f,.80f,2.23f,concrete);
            AlongZ(annex,"Parete nord ventilazione", -13f,3.65f,4f,concrete);
            AlongZ(annex,"Parete ovest galleria", InspectionRoom.xMin,InspectionRoom.yMin,InspectionRoom.yMax,concrete);
            AlongX(annex,"Parete nord galleria", InspectionRoom.xMin,InspectionRoom.xMax,InspectionRoom.yMax,concrete);
            AlongX(annex,"Parete sud galleria", InspectionRoom.xMin,InspectionRoom.xMax,InspectionRoom.yMin,concrete);
            AlongX(annex,"Parete ispezione intermedia", -16.20f,-13f,1.54f,concrete);
            AlongZ(annex,"Parete ispezione sud", -15.36f,-1.20f,.30f,concrete);
            AlongZ(annex,"Parete ispezione nord", -16.55f,2.66f,3.86f,concrete);
            var area = InspectionRoom;
            Box("Pavimento",new Vector3(area.center.x,-.15f,area.center.y),
                new Vector3(area.width+.04f,.30f,area.height+.03f),deck,annex);
            Box("Soffitto",new Vector3(area.center.x,3.65f,area.center.y),
                new Vector3(area.width+.04f,.20f,area.height+.03f),concrete,annex);

            TrimOpening(annex,-13f,-.97f,.80f,steel);
            TrimOpening(annex,-13f,2.23f,3.65f,steel);
            Marker(annex,"ISPEZIONE CONDOTTE",new Vector3(-12.805f,3.24f,-.08f),steel);
            EndPost(annex,-16.20f,1.54f,warning);
            EndPost(annex,-15.36f,.30f,warning);
            EndPost(annex,-16.55f,2.66f,warning);
            CeilingLight(annex,new Vector3(-14.18f,3.52f,.62f),steel,amber,new Color(.89f,.63f,.38f));
            CeilingLight(annex,new Vector3(-17.10f,3.52f,1.18f),steel,amber,new Color(.82f,.47f,.27f));
            CeilingLight(annex,new Vector3(-14.48f,3.52f,2.70f),steel,amber,new Color(.52f,.77f,.80f));

            var scene = layout.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Salvataggio pianta tecnica fallito.");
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

        static void Marker(Transform parent,string content,Vector3 position,Material steel)
        {
            var plate = Box("Targa "+content,position,new Vector3(1.37f,.25f,.055f),steel,parent);
            plate.transform.rotation = Quaternion.Euler(0,-90,0);
            Label(content,position+Vector3.right*.034f,.015f,Color.white,parent);
            var text = parent.GetChild(parent.childCount-1);
            text.rotation = plate.transform.rotation;
            text.gameObject.AddComponent<WorldText>().fontShader = Shader.Find("HorrorAudio/WorldText");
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
