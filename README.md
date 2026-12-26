# LARPILLA

A multiplayer VR playground for apes who found an abandoned bunker, some cardboard and a lot of tape. You move with your
arms. Everything else follows from that.

Unity 6000.3 (LTS), URP, OpenXR. Quest 2, 3, 3S and PC VR, plus keyboard and mouse for testing.

## [⬇ Download Larpilla.apk](https://github.com/markovandermerwe549-ops/Larpilla/raw/main/Larpilla.apk)

For Quest 2, 3 and 3S. Turn on developer mode, install the file with SideQuest, and look under *Apps > Unknown sources*.
Version 0.9.1 is offline only for now. It fixes the invisible body in 0.9.0.

## Working on the game

1. Open this folder with **Unity 6000.3.31f1**. For Quest builds, add *Android Build Support* with *OpenJDK* and *SDK & NDK Tools*.
2. The first import takes a while. Then LARPILLA offers to assemble itself: say **Assemble now** (or use *Larpilla > Build Everything* later).
3. Open `Assets/Larpilla/Scenes/Boot.unity` and press Play. No headset is needed.

| | |
|---|---|
| [Playing and testing](Assets/Larpilla/Documentation/Playing.md) | Controls, desktop mode, two players on one PC |
| [Online services](Assets/Larpilla/Documentation/Online.md) | Rooms, voice, friends, trophies, staff |
| [Building](Assets/Larpilla/Documentation/Building.md) | `Larpilla.apk`, PC VR, command line |
| [How it works](Assets/Larpilla/Documentation/Architecture.md) | A map of the code, and where to change things |
| [Making art](Assets/Larpilla/Documentation/Art.md) | How the maps, apes, sounds and textures are produced |
| [Status](Assets/Larpilla/Documentation/Status.md) | What is finished, what is checked and how, what is not |
| [Licences](Assets/Larpilla/Documentation/Licences.md) | Everything here that somebody else made |
