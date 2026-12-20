# Chhat Hopper

A rooftop jetpack runner set over old Lahore on Basant day. Semester project for **CG223 Game Programming** (Fall 2026, BSCGD-V) by **Muhammad Zakria (241952)**.

Inspired by *Jetpack Jump* (Kwalee) — the launch-and-upgrade core mechanic only. Name, art, sound and setting are original.

## The twist: Roof Choice
Swipe between three rows of rooftops. Every roof changes your next bounce:

| Roof | Effect |
|---|---|
| Tin | fast, low skim |
| Water tank | big high bounce, slower |
| Clothesline | soft catch, always bounces |
| Gap | the run ends |

## Controls
| | Phone | PC / browser |
|---|---|---|
| Start, jump, bounce | tap | Space / click |
| Jetpack | hold | hold Space / mouse |
| Change row | swipe left / right | A / D or arrow keys |
| Pause | ⏸ button | Esc |

## Content
- 10 zones (300 m – 1,500 m), 3 stars each
- 4 upgrades (ScriptableObjects): Jump Power, Jetpack Fuel, Offline Earnings, Coin Magnet
- 3 jetpack evolutions
- Hazards: gaps, kite strings, pigeon flocks, the Giant Patang boss (Animator + state machine)
- Online feature: live Lahore wind from the Open-Meteo API gives a coin bonus; works offline
- Low-poly 3D athlete modelled in Blender (`Assets/ChhatHopper/Art/Source/Blender/athlete_build.py`)

## Project layout
```
Assets/ChhatHopper/
  Scripts/        gameplay (PlayerController, GameManager, LevelBuilder, InputReader, CameraFollow ...)
    Core/         SaveSystem, Economy, LahoreWind (online), GraphicsQuality
    Data/         ScriptableObject types (LevelData, UpgradeData, RoofType, PlayerTuning, GameConfig)
    UI/           every screen
    World/        PlayerRig3D, BossKite, PigeonFlock, KiteString, Billboard ...
  Editor/         menu "Chhat Hopper": builds the scene, UI, zones and every build
  Data/           ScriptableObject assets (zones, upgrades, tuning)
  Art/, UI/       sprites, atlases, 3D models, Blender source
Assets/WebGLTemplates/ChhatPortrait/   portrait web page for the WebGL build
```

## Building
Unity **6000.3.18f1** (URP). Open the project, then use the **Chhat Hopper** menu:
`Build Game Scene`, `Build Android (.apk)`, `Build WebGL`, `Build Windows (.exe)`.

Or from a terminal with Unity closed (build Android in its own run):
```
Unity.exe -batchmode -quit -projectPath <this folder> -executeMethod ChhatHopperSetup.BatchBuild -targets=android
Unity.exe -batchmode -quit -projectPath <this folder> -executeMethod ChhatHopperSetup.BatchBuild -targets=webgl,windows
```

The WebGL build must be served from a web address (a browser will not run it from `file://`).
Locally, double-click `PLAY Chhat Hopper.bat` inside the WebGL build folder.

## Credits
- Font: Roboto (Google) — Apache License 2.0
- Weather data: Open-Meteo.com — CC BY 4.0
- Music and sound effects: generated in code
- Engine and packages: Unity 6, URP, Cinemachine, TextMeshPro, Input System
- AI assistance declared in the AI-use log of the technical report
