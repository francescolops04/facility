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

        string Objective()
        {
            switch (ActivatedCount)
            {
                case 0:
                    if (!TurbineStarted) return "Ventilazione · Tieni premuto E sul quadro per avviare la turbina.";
                    return VentHatchOpen ? "Ventilazione · Rimuovi il filtro ostruito."
                        : "Ventilazione · Segui il rumore della condotta e apri lo sportello.";
                case 1:
                    if (!pumpControls) return "Pompe · Al bivio segui il segnale e trova il quadro attivo.";
                    if (WrongValveFeedback) return "La pressione non scende. Ascolta e prova l’altro ramo.";
                    return PumpPressureReleased ? "Pompe · Pressione scaricata. Riattiva il quadro del ramo."
                        : "Pompe · Segui il segnale e apri la valvola sul ramo in pressione.";
                case 2: return HasFuse ? "Generatore · Porta il fusibile al generatore e inseriscilo con E."
                    : FuseCabinetOpen || !fuseCabinetDoor ? "Generatore · Recupera il fusibile nel deposito ricambi."
                    : "Generatore · Segui il segnale ovattato nel deposito ricambi.";
                default: return ExitObjective();
            }
        }

        string DevicePrompt(DeviceBeacon aimed)
        {
            if (ExitRoutePrompt() is string route) return route;
            if (VentRepairPrompt() is string repair) return repair;
            if (AimedPumpValve() >= 0) return PumpPressureReleased ? "PRESSIONE SCARICATA" : "[ E ]  GIRA LA VALVOLA";
            if (AimingAtFuseCabinet()) return "[ E ]  APRI L’ARMADIETTO";
            if (AimingAtFuse()) return "[ E ]  PRENDI IL FUSIBILE";
            if (!aimed) return null;
            if (!aimed.enabled) return "QUADRO DI RISERVA";
            if (aimed.Activated) return "SISTEMA ATTIVO";
            if (aimed != CurrentDevice) return "RIPRISTINA PRIMA GLI ALTRI SISTEMI";
            if (ActivatedCount == 0) return TurbineStarted ? "TURBINA IN MOTO · FILTRO OSTRUITO"
                : "[ TIENI E ]  AVVIA LA TURBINA";
            if (ActivatedCount == 2 && spareFuse)
                return HasFuse ? "[ E ]  INSERISCI IL FUSIBILE" : "MANCA IL FUSIBILE · CERCA NEL DEPOSITO";
            return pumpControls && !PumpPressureReleased ? "SCARICA LA PRESSIONE ALLA VALVOLA" : "[ E ]  RIATTIVA LE POMPE";
        }
    }
}
