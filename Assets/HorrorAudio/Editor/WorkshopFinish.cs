using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class WorkshopFinish
    {
        const string PathRoot="Assets/HorrorAudio/Materials/";
        public static void Apply()
        {
            WorkshopBuilder.Install();
            LightSurfaces.Apply();
            var workshop=GameObject.Find("Officina di manutenzione").transform;
            var fixture=AssetDatabase.LoadAssetAtPath<Material>(PathRoot+"Amber.mat");
            foreach (var renderer in workshop.GetComponentsInChildren<MeshRenderer>())
                if (renderer.name=="Luce lineare") renderer.sharedMaterial=fixture;
            if (!workshop.Find("Linea di sicurezza"))
            {
                var stripe=FirstRoomBuilder.Mat("Segnaletica industriale", new Color(.85f,.55f,.13f),.12f,new Color(.27f,.13f,.025f));
                for (int i=0;i<13;i++)
                {
                    var line=FirstRoomBuilder.Box("Linea di sicurezza",new Vector3(-3.25f-i*.61f,.021f,-6.05f),new Vector3(.36f,.012f,.10f),stripe,workshop);
                    Object.DestroyImmediate(line.GetComponent<Collider>());
                }
                foreach (float x in new[]{-11f,-8.6f,-6.2f})
                {
                    FirstRoomBuilder.Box("Lampada banco",new Vector3(x,2.38f,-11.51f),new Vector3(1.45f,.05f,.12f),fixture,workshop);
                    FirstRoomBuilder.Lamp("Luce utensili",new Vector3(x,2.17f,-10.97f),new Color(1,.73f,.45f),2,3.5f,workshop);
                }
                var fan=GameObject.Find("Rotore Ventilazione");
                if (fan)
                {
                    var rim=FirstRoomBuilder.Mat("Bordo ventola",new Color(.64f,.39f,.10f),.5f,new Color(.17f,.09f,.02f));
                    for (int i=0;i<36;i++)
                    {
                        float a=i*10*Mathf.Deg2Rad;
                        var segment=FirstRoomBuilder.Box("Anello di protezione",fan.transform.position+new Vector3(.09f,Mathf.Sin(a)*.91f,Mathf.Cos(a)*.91f),new Vector3(.07f,.17f,.05f),rim,workshop);
                        segment.transform.rotation=Quaternion.Euler(-10*i,0,0);
                        Object.DestroyImmediate(segment.GetComponent<Collider>());
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            var cam=Object.FindAnyObjectByType<Camera>();
            var oldPos=cam.transform.position; var oldRot=cam.transform.rotation;
            var rt=RenderTexture.GetTemporary(900,520,24);
            var previous=RenderTexture.active;
            try
            {
                for(int i=0;i<2;i++)
                {
                    cam.transform.position=i==0?new Vector3(-2.8f,1.62f,-4.7f):new Vector3(-5.2f,1.62f,-2.4f);
                    cam.transform.LookAt(i==0?new Vector3(-9,1.3f,-9):new Vector3(-7.9f,1.2f,.1f));
                    cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                    var img=new Texture2D(900,520,TextureFormat.RGB24,false);
                    img.ReadPixels(new Rect(0,0,900,520),0,0);img.Apply();
                    File.WriteAllBytes("Automation/"+(i==0?"officina":"ventola")+".png",img.EncodeToPNG()); Object.DestroyImmediate(img);
                }
            }
            finally{cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);cam.transform.SetPositionAndRotation(oldPos,oldRot);}
        }
    }
}
