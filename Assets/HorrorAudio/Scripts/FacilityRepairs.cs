using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public GameObject pumpControls;
        public Transform[] pumpValveWheels;
        public Transform[] pumpGaugeNeedles;
        public GameObject[] exitGuideLights;

        internal bool PumpPressureReleased { get; private set; }
        internal float DisplayedPumpPressure { get; private set; } = 1f;
        int turnedValve = -1;
        float wrongValveUntil;
        float exitPowerAt;
        int litExitGuides;

        int AimedPumpValve()
        {
            if (ActivatedCount != 1 || !pumpControls || !pumpControls.activeInHierarchy ||
                !Physics.Raycast(view.transform.position, view.transform.forward, out var hit, interactionDistance, ~0, QueryTriggerInteraction.Collide))
                return -1;

            for (int i = 0; i < pumpValveWheels.Length; i++)
                if (hit.transform.IsChildOf(pumpValveWheels[i])) return i;
            return -1;
        }

        internal bool TryTurnPumpValve()
        {
            if (Screen != ScreenState.Playing || PumpStudy.Active) return false;
            int valve = AimedPumpValve();
            if (valve < 0) return false;
            if (PumpPressureReleased || (WrongValveFeedback && turnedValve == valve)) return true;

            turnedValve = valve;
            // PrepareRoom places the emitting pump on the chosen side at the start of each run.
            if ((valve == 0) == (devices[1].transform.position.x < 0))
            {
                PumpPressureReleased = true;
                wrongValveUntil = 0;
                if (recorder) recorder.Mark("pressione_scaricata");
            }
            else
            {
                wrongValveUntil = Time.time + 1.8f;
                if (FacilitySoundscape.Current)
                    FacilitySoundscape.Current.PlayPipe(pumpValveWheels[valve].position);
                if (recorder) recorder.Mark("valvola_errata");
            }
            return true;
        }

        bool WrongValveFeedback => Time.time < wrongValveUntil;

        void UpdatePumpControls()
        {
            if (!pumpControls || ActivatedCount == 0) return;
            float pressure = PumpPressureReleased ? 0f : WrongValveFeedback ? 1f + .13f * Mathf.Sin(Time.time * 29f) : 1f;
            DisplayedPumpPressure = Mathf.MoveTowards(DisplayedPumpPressure, pressure, Time.deltaTime * 2.8f);
            for (int i = 0; i < pumpValveWheels.Length; i++)
            {
                float angle = i == turnedValve ? (PumpPressureReleased ? -90f : WrongValveFeedback ? -32f : 0f) : 0f;
                var wheel = pumpValveWheels[i];
                wheel.localRotation = Quaternion.RotateTowards(wheel.localRotation, Quaternion.Euler(0,0,angle), Time.deltaTime * 240f);
                pumpGaugeNeedles[i].localRotation = Quaternion.Euler(0,0,Mathf.LerpUnclamped(65f,-53f,DisplayedPumpPressure));
            }
        }

        void PowerExit(bool playBlackoutCue=true)
        {
            exitPowerAt = Time.time;
            exitGate.Open();
            StartBlackout(playBlackoutCue);
            UpdateExitGuides();
        }

        void UpdateExitGuides()
        {
            while (exitGuideLights != null && litExitGuides < exitGuideLights.Length &&
                Time.time >= exitPowerAt + litExitGuides * .32f)
            {
                exitGuideLights[litExitGuides].SetActive(true);
                litExitGuides++;
            }
        }
    }
}
