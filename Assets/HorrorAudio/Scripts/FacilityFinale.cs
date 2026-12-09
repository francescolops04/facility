using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public BoxCollider finalExitZone;
        public GameObject emergencyLighting;
        public Light[] mainsLights;
        public Renderer[] mainsFixtures;

        internal bool Blackout { get; private set; }
        internal const float BlackoutExposure = -1.6f;
        VolumeProfile blackoutLook;

        void StartBlackout(bool playBlackoutCue)
        {
            if (!emergencyLighting || Blackout) return;
            Blackout = true;
            foreach (var light in mainsLights) if (light) light.enabled = false;
            foreach (var fixture in mainsFixtures) if (fixture) fixture.enabled = false;
            RenderSettings.ambientLight = new Color(.004f,.006f,.009f);
            RenderSettings.ambientIntensity = .04f;
            RenderSettings.reflectionIntensity = .20f;
            RenderSettings.fogColor = new Color(.004f,.006f,.009f);
            emergencyLighting.SetActive(true);
            var volume = emergencyLighting.AddComponent<Volume>();
            blackoutLook = ScriptableObject.CreateInstance<VolumeProfile>();
            blackoutLook.Add<ColorAdjustments>().postExposure.Override(BlackoutExposure);
            volume.sharedProfile = blackoutLook;
            volume.isGlobal = true;
            volume.priority = 60f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            if (exitPresence) exitPresence.Arm();
            FacilitySoundscape.Current?.BeginFinaleAudio(playBlackoutCue);
        }

        void DisposeBlackout()
        {
            if (!blackoutLook) return;
            foreach (var adjustment in blackoutLook.components) Destroy(adjustment);
            Destroy(blackoutLook);
        }

        bool AtFinalExit()
        {
            if (ActivatedCount != devices.Length || !exitGate.FullyOpen) return false;
            var at = player.transform.position;
            if (finalExitZone)
                return finalExitZone.bounds.Contains(at+Vector3.up*.92f);
            return at.z < -6.2f && Mathf.Abs(at.x) < 1.25f;
        }

        void RestoreExitCheckpoint()
        {
            retryExit = false;
            foreach (var device in devices) device.Activate(false);
            ActivatedCount = devices.Length;
            foreach (var gate in entryGates) gate.Open(false);
            HasFuse = true;
            if (spareFuse) spareFuse.gameObject.SetActive(false);
            if (installedFuse) installedFuse.SetActive(true);
            if (ventFilter) ventFilter.gameObject.SetActive(false);
            if (ventClearLight) ventClearLight.SetActive(true);
            if (ventHatch) VentHatchOpen = true;
            PumpPressureReleased = true;
            var generator = devices[2].transform;
            player.Respawn(generator.TransformPoint(new Vector3(0,.05f,-1.65f)),generator.rotation);
            PowerExit(false);
        }
    }
}
