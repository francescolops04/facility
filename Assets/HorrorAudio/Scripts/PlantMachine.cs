using UnityEngine;
using FMODUnity;

namespace HorrorAudio
{
    public sealed class PlantMachine : MonoBehaviour
    {
        public DeviceBeacon device;
        public Transform rotor;
        public Light workLight;
        public string loopFile;
        FMOD.Sound sample;
        FMOD.Channel voice;
        float running;
        bool playbackFailed;
        float LoopVolume => running * (device.FacilityGuideMix ? .22f : .25f);

        internal bool ReadLoop(out float volume, out float pitch)
        {
            volume = pitch = 0;
            return voice.hasHandle() && voice.getVolume(out volume) == FMOD.RESULT.OK &&
                voice.getPitch(out pitch) == FMOD.RESULT.OK;
        }

        void Update() => UpdateLoop(Time.deltaTime);

        internal void UpdateLoop(float seconds)
        {
            if (PumpStudy.Active) return;

            // Priming and rotor speed share the same control. An interrupted attempt
            // spins down before the loop is stopped, so release never cuts the sample.
            float target = device.Activated || device.MotorStarted ? 1 : device.StartProgress * .8f;
            float rate = target < running ? 1.4f : device.StartProgress > 0 ? 1.5f : .45f;
            running = Mathf.MoveTowards(running, target, seconds * rate);
            float speed = running > 0 ? 210 * running : Mathf.Max(0, Mathf.Sin(Time.time * 2)) * 14;
            rotor.Rotate(Vector3.forward, speed * seconds, Space.Self);
            workLight.intensity = .55f + running * 3;

            if (running <= 0)
            {
                StopLoop();
                return;
            }
            if (!voice.hasHandle() && !playbackFailed) StartLoop();
            if (voice.hasHandle())
            {
                voice.setVolume(LoopVolume);
                voice.setPitch(.65f + running * .35f);
            }
        }

        void StartLoop()
        {
            try
            {
                if (!sample.hasHandle())
                    BeaconAcoustics.Check(RuntimeManager.CoreSystem.createSound(System.IO.Path.Combine(Application.streamingAssetsPath, loopFile),
                        FMOD.MODE._3D | FMOD.MODE.LOOP_NORMAL, out sample));
                BeaconAcoustics.Check(RuntimeManager.CoreSystem.playSound(sample, default, true, out voice));
                var at = RuntimeUtils.ToFMODVector(rotor.position);
                var velocity = new FMOD.VECTOR();
                BeaconAcoustics.Check(voice.set3DAttributes(ref at, ref velocity));
                BeaconAcoustics.Check(voice.setVolume(LoopVolume));
                BeaconAcoustics.Check(voice.setPitch(.65f + running * .35f));
                BeaconAcoustics.Check(voice.setPaused(false));
            }
            catch (System.Exception e)
            {
                StopLoop();
                playbackFailed = true;
                Debug.LogError(e, this);
            }
        }

        void StopLoop()
        {
            if (!voice.hasHandle()) return;
            voice.stop();
            voice.clearHandle();
        }

        void OnDestroy()
        {
            StopLoop();
            if (sample.hasHandle()) sample.release();
        }
    }
}
