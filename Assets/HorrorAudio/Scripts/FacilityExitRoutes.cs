using UnityEngine;

namespace HorrorAudio
{
    public sealed partial class FacilityGame
    {
        public PowerGate serviceEntry;
        public PowerGate serviceJunction;
        public Transform mainRouteSwitch;
        public Transform serviceRouteSwitch;
        public GameObject mainRouteIndicator;
        public GameObject serviceRouteIndicator;

        internal enum ExitRoute { None, Main, Service }
        internal ExitRoute SelectedExitRoute { get; private set; }

        bool HasExitChoice => serviceEntry && serviceJunction && mainRouteSwitch && serviceRouteSwitch;

        ExitRoute AimedExitRoute()
        {
            if (!HasExitChoice || !Physics.Raycast(view.transform.position,view.transform.forward,out var hit,interactionDistance))
                return ExitRoute.None;
            if (hit.transform.IsChildOf(mainRouteSwitch)) return ExitRoute.Main;
            if (hit.transform.IsChildOf(serviceRouteSwitch)) return ExitRoute.Service;
            return ExitRoute.None;
        }

        internal bool TrySelectExitRoute()
        {
            if (Screen != ScreenState.Playing || Completed || ActivatedCount != devices.Length ||
                SelectedExitRoute != ExitRoute.None) return false;
            var route = AimedExitRoute();
            if (route == ExitRoute.None) return false;
            SelectedExitRoute = route;
            if (route == ExitRoute.Main)
            {
                if (mainRouteIndicator) mainRouteIndicator.SetActive(true);
                PowerExit();
                if (recorder) recorder.Mark("uscita_illuminata");
            }
            else
            {
                if (serviceRouteIndicator) serviceRouteIndicator.SetActive(true);
                serviceEntry.Open();
                serviceJunction.Open(false);
                if (recorder) recorder.Mark("uscita_servizio");
            }
            return true;
        }

        string ExitRoutePrompt()
        {
            var route = AimedExitRoute();
            if (route == ExitRoute.None) return null;
            if (ActivatedCount != devices.Length) return "RIPRISTINA PRIMA IL GENERATORE";
            if (SelectedExitRoute != ExitRoute.None)
                return route == SelectedExitRoute ? "LINEA ALIMENTATA" : "CORRENTE GIÀ ASSEGNATA";
            return route == ExitRoute.Main ? "[ E ]  ALIMENTA L’USCITA ILLUMINATA" : "[ E ]  APRI IL PASSAGGIO DI SERVIZIO";
        }

        string ExitObjective()
        {
            if (!HasExitChoice || SelectedExitRoute == ExitRoute.Main)
                return "Torna alla sala controllo e segui le luci verdi fino all’uscita.";
            if (SelectedExitRoute == ExitRoute.Service)
                return "Entra nella serranda di servizio del generatore e segui le luci d’emergenza.";
            return "Generatore attivo. Scegli quale percorso alimentare ai due interruttori.";
        }

        bool ReachedExit()
        {
            if (ActivatedCount != devices.Length) return false;
            bool open = SelectedExitRoute == ExitRoute.Service
                ? serviceEntry.FullyOpen && serviceJunction.FullyOpen
                : exitGate.FullyOpen;
            var position = player.transform.position;
            return open && position.z < -8.35f && Mathf.Abs(position.x) < 1.25f;
        }
    }
}
