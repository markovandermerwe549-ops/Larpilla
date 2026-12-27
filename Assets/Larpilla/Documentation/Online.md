# Online services

Without any of this the game runs offline and over a local network. Public rooms, codes, voice, friends, trophies, bans
and staff rights need a Unity Cloud project. All of it has a free tier; check Unity's current limits before you launch.

## 1. Link a project

*Edit > Project Settings > Services*, choose your organisation and create or pick a project. In the
[Unity Cloud dashboard](https://cloud.unity.com) switch on **Authentication**, **Relay**, **Lobby** (listed under
Multiplayer), **Cloud Save**, **Cloud Code** and **Secret Manager**.

The project is linked already (`cloudProjectId` in `ProjectSettings.asset`); put your own there if you make a copy of the game.

Players sign in anonymously, and only after they have agreed to the terms does the game look for a public room. The game sends a display name, a fur colour and an outfit; it asks for no e-mail, age or real name.

## 2. Make the key that signs player passes (optional)

```bash
Tools/make_server_key.sh
```

This writes the public half into the project and the private half to `server_key_private.txt`. In the dashboard open
**Secret Manager**, add a secret called `LARP_PASS_KEY` for your environment, paste the private half, then delete the file.
Never ship or commit it: whoever has it can make themselves staff.

Until the key exists, rooms still work, and so do the owner, roles and bans (below), but there are no online trophies and reports go nowhere.

## 3. Deploy the backend (optional)

`Backend/LarpillaCloud` is a Cloud Code C# module. Either install the *Deployment* package and deploy
`Backend/LarpillaCloud.ccmr` from *Services > Deployment*, or use the command line:

```bash
ugs deploy Backend/LarpillaCloud.ccmr
```

## 4. Make yourself staff

Start the game once while linked, then find your player ID in the dashboard under **Player Management**. Open
**Cloud Save > Players > your ID > Private data** and set the key `account` to:

```json
{"Rights":2,"Unlocks":65}
```

Staff can name moderators from then on with the module's `Grant` function. Moderators can remove players and suspend
them for up to a week; only staff can go further.

## The owner, roles and bans

These work without any backend. `Networking/Room/Passport.cs`, `Decree.cs` and `DecreeBook.cs`:

- Every device makes itself a key (Ed25519) the first time it runs. At the door the host asks a random question and the game
  signs it, so nobody can pretend to be somebody else.
- The owner has a second key, worked out from the secret **master code**. The game only knows the public half, in
  `Resources/OwnerKey.txt`. Make a master code of your own with `python3 Tools/make_owner_code.py ~/OWNER_CODE.txt`. A new one
  ends the old one and everything that was signed with it.
- `Tools/OwnerPanel/owner_panel.py` is a window that makes short **owner codes** from the master code, a hundred different ones.
  `OwnerKey.txt` holds a small locked box for each, with the owner's key inside; the right code opens it. So codes work without
  internet and without building the game again. Whoever has one of them is the owner. Only a new master code ends them.
- A role or a ban is a short note about one player, signed by the owner. Players carry their own role with them. Bans are
  passed on from game to game, and every host checks the signature before it lets anybody in. The newest note counts.
- Orders from mods, admins and co-owners are signed too, and a role never reaches people of the same rank or above.

What this cannot do: a banned player who removes the game and installs it again gets a new key and looks like a new player.
A ban reaches a room once anybody in it has heard of it. And somebody who changes the game itself can host a room that ignores
bans; no peer-hosted game can prevent that.

## How rooms are found

`Online/SessionService.cs` does it. A private room is published under a fingerprint of its code, never the code itself. Everybody
looking picks the fullest room, then the oldest, so they end up together. A new room gets a name that others in the same
situation arrive at too: those who start at the same moment, or have just lost the same room. Somebody alone in a room keeps
looking and moves over when there is company elsewhere. If the relay cannot be reached the next try uses web sockets, which
more networks let through.

## Voice

`Networking/Voice/RoomVoice.cs`. Speech goes to the room's host in the same connection as everything else, forty milliseconds at a
time and about 2.5 kB a second while somebody talks, and the host passes it on to everybody within 26 metres. It needs no
service of its own and works on a home network too. The microphone is closed while it is switched off.

## Who decides what

One player's machine hosts each room and referees it: who is in the Grid, every shot, points, props.
It checks every movement packet for speed and reach and corrects what it does not believe. The owner's signature decides about roles and bans (above). With the backend, trophies
and staff rights arrive in a signed pass that answers a random question from the host, so it can be neither
forged nor replayed. A cheating *host* is the remaining weak point, as in any peer-hosted game. If that becomes a problem,
`RoomHost` has no Unity dependencies and can run on a dedicated server.
