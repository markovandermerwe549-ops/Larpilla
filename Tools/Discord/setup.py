#!/usr/bin/env python3
"""Fills an empty Discord server for LARPILLA: channels, roles, rules, first posts, protection, a lasting invite.

Runs as a bot that the server's owner made and let in with Administrator. It looks before it makes anything, so it can be
run again. It never deletes anything of yours, and it leaves the server's name alone. A server without a picture gets one.

    setup.py check      who the bot is, which servers it is in, and the link that lets it into one
    setup.py run        do it
The bot's token comes from DISCORD_TOKEN, or from a proxy that adds the header by itself. It is never printed.
"""
import base64, itertools, json, os, sys, time, urllib.error, urllib.request, uuid
API = os.environ.get('DISCORD_API', 'https://discord.com/api/v10'); HERE = os.path.dirname(os.path.abspath(__file__)); PAGE = 'https://github.com/markovandermerwe549-ops/Larpilla'

class Refused(Exception): pass
def call(method, path, body=None, files=(), form=None):
    """One request. Waits when Discord says so. form is for the one place that wants plain fields and a file."""
    head = {'User-Agent': 'DiscordBot (https://discord.com, 1.0)'}; data = None
    if os.environ.get('DISCORD_TOKEN'): head['Authorization'] = 'Bot ' + os.environ['DISCORD_TOKEN']
    if files or form:
        mark = uuid.uuid4().hex; part = lambda name, more, kind, raw: f'--{mark}\r\nContent-Disposition: form-data; name="{name}"{more}\r\nContent-Type: {kind}\r\n\r\n'.encode() + raw + b'\r\n'
        if form: data = b''.join(part(k, '', 'text/plain; charset=utf-8', v.encode()) if k != 'file' else part(k, f'; filename="{os.path.basename(v)}"', 'image/png', open(v, 'rb').read()) for k, v in form.items()) + f'--{mark}--\r\n'.encode(); head['Content-Type'] = 'multipart/form-data; boundary=' + mark
        else: data = part('payload_json', '', 'application/json', json.dumps(body).encode()) + b''.join(part(f'files[{i}]', f'; filename="{os.path.basename(f)}"', 'image/jpeg', open(f, 'rb').read()) for i, f in enumerate(files)) + f'--{mark}--\r\n'.encode(); head['Content-Type'] = 'multipart/form-data; boundary=' + mark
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
HELPER = bits(13, 40); MODERATOR = bits(1, 2, 7, 8, 13, 22, 23, 24, 27, 34, 40); ADMIN = bits(1, 2, 4, 7, 8, 13, 17, 19, 22, 23, 24, 27, 28, 30, 33, 34, 40)   # time out and tidy; plus kick and ban; plus channels and lower roles. Nobody gets Administrator
READ_ONLY = bits(11, 35, 36, 38); SEE = bits(10); STAFF = ('OWNER', 'DEVELOPER', 'ADMIN', 'MODERATOR', 'HELPER')
# name, colour, shown apart in the list, what it may do, what it is for. Highest first
ROLES = [('OWNER', 0xF0B429, True, '0', 'runs LARPILLA'), ('DEVELOPER', 0x26BABA, True, '0', 'helps make the game'), ('ADMIN', 0xE3281D, True, ADMIN, 'runs this server'), ('MODERATOR', 0x17A596, True, MODERATOR, 'keeps it kind'), ('HELPER', 0x57C785, True, HELPER, 'answers questions'),
    ('CHAMPION', 0xFFD54A, True, '0', 'won an event'), ('BETA TESTER', 0xFF7A28, True, '0', 'tries new versions first'), ('BUG HUNTER', 0xB6E04A, False, '0', 'found bugs that got fixed'), ('IDEA MONKEY', 0x9BE7FF, False, '0', 'had an idea that got into the game'), ('ARTIST', 0xF070B0, False, '0', 'makes great fan art'), ('CREATOR', 0xFF4F4F, False, '0', 'makes videos or streams about LARPILLA'), ('OG MONKEY', 0xC9A26B, True, '0', 'was here at the very start')]
