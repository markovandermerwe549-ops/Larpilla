# How it works

## The idea in one paragraph

Everything that decides something is plain C# with no Unity objects in it: movement, game rules, name checks, the room's
referee and its messages, the ape's pose, what the computer does with a key. It runs in the game, in Unity's test runner and in a
console program without Unity. Around it sits a thin layer that reads controllers, asks PhysX, draws and makes noise.

## Folders under `Assets/Larpilla`

| Folder | What is in it |
|---|---|
| `Core` | Settings, profile, surface types, layers, the service interfaces and their offline stand-ins |
| `Locomotion` | `ArmLocomotionSolver` and its tuning. `DesktopHandSimulator` moves two arms from a keyboard |
| `Player` | `LocalPlayer` (rig, camera, solver), input for headset and desk, PhysX behind the solver |
| `Characters` | `ApePoser` (inverse kinematics, no engine) and `ApeAvatar` (bones, face, detail levels). `LegPoser` (steps, dangling, no engine) and `ApeLegs` move the clip-on legs, which the ape itself knows nothing about |
| `GameModes` | `GridRules`: health, points, who is out. It sees players, times and events, nothing else. `GridView` is what the rest of the game may know about it |
| `Grid` | What you see of it: `GridPresenter` (going there and back), `Shooter`, `Pistol`, `ShotFx`, the cardboard apes |
| `Networking` | `Protocol`: poses, interpolation, movement checks. `Room`: host, client, and who is who (`Passport`, `Decree`, `DecreeBook`, `Ed25519`). The rest joins them to Netcode |
| `Online` | Unity Cloud: accounts, rooms, friends, voice. Define `LARPILLA_OFFLINE` to build without it |
| `Maps` | The room: meshes, collision, light. `Scripts`: loading, air, light volumes, everything you can touch |
| `Capture` | The camera: `CameraPad`, `Recorder` and where films go. The headset's encoder is `Assets/Plugins/Android/LarpRecorder.java` |
| `Cosmetics`, `Computer`, `UserInterface`, `Audio`, `Physics`, `Moderation`, `DeveloperTools`, `Settings`, `Shaders` | What they say |
| `Editor` | Builds prefabs, scenes and players from all of the above |

## Moving

Each frame the solver is told where the head and hands *want* to be. A hand that would pass into something stops there
and stays: from then on, moving the real hand moves the body the other way. Two hands share the work. How fast the body was moving
over the last few frames becomes the speed you leave with, so a jump is exactly the push you gave, within a limit. Hands
slip by surface (`SurfaceGrip`): not on bark, almost completely on ice. The body is a swept sphere of its own and never
passes through a wall because a hand did. All numbers are in `Settings/Locomotion.asset`.

## Rooms

`RoomHost` runs on one player's machine; that player's own `RoomClient` talks to it through the same messages as
everyone else. Poses go up 24 times a second in 40 bytes, are checked (`MovementValidator`) and passed on more often to
those nearby (`InterestPolicy`). `SnapshotBuffer` plays other people's movement a moment late and smooth. A shot is found on
the shooter's screen and judged by the host (`ShotCheck`), against where the other player was at that moment. If the host
leaves, the room closes and its players try to meet again under the same code.

## The map

There are two: the room where you wake up, `larpart/maps/den.py`, and the Grid, `larpart/maps/grid.py`, 200 metres away in the
same world (`export_map.WORLD`). The Grid is loaded when somebody asks for it.

Light is baked twice: once for lamps that never change, once for the alarm. The
shader adds the second one times a number, so the alarm really sweeps the walls for the price of one texture read. Apes and
props take their light from a grid of six-sided probes (`LightVolume`). On Quest 3 and PC they also cast a real shadow.

## Where to change things

| To change | Look at |
|---|---|
| How jumping feels | `Settings/Locomotion.asset`, live in the developer panel's MOVE tab |
| The Grid's rules | `GameModes/GridRules.cs`. Bump the protocol version if the host has to judge differently |
| What a role may do | `RoomHost.May` and `Decree.RightsOf` |
| The owner's wall | `UserInterface/OwnerWall.cs` |
| Add a cosmetic | A `@piece` in `cosmetics.py`, a line in `CosmeticData.cs`, then *Build Everything* |
| Add something to the room | A mark in `den.py`, an entry in `MapForge.Kinds` |
| What the terms say | `UserInterface/TermsPanel.cs`. They come back whenever the version changes |
| What a surface sounds or grips like | `SurfaceAudio.cs`, `SurfaceType.cs` |
| What the backend allows | `Backend/LarpillaCloud/Module.cs` |
