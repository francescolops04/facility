using System;
using FMOD;
using FMODUnity;
using UnityEngine;

namespace HorrorAudio
{
    // A short corridor and a more reverberant pump hall, with a continuous doorway transition.
    internal sealed class BeaconAcoustics : IDisposable
    {
        ChannelGroup output;
        DSP reverb, panner;
        float previousBlend = -1;
        internal bool Ready => reverb.hasHandle();

        internal static void Check(RESULT result)
        {
            if (result != RESULT.OK) throw new InvalidOperationException("Audio FMOD: " + result);
        }

        internal void Attach(FMOD.Studio.EventInstance voice, bool stereo)
        {
            Check(voice.getChannelGroup(out output));
            if (stereo)
            {
                if (!BypassSpatializer(output)) throw new InvalidOperationException("Spatializer Meta assente");
                Check(RuntimeManager.CoreSystem.createDSPByType(DSP_TYPE.PAN, out panner));
                Check(panner.setParameterInt((int)DSP_PAN.MODE, (int)DSP_PAN_MODE_TYPE.STEREO));
                Check(output.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, panner));
            }
            AttachRoom(RuntimeManager.CoreSystem, output);
        }

        internal void AttachRoom(FMOD.System system, ChannelGroup group)
        {
            output = group;
            Check(system.createDSPByType(DSP_TYPE.SFXREVERB, out reverb));
            Check(output.addDSP(CHANNELCONTROL_DSP_INDEX.HEAD, reverb));
        }

        static bool BypassSpatializer(ChannelGroup group)
        {
            Check(group.getNumDSPs(out int count));
            for (int i = 0; i < count; i++)
            {
                Check(group.getDSP(i, out var dsp));
                Check(dsp.getInfo(out string name, out _, out _, out _, out _));
                if (name.IndexOf("spatializer", StringComparison.OrdinalIgnoreCase) < 0 ||
                    name.IndexOf("meta", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Check(dsp.setBypass(true));
                return true;
            }
            Check(group.getNumGroups(out int children));
            for (int i = 0; i < children; i++)
            {
                Check(group.getGroup(i, out var child));
                if (BypassSpatializer(child)) return true;
            }
            return false;
        }

        internal void Pan(float pan) => Check(panner.setParameterFloat((int)DSP_PAN._2D_STEREO_POSITION, Mathf.Clamp(pan, -1, 1) * 100));

        internal void UpdateRoom(float z)
        {
            float blend = Mathf.InverseLerp(3.5f, 6, z);
            if (Mathf.Abs(blend - previousBlend) < .01f) return;
            previousBlend = blend;
            Set(DSP_SFXREVERB.DECAYTIME, Mathf.Lerp(420, 1450, blend));
            Set(DSP_SFXREVERB.EARLYDELAY, Mathf.Lerp(8, 24, blend));
            Set(DSP_SFXREVERB.WETLEVEL, Mathf.Lerp(-20, -12, blend));
        }

        void Set(DSP_SFXREVERB parameter, float value) => Check(reverb.setParameterFloat((int)parameter, value));

        public void Dispose()
        {
            if (panner.hasHandle())
            {
                if (output.hasHandle()) output.removeDSP(panner);
                panner.release();
                panner.clearHandle();
            }
            if (!reverb.hasHandle()) return;
            if (output.hasHandle()) output.removeDSP(reverb);
            reverb.release();
            reverb.clearHandle();
        }
    }
}
