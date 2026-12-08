using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HorrorAudio.Editor
{
    public static class GeometrySeals
    {
        const string Folder="Automation/Geometria";
        static readonly Rect[] Rooms={
            Rect.MinMaxRect(-4,-4,4,4),Rect.MinMaxRect(-13,-4,-4,4),
            Rect.MinMaxRect(4,-4,13,4),Rect.MinMaxRect(-4,4,4,13),
            Rect.MinMaxRect(-1.4f,-10,1.4f,-4),Rect.MinMaxRect(-13,-12,-1.4f,-4)
        };
        [Serializable] public sealed class Audit
        {
            public int doorRays,doorHoles,outerRays,outerHoles,floorRays,floorHoles,ceilingRays,ceilingHoles,joinErrors;
            public List<string> examples=new List<string>();
            public bool Passed=>doorHoles+outerHoles+floorHoles+ceilingHoles+joinErrors==0;
        }
        static PowerGate[] Gates()=>UnityEngine.Object.FindObjectsByType<PowerGate>(FindObjectsSortMode.None).OrderBy(g=>g.name).ToArray();
        static bool IsFloor(Collider c)=>c.name=="Pavimento" || c.name=="Pavimento officina";
        static bool IsCeiling(Collider c)=>c.name=="Soffitto" || c.name=="Copertura";
        static bool IsStructure(Collider c)
        {
            if(c.GetComponentInParent<PowerGate>())return true;
            string n=c.name.ToLowerInvariant();
            return n.Contains("parete") || n.Contains("nord") || n.Contains("ovest") || n.StartsWith("est ") ||
                n.Contains("corridoio") || n.Contains("pilastro") || n.Contains("architrave");
        }
        static Rect[] activeRooms = Rooms;
        static bool Inside(Vector2 p,float inset=0)=>activeRooms.Any(r=>p.x>r.xMin+inset && p.x<r.xMax-inset && p.y>r.yMin+inset && p.y<r.yMax-inset);
        static bool Cast(Vector3 from,Vector3 direction,float distance,Func<Collider,bool> accept)
            =>Physics.RaycastAll(from,direction,distance,~0,QueryTriggerInteraction.Ignore).Any(h=>accept(h.collider));
        static void Missing(Audit result,string kind,Vector3 p)
        {
            if(result.examples.Count<120)result.examples.Add(kind+" "+p.ToString("F3"));
        }
        static void Flat(Audit result,Vector2 p)
        {
            if(!Inside(p,.0001f))return;
            var at=new Vector3(p.x,0,p.y);
            result.floorRays++;
            if(!Cast(at+Vector3.up*.2f,Vector3.down,.45f,IsFloor)){result.floorHoles++;Missing(result,"Pavimento",at);}
            result.ceilingRays++;
            if(!Cast(at+Vector3.up*3.3f,Vector3.up,.6f,IsCeiling)){result.ceilingHoles++;Missing(result,"Copertura",at);}
        }
        public static Audit Inspect(string label)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play prima dell’ispezione statica");
            activeRooms = GameObject.Find(FacilityLabyrinthLayout.RootName)
                ? Rooms.Concat(FacilityLabyrinthLayout.AddedRooms).ToArray() : Rooms;
            Directory.CreateDirectory(Folder);Physics.SyncTransforms();var result=new Audit();
            foreach(var gate in Gates())
            {
                for(int side=-1;side<=1;side+=2)
                for(int ix=0;ix<=120;ix++)for(int iy=0;iy<=124;iy++)
                {
                    var at=gate.transform.TransformPoint(new Vector3(-1.2f+ix*.02f,.0125f+iy*.025f,side*.5f));
                    result.doorRays++;
                    if(!Cast(at,gate.transform.forward*-side,1,c=>c.GetComponentInParent<PowerGate>()==gate))
                    {result.doorHoles++;Missing(result,"Porta "+gate.name,at);}
                }
            }
            foreach(var room in activeRooms)
            {
                var corners=new[]{new Vector2(room.xMin,room.yMin),new Vector2(room.xMax,room.yMin),new Vector2(room.xMax,room.yMax),new Vector2(room.xMin,room.yMax)};
                var normals=new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left};
                for(int edge=0;edge<4;edge++)
                {
                    Vector2 a=corners[edge],b=corners[(edge+1)%4],normal=normals[edge];
                    int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/.025f);
                    for(int i=0;i<steps;i++)
                    {
                        Vector2 p=Vector2.Lerp(a,b,(i+.5f)/steps);
                        foreach(float offset in new[]{-.005f,.005f})Flat(result,p+normal*offset);
                        if(Inside(p+normal*.04f))continue;
                        foreach(float y in new[]{.04f,.4f,1.62f,2.8f,3.54f})
                        {
                            var at=new Vector3(p.x,y,p.y);var direction=new Vector3(normal.x,0,normal.y);
                            result.outerRays++;
                            if(!Cast(at-direction*.35f,direction,.7f,IsStructure)){result.outerHoles++;Missing(result,"Perimetro",at);}
                        }
                    }
                }
            }
            for(float x=activeRooms.Min(room=>room.xMin)+.125f;x<activeRooms.Max(room=>room.xMax);x+=.25f)
            for(float z=activeRooms.Min(room=>room.yMin)+.125f;z<13;z+=.25f)Flat(result,new Vector2(x,z));
            var roof=GameObject.Find("Copertura");var entrance=GameObject.Find("Architrave ingresso");
            if(roof && entrance)
            {
                float bottom=roof.GetComponent<Renderer>().bounds.min.y;
                if(entrance.GetComponent<Renderer>().bounds.max.y<bottom+.02f)
                {result.joinErrors++;Missing(result,"Architrave non sovrapposto al soffitto",entrance.transform.position);}
                if(Mathf.Abs(bottom-3.55f)>.005f){result.joinErrors++;Missing(result,"Copertura non allineata",roof.transform.position);}
            }
            File.WriteAllText(Folder+"/"+label+".json",JsonUtility.ToJson(result,true));
            Capture(label);
            return result;
        }
        internal static void FitGate(PowerGate gate)
        {
            // A 2.40 m opening receives 3 cm overlap on each side, into full-height guides.
            gate.panel.localPosition=new Vector3(0,1.55f,0);
            gate.panel.localScale=new Vector3(2.46f,3.14f,.26f);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/HorrorAudio/Materials/Metal.mat");
            foreach(int side in new[]{-1,1})
            {
                string name=side<0?"Guida serranda sinistra":"Guida serranda destra";
                var guide=gate.transform.Find(name);
                if(!guide)
                {
                    var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;
                    guide=obj.transform;guide.SetParent(gate.transform,false);
                }
                guide.localPosition=new Vector3(side*1.26f,1.8f,0);guide.localRotation=Quaternion.identity;
                guide.localScale=new Vector3(.12f,3.64f,.38f);
                guide.GetComponent<Renderer>().sharedMaterial=material;
            }
            EditorUtility.SetDirty(gate.panel);EditorUtility.SetDirty(gate);
        }
        [MenuItem("Horror Audio/Correggi giunzioni e serrande")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Fermare Play");
            FacilityBuilder.Open();var before=Inspect("prima");
            foreach(var gate in Gates())FitGate(gate);
            var roof=GameObject.Find("Copertura");
            if(roof){var p=roof.transform.position;p.y=3.65f;roof.transform.position=p;}
            var lintel=GameObject.Find("Architrave ingresso");
            if(lintel)
            {
                var p=lintel.transform.position;p.y=3.26f;lintel.transform.position=p;
                var size=lintel.transform.localScale;size.y=.74f;lintel.transform.localScale=size;
            }
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            var after=Inspect("dopo");
            File.WriteAllText(Folder+"/risultato.txt",(after.Passed?"SUCCESS":"FAILED")+"\n"+
                "Prima: fessure porte "+before.doorHoles+", perimetro "+before.outerHoles+", pavimenti "+before.floorHoles+", soffitti "+before.ceilingHoles+", raccordi "+before.joinErrors+"\n"+
                "Dopo: fessure porte "+after.doorHoles+", perimetro "+after.outerHoles+", pavimenti "+after.floorHoles+", soffitti "+after.ceilingHoles+", raccordi "+after.joinErrors+"\n"+
                "Raggi porte "+after.doorRays+", perimetro "+after.outerRays+", pavimenti "+after.floorRays+", soffitti "+after.ceilingRays+". Finestre e passaggi previsti sono conservati.\n");
            if(!after.Passed)throw new InvalidOperationException("Giunzioni ancora da correggere: vedere Automation/Geometria/dopo.json");
        }
        static void Capture(string label)
        {
            string folder=Folder+"/"+label;Directory.CreateDirectory(folder);
            var camera=UnityEngine.Object.FindAnyObjectByType<FacilityGame>().view;
            var position=camera.transform.position;var rotation=camera.transform.rotation;
            var target=camera.targetTexture;var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(960,640,24);
            try
            {
                int number=0;
                foreach(var gate in Gates())
                {
                    number++;
                    foreach(int side in new[]{-1,1})
                    {
                        camera.transform.position=gate.transform.TransformPoint(new Vector3(.87f,1.62f,.5f*side));
                        camera.transform.LookAt(gate.transform.TransformPoint(new Vector3(1.22f,1.62f,0)));
                        camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                        var image=new Texture2D(960,640,TextureFormat.RGB24,false);
                        image.ReadPixels(new Rect(0,0,960,640),0,0);image.Apply();
                        File.WriteAllBytes(folder+"/porta-"+number+"-lato-"+side+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
                    }
                }
            }
            finally
            {
                camera.targetTexture=target;camera.transform.SetPositionAndRotation(position,rotation);
                RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
