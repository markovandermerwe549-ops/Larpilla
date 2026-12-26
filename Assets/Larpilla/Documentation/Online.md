# Online services

Without any of this the game runs offline and over a local network. Public rooms, codes, voice, friends, trophies, bans
and staff rights need a Unity Cloud project. All of it has a free tier; check Unity's current limits before you launch.

## 1. Link a project

*Edit > Project Settings > Services*, choose your organisation and create or pick a project. In the
[Unity Cloud dashboard](https://cloud.unity.com) switch on **Authentication**, **Relay**, **Lobby** (listed under
Multiplayer), **Vivox**, **Cloud Save**, **Cloud Code** and **Secret Manager**.

Players sign in anonymously. The game sends a display name, a fur colour and an outfit; it asks for no e-mail, age or real name.

## 2. Make the key that signs player passes

```bash
Tools/make_server_key.sh
```

This writes the public half into the project and the private half to `server_key_private.txt`. In the dashboard open
**Secret Manager**, add a secret called `LARP_PASS_KEY` for your environment, paste the private half, then delete the file.
Never ship or commit it: whoever has it can make themselves staff.

Until the key exists, rooms still work, but nobody has rights or online trophies, and public rooms cannot refuse banned accounts.

## 3. Deploy the backend

`Backend/LarpillaCloud` is a Cloud Code C# module. Either install the *Deployment* package and deploy
`Backend/LarpillaCloud.ccmr` from *Services > Deployment*, or use the command line:

```bash
ugs deploy Backend/LarpillaCloud.ccmr
```

## 4. Make yourself staff

Start the game once while linked, then find your player ID on the computer's PLAYER page. In the dashboard open
**Cloud Save > Players > your ID > Private data** and set the key `account` to:

```json
{"Rights":2,"Unlocks":65}
```

Staff can name moderators from then on with the module's `Grant` function. Moderators can remove players and suspend
them for up to a week; only staff can go further.

## News on the computer

Cloud Save, **Custom items**, private, ID `larp-news`, key `text`.

## Who decides what

One player's machine hosts each room and referees it: tags, rounds, lava, checkpoints, fuses, the creature, props, votes.
It checks every movement packet for speed and reach and corrects what it does not believe. The backend decides who you
are: rights, trophies and bans arrive in a signed pass that answers a random question from the host, so it can be neither
forged nor replayed. A cheating *host* is the remaining weak point, as in any peer-hosted game. If that becomes a problem,
`RoomHost` has no Unity dependencies and can run on a dedicated server.
