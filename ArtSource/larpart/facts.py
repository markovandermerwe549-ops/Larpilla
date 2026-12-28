"""WorldFacts.json: what the host needs to know about every map, loaded or not."""
from . import paths
import json, sys, numpy as np
from . import bake as B
from .export_map import WORLD
TOYS = ('CUSHION', 'DUCK', 'CRATE', 'BARREL')
U = lambda p: dict(zip('xyz', B.unity(np.asarray(p, float)).round(3).tolist()))
SHIPPED = ('Den', 'Grid', 'Lake', 'Plaza')   # the maps that are in the game. The others are kept as sources only
def pool(q, name, W):
    """One sheet of water as cells in world space. Unity's x and z run against Blender's x and y, so both axes are turned round."""
    import base64; place, deep = np.asarray(q['place'], np.uint8)[::-1, ::-1], np.clip(np.asarray(q['depth']) / .05, 0, 255).astype(np.uint8)[::-1, ::-1]; ny, nx = place.shape; c = float(q['cell']); b = lambda a: base64.b64encode(np.ascontiguousarray(a).tobytes()).decode()
    return dict(map=name, level=q['level'] + W[2], top=q['top'] + W[2], bottom=q['bottom'] + W[2], x=float(-(q['x'] + W[0] + nx * c)), z=float(-(q['y'] + W[1] + ny * c)), cell=c, nx=nx, nz=ny, place=b(place), depth=b(deep))
def build():
    maps, pools = [], []
    for n, name in enumerate(SHIPPED):
        W = WORLD[name]
        m, k = B.load(name); W = np.array(W, float); T = np.concatenate([c[0] for c in k.col]); a, b = B.unity(T.min((0, 1)) + W), B.unity(T.max((0, 1)) + W); lo, hi = np.minimum(a, b), np.maximum(a, b); of = lambda kind: [U(np.array(q['pos']) + W) for q in sorted((q for q in k.marks if q['kind'] == kind), key=lambda q: q.get('index', 0))]
        loose = [q for q in k.marks if q['kind'] in ('ball', 'throwable')]; props = [dict(id=100 * (n + 1) + i, kind='BALL' if q['kind'] == 'ball' else TOYS[q.get('index', i) % 4], at=U(np.array(q['pos']) + W)) for i, q in enumerate(loose)]
        d = dict(name=name, min=dict(zip('xyz', lo.round(2).tolist())), max=dict(zip('xyz', hi.round(2).tolist())), spawns=of('spawn') + of('entry'), props=props, yaw=float({'Lake': 0}.get(name, 180))); maps.append(d)
        if hasattr(m, 'waters'): pools += [pool(q, name, W) for q in m.waters()]
    from .maps import yard; W = np.array(WORLD['Plaza'], float); runs = [dict(id=c['id'], name=c['name'], level=c['level'], map='Plaza', start=U(np.array([*c['start'], .05]) + W), rings=[U(np.array(r) + W) for r in c['rings']], gold=c['medals'][0], silver=c['medals'][1], bronze=c['medals'][2], pay=c['pay']) for c in yard.COURSES]
    import os; out = paths.ASSETS + '/Resources'; json.dump(dict(courses=runs), open(out + '/Courses.json', 'w'), separators=(',', ':')); os.makedirs(out, exist_ok=True); json.dump(dict(pools=pools), open(out + '/Waters.json', 'w'), separators=(',', ':')); print(len(pools), 'pools'); json.dump(dict(maps=maps), open(out + '/WorldFacts.json', 'w'), separators=(',', ':')); print({m['name']: (len(m['spawns']), len(m['props'])) for m in maps}, os.path.getsize(out + '/WorldFacts.json') // 1024, 'KB')
if __name__ == '__main__': build()
