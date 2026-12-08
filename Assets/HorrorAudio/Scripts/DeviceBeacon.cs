using System;
using UnityEngine;

namespace HorrorAudio
{
    public sealed class DeviceBeacon : MonoBehaviour
    {
        public const string EventPath = "event:/prototype-device";
        public string audioEvent = EventPath;
        public string displayName = "Dispositivo";
        public bool startSilent;
        public bool useSimpleOcclusion;
        public bool activationAudio;
        public Transform listener;
        public float Occlusion { get; private set; }
        float obstructionTarget,nextObstruction;
        bool parameterErrorReported;
        public bool SignalActive { get; private set; }
        public string AudioEvent => string.IsNullOrEmpty(audioEvent) ? EventPath : audioEvent;
        public bool Activated { get; private set; }
        internal float StartProgress { get; set; }
        internal bool MotorStarted { get; set; }
        public bool AudioReady { get; private set; }
        public string AudioIssue { get; private set; }
        FMOD.Studio.EventInstance instance;
        FMOD.DSP studyMeter;
        internal bool ReadSignal(out float left, out float right)
        {
            left = right = 0;
            if (!studyMeter.hasHandle())
            {
                if (!instance.isValid() || instance.getChannelGroup(out var group) != FMOD.RESULT.OK ||
                    group.getDSP(FMOD.CHANNELCONTROL_DSP_INDEX.HEAD, out var dsp) != FMOD.RESULT.OK ||
                    dsp.setMeteringEnabled(false, true) != FMOD.RESULT.OK) return false;
                studyMeter = dsp;
            }
            if (studyMeter.getMeteringInfo(IntPtr.Zero, out FMOD.DSP_METERING_INFO info) != FMOD.RESULT.OK ||
                info.numchannels < 2 || info.numsamples < 1) return false;
            left = info.rmslevel[0];
            right = info.rmslevel[1];
            return true;
        }
        public Renderer indicator;
        public Transform soundOrigin;
        internal Transform SignalOriginOverride { get; set; }
        public Transform SourceTransform => SignalOriginOverride ? SignalOriginOverride : soundOrigin ? soundOrigin : transform;
        void Start() { if (!startSilent) BeginSignal(); }
        readonly BeaconAcoustics acoustics = new BeaconAcoustics();
        public bool studyRendering, stereoRendering;
        internal bool FacilityGuideMix { get; set; }
        internal float DistanceSupport => listener
            ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.2f,9f,Vector3.Distance(listener.position,SourceTransform.position)))
            : 0f;
        public bool RoomReady => acoustics.Ready && string.IsNullOrEmpty(AudioIssue);
        public void BeginSignal()
        {
            if (Activated || SignalActive) return;
            try
            {
                if (!instance.isValid()) instance = FMODUnity.RuntimeManager.CreateInstance(AudioEvent);
                Check(instance.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(SourceTransform)), "posizione iniziale");
                if (useSimpleOcclusion) Check(instance.setParameterByName("Occlusion",0),"parametro occlusione");
                Check(instance.setPaused(useSimpleOcclusion), "pausa configurazione");
                Check(instance.start(), "avvio");
                if (useSimpleOcclusion)
                {
                    Check(FMODUnity.RuntimeManager.StudioSystem.flushCommands(), "sincronizzazione");
                    acoustics.Attach(instance, stereoRendering);
                    UpdateRendering();
                    Check(instance.setPaused(false), "riproduzione");
                }
                AudioReady = true;
                SignalActive = true;
                AudioIssue = null;
            }
            catch (Exception e)
            {
                AudioIssue = "Segnale FMOD non disponibile: " + e.Message;
                Debug.LogError(AudioIssue, this);
            }
        }
        static void Check(FMOD.RESULT result, string operation)
        {
            if (result != FMOD.RESULT.OK) throw new InvalidOperationException(operation + ": " + result);
        }
        void UpdateRendering()
        {
            var attributes = FMODUnity.RuntimeUtils.To3DAttributes(SourceTransform);
            if (listener && acoustics.Ready)
            {
                acoustics.UpdateRoom(listener.position.z);
                if (studyRendering)
                {
                    Vector3 relative = SourceTransform.position - listener.position;
                    Vector3 direction = relative.normalized;
                    // Render direction at a fixed radius. Apply the same distance law in both trials.
                    attributes.position = FMODUnity.RuntimeUtils.ToFMODVector(listener.position + direction);
                    // Matched at the fork using the two-channel RMS of a full signal cycle.
                    const float stereoReferenceGain = .569f;
                    float referenceGain = stereoRendering ? stereoReferenceGain : 1f;
                    BeaconAcoustics.Check(instance.setVolume(referenceGain / Mathf.Sqrt(Mathf.Max(1, relative.magnitude))));
                    if (stereoRendering) acoustics.Pan(Vector3.Dot(listener.right, direction));
                }
            }
            // Lift the distant guide before the authored 3D and occlusion mix, with similar levels up close.
            if (FacilityGuideMix && !studyRendering)
                Check(instance.setVolume(Mathf.Lerp(.95f,5.8f,DistanceSupport)),"livello segnale guida");
            BeaconAcoustics.Check(instance.set3DAttributes(attributes));
        }
        void LateUpdate()
        {
            // Update source position every frame, including after moving it in the Editor.
            if (instance.isValid() && SignalActive && !Activated && AudioIssue == null)
            {
                try { UpdateRendering(); } catch (Exception e) { AudioIssue = e.Message; Debug.LogError(AudioIssue, this); return; }
                if (useSimpleOcclusion && listener != null)
                {
                    if (Time.time>=nextObstruction)
                    {
                        nextObstruction=Time.time+.1f;
                        obstructionTarget=Obstructed()?1:0;
                    }
                    Occlusion=Mathf.MoveTowards(Occlusion,obstructionTarget,Time.deltaTime*3);
                    var result=instance.setParameterByName("Occlusion",Occlusion);
                    if(result!=FMOD.RESULT.OK && !parameterErrorReported)
                    {
                        parameterErrorReported=true;AudioIssue="Parametro Occlusion: "+result;Debug.LogError(AudioIssue,this);
                    }
                }
            }
        }
        public bool Obstructed()
        {
            if (!listener) return false;
            Vector3 ray=listener.position-SourceTransform.position;
            if(ray.magnitude<.1f)return false;
            foreach (var hit in Physics.RaycastAll(SourceTransform.position,ray.normalized,ray.magnitude-.05f,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(listener.root))continue;
                return true;
            }
            return false;
        }
        public void Activate(bool playAudio = true)
        {
            if (Activated) return;
            Activated = true;
            SignalActive = false;
            if (playAudio && activationAudio && FacilitySoundscape.Current != null) FacilitySoundscape.Current.Activation(SourceTransform.position);
            if (instance.isValid()) instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            if (indicator != null)
            {
                indicator.material.color = new Color(0.2f, 0.85f, 0.6f);
                indicator.material.SetColor("_EmissionColor", new Color(0.1f, 1.3f, 0.65f));
            }
        }
        void OnDestroy()
        {
            if (!instance.isValid()) return;
            acoustics.Dispose();
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            instance.release();
        }
    }
}
