using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public Transform spareFuse;
        public GameObject installedFuse;
        internal bool HasFuse { get; private set; }

        const float PrimeDuration = 1.65f;
        float primeTime;
        bool atVentControl;

        internal bool AdvanceVentilation(bool held, float seconds)
        {
            if (!held || Screen != ScreenState.Playing || ActivatedCount != 0 || !IsAimingAt(devices[0]))
            {
                primeTime = 0;
                return false;
            }
            primeTime = Mathf.Min(PrimeDuration, primeTime + seconds);
            return primeTime >= PrimeDuration && TryActivate();
        }

        bool AimingAtFuse()
        {
            return ActivatedCount == 2 && !HasFuse && spareFuse && spareFuse.gameObject.activeInHierarchy &&
                Physics.Raycast(view.transform.position, view.transform.forward, out var hit, interactionDistance) &&
                hit.transform.IsChildOf(spareFuse);
        }

        internal bool TryTakeFuse()
        {
            if (Screen != ScreenState.Playing || !AimingAtFuse()) return false;
            HasFuse = true;
            spareFuse.gameObject.SetActive(false);
            if (recorder) recorder.Mark("fusibile_raccolto");
            return true;
        }

        string Objective()
        {
            switch (ActivatedCount)
            {
                case 0: return "Ventilazione · Tieni premuto E sul quadro per avviare la turbina.";
                case 1: return "Pompe · Al bivio segui il segnale e trova il quadro attivo.";
                case 2: return HasFuse ? "Generatore · Porta il fusibile al generatore e inseriscilo con E."
                    : "Generatore · Recupera il fusibile nel deposito ricambi.";
                default: return "Raggiungi l’uscita verde.";
            }
        }

        string DevicePrompt(DeviceBeacon aimed)
        {
            if (AimingAtFuse()) return "[ E ]  PRENDI IL FUSIBILE";
            if (!aimed) return null;
            if (!aimed.enabled) return "QUADRO DI RISERVA";
            if (aimed.Activated) return "SISTEMA ATTIVO";
            if (aimed != CurrentDevice) return "RIPRISTINA PRIMA GLI ALTRI SISTEMI";
            if (ActivatedCount == 0) return "[ TIENI E ]  AVVIA LA TURBINA";
            if (ActivatedCount == 2 && spareFuse)
                return HasFuse ? "[ E ]  INSERISCI IL FUSIBILE" : "MANCA IL FUSIBILE · CERCA NEL DEPOSITO";
            return "[ E ]  RIATTIVA LE POMPE";
        }
    }
}
