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

Turning, comfort ring, voice, graphics and the rest are on the computer in the Den, and the quick ones on your wrist.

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
| Poke a button or key | F |
| Menu, recentre, talk | Tab, R, V |
| Developer panel | F1 |

Desktop players are marked as such and kept out of public VR rooms.

## Two players without any online service

1. Start a build and the editor on the same PC (or two PCs on one network).
2. In one, open the developer panel, tab **NET**, press **HOST LAN**.
3. In the other press **JOIN THIS PC**. For another machine, change the address in `NetDiagnostics.JoinLocal`.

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
