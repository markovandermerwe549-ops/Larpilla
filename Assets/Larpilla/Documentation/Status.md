# Status

**Very early beta.** Written to be believed. "Checked" says how; if a line does not mention a headset, nobody has seen it in one.

## What has been checked, and how

| | |
|---|---|
| Movement, rules, rooms, protocol, computer, name filter, wardrobe, money, fishing, arcade, pets | 504 automated tests outside Unity. Those that do not need the maps run inside it too |
| Fishing | A scripted player with two hands did all of it in the running game, once right-handed and once left-handed: took the rod off the back, cast 11 metres, waited, struck, wound the fish in, pressed KEEP, carried it to the scale, sold it, and bought a rod, a reel and bait. Three separate copies of the game fished side by side in one room for a minute and a half and saw each other's rods, lines and fish. 24,000 fish were caught by the rules alone, to see how rare rare is |
| Money | Every payment has a name and is paid once. Tests try to be paid twice, sell a fish twice, buy without money, turn back the clock, and damage the save file |
| Costumes | A scripted player put on every one of the 254 pieces in the running game: each has a model, hangs on the body, bends with it, and leaves nothing behind when it comes off. At the wall it tried something on, was refused without money, was asked before paying, paid once, kept an outfit, undressed and put it back on. All 254 were also put on show, one by one: each is whole, in the middle, and turned to its best side |
| The plaza | A scripted player went there by the board and by the wrist menu, pushed a door, walked through both gates of the Hall and home through the south gate, read the news, and bought something from a stand. The real movement code explored it: nobody got stuck or fell out |
| The training yard | A robot with arms no faster than a person's did all eight exercises on the real shapes and rang every bell, in 3 to 8 seconds each. A planner found a way through all four timed runs. In the running game a scripted player rang every bell, watched the coach ring every bell, and ran a lap twice, the second time with the ghost of the first. The room's own clock agreed |
| The Larpcade | A scripted player with two hands played every machine in the running game: threw 24 of 53 balls in, bonked 58 crabs without a miss, hit the pad hard and softly, broke 14 bricks with the handle, fed the eel with the stick, hit 39 of 40 notes and got three toys in three tries. It played every one of the 47 keys, bars, skins and gongs of the band. Without Unity the rules were played thousands of times, also by cheats: scores nobody can make, two players at one machine, people who leave in the middle. Five separate copies of the game met in the arcade and on its roof, and everybody saw how the others were doing |
| Pets | Nine kinds followed robots that sprinted, jumped and climbed over three maps. In 250 of 253 rests the pet stood beside its owner within three seconds, where they could see it, and none was ever lost. In the running game a scripted player stroked, held, threw and dressed one, took a fish out of the box and fed it, clapped for a trick, bought a cat on the board and called it MIEZE. All 56 coats were put side by side: each is whole. Five separate copies met on the square and saw each other's pets. Cheats who send a pet across the map, flood the room or give it a nasty name get nowhere |
| Nobody is thrown | Arms flailing at up to 6.5 m/s for eleven hours of play on the real shapes of all four maps, 3.9 million steps: one push 0.03 m/s too strong, no head or hand deeper than 3 cm in anything. In the same test the movement of 0.13.0 threw people about once a minute, up to 4.5 m/s faster than their arms |
| No holes | A marble dropped on every quarter of a metre of every map, 420,000 of them: none falls through |
| The lake | The real movement code explored the real collision mesh: 36,000 of 40,000 places to stand can be reached, nobody got stuck or fell out of the world |
| The room | The real movement code explored the real collision meshes: no way out, no falling through, no stuck spot. Crown, golden banana, computer and stands can all be reached |
| Terms, computer, camera, mirror | Used in the running game by a scripted player with two hands: every page of the terms turned and agreed to, a name and a room code typed key by key, all three sliders dragged, the camera picked up, carried, photographed and filmed with, and the mirror compared with and without the ape |
| The Grid | Played in the running game twice, once by a scripted player with two hands and once with a mouse: press GRID, get the pistol, knock over cardboard apes, empty the magazine, load, go home. Four copies shot at each other in one room |
| Owner, roles, bans | 14 tests with cheats: forged, borrowed, altered and outdated notes, stolen names and accounts, orders signed by somebody else. The signature code agrees with the published test values and with an independent library. In the running game a scripted owner typed the code, gave every role, made one up, banned and pardoned. With four separate copies the owner, a guest in somebody else's room, banned a player, who was thrown out and refused at the door |
| Several copies of the game | Three copies ran at the same time on one machine. Each saw the others walk, typically 40 cm behind where they were at a run |
| Online rooms | Separate copies of the game met through Unity's real accounts and rooms: strangers pressing public at the same moment, friends typing the same code at once, two of three leaving a public room for a code, a host who left, a host whose game was killed and came back, and everybody's game being killed at once. All found each other again, the last two in about 20 seconds from starting the game. A network that blocks the relay is noticed and named |
| Room with 16 players | Simulated, with delay, loss and cheating clients. Others appear at most 0.97 m behind where they are at full sprint; the host uploads about 197 kB/s |
| Backend | 19 checks against Unity's published Cloud Code library with an in-memory store, including forged and replayed passes |
| Every C# file | Compiled with no errors against Unity 6000.3.31f1, once as the editor would and once as a player build would |
| Names | Every sound, prop, texture and shader property the code asks for exists |

## What has not

