using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static HorrorAudio.Editor.FirstRoomBuilder;

namespace HorrorAudio.Editor
{
    public static class WorkshopBuilder
    {
        static Transform room;
        static Material steel, deck, teal, ochre, lamp, concrete;

        [MenuItem("Horror Audio/Integra officina")]
        public static void Install()
        {
            FacilityBuilder.Open();
            var game = UnityEngine.Object.FindAnyObjectByType<FacilityGame>();
            if (GameObject.Find("Officina di manutenzione")) return;
            room = new GameObject("Officina di manutenzione").transform;
            steel = Mat("Acciaio brunito", new Color(.17f,.21f,.23f), .68f);
            deck = Mat("Lamiera officina", new Color(.30f,.35f,.35f), .65f);
            teal = Mat("Smalto macchine", new Color(.08f,.32f,.3f), .42f);
            ochre = Mat("Ocra di sicurezza", new Color(.84f,.47f,.09f), .3f);
            lamp = Mat("Neon officina", Color.white, 0, new Color(2.2f,2.4f,2.3f));
            concrete = Mat("Concrete", Color.gray);
            // The workshop occupies the south-west corner between the control room and ventilation.
            Block("Pavimento officina",-7.2f,-.15f,-8,11.6f,.3f,8,deck);
            Block("Copertura",-7.2f,3.65f,-8,11.6f,.2f,8,concrete);
            Block("Parete sud",-7.2f,1.8f,-12,11.6f,3.6f,.24f,concrete);
            Block("Parete est",-1.4f,1.8f,-8,.24f,3.6f,8,concrete);
            Block("Parete ovest",-13,1.8f,-8,.24f,3.6f,8,concrete);
            var westWall = GameObject.Find("Ovest sud");
            UnityEngine.Object.DestroyImmediate(westWall);
            Block("Tratto nord ovest",-11.95f,1.8f,-4,2.1f,3.6f,.25f,concrete);
            Block("Tratto nord centrale",-6.45f,1.8f,-4,4.9f,3.6f,.25f,concrete);
            var south = game.exitGate.transform;
            foreach (Transform part in south)
                if (part.name.StartsWith("Parete") && part.position.x < -2) { part.gameObject.SetActive(false); break; }
            Block("Pilastro ingresso",-3.87f,1.8f,-4,.26f,3.6f,.25f,steel);
            Block("Architrave ingresso",-2.65f,3.26f,-4,2.6f,.74f,.3f,teal);
            // Wired observation window from the control room into ventilation.
            foreach (Transform part in game.entryGates[0].transform)
                if (part.name.StartsWith("Parete") && part.position.z < -2) { part.gameObject.SetActive(false); break; }
            Block("Davanzale",-4,.47f,-2.6f,.3f,.94f,2.8f,teal);
            Block("Telaio superiore",-4,3,-2.6f,.3f,1.2f,2.8f,steel);
            for (int i=0;i<5;i++) Block("Montante finestra",-4,1.65f,-3.92f+i*.66f,.08f,1.5f,.045f,steel);
            for (int i=0;i<5;i++)
            {
                float x=-12+i*2.35f;
                Block("Trave",x,3.42f,-8,.15f,.29f,7.9f,steel);
                Block("Giunto lamiera",x,.008f,-8,.018f,.014f,7.9f,steel);
                Block("Luce lineare",x,3.18f,-8,.11f,.07f,1.8f,lamp);
            }
            for (int i=0;i<3;i++)
            {
                float x=-11+i*2.4f;
                Block("Banco da lavoro",x,.97f,-11.3f,2.2f,.14f,.95f,deck);
                Block("Cassettiera",x-.58f,.48f,-11.3f,.8f,.88f,.78f,teal);
                Block("Pannello utensili",x,1.8f,-11.79f,2,.94f,.08f,steel);
                for (int j=0;j<6;j++)
                    Block("Utensile",x-.72f+j*.28f,1.8f,-11.70f,.045f,.25f+(j%3)*.12f,.065f,ochre);
            }
            for (int i=0;i<2;i++)
            {
                float z=-6.5f-i*2;
                Block("Scaffale",-12.3f,.9f,z,.85f,.1f,1.95f,steel);
                Block("Ripiano",-12.3f,1.8f,z,.85f,.1f,1.95f,steel);
                Block("Cassa ricambi",-12.25f,1.17f,z,.65f,.45f,1,teal);
                foreach (float x in new[]{-12.68f,-11.92f})
                    Block("Montante scaffale",x,1.1f,z-.91f,.07f,2.2f,.07f,ochre);
            }
            var workLight=Lamp("Luce banco",new Vector3(-7,2.8f,-8),new Color(.78f,.92f,1),3,12,room);
            Lamp("Luce ingresso",new Vector3(-2.65f,2.7f,-5),new Color(1,.65f,.32f),2,7,room);
            // Fixed louvers and moving blades are visible from the observation window.
            var fan=Machine(game.devices[0], new Vector3(-7.78f,1.25f,.1f), "fan-running.wav",workLight,90);
            for (int i=0;i<8;i++)
            {
                float a=i*45*Mathf.Deg2Rad;
                var blade=Box("Pala",fan.position,new Vector3(.24f,.68f,.07f),teal,fan);
                blade.transform.localPosition=new Vector3(-Mathf.Sin(a)*.49f,Mathf.Cos(a)*.49f,0);
                blade.transform.localRotation=Quaternion.Euler(0,0,i*45+17);
            }
            for(int i=0;i<9;i++) Block("Griglia ventola",-7.63f,1.25f,-.8f+i*.22f,.055f,1.94f,.036f,steel);
            var engine=Machine(game.devices[2],new Vector3(7.04f,1,-.4f),"engine-running.wav",
                Lamp("Spia generatore",new Vector3(7,2.8f,0),new Color(1,.66f,.25f),1,7,room),-90);
            for(int i=0;i<5;i++)
            {
                var spoke=Box("Volano",engine.position,new Vector3(.10f,1.45f,.12f),ochre,engine);
                spoke.transform.localRotation=Quaternion.Euler(0,0,36*i);
                Block("Aletta motore",8.1f,1.88f,-1.27f+i*.42f,1.78f,.18f,.12f,steel);
            }
            var pump=Machine(game.devices[1],new Vector3(0,1.6f,7.23f),"pump-running.wav",
                Lamp("Spia pompe",new Vector3(0,3,8),new Color(.28f,.75f,.75f),1,6,room),0);
            for(int i=0;i<3;i++)
            {
                var spoke=Box("Razza valvola",pump.position,new Vector3(.07f,.62f,.06f),ochre,pump);
                spoke.transform.localRotation=Quaternion.Euler(0,0,i*60);
            }
            for(int i=0;i<18;i++)
                Block("Listello grigliato",0,.018f,4.22f+i*.49f,7.85f,.025f,.045f,steel);
            foreach(var text in new[]{"OFFICINA","VENTILAZIONE"})
            {
                bool first=text=="OFFICINA";
                Label(text,new Vector3(first?-2.65f:-9.9f,2.75f,-4+(first?.18f:-.18f)),.023f,Color.white,room);
                var label=room.GetChild(room.childCount-1);
                if(first)label.rotation=Quaternion.Euler(0,180,0);
                label.gameObject.AddComponent<WorldText>().fontShader=Shader.Find("HorrorAudio/WorldText");
            }
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        static Transform Machine(DeviceBeacon device, Vector3 at,string file,Light light,float yaw)
        {
            var rotor=new GameObject("Rotore "+device.displayName).transform;
            rotor.SetParent(room); rotor.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            var rig=rotor.gameObject.AddComponent<PlantMachine>();
            rig.device=device; rig.rotor=rotor; rig.workLight=light; rig.loopFile=file;
            return rotor;
        }
        static void Block(string name,float x,float y,float z,float w,float h,float d,Material m)
            => Box(name,new Vector3(x,y,z),new Vector3(w,h,d),m,room);
    }
}
