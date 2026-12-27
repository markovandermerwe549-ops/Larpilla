#!/usr/bin/env python3
"""Fills an empty Discord server for LARPILLA: channels, roles, rules, first posts, protection, a lasting invite.

Runs as a bot that the server's owner made and let in with Administrator. It looks before it makes anything, so it can be
run again. It never deletes, and it leaves the server's name and picture alone.

    setup.py check      who the bot is, which servers it is in, and the link that lets it into one
    setup.py run        do it
The bot's token comes from DISCORD_TOKEN, or from a proxy that adds the header by itself. It is never printed.
"""
import json, os, sys, time, urllib.error, urllib.request, uuid
API = os.environ.get('DISCORD_API', 'https://discord.com/api/v10'); HERE = os.path.dirname(os.path.abspath(__file__)); PAGE = 'https://github.com/markovandermerwe549-ops/Larpilla'

class Refused(Exception): pass
def call(method, path, body=None, files=()):
    """One request. Waits when Discord says so."""
    head = {'User-Agent': 'DiscordBot (https://discord.com, 1.0)'}; data = None
    if os.environ.get('DISCORD_TOKEN'): head['Authorization'] = 'Bot ' + os.environ['DISCORD_TOKEN']
    if files:
        mark = uuid.uuid4().hex; part = lambda name, more, kind, raw: f'--{mark}\r\nContent-Disposition: form-data; name="{name}"{more}\r\nContent-Type: {kind}\r\n\r\n'.encode() + raw + b'\r\n'
        data = part('payload_json', '', 'application/json', json.dumps(body).encode()) + b''.join(part(f'files[{i}]', f'; filename="{os.path.basename(f)}"', 'image/jpeg', open(f, 'rb').read()) for i, f in enumerate(files)) + f'--{mark}--\r\n'.encode(); head['Content-Type'] = 'multipart/form-data; boundary=' + mark
    elif body is not None: data = json.dumps(body).encode(); head['Content-Type'] = 'application/json'
    for _ in range(8):
        try:
            with urllib.request.urlopen(urllib.request.Request(API + path, data, head, method=method), timeout=40) as r: raw = r.read(); return json.loads(raw) if raw else None
        except urllib.error.HTTPError as e:
            text = e.read().decode('utf8', 'replace')
            if e.code == 429: time.sleep(min(30, float(json.loads(text).get('retry_after', 2)) + .2)); continue
            raise Refused(f'{method} {path.split("?")[0]}: {e.code} {text[:300]}') from None
    raise Refused(f'{method} {path}: too busy')

# ---- what it should look like ------------------------------------------------------------------------------------------

bits = lambda *b: str(sum(1 << i for i in b))
EVERYONE = bits(0, 6, 9, 10, 11, 14, 15, 16, 18, 20, 21, 25, 26, 31, 35, 37, 38, 42, 46, 49)         # talk, post pictures, react, voice. No mass mentions
MODERATOR = bits(1, 2, 7, 8, 13, 22, 23, 24, 27, 34, 40)                                          # kick, ban, time out, tidy up. Not Administrator
READ_ONLY = bits(11, 35, 36, 38); SEE = bits(10)
ROLES = [('MAKER', 0xE9B51B, True, '0'), ('MODERATOR', 0x17A596, True, MODERATOR), ('BETA TESTER', 0xE3281D, True, '0'), ('QUEST', 0x2F86E8, False, '0'), ('PC', 0xA458E2, False, '0')]
TEXT, VOICE, GROUP, NEWS = 0, 2, 4, 5
ROOMS = [   # group, then (key, name, kind, topic, slow mode, everybody may write)
    ('👋 START HERE', [('welcome', '👋・welcome', TEXT, 'What this is and where to go', 0, False), ('rules', '📜・rules', TEXT, 'Short, and we mean them', 0, False), ('updates', '📢・updates', TEXT, 'New versions of LARPILLA', 0, False), ('download', '📥・download', TEXT, 'The only real download links', 0, False)]),
    ('🐵 HANG OUT', [('general', '💬・general', TEXT, 'Talk about anything. Keep it kind', 2, True), ('codes', '🔑・room-codes', TEXT, 'Post a room code and play together', 10, True), ('pictures', '📸・pictures', TEXT, 'Photos and videos from the game camera', 5, True)]),
    ('🔧 MAKE IT BETTER', [('bugs', '🐛・bugs', TEXT, 'Something broke? Say what, where, and on which headset', 10, True), ('ideas', '💡・ideas', TEXT, 'One idea per message. Vote with 👍', 30, True)]),
    ('🔊 VOICE', [('lobby', 'Lobby', VOICE, None, 0, True), ('room1', 'Room 1', VOICE, None, 0, True), ('room2', 'Room 2', VOICE, None, 0, True)]),
    ('🔒 STAFF', [('staff', 'staff-chat', TEXT, 'Only staff can see this', 0, True), ('log', 'mod-log', TEXT, 'What the filters caught', 0, True)])]
