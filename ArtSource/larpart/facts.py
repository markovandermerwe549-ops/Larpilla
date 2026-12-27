"""WorldFacts.json: what the host needs to know about every map, loaded or not."""
from . import paths
import json, sys, numpy as np
from . import bake as B
from .export_map import WORLD
TOYS = ('CUSHION', 'DUCK', 'CRATE', 'BARREL')
U = lambda p: dict(zip('xyz', B.unity(np.asarray(p, float)).round(3).tolist()))
SHIPPED = ('Den', 'Grid')   # the maps that are in the game. The others are kept as sources only
def build():
    maps = []
    for n, name in enumerate(SHIPPED):
        W = WORLD[name]
        m, k = B.load(name); W = np.array(W, float); T = np.concatenate([c[0] for c in k.col]); a, b = B.unity(T.min((0, 1)) + W), B.unity(T.max((0, 1)) + W); lo, hi = np.minimum(a, b), np.maximum(a, b); of = lambda kind: [U(np.array(q['pos']) + W) for q in sorted((q for q in k.marks if q['kind'] == kind), key=lambda q: q.get('index', 0))]
        loose = [q for q in k.marks if q['kind'] in ('ball', 'throwable')]; props = [dict(id=100 * (n + 1) + i, kind='BALL' if q['kind'] == 'ball' else TOYS[q.get('index', i) % 4], at=U(np.array(q['pos']) + W)) for i, q in enumerate(loose)]
        d = dict(name=name, min=dict(zip('xyz', lo.round(2).tolist())), max=dict(zip('xyz', hi.round(2).tolist())), spawns=of('spawn') + of('entry'), props=props); maps.append(d)
    import os; out = paths.ASSETS + '/Resources'; os.makedirs(out, exist_ok=True); json.dump(dict(maps=maps), open(out + '/WorldFacts.json', 'w'), separators=(',', ':')); print({m['name']: (len(m['spawns']), len(m['props'])) for m in maps}, os.path.getsize(out + '/WorldFacts.json') // 1024, 'KB')
if __name__ == '__main__': build()
