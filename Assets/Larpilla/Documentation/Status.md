# Status

**Very early beta.** Written to be believed. "Checked" says how; if a line does not mention a headset, nobody has seen it in one.

## What has been checked, and how

| | |
|---|---|
| Movement, rules, rooms, protocol, computer, name filter, wardrobe | 249 automated tests outside Unity, and the same ones inside it |
| The room | The real movement code explored the real collision meshes: no way out, no falling through, no stuck spot. Crown, golden banana, computer and stands can all be reached |
| Terms, computer, camera, mirror | Used in the running game by a scripted player with two hands: every page of the terms turned and agreed to, a name and a room code typed key by key, all three sliders dragged, the camera picked up, carried, photographed and filmed with, and the mirror compared with and without the ape |
| Two copies of the game | Three copies ran at the same time on one machine and played a round of Infection over the network. Each saw the others walk, typically 40 cm behind where they were at a run, and a tag passed from one to another |
| Online rooms | Separate copies of the game met through Unity's real accounts and rooms: strangers pressing public at the same moment, friends typing the same code at once, two of three leaving a public room for a code, a host who left, a host whose game was killed and came back, and everybody's game being killed at once. All found each other again, the last two in about 20 seconds from starting the game. A network that blocks the relay is noticed and named |
| Room with 16 players | Simulated, with delay, loss and cheating clients. Others appear at most 0.97 m behind where they are at full sprint; the host uploads about 197 kB/s |
| Backend | 19 checks against Unity's published Cloud Code library with an in-memory store, including forged and replayed passes |
| Every C# file | Compiled with no errors against Unity 6000.3.31f1, once as the editor would and once as a player build would |
| Names | Every sound, prop, texture and shader property the code asks for exists |

## What has not

- **Nothing here has been measured on a headset.** Version 0.9.0 was started on one by a player, who found that they had no body. Frame rate, comfort, controllers and recording on a Quest are untested. All pictures come from Unity on a flat virtual screen.
- **Filming on a headset** uses its own video chip through `LarpRecorder.java`. The Java compiles and the PC version makes good files, but no Quest has recorded with it yet.
- **Two headsets have not met yet.** Accounts, rooms and codes were tested against Unity's real servers (above), but the machine used for testing cannot reach Unity's relay, which carries the movement between homes. There the copies talked to each other directly.
- **Voice has not been heard by a person.** Three copies hummed a different note each, and each was measured to hear the other two and not itself. A real microphone, echo from the headset's speakers, and what it sounds like are untested.
- **Nobody has heard the sounds.** They were generated and measured (levels, clipping, loop seams), not listened to.
- **Movement feel** has been tuned by numbers. It needs hands.
- **The LIV SDK is not in here.** The camera is the game's own. LIV gives its SDK only to registered developers, per game.

## Budgets the game is built to

| | Quest 2 | Quest 3 and 3S | PC |
|---|---|---|---|
| Target | 72 Hz | 90 Hz | 90 to 144 Hz |
| Real-time lights | none | one, for shadows only | one, for shadows only |
| Post-processing, depth or colour copies | none | none | none |
| Ape, near / middle / far | 13,500 / 5,700 / 2,000 triangles, and 1,700 for the eyes | same | same |
| The room | about 8,000 triangles in one material | same | same |

If frames arrive late the resolution steps down by itself. The mirror draws less often from across the room, and the camera
only while somebody can see its screen or it is filming.

## What is in it

| | |
|---|---|
| Player model | Plush ape without legs of its own: 38 bones, two fingers and a thumb on each hand, 6 face shapes, blinking, talking mouth, IK, a lower body that trails and settles, three detail levels |
| Legs | Clip-on, on or off with a switch on the mirror. 10 bones, two detail levels (3,000 and 1,000 triangles). Steps, wall footing, dangling, sitting |
| Movement | Pushing, climbing, wall jumps and runs, sliding, surface grip, limits, ropes |
| Map | One room, where you wake up: climbing wall, monkey bars, catwalk, pipes, rope, trampoline, hoop, throne |
| Computer | Name, room code, and three colour sliders from 000 to 255. Nothing else |
| Terms | On the first start and after every update, before anything online |
| Camera | Selfie, ahead, follow, through your eyes; zoom, smoothing, photos, video with sound |
| Multiplayer | Public rooms and rooms by code, 16 players, interpolation, reconnection, host-side checks. Netcode for GameObjects and Unity Relay |
| Voice | Travels in the room's own connection, packed with Opus. Positional, mute, volume, push-to-talk, noise gate, mouth movement |
| Modes | Casual, Infection, Tag, Freeze Tag, Hunt, Hide and Seek, Floor Is Lava, Sandbox. Horror and Parkour are in the code but need maps this version does not have, so nobody can pick them |
| Cosmetics | 36 pieces and the legs on three stands, try-on, mirror |
| Safety | Mute, block, report, kick, suspensions, bans, name filter, personal space. Reports, suspensions and bans need the backend from [Online.md](Online.md) to be deployed, which has not happened yet: until then REPORT only mutes the player for you. There is no moderation website |
