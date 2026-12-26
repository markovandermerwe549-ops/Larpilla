# LARPILLA

**Very early beta.** A multiplayer VR playground for apes who found an abandoned bunker, some cardboard and a lot of tape.
You move with your arms. Everything else follows from that.

Unity 6000.3 (LTS), URP, OpenXR. Quest 2, 3, 3S and PC VR, plus keyboard and mouse for testing.

![The room](Docs/Previews/Room.jpg)

## [⬇ Download Larpilla.apk](https://github.com/markovandermerwe549-ops/Larpilla/raw/main/Larpilla.apk)

For Quest 2, 3 and 3S. Turn on developer mode, install the file with SideQuest, and look under *Apps > Unknown sources*.
If it will not install over an older version, remove the old one first.

**New in 0.10.2: voice chat**

- Talk to everybody in your room. You hear people from where they stand.
- **MIC** in the menu on your wrist switches between open, hold A to talk, and off. The board in the room mutes and blocks.
- Everybody needs this version to meet.

**New in 0.10.1: online play is on**

- Start the game, agree to the terms, and you walk into a public room with whoever is there.
- To play with friends, press **ROOM CODE** on the computer, type the same code, and press **ENTER**.
- If a host leaves or their game crashes, everybody else meets again in a new room by themselves.

**New in 0.10.0**

- One room, where you wake up, rebuilt from scratch: climbing wall, monkey bars, catwalk, rope, trampoline, hoop.
- A new monkey: plush, rounder, two fingers and a thumb, and you can see your own arms and chest.
- A new computer that only does your name, a room code, and your colour with three sliders from 000 to 255.
- A camera you can grab: selfie, follow, through your eyes, photos and video.
- Terms and conditions on the first start and after every update.

| | |
|---|---|
| ![The monkey](Docs/Previews/Character.jpg) | ![A selfie](Docs/Previews/Camera.jpg) |

## Working on the game

1. Open this folder with **Unity 6000.3.31f1**. For Quest builds, add *Android Build Support* with *OpenJDK* and *SDK & NDK Tools*.
2. The first import takes a while. Then LARPILLA offers to assemble itself: say **Assemble now** (or use *Larpilla > Build Everything* later).
3. Open `Assets/Larpilla/Scenes/Boot.unity` and press Play. No headset is needed.

| | |
|---|---|
| [Playing and testing](Assets/Larpilla/Documentation/Playing.md) | Controls, the computer, the camera, desktop mode, two players on one PC |
| [Online services](Assets/Larpilla/Documentation/Online.md) | Rooms, voice, friends, trophies, staff |
| [Building](Assets/Larpilla/Documentation/Building.md) | `Larpilla.apk`, PC VR, command line |
| [How it works](Assets/Larpilla/Documentation/Architecture.md) | A map of the code, and where to change things |
| [Making art](Assets/Larpilla/Documentation/Art.md) | How the room, apes, sounds and textures are produced |
| [Status](Assets/Larpilla/Documentation/Status.md) | What is finished, what is checked and how, what is not |
| [Licences](Assets/Larpilla/Documentation/Licences.md) | Everything here that somebody else made |
