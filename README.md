# Facility

Facility is a first-person horror game developed for the Procedural and Spatial Sound course at the University of Milan. Players follow sound cues to restore an industrial plant and reach the exit. The project combines Unity gameplay with FMOD events and Meta XR binaural rendering.

## Authors

Tahir Agalliu and Francesco Lops, Department of Computer Science, University of Milan.

- Francesco Lops developed the environment, level layout and progression, gameplay sequences, and audio mix refinements.
- Tahir Agalliu developed the spatial audio integration for the turbine and fuse cabinet, the listening study, and the recording and analysis tools.
- Both authors developed the game concept and integrated spatial audio into the gameplay.

## Run Facility

Download the platform archive from the [Facility 0.9.6 release](https://github.com/francescolops04/facility/releases/tag/v0.9.6).

- **Windows x64:** extract the complete ZIP and open `Facility.exe`. Keep the Unity data directory and bundled libraries alongside the executable.
- **macOS 12 or later (Apple Silicon):** extract the ZIP and open `Facility.app`. macOS may require approval on first launch because the application uses an ad hoc signature.

Use stereo headphones. Choose **Play** for the campaign. Move with **WASD**, look with the mouse, and use **E** to interact. Choose **Play without sharing** to play without sending gameplay records.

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

  The Windows release uses Direct3D 11 with the BitBlt presentation model. When preparing a Windows Build Profile, retain the project's graphics API and swap-chain settings.

### Windows graphics troubleshooting

The [Windows diagnostic launcher](Tools/Windows/Facility-Test-Windows.bat) can start the player in a window and write a local diagnostic log. Copy it alongside `Facility.exe` and select **2** to use the executable's default graphics settings. The Direct3D 12 comparison is intended for older diagnostic builds that include that graphics API.

The Unity verification entry point is `HorrorAudio.Editor.VerifyFacility.Run`. It exercises the listening task, campaign progression, and audio before building the macOS player. Run the analysis checks from the repository root with:

```sh
python3 -m unittest discover -s Studio/tests
```

The version evaluated in the paper is **0.9.6**, commit `5956539cdcea`.
