using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorAudio
{
    public sealed class FacilitySoundscape : MonoBehaviour
    {
        public static FacilitySoundscape Current { get; private set; }
        public FacilityGame game;
        public FirstRoomPlayer player;
        public float stepDistance=1.25f;
        public BoxCollider workshopGrate;
        public BoxCollider loadingGrate;
        public bool Ready { get; private set; }
        public string Issue { get; private set; }
        public int FootstepsPlayed { get; private set; }
        public int LastFootstepIndex { get; private set; }=-1;
        public float ProgressValue { get; private set; }
        FMOD.Studio.EventInstance air,power;
        readonly List<FMOD.Studio.EventInstance> oneShots=new List<FMOD.Studio.EventInstance>();
        readonly FMOD.Sound[] treads = new FMOD.Sound[2];
        FMOD.Sound pipeSample;
        FMOD.Channel pipeVoice;
        float nextPipeHit = -1;
        internal static Vector3 PipePosition(int section) => new Vector3(3.65f, 2.9f, 6 + section * 1.5f);
        internal bool PlayPipe(int section) => PlayPipe(PipePosition(section));
        internal bool PlayPipe(Vector3 origin,float volume=.18f)
        {
            try
            {
                if (!pipeSample.hasHandle())
                {
                    string path = System.IO.Path.Combine(Application.streamingAssetsPath, "pipe-knock.wav");
                    Check(FMODUnity.RuntimeManager.CoreSystem.createSound(path, FMOD.MODE._3D | FMOD.MODE._3D_INVERSEROLLOFF, out pipeSample));
                    Check(pipeSample.set3DMinMaxDistance(1, 16));
                }
                Check(FMODUnity.RuntimeManager.CoreSystem.playSound(pipeSample, default, true, out pipeVoice));
                var position = FMODUnity.RuntimeUtils.ToFMODVector(origin);
                var velocity = new FMOD.VECTOR();
                Check(pipeVoice.set3DAttributes(ref position, ref velocity));
                Check(pipeVoice.setVolume(volume));
                Check(pipeVoice.setPaused(false));
                return true;
            }
            catch (Exception e) { if (pipeVoice.hasHandle()) pipeVoice.stop(); Report(e); return false; }
        }

        void UpdatePipe()
        {
            Vector3 position = player.transform.position;
            if (PumpStudy.Active || game.ActivatedCount != 1 || position.z < 4 || Mathf.Abs(position.x) >= 4)
            {
                nextPipeHit = -1;
                return;
            }
            if (nextPipeHit < 0) nextPipeHit = Time.time + UnityEngine.Random.Range(2f, 5f);
            if (Time.time < nextPipeHit) return;
            PlayPipe(PipePosition(UnityEngine.Random.Range(0, 4)),.115f);
            nextPipeHit = Time.time + UnityEngine.Random.Range(7f, 14f);
        }

        SampleShuffle steps;
        float walked,duck=1,duckUntil,airGuideLevel=1,powerGuideLevel=1;
        bool GuideIsActive => !PumpStudy.Active && game.CurrentDevice && game.CurrentDevice.SignalActive;
        void Awake(){Current=this;steps=new SampleShuffle(8,Environment.TickCount);player.Walked += CountSteps;}
        void Start()
        {
            try
            {
                air=FMODUnity.RuntimeManager.CreateInstance("event:/ambience-air");
                power=FMODUnity.RuntimeManager.CreateInstance("event:/ambience-power");
                Check(air.setParameterByName("Tension",0));Check(power.setParameterByName("Progress",0));
                Check(air.start());Check(power.start());Ready=true;
            }
            catch(Exception e){Report(e);}
        }
        static void Check(FMOD.RESULT result){if(result!=FMOD.RESULT.OK)throw new InvalidOperationException(result.ToString());}
        void Report(Exception e){Issue=e.Message;Debug.LogError("Soundscape: "+Issue,this);}
        void CountSteps(float distance)
        {
            if (distance <= 0) return;
            walked += distance;
            if (walked >= stepDistance)
            {
                walked %= stepDistance;
                PlayFootstep();
            }
        }
        void Update()
        {
            for(int i=oneShots.Count-1;i>=0;i--)
            {
                var voice=oneShots[i];voice.getPlaybackState(out var state);
                if(state==FMOD.Studio.PLAYBACK_STATE.STOPPED){voice.release();oneShots.RemoveAt(i);}
            }
            if(!Ready)return;
            UpdatePipe();
            ProgressValue=Mathf.MoveTowards(ProgressValue,game.ActivatedCount,Time.deltaTime*1.5f);
            power.setParameterByName("Progress",ProgressValue);
            air.setParameterByName("Tension",ProgressValue/3f);
            float target=game.Completed?0:Time.time<duckUntil?.5f:1;
            duck=Mathf.MoveTowards(duck,target,Time.deltaTime*(game.Completed?.7f:2));
            bool guide = GuideIsActive;
            float distance = guide ? game.CurrentDevice.DistanceSupport : 0f;
            float rate = Time.deltaTime * 1.4f;
            airGuideLevel=Mathf.MoveTowards(airGuideLevel,guide ? Mathf.Lerp(.84f,.58f,distance) : 1f,rate);
            powerGuideLevel=Mathf.MoveTowards(powerGuideLevel,guide ? Mathf.Lerp(.80f,.53f,distance) : 1f,rate);
            air.setVolume(duck*airGuideLevel);power.setVolume(duck*powerGuideLevel);
        }
        internal bool UsesGrateSurface(Vector3 position)
        {
            return OnSurface(workshopGrate,position) || OnSurface(loadingGrate,position) ||
                (position.z > 4 && Mathf.Abs(position.x) < 4);
        }

        static bool OnSurface(BoxCollider surface,Vector3 position)
        {
            if (!surface) return false;
            var bounds = surface.bounds;
            return bounds.Contains(new Vector3(position.x,bounds.center.y,position.z));
        }

        public bool PlayFootstep()
        {
            int selected=steps.Next();
            float guideTrim=GuideIsActive ? .84f : 1f;
            var pos = player.transform.position;
            bool plate = (pos.x < -1.4f && pos.z < -4) || (pos.z < -10 && pos.x > -1.4f);
            bool grate = UsesGrateSurface(pos);
            guideTrim *= player.FootstepVolume;
            if (!PumpStudy.Active && game.exitPresence)
                game.exitPresence.HearStep(pos,grate);
            if (!PumpStudy.Active && (plate || grate))
            {
                int kind = grate ? 1 : 0;
                try
                {
                    if (!treads[kind].hasHandle())
                        Check(FMODUnity.RuntimeManager.CoreSystem.createSound(System.IO.Path.Combine(Application.streamingAssetsPath, plate ? "tread-plate.wav" : "tread-grid.wav"), FMOD.MODE._2D, out treads[kind]));
                    Check(FMODUnity.RuntimeManager.CoreSystem.playSound(treads[kind], default, true, out var layer));
                    Check(layer.setVolume((player.Running ? .34f : .22f)*guideTrim));
                    Check(layer.setPaused(false));
                }
                catch (Exception e) { Report(e); }
            }
            bool ok=Play("event:/step-"+(selected+1).ToString("00"),Vector3.zero,(player.Running ? .83f : .62f)*guideTrim,UnityEngine.Random.Range(.96f,1.04f),false);
            if(ok){FootstepsPlayed++;LastFootstepIndex=selected;}
            return ok;
        }
        public bool PlayGate(Vector3 position,string path="event:/gate-open"){return Play(path,position,.85f,UnityEngine.Random.Range(.98f,1.02f),true);}
        public void Activation(Vector3 position)
        {
            duckUntil=Time.time+1.5f;
            Play("event:/relay-click",Vector3.zero,.6f,1,false);
            Play("event:/power-on",position,.65f,UnityEngine.Random.Range(.98f,1.02f),true);
        }
        bool Play(string path,Vector3 position,float volume,float pitch,bool spatial)
        {
            FMOD.Studio.EventInstance instance=default;
            try
            {
                instance=FMODUnity.RuntimeManager.CreateInstance(path);
                if(spatial)Check(instance.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(position)));
                Check(instance.setVolume(volume));Check(instance.setPitch(pitch));Check(instance.start());
                oneShots.Add(instance);return true;
            }
            catch(Exception e)
            {
                if(instance.isValid()){instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);instance.release();}
                Report(e);return false;
            }
        }
        void OnDestroy()
        {
            foreach (var tread in treads) if (tread.hasHandle()) tread.release();
            if (pipeVoice.hasHandle()) pipeVoice.stop();
            if (pipeSample.hasHandle()) pipeSample.release();
            if (player) player.Walked -= CountSteps;
            foreach(var voice in oneShots) if(voice.isValid()){voice.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);voice.release();}
            oneShots.Clear();
            if(air.isValid()){air.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);air.release();}
            if(power.isValid()){power.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);power.release();}
            if(Current==this)Current=null;
        }
    }
}
