# Facility

Facility is a first-person horror game developed for the Procedural and Spatial Sound course at the University of Milan. Players follow sound cues to restore an industrial plant and reach the exit. The project combines Unity gameplay with FMOD events and Meta XR binaural rendering.

## Authors

Tahir Agalliu and Francesco Lops, Department of Computer Science, University of Milan.

- Francesco Lops developed the environment, level layout and progression, gameplay sequences, and audio mix refinements.
- Tahir Agalliu developed the spatial audio integration for the turbine and fuse cabinet, the listening study, and the recording and analysis tools.
- Both authors developed the game concept and integrated spatial audio into the gameplay.

## Run Facility

Use stereo headphones. Extract the entire distribution archive before launching the game. On macOS, open the application bundle. On Windows, keep the executable alongside the accompanying Unity data directory and libraries.

Choose **Play** for the campaign. Move with **WASD**, look with the mouse, and use **E** to interact. Choose **Play without sharing** to play without sending gameplay records.

## Listening study

The pump-room task compares Meta XR binaural rendering with stereo panning. Each participant completes one practice round followed by eight recorded trials, covering combinations of renderer, target side, and a competing pipe sound. First-choice accuracy is the primary outcome. The pilot also records navigation behavior and listening responses.

Choose **Listening study** and enter an order from 1 to 8. **Start practice and save locally** writes study records to the application's persistent data folder under `ProvePompa`. **Share and start practice** allows optional upload to the project receiver when available. Choose sharing only for a session organised for data collection. The repository does not contain individual participant records.

- [Study design, procedure, and analysis](Studio/Protocollo_Facility.md)
- [Local records and optional upload](Studio/Raccolta_partite.md)

## Open the source project

1. Open the repository root in Unity **6000.6.7f1**.
2. Open `Assets/HorrorAudio/Scenes/Facility.unity` and enter Play mode.
3. For audio authoring, open the FMOD Studio project under `FMODProject/horror-audio/`. The Unity project includes the built banks in `Assets/StreamingAssets/`.

## Build the desktop applications

- **macOS:** use **Horror Audio → Crea app per Mac**. The application is written to `Builds/HorrorAudio.app`. The build command applies an ad hoc local signature. Distribution through Gatekeeper without a manual approval requires Developer ID signing and Apple notarization.
- **Windows x64:** install the Windows Build Support (Mono) module for the same Unity editor version. Download and extract [Meta XR Audio SDK for FMOD 85.0](https://developers.meta.com/vr/downloads/package/meta-xr-audio-sdk-fmod/). In Unity Build Profiles select Windows x64, include only `Facility.unity`, and build as `Facility.exe`. Copy the SDK file `FMOD/x64/MetaXRAudioFMOD.dll` into `Facility_Data/Plugins/x86_64/` under the name `libMetaXRAudioFMOD.dll`, matching the plugin name configured in FMOD. Include the SDK license and Windows third-party notices and distribute the entire build directory.

  The Windows Player is configured to prefer **Direct3D 11**, with Direct3D 12 as fallback. If a Windows Build Profile overrides Player Settings, make sure Direct3D 11 is first in its graphics API list. This compatibility setting does not change macOS rendering.

### Windows graphics troubleshooting

For an existing or newly built Windows distribution, copy [`Tools/Windows/Facility-Test-Windows.bat`](Tools/Windows/Facility-Test-Windows.bat) into the extracted game directory, alongside `Facility.exe`. Run the batch file and select **1** for a windowed Direct3D 11 test. Select **2** for the build's default graphics API, or **4** for an explicit Direct3D 12 comparison if that API is included in the build. Select **3** to test Direct3D 11 with the PC quality level explicitly selected. The launcher checks the required audio files and stores the Player logs in a local `Facility-Diagnostica` folder. Choose **Play without sharing** while troubleshooting. No diagnostic data is uploaded by the launcher.

The Unity verification entry point is `HorrorAudio.Editor.VerifyFacility.Run`. It exercises the listening task, campaign progression, and audio before building the macOS player. Run the analysis checks from the repository root with:

```sh
python3 -m unittest discover -s Studio/tests
```

The version evaluated in the paper is **0.9.6**, commit `5956539cdcea`.
