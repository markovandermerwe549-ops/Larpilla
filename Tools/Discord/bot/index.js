// LARPILLA's Discord bot. It is always online and answers three commands: /download, /howto and /challenge.
// Needs Node.js 22 or newer and nothing else. Give it the bot's token in the environment variable DISCORD_TOKEN,
// or in a file called token.txt next to this one. It reads no messages and needs no powers in the server.
'use strict';
const fs = require('fs'), path = require('path');
const API = process.env.DISCORD_API || 'https://discord.com/api/v10', PAGE = 'https://github.com/markovandermerwe549-ops/Larpilla';
const note = path.join(__dirname, 'token.txt'), TOKEN = (process.env.DISCORD_TOKEN || (fs.existsSync(note) ? fs.readFileSync(note, 'utf8') : '')).trim().replace(/^Bot\s+/i, '');
const say = text => console.log(new Date().toISOString().slice(0, 19).replace('T', ' ') + '  ' + text), stop = text => { console.error(text); process.exit(1); }, wait = ms => new Promise(done => setTimeout(done, ms));
if (typeof WebSocket === 'undefined') stop('This needs Node.js 22 or newer. Here it is ' + process.version + '. Choose a newer version and start again.');
if (!TOKEN) stop('The token is missing. Put it in the variable DISCORD_TOKEN, or in a file called token.txt next to index.js, and start again.');

// ---- what it can say ----------------------------------------------------------------------------------------------------
const DARES = ['Throw a ball through the hoop.', 'Take a selfie with a friend.', 'Cross the monkey bars without touching the floor.', 'Find the golden banana.', 'Get the real crown at the top of the climbing wall.', 'Score five times in a row.',
  'Go from the climbing wall to the catwalk without touching the floor.', 'Climb to the top of the rope.', 'Win a round of tag without ever being tagged.', 'Dress up as a wizard and make somebody laugh.', 'Bounce as high as you can on the trampoline and take a photo at the top.', 'Hide so well that nobody finds you in Hide and Seek.'];
const link = (label, url) => ({ type: 2, style: 5, label, url });
const COMMANDS = {
  download: { description: 'Get LARPILLA for Quest or PC', answer: () => ({ content: '**Get LARPILLA.** It is free. Everybody needs the newest version to meet.', components: [{ type: 1, components: [link('Quest 2, 3, 3S', PAGE + '/raw/main/Larpilla.apk'), link('Windows PC', PAGE + '/raw/main/Larpilla-PC.zip'), link('All about it', PAGE)] }] }) },
  howto: { description: 'How to play together', answer: () => ({ content: '**How to play together**\n**1.** Press **ROOM CODE** on the computer in the game.\n**2.** Type 4 to 10 letters or numbers and press **ENTER**.\n**3.** Your friends type the same code. Quest and PC can play together this way.' }) },
  challenge: { description: 'A challenge to try in the game', answer: () => ({ content: '🏆 **Your challenge:** ' + DARES[Math.floor(Math.random() * DARES.length)] }) }
};

// ---- talking to Discord -------------------------------------------------------------------------------------------------
async function api(method, where, body) {
  for (let turn = 0; ; turn++) {
    const r = await fetch(API + where, { method, headers: { Authorization: 'Bot ' + TOKEN, 'User-Agent': 'DiscordBot (https://discord.com, 1.0)', 'Content-Type': 'application/json' }, body: body && JSON.stringify(body), signal: AbortSignal.timeout(20000) });
    if (r.status === 401) stop('Discord does not know this token. Press Reset Token on the bot page, put the new one in and start again.');
    if ((r.status === 429 || r.status >= 500) && turn < 6) { const again = r.status === 429 ? (await r.json().catch(() => ({}))).retry_after ?? 2 : 2 ** turn; await wait(Math.min(60, again) * 1000 + 200); continue; }
    if (!r.ok) throw new Error(method + ' ' + where.split('/').slice(0, 2).join('/') + ' ' + r.status); return r.status === 204 ? null : r.json();
  }
}
async function answer(i) {
  const c = i.type === 2 && COMMANDS[i.data.name]; if (!c) return;
  await api('POST', `/interactions/${i.id}/${i.token}/callback`, { type: 4, data: { ...c.answer(), allowed_mentions: { parse: [] } } });
}

// ---- staying online -----------------------------------------------------------------------------------------------------
const HOPELESS = { 4004: 'Discord does not know this token. Press Reset Token on the bot page, put the new one in and start again.', 4010: 'Wrong shard.', 4011: 'Too many servers for one bot.', 4012: 'This version of the bot is too old.', 4013: 'Wrong intents.', 4014: 'Intents that are not allowed.' };
let now = null, seq = null, session = null, back = null, tries = 0, leaving = false;
async function connect() {
  let door; try { door = session && back || (await api('GET', '/gateway/bot')).url; } catch (e) { return again('cannot reach Discord, ' + e.message); }
  const ws = now = new WebSocket(door.replace(/\/$/, '') + '/?v=10&encoding=json'), send = (op, d) => ws.readyState === 1 && ws.send(JSON.stringify({ op, d })); let over = false, heard = true, beat = null;
  const lost = (why, fresh) => { if (over) return; over = true; clearTimeout(beat); clearInterval(beat); if (fresh) { session = null; seq = null; } if (ws.readyState < 2) ws.close(4000); if (!leaving) again(why); };
  const pulse = () => { if (!heard) return lost('no answer'); heard = false; send(1, seq); };
  const silent = setTimeout(() => lost('no hello'), 30000);
  ws.onmessage = ({ data }) => {
    const { op, d, s, t } = JSON.parse(data); if (s) seq = s;
    if (op === 10) {
      clearTimeout(silent); beat = setTimeout(() => { pulse(); beat = setInterval(pulse, d.heartbeat_interval); }, d.heartbeat_interval * Math.random());
      if (session) send(6, { token: TOKEN, session_id: session, seq }); else send(2, { token: TOKEN, intents: 0, properties: { os: process.platform, browser: 'larpilla', device: 'larpilla' }, presence: { since: null, afk: false, status: 'online', activities: [{ name: 'LARPILLA', type: 0 }] } });
    } else if (op === 11) heard = true; else if (op === 1) send(1, seq); else if (op === 7) lost('Discord asked for a new connection'); else if (op === 9) lost('the session ran out', !d);
    else if (t === 'READY') { session = d.session_id; back = d.resume_gateway_url; tries = 0; say(d.user.username + ' is online.'); } else if (t === 'RESUMED') { tries = 0; say('Online again.'); }
    else if (t === 'INTERACTION_CREATE') answer(d).catch(e => say('could not answer: ' + e.message));
  };
  ws.onclose = ({ code }) => { clearTimeout(silent); if (HOPELESS[code] && !over) stop(HOPELESS[code]); lost('connection closed, ' + code, code === 4007 || code === 4009 || code === 1000 || code === 1001); };
  ws.onerror = () => lost('connection lost');
}
function again(why) { const s = Math.min(60, 2 ** tries++) + Math.random() * 2; say(`${why}. Trying again in ${Math.round(s)} s.`); setTimeout(connect, s * 1000); }
for (const sign of ['SIGINT', 'SIGTERM']) process.on(sign, () => { leaving = true; if (now && now.readyState === 1) now.close(1000); setTimeout(() => process.exit(0), 400); });

(async () => {
  try { const me = await api('GET', '/applications/@me'); await api('PUT', `/applications/${me.id}/commands`, Object.entries(COMMANDS).map(([name, c]) => ({ name, description: c.description, type: 1 }))); } catch (e) { say('could not set the commands: ' + e.message); }
  connect();
})();
