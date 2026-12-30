# Ceasefire (정전)

[한국어](README.md) | English

A single-player, third-person mech action game for Windows, built in Unity 6. All twelve missions and the ending can be played back to back.

C++ programs generate the maps and sounds, and Blender produces the mechs and weapons. Unity editor code then assembles the results into scenes and prefabs, so changing a map means changing code, not editing a scene.

![The four mechs used in the game](Docs/기체_화면.jpg)

## At a glance

| Item | Details |
| --- | --- |
| Engine | Unity 6000.3.5f2, URP 17.3, Input System 1.17 |
| Languages | C# (game and editor tools), C++17 (map and sound generators), HLSL (shaders), Python (helper tools) |
| Platform | Windows, with keyboard and mouse or gamepad |
| Maps | 14 battlefields and bases, plus one hangar |
| Status | In development. All twelve missions and the ending are in; difficulty is not tuned yet |

The in-game text is in Korean.

![Gameplay screens](Docs/실행_화면.jpg)

## How it is built

```mermaid
flowchart LR
    A["C++ MapBuilder<br>map shapes, layout, surface materials"] -->|GLB, JSON, material images| D
    B["Blender<br>mechs, weapons"] -->|GLB| D
    C["C++ SoundBuilder<br>effects, music"] -->|WAV| D
    E["Config.luau from the Roblox version"] -->|balance.json| F
    D["Unity editor code<br>ContentBuilder"] -->|scenes, prefabs, texture arrays| F["Game"]
```

