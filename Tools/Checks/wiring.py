#!/usr/bin/env python3
"""Checks that everything the scripts and scene builders ask for by name is really in the project.

Unity only notices a misspelt sound, prop part or shader property while the game runs. This notices now:
marks, models and their parts, loops and one-shots, textures, shader properties, prefabs and resources.
"""
import glob, json, os, re, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Larpilla'); os.chdir(ROOT); bad = []
read = lambda p: open(p, encoding='utf-8').read()
def need(ok, what): ok or bad.append(what)
code = {p: read(p) for p in glob.glob('**/*.cs', recursive=True) if '/Tests/' not in '/' + p}; editor = {p: s for p, s in code.items() if p.startswith('Editor/')}; every = '\n'.join(code.values()); build = '\n'.join(editor.values())

# marks -> builders
kinds = set(re.findall(r'\["(\w+)"\]\s*=', read('Editor/MapForge.cs'))); layouts = {json.loads(read(p))['name']: json.loads(read(p)) for p in glob.glob('Maps/*/*_Layout.json')}; streamed = re.search(r'All = \{([^}]*)\}', read('Maps/Scripts/MapStreamer.cs')).group(1); maps = re.findall(r'"(\w+)"', streamed)
need(set(maps) == set(layouts), f'maps {maps} against layouts {sorted(layouts)}')
for name, lay in layouts.items():
    for m in lay['marks']: need(m['kind'] in kinds, f'{name}: nothing builds a {m["kind"]}'); need(m['kind'] != 'gate' or m['map'] in maps, f'{name}: gate to {m["map"]}'); need(m['kind'] != 'ambience' or os.path.exists(f'Audio/Loops/{m["item"]}.ogg'), f'{name}: no loop {m["item"]}'); need(m['kind'] != 'zipline' or any(m['target'].values()), f'{name}: zip line has no far end')
    for f in (f'{name}.fbx', f'{name}_Collision.fbx', f'{name}_LightVolume.bytes', f'T_{name}_LightA.png', f'T_{name}_Reflect.png'): need(os.path.exists(f'Maps/{name}/{f}'), f'{name}: {f} is missing')
    need(any(m['kind'] == 'spawn' for m in lay['marks']), f'{name}: nowhere to arrive'); need(lay['atlas'] in ('interior', 'nature', 'urban'), f'{name}: atlas {lay["atlas"]}'); need(name == 'Den' or any(m['kind'] == 'gate' for m in lay['marks']), f'{name}: no way out')
facts = {m['name']: m for m in json.loads(read('Resources/WorldFacts.json'))['maps']}; toys = re.findall(r'"([A-Z]+)"', re.search(r'Kinds = \{([^}]*)\}', read('Physics/SandboxToys.cs')).group(1)); made = re.findall(r'Toy\("([A-Z]+)"', build)
need(set(facts) == set(maps), 'WorldFacts covers ' + str(sorted(facts))); need(set(toys) == set(made), f'toys {toys} against prefabs {made}')
for n, f in facts.items():
    for p in f['props']: need(p['kind'] in toys, f'{n}: no toy {p["kind"]}')
    lay = layouts.get(n, {'marks': []}); count = lambda k: sum(m['kind'] == k for m in lay['marks']); need(len(f['checkpoints']) == count('checkpoint') and len(f['fuses']) == count('fuse') and len(f['exits']) == count('exit'), f'{n}: facts and layout disagree. Run larpart.facts again')

# models and parts
parts = lambda key, folder='Prefabs/Models/': [p['name'] for p in json.loads(read(f'{folder}{key}.json'))['parts']]
for key in set(re.findall(r'Forge\.Prop\("(\w+)"', build)): need(os.path.exists(f'Prefabs/Models/{key}.json') and os.path.exists(f'Prefabs/Models/{key}.fbx'), f'no prop {key}')
for key, names in dict(computer=['body', 'glass'], campad=['lamp'], fusebox=['lever', 'lamp'], launchpad=['bed'], ring=['body'], gate_lamp=['lamp'], understudy=['body', 'head', 'leftUpper', 'leftLower', 'rightUpper', 'rightLower']).items(): need(set(names) <= set(parts(key)), f'{key} lacks {set(names) - set(parts(key))}')
bones = re.findall(r'\w+', re.sub(r'=\s*\d+|//.*', '', re.search(r'enum ApeBone[^{]*\{(.*?)\}', every, re.S).group(1))); keys = re.findall(r'new CosmeticDef\(\d+, "(\w+)"', every)
for k in keys:
    need(os.path.exists(f'Cosmetics/Models/{k}.json'), f'no model for {k}')
    if not os.path.exists(f'Cosmetics/Models/{k}.json'): continue
    j = json.loads(read(f'Cosmetics/Models/{k}.json')); [need(p['bone'] in bones, f'{k}: no bone {p["bone"]}') for p in j['parts']]; [need(m['name'] in [p['name'] for p in j['parts']], f'{k}: nothing called {m["name"]} to move') for m in j['motions']]; need(not j['parts'] or os.path.exists(f'Cosmetics/Models/{k}.fbx'), f'{k}: no mesh'); need(not j['skins'] or os.path.exists(f'Cosmetics/Models/{k}_skin.fbx'), f'{k}: no garment'); need(j['preset'] in ('', 'fireflies', 'sparkle', 'staff'), f'{k}: preset {j["preset"]}')