STANDARD = {'general': ('general', TEXT), 'lobby': ('General', VOICE)}; STANDARD_GROUPS = {'🐵 HANG OUT': 'Text Channels', '🔊 VOICE': 'Voice Channels'}   # what Discord puts into a new server; taken over instead of doubled

def posts(c, version):
    """The first message in each channel. c turns a channel's key into a link to it."""
    link = lambda text, url: dict(type=2, style=5, label=text, url=url); row = lambda *b: [dict(type=1, components=list(b))]; quest, pc = link('Quest 2, 3, 3S', PAGE + '/raw/main/Larpilla.apk'), link('Windows PC', PAGE + '/raw/main/Larpilla-PC.zip')
    return {
        'welcome': dict(files=['welcome.jpg'], content=f'''# Welcome to LARPILLA!
You are a plush monkey and you move with your arms. Climb, jump, talk, dress up, play tag with friends. In VR or on a PC.

**It is a very early beta.** Things will break. Tell us and we fix them.

**1.** Read {c('rules')}
**2.** Get the game in {c('download')}
**3.** Post a code in {c('codes')} and play together'''),
        'rules': dict(content=f'''# Rules
**1. Be kind.** Everybody is new once.
**2. No slurs, no bullying, no threats.** Not as a joke either.
**3. You must be 13 or older.** That is Discord's rule too.
**4. Nothing sexual, gory or illegal.** Not in names or pictures either.
**5. Never share personal information.** No real names, addresses, schools or passwords, yours or anybody else's.
**6. No spam, no adverts, no invites to other servers.**
**7. No cheats and no fake downloads.** The only real links are in {c('download')}.
**8. Do not ask to be staff.**
**9. Trouble? Tell a moderator.** Do not fight it out.

Breaking these gets you a warning, a time-out or a ban. They count in the game too.'''),
        'download': dict(components=row(quest, pc, link('All about it', PAGE)), content=f'''# Get LARPILLA {version}
**Quest 2, 3 and 3S:** turn on developer mode, install the file with SideQuest, and look under *Apps > Unknown sources*.
**Windows PC:** unzip it, open the LARPILLA folder and start Larpilla.exe. No headset needed. If Windows warns you, click *More info*, then *Run anyway*.

It is free. Everybody needs the same version to meet. Only use the links below: anything else is not from us.'''),
        'updates': dict(files=['legs.jpg'], content=f'''# LARPILLA {version}: legs!
Your monkey can wear legs now. They walk, dangle when you jump, push against walls and stretch out when you sit still.
**On or off:** press **LEGS** on the mirror, or in the menu.

Also fixed: hands on Quest, and names that read backwards in photos.
Get it in {c('download')}. Your friends need it too, or you cannot meet.'''),
        'codes': dict(pin=True, content='''**How to play together**
**1.** In the game, press **ROOM CODE** on the computer. Type 4 to 10 letters or numbers and press **ENTER**.
**2.** Post the code here. Everybody who types the same code is in the same room, up to 16 monkeys.
**3.** Quest and PC can play together this way. Everybody needs the newest version.'''),
        'bugs': dict(pin=True, content='''**Found a bug? Copy this and fill it in:**
```
What happened:
What I did just before:
Quest 2, 3, 3S or PC:
Version (at the top of the menu):
```
A picture or a video helps a lot.'''),
        'ideas': dict(pin=True, content='One idea per message, so everybody can vote with 👍. The ones people want most come first.')}

