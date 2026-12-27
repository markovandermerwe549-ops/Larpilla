# LARPILLA on Discord

Invite: https://discord.gg/dTktWaMjhk

`setup.py` fills a server: channels, roles, rules, first posts, questions for newcomers, filters, emojis, stickers, sounds.
It looks before it makes anything, so it can be run again after a change. It needs a bot with Administrator, only while it runs.

`bot/` is the bot that stays online. It answers **/download**, **/howto** and **/challenge**, reads no messages and needs no
powers. It runs wherever Node.js 22 or newer runs, day and night, and needs no packages:

1. Put `index.js` and `package.json` there.
2. Put the bot's token in the environment variable `DISCORD_TOKEN`. Never in this repository, never in a chat.
3. Start `node index.js`.

It comes back by itself when the connection breaks.
