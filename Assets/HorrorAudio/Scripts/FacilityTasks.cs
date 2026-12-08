using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public Transform spareFuse;
        public GameObject installedFuse;
        public Transform fuseCabinetDoor;
        public Transform fuseSignalOrigin;
        internal bool FuseCabinetOpen { get; private set; }
        internal bool HasFuse { get; private set; }

        const float PrimeDuration = 1.65f;
        float primeTime;
        bool atVentControl;

        internal bool AdvanceVentilation(bool held, float seconds)
        {
            if (!held || Screen != ScreenState.Playing || ActivatedCount != 0 || TurbineStarted || !IsAimingAt(devices[0]))
            {
                ResetVentilation();
                return false;
            }
            primeTime = Mathf.Min(PrimeDuration, primeTime + seconds);
            devices[0].StartProgress = primeTime / PrimeDuration;
            return primeTime >= PrimeDuration && TryActivate();
        }

        void ResetVentilation()
        {
            primeTime = 0;
            devices[0].StartProgress = 0;
        }

        bool AimingAtFuseCabinet()
        {
            return ActivatedCount == 2 && fuseCabinetDoor && !FuseCabinetOpen &&
                Physics.Raycast(view.transform.position, view.transform.forward, out var hit, interactionDistance) &&
                hit.transform.IsChildOf(fuseCabinetDoor);
        }

        internal bool TryOpenFuseCabinet()
        {
            if (Screen != ScreenState.Playing || !AimingAtFuseCabinet()) return false;
            FuseCabinetOpen = true;
            if (FacilitySoundscape.Current)
                FacilitySoundscape.Current.PlayGate(fuseCabinetDoor.position);
            return true;
        }

        void UpdateFuseCabinet()
        {
            if (FuseCabinetOpen)
                fuseCabinetDoor.localRotation = Quaternion.RotateTowards(fuseCabinetDoor.localRotation,
                    Quaternion.Euler(0, 115, 0), 250 * Time.deltaTime);
        }

        bool AimingAtFuse()
        {
            return ActivatedCount == 2 && (!fuseCabinetDoor || FuseCabinetOpen) && !HasFuse && spareFuse && spareFuse.gameObject.activeInHierarchy &&
                Physics.Raycast(view.transform.position, view.transform.forward, out var hit, interactionDistance) &&
                hit.transform.IsChildOf(spareFuse);
        }

        internal bool TryTakeFuse()
        {
            if (Screen != ScreenState.Playing || !AimingAtFuse()) return false;
            HasFuse = true;
            devices[2].SignalOriginOverride = null;
            spareFuse.gameObject.SetActive(false);
            if (recorder) recorder.Mark("fusibile_raccolto");
            return true;
        }

        internal string CurrentObjective()
        {
            switch (ActivatedCount)
            {
                case 0:
                    if (!TurbineStarted) return "Find the ventilation control.";
                    return VentHatchOpen ? "Remove the clogged filter." : "Follow the sound into the workshop.";
                case 1:
                    if (!entryGates[1].IsOpen) return "Follow the signal to the pump room.";
                    return pumpControls && !PumpPressureReleased ? "Find the active branch and turn its valve."
                        : "Restart the pumps at the active control.";
                case 2:
                    if (HasFuse) return "Insert the fuse at the generator.";
                    return FuseCabinetOpen ? "Take the fuse." : "Follow the muffled signal to the fuse.";
                default:
                    return "Follow the emergency lights to the exit.";
            }
        }

        internal string InteractionHint()
        {
            if (AtPumpDoor()) return entryGates[1].Ajar ? "Press E to open the door." : "Press E to crack the door.";
            if (TurbineStarted)
            {
                var ventPart = AimedVentPart();
                if (ventPart) return ventPart == ventHatch ? "Press E to open the hatch." : "Press E to remove the filter.";
            }
            if (AimedPumpValve() >= 0 && !PumpPressureReleased) return "Press E to turn the valve.";
            if (AimingAtFuseCabinet()) return "Press E to open the cabinet.";
            if (AimingAtFuse()) return "Press E to take the fuse.";

            var device = AimedDevice();
            if (!device || !device.enabled || device != CurrentDevice) return null;
            if (ActivatedCount == 0) return TurbineStarted ? null : "Hold E to start the turbine.";
            if (ActivatedCount == 1) return pumpControls && !PumpPressureReleased ? null : "Press E to restart the pumps.";
            return spareFuse && !HasFuse ? null : "Press E to install the fuse.";
        }
    }
}