FUR = [('BLUE FUR', 0x2F86E8, '🔵'), ('RED FUR', 0xE83A2F, '🔴'), ('GREEN FUR', 0x3EBE60, '🟢'), ('YELLOW FUR', 0xF5B22A, '🟡'), ('PURPLE FUR', 0xA458E2, '🟣'), ('PINK FUR', 0xF070B0, '🌸'), ('TEAL FUR', 0x26BABA, '🐬'), ('ORANGE FUR', 0xF07A28, '🟠')]   # the eight the game starts people with
PLAYS_ON = [('QUEST 2', '🥽'), ('QUEST 3', '🥽'), ('QUEST 3S', '🥽'), ('PC', '💻'), ('PC VR', '🖥️')]; LIKES = [('CLIMBER', '🧗'), ('TAGGER', '🏃'), ('LARPER', '🎭'), ('PHOTOGRAPHER', '📸'), ('CHILLER', '😎'), ('SPEEDRUNNER', '⚡')]
LIVES = [('EUROPE', '🏰'), ('AFRICA', '🦁'), ('NORTH AMERICA', '🗽'), ('SOUTH AMERICA', '🦜'), ('ASIA', '🐼'), ('OCEANIA', '🐨')]; PINGS = [('UPDATE PING', '📢'), ('EVENT PING', '🎉'), ('PLAY PING', '🎮')]
ROLES += [(n, c, False, '0', '') for n, c, _ in FUR] + [(n, 0, False, '0', '') for g in (PLAYS_ON, LIKES, LIVES, PINGS) for n, _ in g]
STICKERS = [('hi', 'Hi!', 'A red monkey waving', '👋'), ('chill', 'Chilling', 'A blue monkey taking it easy', '😎'), ('jump', 'Yay!', 'A green monkey jumping for joy', '🎉'), ('champion', 'Champion', 'A yellow monkey in a cardboard crown', '👑')]
SOUNDS = [('boing', '🦘'), ('win', '🏆'), ('tagged', '🏃'), ('treasure', '🍌'), ('nope', '🙅'), ('larpilla', '🐵')]
QUESTIONS = [('What color is your monkey?', True, True, FUR), ('What do you play on?', False, True, PLAYS_ON), ('What do you want to hear about?', False, True, PINGS), ('What do you like doing?', False, False, LIKES), ('Where do you play? It helps to find people who are awake', True, False, LIVES)]   # only one answer, asked at the door
TEXT, VOICE, GROUP, NEWS = 0, 2, 4, 5
OPEN, READ, TEST = 'everybody', 'read only', 'testers only'
ROOMS = [   # group, then (key, name, kind, topic, slow mode, who, how many fit)
    ('👋 START HERE', [('welcome', '👋・welcome', TEXT, 'What this is and where to go', 0, READ), ('rules', '📜・rules', TEXT, 'Short, and we mean them', 0, READ), ('roles', '🎭・roles', TEXT, 'Pick your own, or earn one', 0, READ), ('updates', '📢・updates', TEXT, 'New versions of LARPILLA', 0, READ), ('download', '📥・download', TEXT, 'The only real download links', 0, READ), ('faq', '❓・faq', TEXT, 'Look here first', 0, READ)]),
    ('🐵 HANG OUT', [('general', '💬・general', TEXT, 'Talk about anything. Keep it kind', 2, OPEN), ('hi', '🙋・say-hi', TEXT, 'Tell us about your monkey, not about where you live', 30, OPEN), ('memes', '😂・memes', TEXT, 'Funny, not mean', 5, OPEN), ('pictures', '📸・pictures', TEXT, 'Photos from the game camera', 5, OPEN), ('clips', '🎬・clips', TEXT, 'Your best and worst moments', 5, OPEN), ('art', '🎨・fan-art', TEXT, 'Only things you made yourself', 10, OPEN), ('pets', '🐶・pets', TEXT, 'Show us your pets', 5, OPEN)]),
    ('🎮 PLAY TOGETHER', [('codes', '🔑・room-codes', TEXT, 'Post a room code and play together', 15, OPEN), ('friends', '🤝・find-friends', TEXT, 'Looking for somebody to play with? Say when and on what', 30, OPEN), ('events', '🎉・events', TEXT, 'When we all play at once', 0, READ), ('dares', '🏆・challenges', TEXT, 'Post proof when you did one', 10, OPEN)]),
    ('🔧 MAKE IT BETTER', [('bugs', '🐛・bugs', TEXT, 'Something broke? Say what, where, and on which headset', 10, OPEN), ('ideas', '💡・ideas', TEXT, 'One idea per message. Vote with 👍', 30, OPEN), ('costumes', '👑・costume-ideas', TEXT, 'What should monkeys wear next?', 30, OPEN), ('maps', '🗺️・map-ideas', TEXT, 'Where should we go next?', 30, OPEN), ('testers', '🧪・beta-testers', TEXT, 'New versions before everybody else gets them', 0, TEST)]),
    ('🔊 VOICE', [('lobby', '🔊 Lobby', VOICE, None, 0, OPEN), ('room1', '🐵 Monkey Room 1', VOICE, None, 0, OPEN), ('room2', '🐵 Monkey Room 2', VOICE, None, 0, OPEN), ('room3', '🐵 Monkey Room 3', VOICE, None, 0, OPEN), ('duo', '👥 Just us two', VOICE, None, 0, OPEN, 2), ('squad', '🍌 Banana Squad', VOICE, None, 0, OPEN, 4), ('throne', '👑 Throne Room', VOICE, None, 0, OPEN, 16), ('afk', '😴 Fell asleep', VOICE, None, 0, OPEN)]),
    ('🔒 STAFF', [('staff', '💬・staff-chat', TEXT, 'Only staff can see this', 0, OPEN), ('todo', '📝・to-do', TEXT, 'What still has to happen', 0, OPEN), ('log', '📋・mod-log', TEXT, 'What the filters caught', 0, OPEN), ('meeting', '🔒 Staff voice', VOICE, None, 0, OPEN)])]