# ---- making it so ------------------------------------------------------------------------------------------------------

def check():
    app = call('GET', '/applications/@me'); print(f"The bot is '{app['name']}'. This link lets it into a server:\nhttps://discord.com/oauth2/authorize?client_id={app['id']}&scope=bot&permissions=8"); mine = call('GET', '/users/@me/guilds'); print('It is in:', ', '.join(g['name'] for g in mine) or 'no server yet'); return mine

def run(version):
    mine = call('GET', '/users/@me/guilds'); want = os.environ.get('DISCORD_SERVER'); mine = [g for g in mine if not want or want in (g['id'], g['name'])]
    if len(mine) != 1: sys.exit(f"The bot must be in exactly one server, not {len(mine)}. Choose with DISCORD_SERVER: " + ', '.join(g['name'] for g in mine))
    gid = mine[0]['id']; G = f'/guilds/{gid}'; guild = call('GET', G); notes = []
    def attempt(what, *a):
        try: return call(*a)
        except Refused as e: notes.append(f'{what}: {e}'); return None

    roles = {r['name']: r for r in call('GET', G + '/roles')}; made = [n for n, *_ in ROLES if n not in roles]
    for name, colour, apart, can in reversed(ROLES):   # each new role starts at the bottom
        if name not in roles: roles[name] = call('POST', G + '/roles', dict(name=name, color=colour, hoist=apart, permissions=can, mentionable=False))
    call('PATCH', f'{G}/roles/{gid}', dict(permissions=EVERYONE)); attempt('your MAKER role', 'PUT', f"{G}/members/{guild['owner_id']}/roles/{roles['MAKER']['id']}")

    there = call('GET', G + '/channels'); find = lambda name, kinds, group=None: next((c for c in there if c['name'] == name and c['type'] in kinds and (group is None or c.get('parent_id') == group)), None); at = {}
    for place, (title, rooms) in enumerate(ROOMS):
        staff = title.endswith('STAFF'); rule = lambda allow, deny, who: dict(id=who, type=0, allow=allow, deny=deny); private = [rule('0', SEE, gid), rule(SEE, '0', roles['MAKER']['id']), rule(SEE, '0', roles['MODERATOR']['id'])]
        g = find(title, (GROUP,)) or find(STANDARD_GROUPS.get(title, '\0'), (GROUP,)); body = dict(name=title, position=place, permission_overwrites=private if staff else [])
        if g is None: g = call('POST', G + '/channels', dict(body, type=GROUP)); made.append(title)
        elif g['name'] != title: g = call('PATCH', f"/channels/{g['id']}", body); made.append(title)
        for order, (key, name, kind, topic, slow, open_) in enumerate(rooms):
            old = STANDARD.get(key); c = find(name, (kind, NEWS) if kind == TEXT else (kind,)) or (find(*[old[0], (old[1],)]) if old else None)
            body = dict(name=name, parent_id=g['id'], position=order, permission_overwrites=private if staff else [] if open_ else [rule('0', READ_ONLY, gid), rule(bits(11), '0', roles['MAKER']['id'])])
            if kind == TEXT: body.update(topic=topic, rate_limit_per_user=slow)
            if c is None: c = call('POST', G + '/channels', dict(body, type=kind)); made.append(name)
            elif c['name'] != name: c = call('PATCH', f"/channels/{c['id']}", body); made.append(name)
            at[key] = c

    me = call('GET', '/users/@me')['id']; link = lambda key: f"<#{at[key]['id']}>"
    for key, p in posts(link, version).items():
        if any(m['author']['id'] == me for m in call('GET', f"/channels/{at[key]['id']}/messages?limit=50")): continue
        files = [os.path.join(HERE, f) for f in p.get('files', [])]; m = call('POST', f"/channels/{at[key]['id']}/messages", dict(content=p['content'], components=p.get('components', []), allowed_mentions=dict(parse=[]), attachments=[dict(id=i, filename=os.path.basename(f)) for i, f in enumerate(files)]), files); made.append('post in ' + key)
        if p.get('pin'): attempt('pin in ' + key, 'PUT', f"/channels/{at[key]['id']}/pins/{m['id']}")

    # strangers need a checked e-mail address, pictures are scanned, nobody's phone buzzes for every message
    call('PATCH', G, dict(verification_level=max(2, guild.get('verification_level', 0)), explicit_content_filter=2, default_message_notifications=1, system_channel_id=at['general']['id']))
    if 'COMMUNITY' not in guild.get('features', []): attempt('community features', 'PATCH', G, dict(features=guild.get('features', []) + ['COMMUNITY'], rules_channel_id=at['rules']['id'], public_updates_channel_id=at['staff']['id'], preferred_locale='en-US', description='LARPILLA: a multiplayer game about plush monkeys who move with their arms. VR and PC.'))
    if at['updates']['type'] != NEWS: attempt('updates as announcements', 'PATCH', f"/channels/{at['updates']['id']}", dict(type=NEWS))

    have = {r['name'] for r in attempt('filters', 'GET', G + '/auto-moderation/rules') or []}; tell = dict(type=2, metadata=dict(channel_id=at['log']['id'])); stop = lambda why: dict(type=1, metadata=dict(custom_message=why)); free = [roles['MAKER']['id'], roles['MODERATOR']['id']]
    for name, kind, meta, acts in (('Slurs and sexual words', 4, dict(presets=[2, 3]), [stop('Not here, please. See the rules.'), tell]), ('Invites to other servers', 1, dict(keyword_filter=['*discord.gg/*', '*discord.com/invite/*', '*discordapp.com/invite/*']), [stop('No invites to other servers, please.'), tell]), ('Mention spam', 5, dict(mention_total_limit=6, mention_raid_protection_enabled=True), [stop('Too many mentions.'), tell, dict(type=3, metadata=dict(duration_seconds=600))]), ('Spam', 3, {}, [stop('That looks like spam.'), tell])):
        if name not in have and attempt('filter: ' + name, 'POST', G + '/auto-moderation/rules', dict(name=name, event_type=1, trigger_type=kind, trigger_metadata=meta, actions=acts, enabled=True, exempt_roles=free)): made.append('filter: ' + name)

    pick = lambda i, title, note, face, role: dict(id=str(i), title=title, description=note, emoji_name=face, channel_ids=[at['general']['id']], role_ids=[roles[role]['id']]); attempt('question for newcomers', 'PUT', G + '/onboarding', dict(enabled=True, mode=0, default_channel_ids=[at[k]['id'] for k in ('welcome', 'rules', 'updates', 'download', 'general', 'codes', 'pictures', 'bugs', 'ideas')], prompts=[dict(id='1', type=0, title='What do you play on?', single_select=False, required=False, in_onboarding=True, options=[pick(2, 'Quest', 'Quest 2, 3 or 3S', '🥽', 'QUEST'), pick(3, 'PC', 'With a mouse or a PC headset', '💻', 'PC')])]))
    door = next((i for i in call('GET', f"/channels/{at['welcome']['id']}/invites") if i.get('max_age') == 0 and i.get('max_uses') == 0), None) or call('POST', f"/channels/{at['welcome']['id']}/invites", dict(max_age=0, max_uses=0, unique=True))
    print('Made: ' + (', '.join(made) or 'nothing, it was all there')); print('\n'.join('Not done, ' + n for n in notes) or 'Everything worked.'); print(f"Invite: https://discord.gg/{door['code']}" + ('' if door.get('max_age') == 0 else f" (runs out after {door.get('max_age', 0) // 86400} days)"))

if __name__ == '__main__':
    try:
        if sys.argv[1:2] == ['run']: run(sys.argv[2] if len(sys.argv) > 2 else '0.10.3')
        else: check()
    except Refused as e: sys.exit('Discord said no. ' + str(e))
