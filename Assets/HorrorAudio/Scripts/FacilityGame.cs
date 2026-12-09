using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HorrorAudio
{
    public sealed partial class FacilityGame : MonoBehaviour
    {
        public FirstRoomPlayer player;
        public Camera view;
        public DeviceBeacon[] devices;
        public PowerGate[] entryGates;
        public PowerGate exitGate;
        public FacilityPresence exitPresence;
        public int ActivatedCount { get; private set; }
        public bool Completed { get; private set; }
        public DeviceBeacon CurrentDevice => ActivatedCount < devices.Length ? devices[ActivatedCount] : null;
        public float interactionDistance = 2.2f;
        float startedAt, elapsed;
        internal PumpStudy study;
        GameplayRecorder recorder;
        static int sharing;
        static bool continueGame, retryExit;
        internal bool TestMode;
        internal enum ScreenState { Menu, Sharing, Controls, Playing, Paused, Settings, Complete, Failed, StudySetup, StudyDone }
        internal ScreenState Screen { get; private set; } = ScreenState.Menu;
        ScreenState settingsReturn;
        bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetChoice() { sharing=0; continueGame=false; retryExit=false; Time.timeScale=1; }
        void Awake() { player.menuManaged=true; }
        void Start()
        {
            GameplayRecorder.ResumePending();
            study = new PumpStudy(this);
            if (PumpStudy.Active && pumpControls) pumpControls.SetActive(false);
            study.PrepareRoom();
            if (PlayerPrefs.HasKey("FacilityFullscreen")) UnityEngine.Screen.fullScreen=PlayerPrefs.GetInt("FacilityFullscreen")==1;
            if (PumpStudy.Active) { SetScreen(ScreenState.Playing); study.StartTrial(); return; }
            foreach (var device in devices) device.FacilityGuideMix = true;
            if (Application.isBatchMode || (continueGame && sharing!=0)) StartGame();
            else SetScreen(ScreenState.Menu);
        }
        internal void OpenPlay() { if(Screen==ScreenState.Menu) SetScreen(ScreenState.Sharing); }
        internal void Choose(bool share)
        {
            if (started) return;
            sharing=share?1:-1;
            SetScreen(ScreenState.Controls);
        }
        internal void DismissControls() { if(Screen==ScreenState.Controls) StartGame(); }
        void StartGame()
        {
            if(started)return;
            started=true;
            SetScreen(ScreenState.Playing);
            startedAt=Time.time;
            entryGates[0].Open();
            if(sharing==1) recorder=GameplayRecorder.Begin(this);
            if (retryExit) RestoreExitCheckpoint();
            else devices[0].BeginSignal();
        }
        internal void SetScreen(ScreenState state)
        {
            Screen=state;
            if (state != ScreenState.Playing) ResetVentilation();
            if (state == ScreenState.Failed || state == ScreenState.Complete)
                FacilitySoundscape.Current?.StopFinaleAudio();
            bool playing=state==ScreenState.Playing;
            Time.timeScale=playing?1:0;
            bool canMove = playing && !(PumpStudy.Active && study != null && study.Finished);
            player.frozen=!canMove;
            player.Capture(canMove);
            SetAudioPaused(!playing);
        }
        static void SetAudioPaused(bool paused)
        {
            if(!FMODUnity.RuntimeManager.IsInitialized && !paused)return;
            var studio=FMODUnity.RuntimeManager.StudioSystem;
            if(studio.getBus("bus:/",out var bus)==FMOD.RESULT.OK) bus.setPaused(paused);
            if(FMODUnity.RuntimeManager.CoreSystem.getMasterChannelGroup(out var master)==FMOD.RESULT.OK) master.setPaused(paused);
        }
        internal void Pause() { if(Screen==ScreenState.Playing) SetScreen(ScreenState.Paused); }
        internal void Resume() { if(Screen==ScreenState.Paused) SetScreen(ScreenState.Playing); }
        internal void OpenSettings()
        {
            if(Screen!=ScreenState.Menu && Screen!=ScreenState.Paused)return;
            settingsReturn=Screen; SetScreen(ScreenState.Settings);
        }
        internal void CloseSettings() { if(Screen==ScreenState.Settings) {PlayerPrefs.Save();SetScreen(settingsReturn);} }
        internal void ReturnToMenu()
        {
            if(recorder) recorder.End("ritorno_menu");
            if(PumpStudy.Active) { study.Finish("interrupted"); study.EndLogging(); PumpStudy.CancelSession(); }
            sharing=0; continueGame=false; retryExit=false;
            RestartScene();
        }
        public void Restart()
        {
            if(recorder) recorder.End("riavvio");
            continueGame=true;
            RestartScene();
        }
        internal void LoseToExitPresence()
        {
            if (Screen != ScreenState.Playing) return;
            if (recorder) recorder.End("raggiunto_all_uscita");
            SetScreen(ScreenState.Failed);
        }

        internal void RetryExit()
        {
            if (Screen != ScreenState.Failed) return;
            retryExit = true;
            Restart();
        }

        void RestartScene()
        {
            Time.timeScale=1; SetAudioPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        internal void QuitGame()
        {
            if(recorder) recorder.End("uscita");
            Time.timeScale=1;SetAudioPaused(false);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        internal void HandleFocus(bool focus) { if(!focus && !TestMode) Pause(); }
        void OnApplicationFocus(bool focus) { HandleFocus(focus); }
        internal bool IsAimingAt(DeviceBeacon device) => AimedDevice() == device;
        void OnDestroy()
        {
            study?.Finish("interrupted");study?.EndLogging();
            if(recorder)recorder.End("chiusura");
            Time.timeScale=1;SetAudioPaused(false);DisposeMenuTextures();
            DisposeBlackout();
        }
        DeviceBeacon AimedDevice()
        {
            if(!Physics.Raycast(view.transform.position,view.transform.forward,out RaycastHit hit,interactionDistance))return null;
            return hit.collider.GetComponentInParent<DeviceBeacon>();
        }
        bool AtPumpDoor()
        {
            if (ActivatedCount != 1) return false;
            var delta=entryGates[1].transform.position+Vector3.up*1.6f-view.transform.position;
            return !entryGates[1].IsOpen && delta.magnitude<2.3f && Vector3.Dot(delta.normalized,view.transform.forward)>.65f;
        }
        public bool TryActivate()
        {
            if(Screen!=ScreenState.Playing || Completed || CurrentDevice==null || AimedDevice()!=CurrentDevice)
            {if(recorder)recorder.Mark("interazione_errata");return false;}
            if (ActivatedCount == 0)
            {
                if (TurbineStarted || primeTime < PrimeDuration) return false;
                if (ventFilter)
                {
                    StartVentMotor();
                    return true;
                }
            }
            if (ActivatedCount == 1 && pumpControls && !PumpPressureReleased) return false;
            if (ActivatedCount == 2 && spareFuse && !HasFuse) return false;
            RestoreCurrentDevice();
            return true;
        }

        void RestoreCurrentDevice()
        {
            if (ActivatedCount == 2 && installedFuse) installedFuse.SetActive(true);
            if(recorder)recorder.Mark("ripristino");
            CurrentDevice.Activate();ActivatedCount++;
            if(CurrentDevice!=null)
            {
                if(ActivatedCount==1)entryGates[1].Crack();else entryGates[ActivatedCount].Open();
                if (ActivatedCount == 2) CurrentDevice.SignalOriginOverride = fuseSignalOrigin;
                CurrentDevice.BeginSignal();
            }
            else PowerExit();
        }
        void Update()
        {
            var keys=Keyboard.current;
            if(keys!=null && keys.escapeKey.wasPressedThisFrame)
            {
                if(Screen==ScreenState.Playing)Pause();
                else if(Screen==ScreenState.Paused)Resume();
                else if(Screen==ScreenState.Settings)CloseSettings();
                else if(Screen==ScreenState.Sharing || Screen==ScreenState.StudySetup || Screen==ScreenState.StudyDone)SetScreen(ScreenState.Menu);
                else if(Screen==ScreenState.Controls)SetScreen(ScreenState.Sharing);
                return;
            }
            if(Screen!=ScreenState.Playing)return;
            if(PumpStudy.Active){study.Tick();return;}
            UpdateVentRepair();
            UpdatePumpControls();
            UpdateFuseCabinet();
            if (ActivatedCount == devices.Length) UpdateExitGuides();
            atVentControl = ActivatedCount == 0 && !TurbineStarted && Cursor.lockState == CursorLockMode.Locked && IsAimingAt(devices[0]);
            if (AdvanceVentilation(atVentControl && keys != null && keys.eKey.isPressed, Time.deltaTime)) return;
            if(!Completed && !atVentControl && keys!=null && keys.eKey.wasPressedThisFrame && Cursor.lockState==CursorLockMode.Locked)
            {
                if(!AtPumpDoor()) { if (!TryServiceVent() && !TryTurnPumpValve() && !TryOpenFuseCabinet() && !TryTakeFuse()) TryActivate(); }
                else if(entryGates[1].Ajar){entryGates[1].Open();if(recorder)recorder.Mark("porta_aperta");}
                else {entryGates[1].Crack();if(recorder)recorder.Mark("porta_socchiusa");}
            }
            if (!Completed && AtFinalExit())
            {
                if(recorder)recorder.End("fine");
                Completed=true;elapsed=Time.time-startedAt;SetScreen(ScreenState.Complete);
                Debug.Log("HORROR_AUDIO_FACILITY_COMPLETE seconds="+elapsed.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            }
        }
    }
}
