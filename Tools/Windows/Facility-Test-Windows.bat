@echo off
setlocal EnableExtensions DisableDelayedExpansion
title Facility - test grafica Windows
pushd "%~dp0" || exit /b 1

rem Cerca solo un eseguibile Unity associato alla propria cartella dati.
set "GAME="
set "DATA="
for %%F in ("Facility.exe" "HorrorAudio.exe" "horror-audio.exe") do (
    if not defined GAME if exist "%%~F" if exist "%%~nF_Data\globalgamemanagers" (
        set "GAME=%%~F"
        set "DATA=%%~nF_Data"
    )
)
if not defined GAME goto :no_game
if not exist "UnityPlayer.dll" goto :incomplete

set "OUT=%CD%\Facility-Diagnostica"
if not exist "%OUT%" mkdir "%OUT%"
if not exist "%OUT%\" goto :no_write
> "%OUT%\Pacchetto.txt" echo FACILITY - verifica pacchetto Windows
>> "%OUT%\Pacchetto.txt" echo Eseguibile: %GAME%
>> "%OUT%\Pacchetto.txt" echo Cartella dati: %DATA%
if exist "%DATA%\Plugins\x86_64\libMetaXRAudioFMOD.dll" (
    >> "%OUT%\Pacchetto.txt" echo Meta XR Audio: DLL con nome richiesto PRESENTE
) else (
    >> "%OUT%\Pacchetto.txt" echo ATTENZIONE: libMetaXRAudioFMOD.dll MANCANTE
    if exist "%DATA%\Plugins\x86_64\MetaXRAudioFMOD.dll" >> "%OUT%\Pacchetto.txt" echo MetaXRAudioFMOD.dll presente, ma nome diverso da quello richiesto.
)
if exist "%DATA%\Plugins\x86_64\fmodstudio.dll" (
    >> "%OUT%\Pacchetto.txt" echo FMOD Studio DLL: PRESENTE
) else (
    >> "%OUT%\Pacchetto.txt" echo ATTENZIONE: fmodstudio.dll MANCANTE
    if exist "%DATA%\Plugins\x86_64\fmodstudioL.dll" >> "%OUT%\Pacchetto.txt" echo FMOD Studio logging DLL: PRESENTE
)
if exist "%DATA%\StreamingAssets\Master.bank" (
    >> "%OUT%\Pacchetto.txt" echo Master.bank: PRESENTE
) else (
    >> "%OUT%\Pacchetto.txt" echo ATTENZIONE: Master.bank MANCANTE
)
if exist "%DATA%\StreamingAssets\Master.strings.bank" (
    >> "%OUT%\Pacchetto.txt" echo Master.strings.bank: PRESENTE
) else (
    >> "%OUT%\Pacchetto.txt" echo ATTENZIONE: Master.strings.bank MANCANTE
)

:menu
cls
echo ===================================================
echo          FACILITY - TEST GRAFICA WINDOWS
echo ===================================================
echo.
echo  1. DirectX 11 - prova consigliata
echo  2. API predefinita della build - confronto
echo  3. DirectX 11 + qualita PC esplicita
echo  4. DirectX 12 - confronto opzionale
echo  Q. Esci
echo.
echo Tutte le prove avviano Facility in finestra 1280x800.
echo Scegli Play without sharing e verifica la scena iniziale.
echo Nessun dato viene inviato da questo script.
echo Il log viene salvato accanto al gioco in Facility-Diagnostica.
echo.
type "%OUT%\Pacchetto.txt"
echo.
choice /c 1234Q /n /m "Premi 1, 2, 3, 4 oppure Q: "
if errorlevel 5 goto :end
if errorlevel 4 goto :dx12
if errorlevel 3 goto :dx11pc
if errorlevel 2 goto :auto
if errorlevel 1 goto :dx11
goto :menu

:dx11
set "MODE=DX11"
set "FLAGS=-force-d3d11"
goto :run
:auto
set "MODE=Default"
set "FLAGS="
goto :run
:dx12
set "MODE=DX12"
set "FLAGS=-force-d3d12"
goto :run
:dx11pc
set "MODE=DX11-PC"
set "FLAGS=-force-d3d11 -screen-quality PC"
goto :run

:run
set "LOG=%OUT%\Player-%MODE%.log"
echo.
echo Avvio Facility - %MODE% ...
echo Il log verra scritto in "%LOG%".
start "" /wait "%CD%\%GAME%" %FLAGS% -screen-fullscreen 0 -screen-width 1280 -screen-height 800 -logFile "%LOG%"
set "RESULT=%ERRORLEVEL%"
>> "%OUT%\Pacchetto.txt" echo Test %MODE% - codice uscita: %RESULT%
if exist "%LOG%" (
    echo.
    echo Log salvato. Righe principali:
    findstr /i /c:"Direct3D" /c:"GfxDevice" /c:"Renderer:" /c:"Vendor:" /c:"Driver:" "%LOG%"
    echo.
    echo Per la diagnosi e sufficiente inviare la cartella Facility-Diagnostica.
) else (
    echo Nessun log creato: il gioco potrebbe non essere partito.
)
echo.
pause
goto :menu

:no_game
echo Non ho trovato Facility.exe con la corrispondente cartella _Data.
echo Estrai tutto il pacchetto Windows e metti questo BAT nella cartella dell'eseguibile.
pause
goto :end
:incomplete
echo UnityPlayer.dll mancante. Estrai l'intero pacchetto del gioco, non solo l'eseguibile.
pause
goto :end
:no_write
echo Impossibile scrivere la cartella diagnostica. Estrai il gioco in una cartella scrivibile.
pause
:end
popd
endlocal