- **Maps:** [MapBuilder](Tools/MapBuilder) decides every shape, placement, collision box, light, and enemy spawn point, and writes them as GLB and JSON. On the Unity side, each JSON file becomes one scene.
- **Sound:** [SoundBuilder](Tools/SoundBuilder/src/main.cpp) uses no recordings. It computes the waveforms and writes WAV files.
- **Combat numbers:** A script extracts these from the settings file of an earlier Roblox game, [mech-prototype](https://github.com/iwonjun/mech-prototype). The game reads them from [JSON files](Unity/Assets/Game/Resources/Data) instead of hard-coding them.
- **Coordinates:** The generators and Roblox use studs with -Z as forward, while Unity uses meters with +Z as forward. In the game code, [Rbx.cs](Unity/Assets/Game/Scripts/Core/Rbx.cs) is the only place that converts between them.

## Key techniques

### Every surface from two texture arrays

![Battlefield maps](Docs/전장맵_화면.jpg)

Walls and floors do not get separate materials for each map. All maps share 28 of them, such as painted steel, concrete, brick, and rock, packed into two BC7 texture arrays. [Surface.hlsl](Unity/Assets/Game/Shaders/Surface.hlsl) adds chipped paint, rust streaks, floor stains, wet patches, and settled snow based on position and surface direction. Changing only the weather values makes the same ground dry, wet, or covered in snow.

### Movement without animation files

[MechPose.cs](Unity/Assets/Game/Scripts/Mech/MechPose.cs) calculates walking, boosting, aiming, slashing, and kneeling every frame. Momentary reactions such as recoil and landing are critically damped springs, so several can overlap and still settle naturally. Kneeling depth is derived from leg length, which lets mechs with different proportions share the same code.

### Pathfinding for a bus

Walking mechs follow a NavMesh built from collision boxes when the game starts. A bus about 12 m long cannot get around corners that way, so it has its own search in [Road.cs](Unity/Assets/Game/Scripts/Mech/Road.cs). It searches over the direction the bus is facing as well as its position, and checks the outline of the body against walls at every step. As a result, the bus swings wide before it turns.

### Tests that play the game to the end

Keyboard, gamepad, and the test pilot all go through the same input in [GameInput.cs](Unity/Assets/Game/Scripts/Core/GameInput.cs). [AutoPlay.cs](Unity/Assets/Game/Scripts/Core/AutoPlay.cs) uses only inputs a person could make to get through dialogue, combat, and the results screen, saving screenshots along the way. It can also run inside the editor without a game window.

There are 240 EditMode tests as of v0.6. They check that every mission location can be reached on foot, that the bus never touches a wall, that walls do not block the camera, and that feet and guns do not sink into the floor.

### Performance

Measured on an RTX 4060 Ti at 2560×1440, with a target of 60 fps.

| Where | Average | Slowest 1% threshold |
| --- | --- | --- |
| Mission 5, about 40 seconds of real combat | 248 fps | 4.9 ms |
| 13 battlefields, heaviest view in each | 131 to 233 fps | 8.5 ms |

Measured on 2026-12-26. The battlefields were measured with five mechs standing still and no mission running.

## Running it

GitHub does not accept files over 100 MB, so the meshes, textures, and prefabs are kept in a Release.

You need Windows, [Unity 6000.3.5f2](https://unity.com/releases/editor/archive), Git, and the [GitHub CLI](https://cli.github.com/), signed in. The generated assets are a download of about 1.3 GB.

```powershell
git clone https://github.com/iwonjun/ceasefire-unity.git
```

```powershell
cd ceasefire-unity
```

```powershell
powershell -ExecutionPolicy Bypass -File Tools/restore_generated.ps1
```

1. Open the `Unity` folder in Unity Hub.
2. Open `Assets/Game/Scenes/Hangar.unity` and press Play.
3. To build an executable, choose **Ceasefire → Windows용으로 만들기** (Build for Windows) from the menu. This creates `Build/Windows/Ceasefire.exe`.

The **모두 다시 만들기** (Rebuild everything) menu item needs generator output that is not in the Release. Follow [the steps below](#regenerating-maps-and-sounds) first.

`Ceasefire_Windows.zip` in the [v0.6 Release](https://github.com/iwonjun/ceasefire-unity/releases/tag/v0.6) runs without Unity and contains all twelve missions and the ending.

## Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move / look | WASD / mouse | Left / right stick |
| Dash (tap), boost (hold) | Shift | L3, hold B |
| Boost attack: shoulder rush with the gun, two-handed thrust with the sword | While boosting: F with the gun, left click with the sword | X while boosting |
| Roll (roll as a hit lands for a perfect dodge) | Ctrl, C | B |
| Jump (tap), hover (hold) | Space | A |
| Right-hand gun: beam rifle, or an SMG with limited ammo | Left click while holding the gun | RT |
| Aim down sights (hold) / zoom | Right click / wheel | LT / D-pad left, right |
| Swap between gun and sword | Wheel (when not aiming down sights) | D-pad left, right (when not aiming down sights) |
| Beam saber (press again to chain cuts, hold for a charged cut); weakened enemies are executed automatically | Left click while holding the sword | X |
| Multiple-launch missiles (hold to lock enemies, release to fire) | Q | RB |
| Chaff and flares | X | D-pad down |
| Coolant tank | E | LB |
| Heat vents | R | Y |
| Order an ally to focus fire | Z, middle click | R3 |
| Look behind (hold) | Tab | View button |
| Pause | Esc | Start |

Before each sortie in the B2 you pick the right-hand gun. The SMG makes no heat but carries only 320 rounds; when they are gone the mech throws it away and fights with the saber.

Firing beams builds up heat. Above 70% your shots hit harder, but if you overheat you cannot fire for a while. Using the coolant tank clears it at once.

## Regenerating maps and sounds

The C++ compiler is [Zig](https://ziglang.org/download/). In Git Bash, set `ZIG` to the location of `zig.exe` on your computer and run the commands below. The material images alone take about 900 MB.

```bash
export ZIG="C:/path/to/zig.exe"
Tools/MapBuilder/build.sh
Tools/SoundBuilder/build.sh
./unity.sh all -quit -executeMethod Ceasefire.EditorTools.ProjectSetup.All
```

The last line recreates the scenes and builds the executable. Close the Unity editor before running it. Any manual scene edits will be lost.

## Folders

| Location | Contents |
| --- | --- |
| `Unity/Assets/Game/Scripts` | Game code: mechs, missions, UI, effects |
| `Unity/Assets/Game/Editor` | Editor code that builds scenes and prefabs |
| `Unity/Assets/Game/Shaders` | Surface, sky, weather, and beam shaders |
| `Unity/Assets/Game/Tests` | EditMode tests |
| `Tools` | Map and sound generators, frame timing, asset restore |
| `Art` | Mech and weapon GLB files, character art, generator output |
| `Docs` | Screenshots and story documents (these reveal the ending) |

Detailed working notes, editing instructions, and test commands are in [README_KO.md](README_KO.md), in Korean.

## Known limitations

- Most missions have only been completed by automated tests. There is no record of a person playing the game from start to finish.
- It is easy to let the fleeing enemy get away at the end of mission 4. Difficulty has not been tuned yet.
- The lighting, staging, and combat motion changes in v0.5 and v0.6 have only been checked in windowless tests. How they look and feel in a real window, the frame rate, and the sound levels are unchecked.
- The five character pictures were drawn by the repository owner. Some characters have no art yet.
- The cockpit warning voice is a placeholder made with a Windows English voice, and its terms of use have not been confirmed.
- No license has been chosen yet.
