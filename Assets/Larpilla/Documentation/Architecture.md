# How it works

## The idea in one paragraph

Everything that decides something is plain C# with no Unity objects in it: movement, game rules, name checks, the room's
referee and its messages, the ape's pose, the computer's pages. It runs in the game, in Unity's test runner and in a
console program without Unity. Around it sits a thin layer that reads controllers, asks PhysX, draws and makes noise.

## Folders under `Assets/Larpilla`

| Folder | What is in it |
|---|---|
| `Core` | Settings, profile, surface types, layers, the service interfaces and their offline stand-ins |
| `Locomotion` | `ArmLocomotionSolver` and its tuning. `DesktopHandSimulator` moves two arms from a keyboard |
| `Player` | `LocalPlayer` (rig, camera, solver), input for headset and desk, PhysX behind the solver, `ModePresenter` |
| `Characters` | `ApePoser` (inverse kinematics, no engine) and `ApeAvatar` (bones, face, detail levels) |
| `GameModes` | One class per mode on top of `GameMode`. They see players, times and events, nothing else |
| `Networking` | `Protocol`: poses, interpolation, movement checks. `Room`: host, client, passes, the creature's mind. The rest joins them to Netcode |
| `Online` | Unity Cloud: accounts, rooms, friends, voice. Define `LARPILLA_OFFLINE` to build without it |
| `Maps` | Per map: meshes, collision, light. `Scripts`: streaming, air, light volumes, everything you can touch |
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
those nearby (`InterestPolicy`). `SnapshotBuffer` plays other people's movement a moment late and smooth. If the host
leaves, the room closes and its players try to meet again under the same code.

## Maps

The seven maps lie in one world at fixed places (`export_map.WORLD`), joined by tunnels. A tunnel is long enough to load
the next map before you reach its shutter, so there are no loading screens after the first.

Light is baked twice per map: once for lamps that never change, once for those that do (alarm, fire, neon, tubes). The
shader adds the second one times a number, so the alarm really sweeps the walls for the price of one texture read. Apes and
props take their light from a grid of six-sided probes (`LightVolume`). On Quest 3 and PC they also cast a real shadow.

## Where to change things

| To change | Look at |
|---|---|
| How jumping feels | `Settings/Locomotion.asset`, live in the developer panel's MOVE tab |
| A mode's rules | `GameModes/TagModes.cs`, `WorldModes.cs` |
| Add a mode | A class, an entry in `GameModeId` and in `GameMode.Create`; bump the protocol version |
| Add a cosmetic | A `@piece` in `cosmetics.py`, a line in `CosmeticData.cs`, then *Build Everything* |
| Add something to a map | A mark in the map's Python file, an entry in `MapForge.Kinds` |
| What a surface sounds or grips like | `SurfaceAudio.cs`, `SurfaceType.cs` |
| What the backend allows | `Backend/LarpillaCloud/Module.cs` |