- **Nobody has stroked a pet with real hands yet.** How far away it should sit, and whether clapping is recognised every time, needs a headset.
- **Nobody has fished with real hands yet.** Whether casting and winding feel right needs a headset.
- **LarpBux live on your own headset**, in a sealed file with two backups. There is no server that watches over them, so somebody who takes the game apart can cheat with them. They buy nothing that makes anybody stronger in the Grid.
- **Nothing here has been measured on a headset.** Version 0.9.0 was started on one by a player, who found that they had no body. Frame rate, comfort, controllers and recording on a Quest are untested. All pictures come from Unity on a flat virtual screen.
- **Filming on a headset** uses its own video chip through `LarpRecorder.java`. The Java compiles and the PC version makes good files, but no Quest has recorded with it yet.
- **Two headsets have not met yet.** Accounts, rooms and codes were tested against Unity's real servers (above), but the machine used for testing cannot reach Unity's relay, which carries the movement between homes. There the copies talked to each other directly.
- **Voice has not been heard by a person.** Three copies hummed a different note each, and each was measured to hear the other two and not itself. A real microphone, echo from the headset's speakers, and what it sounds like are untested.
- **Nobody has heard the sounds.** They were generated and measured (levels, clipping, loop seams), not listened to.
- **Two bugs that only a headset showed.** Pieces of the room were hidden, and buttons were pressed by a spot beside the visible
  finger. Both were found in 0.11.0 by a player and measured here: 20% of 420 random views lacked something, and a shaky typist who
  aims with the visible finger got 98 of 110 keys wrong. Now it is 0 of 420 and 0 of 110. Nobody has tried that in a headset yet.
- **Movement feel** has been tuned by numbers. It needs hands.
- **The PC download is still 0.10.3.** At a desk a click on the computer can push you back a little, so that the next click misses its key.
- **The LIV SDK is not in here.** The camera is the game's own. LIV gives its SDK only to registered developers, per game.

## Budgets the game is built to

| | Quest 2 | Quest 3 and 3S | PC |
|---|---|---|---|
| Target | 72 Hz | 90 Hz | 90 to 144 Hz |
| Real-time lights | none | one, for shadows only | one, for shadows only |
| Post-processing, depth or colour copies | none | none | none |
| Ape, near / middle / far | 13,500 / 5,700 / 2,000 triangles, and 1,700 for the eyes | same | same |
| The room | about 8,000 triangles in one material | same | same |
| The plaza | 142,000 triangles, and 52,000 for leaves. 100 things to draw from the gate and about 180 at the worst spot (it was 226 and 341). Boards, machines, stands and shop windows are only drawn when you are near them, and so is writing too small to read | same | same |
| The lake | 150,000 triangles for the whole world and 111,000 for leaves and grass, in pieces: only what you look at is drawn | same | same |

If frames arrive late the resolution steps down by itself. The mirror draws less often from across the room, and the camera
only while somebody can see its screen or it is filming.

## What is in it

| | |
|---|---|
| Player model | Plush ape without legs of its own: 38 bones, two fingers and a thumb on each hand, 6 face shapes, blinking, talking mouth, IK, a lower body that trails and settles, three detail levels |
| Legs | Clip-on, on or off with a switch on the mirror. 10 bones, two detail levels (3,000 and 1,000 triangles). Steps, wall footing, dangling, sitting |
| Movement | Pushing, climbing, wall jumps and runs, sliding, surface grip, limits, ropes |
| Maps | The room where you wake up: climbing wall, monkey bars, catwalk, pipes, rope, trampoline, hoop, throne. The Grid. The lake and the plaza, with day, night and rain |
| Training yard | Eight exercises with bells, signs and a coach. Four timed runs with medals, a ghost of your best run, and a board with the fastest in the room |
| Larpcade | Seven kinds of machines, twelve in all: hoops, crabs, a test for your arms, two screen games, drums with two songs, a claw with 12 kinds of toys. High scores for you and for the room. A band on the roof with drums, xylophone, piano and gong |
| Pets | 14 kinds with four coats each, their own voices and tricks. They follow, ride on your back, sleep, eat fish, wear your hats, have names, and like you more every day, up to ten |
| Hands | 26 kinds of ground, each with its own grip, sound and buzz: how hard, how long, whether it rings on, how rough it is to slide along |
| Fishing | 123 species in 9 waters, 12 rods, 6 reels, 9 floats, 5 boxes, 6 kinds of bait, a fish book, a market with a scale, a wall of trophies, 30 coins a day |
| LarpBux and levels | Bank with a ledger, 500 levels, 3 daily and 3 weekly quests, 747 achievements |
| Computer | Name, room code, and three colour sliders from 000 to 255. Nothing else |
| Terms | On the first start and after every update, before anything online |
| Camera | Selfie, ahead, follow, through your eyes; zoom, smoothing, photos, video with sound |
| Multiplayer | Public rooms and rooms by code, 16 players, interpolation, reconnection, host-side checks. Netcode for GameObjects and Unity Relay |
| Voice | Travels in the room's own connection, packed with Opus. Positional, mute, volume, push-to-talk, noise gate, mouth movement |
| The Grid (beta) | An arena, a pistol for everybody, 100 health, first to 15 points, launch pads, practice targets |
| Roles | Owner, co-owner, admin, mod, beta tester, and roles with a name and color of their own. The owner's wall gives and takes them |
| Costumes | 254 pieces and the legs: 36 free ones, 202 for LarpBux, 16 to be earned. Try-on, mirrors, favourites, six outfits, daily offers, four shops with 28 stands and eight dressed windows |
| The Game Mode Hall | A gate for each game there is, with live player counts, rewards and your own numbers. News, quests, players, trophies, fish book, and two aquariums with every kind you have caught |
| Safety | Mute, block, kick, silence, bans by the owner, name filter, personal space. Reports only mute the player for you until the backend from [Online.md](Online.md) is deployed, which has not happened yet. A banned player who installs the game again counts as a new one. There is no moderation website |
