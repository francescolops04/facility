using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace HorrorAudio
{
    public sealed class GameplayRecorder : MonoBehaviour
    {
        internal const string Endpoint = "https://gainful-snow-crane-95.hostingersite.com/facility/raccogli.php";
        [Serializable] sealed class Point
        {
            public string evento, zona;
            public int fase;
            public bool corre, misuraAudio;
            public float t,x,z,yaw,avanti,destra,distanza,occlusione,sx,dx,bersaglioX,bersaglioZ;
        }
        [Serializable] sealed class Packet
        {
            public int schema=1, sequence;
            public string session;
            public List<Point> events=new List<Point>();
        }
        [Serializable] sealed class Receipt { public string received; public int sequence; }
        static GameplayRecorder service;
        FacilityGame game;
        Packet packet;
        string previousZone, queue;
        Vector3 previous;
        double began, nextSample, nextSave;
        bool paused;

        internal static void ResumePending()
        {
            if (Application.isBatchMode || service) return;
            var folder = Path.Combine(Application.persistentDataPath, "PartiteDaInviare");
            if (Directory.Exists(folder) && Directory.GetFiles(folder, "*.json").Length > 0) StartService();
        }

        static GameplayRecorder StartService()
        {
            if (service) return service;
            service = new GameObject("Raccolta sessioni").AddComponent<GameplayRecorder>();
            DontDestroyOnLoad(service.gameObject);
            service.queue = Path.Combine(Application.persistentDataPath, "PartiteDaInviare");
            Directory.CreateDirectory(service.queue);
            service.StartCoroutine(service.SendQueued());
            return service;
        }

        [Serializable] sealed class StudyPacket
        {
            public int schema = 2, sequence;
            public string session, kind;
            public string record;
        }

        internal static void QueueStudy(string session, int sequence, string kind, string record)
        {
            var uploader = StartService();
            var payload = new StudyPacket { session = session, sequence = sequence, kind = kind, record = record };
            uploader.WritePacket(session, sequence, JsonUtility.ToJson(payload));
        }

        void WritePacket(string session, int sequence, string json)
        {
            string path = Path.Combine(queue, session+"-"+sequence.ToString("D5")+".json");
            File.WriteAllText(path+".tmp",json);
            File.Move(path+".tmp",path);
        }

        internal static GameplayRecorder Begin(FacilityGame owner)
        {
            StartService();
            service.game=owner;
            service.packet=new Packet{session=Guid.NewGuid().ToString("N")};
            service.began=Time.realtimeSinceStartupAsDouble;
            service.nextSample=service.began;
            service.nextSave=service.began+3;
            service.paused=false;
            service.previous=owner.player.transform.position;
            service.previousZone=null;
            service.Mark("inizio");
            return service;
        }

        static string Zone(Vector3 p)
        {
            if (p.z < -4 && p.x < -1.4f) return "officina";
            if (p.z < -4) return "uscita";
            if (p.z > 4) return "pompe";
            if (p.x < -4) return "ventilazione";
            if (p.x > 4) return "generatore";
            return "guardiola";
        }

        internal void Mark(string name)
        {
            if (packet==null || !game || !game.player) return;
            var p=game.player.transform.position;
            var point=new Point{evento=name,zona=Zone(p),fase=game.ActivatedCount,t=(float)(Time.realtimeSinceStartupAsDouble-began),
                x=p.x,z=p.z,yaw=game.view.transform.eulerAngles.y,corre=game.player.Running};
            var device=game.CurrentDevice;
            if(device)
            {
                Vector3 target=device.SourceTransform.position;
                point.bersaglioX=target.x;point.bersaglioZ=target.z;
                point.distanza=Vector3.Distance(game.view.transform.position,target);
                point.occlusione=device.Occlusion;
                if(name=="posizione") point.misuraAudio=device.ReadSignal(out point.sx,out point.dx);
            }
            if(name=="posizione")
            {
                Vector3 motion=game.player.transform.InverseTransformDirection(p-previous);
                point.avanti=motion.z;point.destra=motion.x;previous=p;
            }
            packet.events.Add(point);
            if(name!="posizione" || packet.events.Count>=32) Flush();
        }

        void LateUpdate()
        {
            if(packet==null || !game) return;
            bool inactive=!Application.isFocused || Cursor.lockState!=CursorLockMode.Locked;
            if(inactive!=paused) { paused=inactive;Mark(paused?"pausa":"ripresa"); }
            if(paused)return;
            double now=Time.realtimeSinceStartupAsDouble;
            if(now<nextSample)return;
            nextSample=now+.25;
            string zone=Zone(game.player.transform.position);
            if(zone!=previousZone){previousZone=zone;Mark("zona");}
            Mark("posizione");
            if(now>=nextSave){nextSave=now+3;Flush();}
        }

        void Flush()
        {
            if(packet==null || packet.events.Count==0)return;
            try
            {
                WritePacket(packet.session,packet.sequence,JsonUtility.ToJson(packet));
                packet.sequence++;packet.events.Clear();
            }
            catch(IOException e){Debug.LogWarning("Salvataggio sessione: "+e.Message);}
        }

        internal void End(string reason)
        {
            if(packet==null)return;
            Mark(reason);Flush();packet=null;game=null;
        }
        void OnApplicationQuit(){End("chiusura");}

        IEnumerator SendQueued()
        {
            int delay=1;
            while(true)
            {
                yield return new WaitForSecondsRealtime(delay);
                string[] files=Directory.GetFiles(queue,"*.json");
                if(files.Length==0){delay=2;continue;}
                bool failed=false;
                foreach(string file in files.OrderBy(f=>f))
                {
                    byte[] bytes=File.ReadAllBytes(file);
                    using var post=new UnityWebRequest(Endpoint,"POST");
                    post.uploadHandler=new UploadHandlerRaw(bytes);
                    post.downloadHandler=new DownloadHandlerBuffer();
                    post.SetRequestHeader("Content-Type","application/json");
                    post.timeout=8;post.redirectLimit=0;
                    yield return post.SendWebRequest();
                    Receipt ack=null;
                    if(post.result==UnityWebRequest.Result.Success){
                        try{ack=JsonUtility.FromJson<Receipt>(post.downloadHandler.text);}catch(ArgumentException){}
                    }
                    if(ack==null || Path.GetFileNameWithoutExtension(file)!=ack.received+"-"+ack.sequence.ToString("D5"))
                    {
                        if (post.responseCode == 400 || post.responseCode == 409 || post.responseCode == 413 || post.responseCode == 415 || post.responseCode == 422)
                        {
                            var rejected = Path.Combine(queue, "Rifiutati");
                            Directory.CreateDirectory(rejected);
                            File.Move(file, Path.Combine(rejected, Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(file)));
                            continue;
                        }
                        failed=true;
                        break;
                    }
                    File.Delete(file);
                }
                delay=failed?Math.Min(60,delay*2):1;
            }
        }
    }
}
