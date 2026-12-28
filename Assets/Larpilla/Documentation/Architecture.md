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
| `Economy` | `Bank` (the ledger: every LarpBuck, paid once), `Levels`, `Achievements`, `Quests`, `Career` (what a player has done and owns) and `Vault` (the file). No engine |
| `Fishing` | `Rules`, without the engine: species, water map, sky, gear, bites and the fight. Around them: `RodView`, `Angler` (your hands), `FishProp` (a caught fish), the market, the shop and the Larpopedia |
| `Training` | `Rules`, without the engine: the timed runs and the `Referee` who times them. Around them: `TrainingBell`, `DrillSign`, `RunYard` (rings, clock, ghost), `RunBoard`, and the `Coach` |
| `Networking` | `Protocol`: poses, interpolation, movement checks. `Room`: host, client, and who is who (`Passport`, `Decree`, `DecreeBook`, `Ed25519`). The rest joins them to Netcode |
| `Online` | Unity Cloud: accounts, rooms, friends, voice. Define `LARPILLA_OFFLINE` to build without it |
| `Maps` | The room: meshes, collision, light. `Scripts`: loading, air, light volumes, everything you can touch |
| `Capture` | The camera: `CameraPad`, `Recorder` and where films go. The headset's encoder is `Assets/Plugins/Android/LarpRecorder.java` |
| `Cosmetics` | `Data`: every piece with its number, price and rarity, and what may be worn together. No engine; `CosmeticShelf.cs` is written by the models' own code. Around it: `CosmeticMount` dresses an ape, `Closet` is what you own and wear, `CostumeTill` sells, `CostumeBoard`, `ShopStand`, `AdBoard` and `Mannequin` show |
| `Computer`, `UserInterface`, `Audio`, `Physics`, `Moderation`, `DeveloperTools`, `Settings`, `Shaders` | What they say |
| `Editor` | Builds prefabs, scenes and players from all of the above |

## Moving

Each frame the solver is told where the head and hands *want* to be. A hand that would pass into something stops there
and stays: from then on, moving the real hand moves the body the other way. Two hands share the work. How fast the body was moving
over the last few frames becomes the speed you leave with, so a jump is exactly the push you gave, within a limit. Hands
slip by surface (`SurfaceGrip`): not on bark, almost completely on ice. The body is a swept sphere of its own and never
passes through a wall because a hand did. All numbers are in `Settings/Locomotion.asset`.

Three things keep a player from being thrown by something they did not do:

- What the arm did in *this* step pushes the body. Whatever was left between hand and controller from before, because the body was
  stuck under something or the rig was turned with a hand at a wall, is `gap`: the body makes that room at walking pace
  (`roomSpeed`), and it never counts as speed.
- When the body hits something, the way into it is struck from the memory the launch speed is averaged from (`Forget`). Otherwise the
  next hand that touches down brings the fall back.
- A hand that holds on keeps its hold through a small turn (`Carry`).

`WildTests` lets arms flail at up to 6.5 m/s, with noise, lost frames, leaning and turning, on the real shapes of every map, and fails
if anybody gets faster than their own arms, or if a head or hand is ever inside something.

## Rooms

`RoomHost` runs on one player's machine; that player's own `RoomClient` talks to it through the same messages as
everyone else. Poses go up 24 times a second in 40 bytes, are checked (`MovementValidator`) and passed on more often to
those nearby (`InterestPolicy`). `SnapshotBuffer` plays other people's movement a moment late and smooth. A shot is found on
the shooter's screen and judged by the host (`ShotCheck`), against where the other player was at that moment. If the host
leaves, the room closes and its players try to meet again under the same code.

## Fishing

The host decides what bites: `Angling` draws a species for the water, the hour, the weather, the bait and the luck of the rod, and
says nothing about it until the hook is set. The fight runs on the angler's machine (`Fight`), because a line has to answer at
once; the host only checks that it lasted long enough. A landed fish becomes a loose thing in the room like a ball, with a tag
that names it. Alone, `SoloRoom` runs the very same host inside your own game, so there is one set of rules.

Which water is where comes from `Resources/Waters.json`, written with the map. All fish share one texture and one material;
they swim in the vertex shader (`LarpillaFish.shader`).

## Money

`Bank` is the only way to it. Every reward has a name and is paid once; repeated ones have an hourly limit; the balance is never
stored, only added up from the ledger. The file is sealed with a key that never leaves the device, and the two versions before it
are kept. That stops mistakes, damage and idle editing. It does not stop somebody who takes the game apart: that needs the bank to
run on a server, which would use the same classes (see [Online.md](Online.md)).