for f in ('Cosmetics/Models/legs_skin.fbx', 'Textures/T_ApeLegs_Albedo.png', 'Textures/T_ApeLegs_Normal.png', 'Resources/Cosmetics/legs.prefab'): need(os.path.exists(f), f'the legs miss {f}')
extra = {os.path.basename(p)[:-5] for p in glob.glob('Cosmetics/Models/*.json')} - set(keys); need(not extra, f'models nobody can wear: {extra}')

# sounds
shots = {re.sub(r'_\d+$', '', os.path.basename(p)[:-4]) for p in glob.glob('Audio/Resources/Audio/*.wav')}; loops = {os.path.basename(p)[:-4] for p in glob.glob('Audio/Loops/*.ogg')}
asked = set()
for call in re.findall(r'Sfx\.Play(?:2D)?\(([^;]*)', every): first = re.split(r',(?![^(\[]*[)\]])', call)[0]; asked |= set(re.findall(r'"(\w+)"', first))
asked |= set(re.findall(r'\bsound = "(\w+)"', every)) | set(re.findall(r'Toy\("[A-Z]+", "\w+", [\d.f]+, "(\w+)"', build)) | {'hit_' + s for s in re.findall(r'=> "(\w+)"', re.search(r'BuildNames\(\)\s*\{(.*?)return n;', read('Audio/SurfaceAudio.cs'), re.S).group(1))}
for s in asked: need(s in shots, f'no sound {s}')
for l in set(re.findall(r'Forge\.Loop\("(\w+)"\)', build)): need(l in loops, f'no loop {l}')

# textures, shaders and their properties
for t in set(re.findall(r'Forge\.Tex\("(\w+)"\)', build)) | set(re.findall(r'"(T_\w+)", new Color', build)): need(os.path.exists(f'Textures/{t}.png'), f'no texture {t}')
props = {}; checked = 0
for p in glob.glob('Shaders/*.shader'): s = read(p); props[re.match(r'\s*Shader "([^"]+)"', s).group(1)] = set(re.findall(r'^\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\("', s, re.M))
for call in re.finditer(r'\bMat\((?=[^;]{0,120}?"(Larpilla/\w+)")', build):
    sh = call.group(1); need(sh in props, f'no shader {sh}'); depth = 0; e = i = call.end() - 1   # from here to the bracket that closes this call
    while True:
        depth += {'(': 1, ')': -1}.get(build[e], 0); e += 1
        if depth == 0: break
    checked += 1
    for q in re.findall(r'\.Set(?:Texture|Color|Float|Vector)\("(_\w+)"', build[i:e]): need(q in props.get(sh, ()), f'{sh} has no {q}')
for q in set(re.findall(r'Shader\.PropertyToID\("(_\w+)"\)', every)): need(q.startswith('_Larp') or any(q.removesuffix('_ST') in v for v in props.values()) or q == '_Ambient', f'no shader reads {q}')

# prefabs and resources asked for by name
made = set(re.findall(r'Make\("(\w+)"', build)) | set(re.findall(r'Forge\.Prefabs \+ "(\w+)\.prefab"', build))
for p in set(re.findall(r'(?:Put\(j, m, |Forge\.Use\()"(\w+)"', build)): need(p in made, f'no prefab {p}')
for r in set(re.findall(r'Resources\.Load(?:<\w+>)?\("(\w+)"\)', every)) - {'ServerKey', 'M_Text', 'M_Panel'}: need(glob.glob(f'**/Resources/{r}.*', recursive=True), f'no resource {r}')

print('\n'.join('  ' + b for b in bad)); print(f'wiring: {len(kinds)} mark kinds, {len(keys)} cosmetics, {len(asked)} sounds, {len(props)} shaders, {checked} materials:', 'FAILED' if bad else 'ok'); sys.exit(bool(bad))
