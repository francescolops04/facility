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
        bool started;

        void Update()
        {
            if (PumpStudy.Active) return;
            running = Mathf.MoveTowards(running, device.Activated ? 1 : 0, Time.deltaTime * .45f);
            float speed = device.Activated ? 210 * running : Mathf.Max(0, Mathf.Sin(Time.time * 2)) * 14;
            rotor.Rotate(Vector3.forward, speed * Time.deltaTime, Space.Self);
            workLight.intensity = .55f + running * 3;
            if (!device.Activated) return;
            if (!started)
            {
                started = true;
                try
                {
                    BeaconAcoustics.Check(RuntimeManager.CoreSystem.createSound(System.IO.Path.Combine(Application.streamingAssetsPath, loopFile),
                        FMOD.MODE._3D | FMOD.MODE.LOOP_NORMAL, out sample));
                    BeaconAcoustics.Check(RuntimeManager.CoreSystem.playSound(sample, default, true, out voice));
                    var at = RuntimeUtils.ToFMODVector(rotor.position);
                    var velocity = new FMOD.VECTOR();
                    BeaconAcoustics.Check(voice.set3DAttributes(ref at, ref velocity));
                    BeaconAcoustics.Check(voice.setVolume(0));
                    BeaconAcoustics.Check(voice.setPaused(false));
                }
                catch (System.Exception e) { Debug.LogError(e, this); }
            }
            if (voice.hasHandle()) { voice.setVolume(running * .25f); voice.setPitch(.65f + running * .35f); }
        }
        void OnDestroy()
        {
            if (voice.hasHandle()) voice.stop();
            if (sample.hasHandle()) sample.release();
        }
    }
}