## The training yard

`CoachTests` does all eight exercises with two arms no faster than a person's, in `ArmLocomotionSolver`, on the yard's real collision
mesh. So the yard cannot be changed into something impossible without a test failing. What it did is packed into `Coach.bytes`
(`larpart/coach.py`), and that is what the coach in the game shows.

The timed runs are a list in `yard.py`: a pad, the rings in their order, and seconds for each medal. `EveryRunCanBeRunAndItsMedalsAreFair`
plans the quickest way over places where one can stand, jumps a decent player can make, trampolines and pegs, and compares it with the
medals. Every player has a `Referee`, and so does every seat in a room: the room times everybody from the poses it receives anyway, so
nobody has to be believed. Your own best times, medals and ghosts are kept on your headset.

## The arcade

`Arcade/Rules` knows nothing of Unity's engine: every game is a small class that is told the time and what the hands did, and says how
many points there are. The tests play them ten thousand times. `Arcade/` around it moves the parts, and is where hands and ears are.

A machine is played on the headset of whoever stands at it. The room (`RoomHost.TakeMachine`) lets only one player at a time have a
machine, passes on what that player does so that everybody sees the same balls and crabs, and refuses scores nobody could have made in
the time they played. The best scores live in the room, your own on your headset. The band sends notes, at most twenty a second.

Models come from `larpart/arcadegear.py`, the building from `larpart/maps/arcade.py`, sounds and both songs from `larpart/audio.py`. The
songs are written as notes there, so the notes of the game and the drums you hear come from the same list.

## Pets

`Pets/Rules/PetBrain` decides where a pet goes, on the same `ILocomotionWorld` the hands use, so `PetWalkTests` can let nine kinds of
pets follow robots over the real maps. A pet cannot get lost: whatever happens, it can jump on its owner's back, which needs no path.
`PetBody` works out how it moves from speed, mood and time; nothing is recorded. All parts of a pet are one mesh bent at its joints.

The owner's headset decides, eight bytes about six times a second go to the room (`PetState`), and `PetGuest` plays them on the others'
side a fifth of a second late. While it rides nothing needs to be sent. What it looks like is part of the `PlayerCard`. The room only
passes on pets that are near their owner, checks names, and thins out floods.

`larpart/pets.py` draws them: each kind is a function of a coat, and a coat is a few colours. Voices are in `larpart/audio.py`.

## Day and night

`Skies` works the hour and the weather out of the clock all machines share. The sun was baked into the map once; `DayCycle` dims
and colours that light, while the lamps, baked separately, stay on.

## The maps

There are four: the room where you wake up, `larpart/maps/den.py`, the Grid, `grid.py`, the lake, `lake.py`, and the plaza,
`plaza.py` with the training yard in `yard.py` and the arcade in `arcade.py`. They lie some 200 metres apart in the same world (`export_map.WORLD`). All but the
first are loaded when somebody asks for them. Only the one you are in is drawn.

Light is baked twice: once for lamps that never change, once for the alarm. The
shader adds the second one times a number, so the alarm really sweeps the walls for the price of one texture read. Apes and
props take their light from a grid of six-sided probes (`LightVolume`). On Quest 3 and PC they also cast a real shadow.

## Where to change things

| To change | Look at |
|---|---|
| How jumping feels | `Settings/Locomotion.asset`, live in the developer panel's MOVE tab |
| What a fish weighs, where it lives, what it says | The table in `larpart/fish.py`, then `python -m larpart.fish pack` |
| Prices, odds, how hard a fish fights | `Fishing/Rules`: `FishBook.cs`, `Angling.cs`, `Gear.cs` |
| Quests, achievements, levels | `Economy/Goals.cs`, `Economy/Levels.cs` |
| The Grid's rules | `GameModes/GridRules.cs`. Bump the protocol version if the host has to judge differently |
| What a role may do | `RoomHost.May` and `Decree.RightsOf` |
| The owner's wall | `UserInterface/OwnerWall.cs` |
| Add a cosmetic | A `@piece` in `cosmetics.py`, a line in `CosmeticData.cs`, then *Build Everything* |
| Add something to the room | A mark in `den.py`, an entry in `MapForge.Kinds` |
| What the terms say | `UserInterface/TermsPanel.cs`. They come back whenever the version changes |
| What a surface sounds, grips or feels like | `SurfaceAudio.cs`, `SurfaceType.cs`, `SurfaceFeel.cs` |
| The timed runs | `COURSES` in `larpart/maps/yard.py`, then `python -m larpart.facts` |
| What the backend allows | `Backend/LarpillaCloud/Module.cs` |
