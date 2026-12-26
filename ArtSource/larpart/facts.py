"""WorldFacts.json: what the rules need to know about every map, loaded or not. Also draws the Understudy's walkable floor."""
from . import paths
import json, sys, numpy as np
from . import bake as B
from .export_map import WORLD
LAVA = dict(Den=.95, Forest=2.1, City=2.4, Caves=-15.0, Mountains=4.5, Backrooms=.75, Playground=1.25)   # metres above each map's own zero
TOYS = ('CUSHION', 'DUCK', 'CRATE', 'BARREL')
U = lambda p: dict(zip('xyz', B.unity(np.asarray(p, float)).round(3).tolist()))
SHIPPED = ('Den',)   # the maps that are in the game. The others are kept as sources only
def nav(k, W, cell=.6):
    import bpy; from mathutils.bvhtree import BVHTree; from mathutils import Vector; T = np.concatenate([c[0] for c in k.col]).astype(float); t = BVHTree.FromPolygons([Vector(v) for v in T.reshape(-1, 3)], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(T))]); lo, hi = T.min((0, 1)), T.max((0, 1)); w, h = int(np.ceil((hi[0] - lo[0]) / cell)), int(np.ceil((hi[1] - lo[1]) / cell)); ok = np.zeros((h, w), bool)
    for j in range(h):
        for i in range(w):  # unity x runs against blender x, unity z against blender y
            x, y = hi[0] - (i + .5) * cell, hi[1] - (j + .5) * cell; d = t.ray_cast(Vector((x, y, 1.4)), Vector((0, 0, -1)), 3.)
            if d[0] is None or abs(d[0].z) > .16: continue
            ok[j, i] = all((t.find_nearest(Vector((x, y, z)))[3] or 0) > c for z, c in ((.62, .36), (1.15, .36), (1.75, .28)))
    from scipy.ndimage import label; l, n = label(ok, np.ones((3, 3))); seeds = [m['pos'] for m in k.marks if m['kind'] == 'patrol']; hit = [l[int((hi[1] - p[1]) / cell), int((hi[0] - p[0]) / cell)] for p in seeds]; best = max(set(hit) - {0}, key=hit.count); ok = l == best; print(f'{k.name} nav {w}x{h}, {ok.sum()} open cells, {n} islands, patrol points on it: {hit.count(best)}/{len(hit)}')
    o = B.unity(np.array([hi[0], hi[1], 0.]) + W); return dict(origin=dict(zip('xyz', o.round(3).tolist())), cell=cell, width=w, height=h, open=''.join('1' if v else '0' for v in ok.ravel()))
def build():
    maps = []
    for n, name in enumerate(SHIPPED):
        W = WORLD[name]
        m, k = B.load(name); W = np.array(W, float); T = np.concatenate([c[0] for c in k.col]); a, b = B.unity(T.min((0, 1)) + W), B.unity(T.max((0, 1)) + W); lo, hi = np.minimum(a, b), np.maximum(a, b); of = lambda kind: [U(np.array(q['pos']) + W) for q in sorted((q for q in k.marks if q['kind'] == kind), key=lambda q: q.get('index', 0))]
        loose = [q for q in k.marks if q['kind'] in ('ball', 'throwable')]; props = [dict(id=100 * (n + 1) + i, kind='BALL' if q['kind'] == 'ball' else TOYS[q.get('index', i) % 4], at=U(np.array(q['pos']) + W)) for i, q in enumerate(loose)]
        d = dict(name=name, min=dict(zip('xyz', lo.round(2).tolist())), max=dict(zip('xyz', hi.round(2).tolist())), lava=round(LAVA[name] + W[2], 3), spawns=of('spawn') + of('entry'), checkpoints=of('checkpoint'), fuses=of('fuse'), patrol=of('patrol'), exits=of('exit'), props=props); d['nav'] = nav(k, W) if name == 'Backrooms' else dict(origin=dict(x=0, y=0, z=0), cell=1., width=0, height=0, open=''); maps.append(d)
    import os; out = paths.ASSETS + '/Resources'; os.makedirs(out, exist_ok=True); json.dump(dict(maps=maps), open(out + '/WorldFacts.json', 'w'), separators=(',', ':')); print({m['name']: (len(m['spawns']), len(m['checkpoints']), len(m['fuses']), len(m['props'])) for m in maps}, os.path.getsize(out + '/WorldFacts.json') // 1024, 'KB')
if __name__ == '__main__': build()
