using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public Transform ventHatch;
        public Transform ventFilter;
        public Transform ventFaultOrigin;
        public Transform ventAirVane;
        public GameObject ventFaultLight;
        public GameObject ventClearLight;

        internal bool TurbineStarted => devices[0].MotorStarted;
        internal bool VentHatchOpen { get; private set; }

        void StartVentMotor()
        {
            devices[0].MotorStarted = true;
            devices[0].SignalOriginOverride = ventFaultOrigin;
            if (ventFaultLight) ventFaultLight.SetActive(true);
            if (recorder) recorder.Mark("turbina_avviata");
        }

        Transform AimedVentPart()
        {
            if (ActivatedCount != 0 || !ventHatch ||
                !Physics.Raycast(view.transform.position, view.transform.forward, out var hit, interactionDistance))
                return null;

            if (!VentHatchOpen && hit.transform.IsChildOf(ventHatch)) return ventHatch;
            if (VentHatchOpen && ventFilter && hit.transform.IsChildOf(ventFilter)) return ventFilter;
            return null;
        }

        internal bool TryServiceVent()
        {
            if (Screen != ScreenState.Playing || !TurbineStarted) return false;
            var part = AimedVentPart();
            if (!part) return false;
            if (part == ventHatch)
            {
                VentHatchOpen = true;
                if (FacilitySoundscape.Current) FacilitySoundscape.Current.PlayGate(ventHatch.position);
                if (recorder) recorder.Mark("sportello_filtro_aperto");
                return true;
            }

            ventFilter.gameObject.SetActive(false);
            if (ventFaultLight) ventFaultLight.SetActive(false);
            if (ventClearLight) ventClearLight.SetActive(true);
            devices[0].SignalOriginOverride = null;
            if (recorder) recorder.Mark("filtro_ventilazione_rimosso");
            RestoreCurrentDevice();
            return true;
        }

        string VentRepairPrompt()
        {
            var part = AimedVentPart();
            if (!part) return null;
            if (!TurbineStarted) return "AVVIA PRIMA LA TURBINA";
            return part == ventHatch ? "[ E ]  APRI LO SPORTELLO" : "[ E ]  RIMUOVI IL FILTRO";
        }

        void UpdateVentRepair()
        {
            if (VentHatchOpen)
                ventHatch.localPosition = Vector3.MoveTowards(ventHatch.localPosition, Vector3.up*.78f, Time.deltaTime*1.6f);
            if (ActivatedCount > 0 && ventAirVane)
                ventAirVane.localRotation = Quaternion.RotateTowards(ventAirVane.localRotation,
                    Quaternion.Euler(-53,0,0), Time.deltaTime * 110f);
        }
    }
}