STANDARD = {'general': ('general', TEXT), 'lobby': ('General', VOICE)}; STANDARD_GROUPS = {'🐵 HANG OUT': 'Text Channels', '🔊 VOICE': 'Voice Channels'}   # what Discord puts into a new server; taken over instead of doubled

def posts(c, at, version):
    """The first message in each channel. c turns a channel's key into a link to it, at does the same for a role."""
    link = lambda text, url: dict(type=2, style=5, label=text, url=url); row = lambda *b: [dict(type=1, components=list(b))]; quest, pc = link('Quest 2, 3, 3S', PAGE + '/raw/main/Larpilla.apk'), link('Windows PC', PAGE + '/raw/main/Larpilla-PC.zip'); each = lambda *names: '\n'.join(f'{at(n)} {why}' for n, *_, why in ROLES if n in names)
    return {
        'welcome': dict(files=['welcome.jpg'], content=f'''# Welcome to LARPILLA!
You are a plush monkey and you move with your arms. Climb, jump, talk, dress up, play tag with friends. In VR or on a PC.

**It is a very early beta.** Things will break. Tell us and we fix them.

**1.** Read {c('rules')}
**2.** Pick your roles in <id:customize>
**3.** Get the game in {c('download')}
**4.** Post a code in {c('codes')} and play together'''),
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
        'roles': dict(content=f'''# Roles
**Pick these yourself in** <id:customize>
Your fur color, what you play on, what you like, where you play, and what we may ping you about.

**Earn these**
{each('CHAMPION', 'BETA TESTER', 'BUG HUNTER', 'IDEA MONKEY', 'ARTIST', 'CREATOR', 'OG MONKEY')}

**The team**
{each(*STAFF)}

Asking for a role is the slowest way to get one.'''),
        'download': dict(components=row(quest, pc, link('All about it', PAGE)), content=f'''# Get LARPILLA {version}
**Quest 2, 3 and 3S:** turn on developer mode, install the file with SideQuest, and look under *Apps > Unknown sources*.
**Windows PC:** unzip it, open the LARPILLA folder and start Larpilla.exe. No headset needed. If Windows warns you, click *More info*, then *Run anyway*.

It is free. Everybody needs the same version to meet. Only use the links below: anything else is not from us.'''),
        'updates': dict(files=['news.jpg'], content=f'''# LARPILLA {version}
**Hands on Quest** sit the way you hold the controllers now, and lie flat on what you touch.
**Names** read the right way round in photos and videos.
**Legs** are optional. Do not want them? Press **LEGS** on the mirror, or in the menu.

Get it in {c('download')}. Your friends need it too, or you cannot meet.'''),
        'faq': dict(content=f'''# Questions everybody asks
**Is it free?** Yes.
**What do I need?** A Quest 2, 3 or 3S, or a PC with Windows 10 or 11. On a PC you do not need a headset.
**Is it in the Meta store?** No. The real links are in {c('download')}.
**How do I move?** Push off the ground with your hands. Touching a wall is holding it. On a PC: WASD, mouse and Space.
**I cannot find my friend.** You both need the newest version and the same room code.
**Can Quest and PC play together?** Yes, in a room with a code.
**How do I change my name or color?** On the computer in the room.
**How do I take off my legs?** Press LEGS on the mirror.
**Where are my photos?** In *Pictures/LARPILLA*. Videos are in *Movies/LARPILLA* on a Quest and *Videos/LARPILLA* on a PC.
**Somebody is being mean in the game.** Mute, block or report them on the board in the room, then tell a moderator here.

Not in the list? Ask in {c('general')}.'''),
        'hi': dict(pin=True, content='''**Say hi! Copy this if you like:**
```
My monkey is called:
Fur color:
Favorite costume:
Best at: climbing / tag / falling off things
```
No real names, ages or addresses, please. Your monkey is enough.'''),
        'codes': dict(pin=True, content=f'''**How to play together**
**1.** In the game, press **ROOM CODE** on the computer. Type 4 to 10 letters or numbers and press **ENTER**.
**2.** Post the code here. Everybody who types the same code is in the same room, up to 16 monkeys.
**3.** Quest and PC can play together this way. Everybody needs the newest version.

Looking for more people? Ping {at('PLAY PING')}, but not all the time.'''),
        'events': dict(content=f'''# Events
When we all play at the same time, it is announced here. Pick {at('EVENT PING')} in <id:customize> and you will not miss it.
Win one and you become a {at('CHAMPION')}.'''),
        'dares': dict(pin=True, content=f'''# Challenges
🟢 **Easy:** throw a ball through the hoop
🟢 **Easy:** take a selfie with a friend
🟡 **Medium:** cross the monkey bars without touching the floor
🟡 **Medium:** find the golden banana
🟠 **Hard:** get the real crown at the top of the climbing wall
🟠 **Hard:** score five times in a row
🔴 **Monkey king:** go from the climbing wall to the catwalk without touching the floor

Did one? Post a photo or video here.'''),
        'bugs': dict(pin=True, content='''**Found a bug? Copy this and fill it in:**
```
What happened:
What I did just before:
Quest 2, 3, 3S or PC:
Version (at the top of the menu):
```
A picture or a video helps a lot.'''),
        'ideas': dict(pin=True, content='One idea per message, so everybody can vote with 👍. The ones people want most come first.'),
        'testers': dict(content='New versions land here before anybody else gets them. Break them, then tell us how.'),
        'todo': dict(pin=True, content=f'''**For the team**
**Give somebody a role:** right-click them (hold on a phone), *Roles*.
**Post an update:** write it in {c('updates')} and press *Publish*. Ping {at('UPDATE PING')}.
**Plan a game night:** write it in {c('events')} and ping {at('EVENT PING')}.
**Somebody breaks the rules:** right-click them, *Timeout*. Worse: *Kick* or *Ban*. The filters write what they stopped into {c('log')}.
**Only make people you really trust {at('ADMIN')} or {at('MODERATOR')}.**''')}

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

    roles = {r['name']: r for r in call('GET', G + '/roles')}; made = [n for n, *_ in ROLES if n not in roles]; made = [f'{len(made)} roles'] if made else []
    # A bot cannot lift a role to its own height, and roles of equal height stand in the order they were made, oldest on top.
    # So they are made from the top down, and any that stand wrong are made again, as long as nobody but the owner is there.
    has = call('GET', f"{G}/members/{guild['owner_id']}")['roles']; yours = ['OWNER', 'DEVELOPER', 'OG MONKEY'] + [r['name'] for r in roles.values() if r['id'] in has and r['name'] in {n for n, *_ in ROLES}]
    stands = [r['name'] for r in sorted(roles.values(), key=lambda r: (-r['position'], int(r['id']))) if r['name'] in {n for n, *_ in ROLES}]
    if len(stands) == len(ROLES) and stands != [n for n, *_ in ROLES]:
        if call('GET', G + '?with_counts=true')['approximate_member_count'] > 2: notes.append('role order: other people are here already and may have roles, so drag them into order by hand')   # more than the owner and the bot
        else: [call('DELETE', f"{G}/roles/{roles.pop(n)['id']}") for n, *_ in ROLES]; made.append('role order')
    for name, colour, apart, can, _ in ROLES:
        if name not in roles: roles[name] = call('POST', G + '/roles', dict(name=name, color=colour, hoist=apart, permissions=can, mentionable=name == 'PLAY PING'))
    call('PATCH', f'{G}/roles/{gid}', dict(permissions=EVERYONE)); [attempt(f'your {n} role', 'PUT', f"{G}/members/{guild['owner_id']}/roles/{roles[n]['id']}") for n in dict.fromkeys(yours)]

    rules_of = lambda c: sorted((o['id'], o['allow'], o['deny']) for o in c['permission_overwrites']); there = call('GET', G + '/channels'); find = lambda name, kinds, group=None: next((c for c in there if c['name'] == name and c['type'] in kinds and (group is None or c.get('parent_id') == group)), None); at = {}
    for place, (title, rooms) in enumerate(ROOMS):
        staff = title.endswith('STAFF'); rule = lambda allow, deny, who: dict(id=who, type=0, allow=allow, deny=deny); only = lambda *names: [rule('0', SEE, gid)] + [rule(SEE, '0', roles[n]['id']) for n in names]; private = only(*STAFF)
        g = find(title, (GROUP,)) or find(STANDARD_GROUPS.get(title, '\0'), (GROUP,)); body = dict(name=title, position=place, permission_overwrites=private if staff else [])
        if g is None: g = call('POST', G + '/channels', dict(body, type=GROUP)); made.append(title)
        elif g['name'] != title or rules_of(g) != rules_of(body): g = call('PATCH', f"/channels/{g['id']}", body); made.append(title)
        for order, (key, name, kind, topic, slow, who, *fits) in enumerate(rooms):
            old = STANDARD.get(key); c = find(name, (kind, NEWS) if kind == TEXT else (kind,)) or (find(*[old[0], (old[1],)]) if old else None)
            body = dict(name=name, parent_id=g['id'], position=order, permission_overwrites=private if staff else only(*STAFF, 'BETA TESTER') if who == TEST else [] if who == OPEN else [rule('0', READ_ONLY, gid)] + [rule(bits(11), '0', roles[n]['id']) for n in STAFF[:3]])
            if kind == TEXT: body.update(topic=topic, rate_limit_per_user=slow)
            if fits: body.update(user_limit=fits[0])
            if c is None: c = call('POST', G + '/channels', dict(body, type=kind)); made.append(name)
            elif c['name'] != name: c = call('PATCH', f"/channels/{c['id']}", body); made.append(name)
            elif rules_of(c) != rules_of(body): c = call('PATCH', f"/channels/{c['id']}", dict(permission_overwrites=body['permission_overwrites'])); made.append('who may enter ' + name)
            at[key] = c

    me = call('GET', '/users/@me')['id']; link = lambda key: f"<#{at[key]['id']}>"
    for key, p in posts(link, lambda n: f"<@&{roles[n]['id']}>", version).items():
        mine = [m for m in call('GET', f"/channels/{at[key]['id']}/messages?limit=50") if m['author']['id'] == me and m.get('type', 0) == 0]
        if mine:   # its oldest post is the one that belongs here; keep its words up to date
            if mine[-1]['content'].strip() != p['content'].strip(): call('PATCH', f"/channels/{at[key]['id']}/messages/{mine[-1]['id']}", dict(content=p['content'], allowed_mentions=dict(parse=[]))); made.append('new words in ' + key)
            continue
        files = [os.path.join(HERE, f) for f in p.get('files', [])]; m = call('POST', f"/channels/{at[key]['id']}/messages", dict(content=p['content'], components=p.get('components', []), allowed_mentions=dict(parse=[]), attachments=[dict(id=i, filename=os.path.basename(f)) for i, f in enumerate(files)]), files); made.append('post in ' + key)
        if p.get('pin'): attempt('pin in ' + key, 'PUT', f"/channels/{at[key]['id']}/pins/{m['id']}")

    # strangers need a checked e-mail address, pictures are scanned, nobody's phone buzzes for every message
    call('PATCH', G, dict(verification_level=max(2, guild.get('verification_level', 0)), explicit_content_filter=2, default_message_notifications=1, system_channel_id=at['general']['id'], afk_channel_id=at['afk']['id'], afk_timeout=900))
    if not guild.get('icon'): attempt('icon', 'PATCH', G, dict(icon='data:image/png;base64,' + base64.b64encode(open(os.path.join(HERE, 'icon.png'), 'rb').read()).decode())); made.append('icon')   # an owner who has one keeps it
    if 'COMMUNITY' not in guild.get('features', []): attempt('community features', 'PATCH', G, dict(features=guild.get('features', []) + ['COMMUNITY'], rules_channel_id=at['rules']['id'], public_updates_channel_id=at['staff']['id'], preferred_locale='en-US', description='LARPILLA: a multiplayer game about plush monkeys who move with their arms. VR and PC.'))
    if at['updates']['type'] != NEWS: attempt('updates as announcements', 'PATCH', f"/channels/{at['updates']['id']}", dict(type=NEWS))

    have = {r['name']: r for r in attempt('filters', 'GET', G + '/auto-moderation/rules') or []}; tell = dict(type=2, metadata=dict(channel_id=at['log']['id'])); stop = lambda why: dict(type=1, metadata=dict(custom_message=why)); free = [roles[n]['id'] for n in STAFF[:4]]
    for name, kind, meta, acts in (('Slurs and sexual words', 4, dict(presets=[2, 3]), [stop('Not here, please. See the rules.'), tell]), ('Invites to other servers', 1, dict(keyword_filter=['*discord.gg/*', '*discord.com/invite/*', '*discordapp.com/invite/*']), [stop('No invites to other servers, please.'), tell]), ('Mention spam', 5, dict(mention_total_limit=6, mention_raid_protection_enabled=True), [stop('Too many mentions.'), tell, dict(type=3, metadata=dict(duration_seconds=600))]), ('Spam', 3, {}, [stop('That looks like spam.'), tell])):
        if name in have and set(have[name]['exempt_roles']) != set(free): attempt('filter: ' + name, 'PATCH', f"{G}/auto-moderation/rules/{have[name]['id']}", dict(exempt_roles=free)); made.append('staff for filter: ' + name)
        elif name not in have and attempt('filter: ' + name, 'POST', G + '/auto-moderation/rules', dict(name=name, event_type=1, trigger_type=kind, trigger_metadata=meta, actions=acts, enabled=True, exempt_roles=free)): made.append('filter: ' + name)

    no = itertools.count(1); ask = lambda title, one, door_, answers: dict(id=str(next(no)), type=0, title=title, single_select=one, required=False, in_onboarding=door_, options=[dict(id=str(next(no)), title=n.capitalize() if n != 'PC VR' and n != 'PC' else n, description='', emoji_name=a[-1], channel_ids=[], role_ids=[roles[n]['id']]) for n, *a in answers])
    attempt('questions for newcomers', 'PUT', G + '/onboarding', dict(enabled=True, mode=0, default_channel_ids=[at[k]['id'] for t, rooms in ROOMS for k, _, kind, _, _, who, *_ in rooms if kind == TEXT and who != TEST and not t.endswith('STAFF')], prompts=[ask(*q) for q in QUESTIONS]))
    raw = lambda kind, *f: f'data:{kind};base64,' + base64.b64encode(open(os.path.join(HERE, *f), 'rb').read()).decode(); have = {e['name'] for e in attempt('emojis', 'GET', G + '/emojis') or []}; new = [f[:-4] for f in sorted(os.listdir(os.path.join(HERE, 'emojis'))) if f[:-4] not in have]; done = [n for n in new if attempt('emoji ' + n, 'POST', G + '/emojis', dict(name=n, image=raw('image/png', 'emojis', n + '.png')))]; made += [f'{len(done)} emojis'] if done else []
    have = {e['name'] for e in attempt('stickers', 'GET', G + '/stickers') or []}; done = [n for f, n, what, tag in STICKERS if n not in have and attempt('sticker ' + n, 'POST', G + '/stickers', None, (), dict(name=n, description=what, tags=tag, file=os.path.join(HERE, 'stickers', f + '.png')))]; made += [f'{len(done)} stickers'] if done else []
    have = {e['name'] for e in (attempt('sounds', 'GET', G + '/soundboard-sounds') or {}).get('items', [])}; done = [n for n, face in SOUNDS if n not in have and attempt('sound ' + n, 'POST', G + '/soundboard-sounds', dict(name=n, sound=raw('audio/mpeg', 'sounds', n + '.mp3'), volume=.8, emoji_name=face))]; made += [f'{len(done)} sounds'] if done else []
    door = next((i for i in call('GET', f"/channels/{at['welcome']['id']}/invites") if i.get('max_age') == 0 and i.get('max_uses') == 0), None) or call('POST', f"/channels/{at['welcome']['id']}/invites", dict(max_age=0, max_uses=0, unique=True))
    print('Made: ' + (', '.join(made) or 'nothing, it was all there')); print('\n'.join('Not done, ' + n for n in notes) or 'Everything worked.'); print(f"Invite: https://discord.gg/{door['code']}" + ('' if door.get('max_age') == 0 else f" (runs out after {door.get('max_age', 0) // 86400} days)"))

if __name__ == '__main__':
    try:
        if sys.argv[1:2] == ['run']: run(sys.argv[2] if len(sys.argv) > 2 else '0.10.3')
        else: check()
    except Refused as e: sys.exit('Discord said no. ' + str(e))
