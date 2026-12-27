# Playing and testing

## In a headset

Push off the ground with your hands. Grip nothing: touching is holding.

| | |
|---|---|
| Turn | Right stick (snap or smooth, or off) |
| Pick up, throw, zip lines | Grip |
| Wrist menu | Menu button, or Y |
| Talk, if set to push-to-talk | A or X |
| Face forward again | Press the right stick |
| Developer panel | Both sticks pressed (see below) |

Legs, turning, comfort ring, microphone, personal space and volumes are on your wrist.

The first time you play, and after every update, the terms come up. Nobody moves or goes online before pressing **I AGREE**.

## Legs

They clip on. Press **LEGS** on the right side of the mirror, or in the menu, to take them off or put them back. They change
nothing about how you move: you still get about on your hands.

## The computer

It does three things and nothing else. Press **NAME**, type, press **ENTER**. Press **ROOM CODE**, type 4 to 10 letters or
numbers, press **ENTER**: you join that room, or open it if nobody has. **ENTER** with no code takes you to a public room. The
three sliders set your colour, red, green and blue, from 000 to 255.

## The camera

Take it off its shelf with grip, or call it with **CAMERA** on your wrist. Let go and it hangs in the air.

| | |
|---|---|
| SELFIE, AHEAD, FOLLOW, MY EYES | Films you, what is in front, you from behind, or what you see |
| ZOOM, STEADY | Five zooms, three amounts of smoothing |
| PHOTO | Three seconds, then a 1920 x 1080 picture in *Pictures/LARPILLA* |
| REC, STOP | 1280 x 720 at 30 frames with the game's sound. MP4 in *Movies/LARPILLA* on a headset, AVI in *Videos/LARPILLA* on a PC |

Friends who are talking can be heard in it. Menus and messages never show up.

## At a desk

The same movement code runs with two simulated arms, so what you test is what ships.

| | |
|---|---|
| Walk, sprint, crouch | WASD, Shift, Ctrl |
| Jump, and climb by looking up a wall | Space |
| Look | Mouse |
| Reach with the left or right hand | Left or right mouse button |
| Hold on to something | G while reaching |
| Twist the hands | Q and E |
| Press a button or key, drag a slider | Put the dot on it and click, or F |
| Menu, recentre, talk | Tab or Esc, R, V |
| Developer panel | F1 |

Desktop players are marked as such and kept out of public VR rooms.

## Two players without any online service

1. Start a build and the editor on the same PC (or two PCs on one network).
2. In one, open the developer panel, tab **NET**, press **HOST LAN**.
3. In the other press **JOIN THIS PC**. For another machine, change the address in `NetDiagnostics.JoinLocal`.

Development builds can also do it by themselves: start one with `-larpilla-host` and others with `-larpilla-join 127.0.0.1`,
or all of them with `-larpilla-room CODE` to meet online. `-larpilla-then 20:CODE` types a code after
twenty seconds, and `-larpilla-direct` lets them talk straight to each other where the relay is out of reach. They stroll about
and write down who they see.

## Developer panel

It opens in the editor and in development builds while you are alone. In a room it needs the *staff* right, which only
the backend can grant and the room's host checks again.

Statistics, collision and hand overlays, free camera, map and mode switching, toys, live movement tuning, network state
and host log, LAN and test rooms, cosmetic try-on and model inspector, fog and flicker, shading quality.

## Tests

| | |
|---|---|
| `Tools/HeadlessTests/run.sh` | Movement, maps, rules, rooms and protocol, without Unity. Needs the .NET 10 SDK. About 15 seconds |
| `dotnet run -c Release --project Backend/Tests` | The cloud module against an in-memory store |
| `python3 Tools/Checks/wiring.py` | Every mark, prop, sound, texture and shader property asked for by name exists |
| `python3 Tools/Checks/components.py` | Unity's one-component-per-file rule |
| *Window > General > Test Runner* | The same tests inside Unity, plus the ones only Unity can answer |
| *Larpilla > Check Project* | Missing scripts and empty references in every prefab and scene |
