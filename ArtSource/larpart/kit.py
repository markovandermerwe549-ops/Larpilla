"""Level-building kit. Collects parts as triangle soup with per-corner UVs, normals, tint, texture layer and emission.

Every part also says what it is made of, so visuals, collision, footstep sounds and grip always agree.
Blender axes: +X right, +Y forward, +Z up, metres.
"""
from . import paths
import numpy as np, json, os
from . import textures as TX

# texture layer -> (metres per tile, surface type)
MATS = dict(plaster=(3.2, 'Plaster'), concrete_ceiling=(4.0, 'Concrete'), floor_tile=(2.4, 'Tile'), concrete=(3.0, 'Concrete'), steel=(1.6, 'Metal'), rust=(1.8, 'Metal'), planks=(1.5, 'Wood'), plywood=(2.2, 'Wood'), cardboard=(1.0, 'Cardboard'), hazard=(1.2, 'Metal'),
            fabric=(1.0, 'Fabric'), rubber=(1.0, 'Rubber'), wallpaper=(2.0, 'Plaster'), carpet=(1.6, 'Carpet'), ceiling_tile=(2.4, 'Plaster'), brick=(2.4, 'Stone'), bark=(2.4, 'Bark'), bark_pale=(2.0, 'Bark'), weathered=(1.7, 'Wood'), grass=(2.2, 'Grass'), dirt=(2.4, 'Dirt'), litter=(2.0, 'Leaves'),
            moss=(1.6, 'Moss'), rock=(3.4, 'Stone'), boulder=(2.6, 'Stone'), snow=(4.0, 'Snow'), ice=(4.0, 'Ice'), cave=(3.2, 'Stone'), crystal=(1.4, 'Crystal'), rope=(.35, 'Rope'), asphalt=(3.0, 'Concrete'), neon_panel=(2.0, 'Tile'), grid=(2.0, 'Tile'), gridlight=(2.0, 'Tile'), signs=(1.0, 'Cardboard'))
MATS.update(lawn=(3.0, 'Grass'), cushion=(2.2, 'Moss'), trail=(3.0, 'Dirt'), beach=(4.0, 'Sand'), cliff=(5.0, 'Stone'), grotto=(4.5, 'Stone'), powder=(4.0, 'Snow'), glaze=(5.0, 'Ice'), trunk=(2.2, 'Bark'), boards=(1.8, 'Wood'), decking=(2.0, 'Wood'), shingles=(2.2, 'Wood'), masonry=(2.4, 'Stone'), sheetmetal=(2.0, 'Metal'), pebbles=(2.6, 'Stone'), canvas=(1.0, 'Fabric'), leafy=(3.0, 'Grass'), stucco=(3.0, 'Plaster'), endgrain=(1.0, 'Wood'))
MATS.update(tiles=(3.2, 'Tile'), brick=(2.0, 'Stone'), paving=(5.0, 'Stone'), terrazzo=(3.4, 'Tile'), card=(1.8, 'Cardboard'), stripes=(1.6, 'Plastic'), matting=(1.6, 'Rubber'))
CLEAN = dict(bark='trunk', bark_pale='trunk', weathered='decking', planks='boards', plywood='boards', rock='cliff', boulder='cliff', moss='cushion', grass='lawn', dirt='trail', litter='leafy', snow='powder', ice='glaze', cave='grotto', fabric='canvas', steel='sheetmetal', concrete='masonry', plaster='stucco', floor_tile='tiles', cardboard='card', hazard='stripes', rubber='matting', concrete_ceiling='stucco', brick_red='brick', carpet='canvas')
STAND_IN = dict(steel='concrete', rust='concrete', plaster='concrete', rubber='fabric', neon_panel='fabric', weathered='planks', bark='planks', rope='fabric', snow='plaster', rock='concrete', boulder='concrete', cave='concrete', dirt='concrete', litter='carpet', moss='grass')
AVG = {}
def average(layer):
    if layer not in AVG:
        import cv2; im = cv2.imread(paths.CACHE + f'/tex/layers/{layer}_c.png')[..., ::-1] / 255.; lin = np.where(im <= .04045, im / 12.92, ((im + .055) / 1.055) ** 2.4); AVG[layer] = lin.mean((0, 1))
    return AVG[layer]
def lin(c):
    if isinstance(c, str): c = [int(c.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    c = np.asarray(c, float)[:3]; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)
def rot(rx=0, ry=0, rz=0):
    from .sdf import rot as r; return r(rx, ry, rz)

class Kit:
    def __init__(s, name, atlas):
        s.name, s.atlas = name, {k: i for i, k in enumerate(atlas)}; s.p = []; s.col = []; s.lights = []; s.marks = []; s.rng = np.random.default_rng(abs(hash(name)) % 2 ** 31 if False else sum(map(ord, name)) * 7919); s.tag = ''; s.flags = {}
    # ---- raw -------------------------------------------------------------------------------------------------
    def raw(s, V, F, mat, uv=None, tint='#ffffff', N=None, smooth=False, emit=0., group=0., collide=True, visual=True, lm=1., surf=None, wind=0., scale=1., two=False, off=None):
        """V verts, F tris. uv: per-corner (m,3,2) in metres, or None for box projection. N: per-vertex normals when smooth."""
        V = np.asarray(V, float); F = np.asarray(F, int); surf = surf or MATS[mat][1]
        if mat not in s.atlas: mat = next(m for m in (CLEAN.get(mat), STAND_IN.get(mat), 'concrete', 'planks', 'boards') if m in s.atlas)   # not every atlas carries every layer
        if len(F) == 0: return s
        fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); ok = np.linalg.norm(fn, axis=1) > 1e-10; F, fn = F[ok], unit(fn[ok]); uv = None if uv is None else np.asarray(uv, float)[ok]; m, sf = MATS[mat]; m *= scale
        if uv is None:
            ax = np.abs(fn).argmax(1); c = V[F]; uv = np.empty((len(F), 3, 2)); o = s.rng.random(2) * 8 if off is None else np.asarray(off, float)
            for a, (i, j) in enumerate(((1, 2), (0, 2), (0, 1))): k = ax == a; uv[k, :, 0] = c[k][:, :, i]; uv[k, :, 1] = c[k][:, :, j]
            uv = uv + o
        if smooth:
            if N is None: N = np.zeros_like(V); np.add.at(N, F.ravel(), np.repeat(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), 3, 0)); N = unit(N)
            cn = N[F]
        else: cn = np.repeat(fn[:, None], 3, 1)
        t = lin(tint) if isinstance(tint, (str, tuple, list)) or np.ndim(tint) == 1 else None; C = np.empty((len(F), 3, 4)); C[..., :3] = t if t is not None else np.asarray(tint)[F]; C[..., 3] = wind if np.ndim(wind) == 0 else np.asarray(wind)[F]
        if visual: s.p.append(dict(P=V[F], UV=uv / m, N=cn, C=C, L=s.atlas[mat], E=emit, G=group, lm=lm, tag=s.tag, two=two))
        if collide: s.col.append((V[F], surf or sf, s.tag))
        return s
    def collider(s, V, F, surf): V = np.asarray(V, float); s.col.append((V[np.asarray(F, int)], surf, s.tag)); return s
    # ---- solids ----------------------------------------------------------------------------------------------
    def box(s, c, size, mat, R=None, bevel=0., skip='', **k):
        """Axis box, optionally rotated and bevelled. skip: faces to omit, any of 'xXyYzZ' (lower = negative side)."""
        h = np.asarray(size, float) / 2; R = np.eye(3) if R is None else R; c = np.asarray(c, float); V, F, UV = [], [], []; b = min(bevel, h.min() * .45); o = s.rng.random(2) * 8
        for a in range(3):
            for sg, nm in ((-1, 'xyz'[a]), (1, 'XYZ'[a])):
                if nm in skip: continue
                i, j = (a + 1) % 3, (a + 2) % 3; q = []
                for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1)): p = np.zeros(3); p[a] = sg * h[a]; p[i] = u * (h[i] - b); p[j] = v * (h[j] - b); q.append(p)
                if sg < 0: q = q[::-1]
                n = len(V); V += q; F += [[n, n + 1, n + 2], [n, n + 2, n + 3]]; w = [((p[1], p[2]), (p[0], p[2]), (p[0], p[1]))[a] for p in q]; UV += [[w[0], w[1], w[2]], [w[0], w[2], w[3]]]
        if b > 0:
            for a in range(3):  # edges
                i, j = (a + 1) % 3, (a + 2) % 3
                for u in (-1, 1):
                    for v in (-1, 1):
                        A = np.zeros((4, 3)); A[:, a] = [-h[a] + b, h[a] - b, h[a] - b, -h[a] + b]; A[:2, i] = u * h[i]; A[:2, j] = v * (h[j] - b); A[2:, i] = u * (h[i] - b); A[2:, j] = v * h[j]
                        n_ = np.zeros(3); n_[i], n_[j] = u, v; 
                        if np.cross(A[1] - A[0], A[2] - A[0]) @ n_ < 0: A = A[::-1]
                        n = len(V); V += list(A); F += [[n, n + 1, n + 2], [n, n + 2, n + 3]]; w = [(p[a], p[j] + p[i]) for p in A]; UV += [[w[0], w[1], w[2]], [w[0], w[2], w[3]]]
            for u in (-1, 1):
                for v in (-1, 1):
                    for w_ in (-1, 1):
                        A = np.array([[u * h[0], v * (h[1] - b), w_ * (h[2] - b)], [u * (h[0] - b), v * h[1], w_ * (h[2] - b)], [u * (h[0] - b), v * (h[1] - b), w_ * h[2]]])
                        if np.cross(A[1] - A[0], A[2] - A[0]) @ [u, v, w_] < 0: A = A[::-1]
                        n = len(V); V += list(A); F.append([n, n + 1, n + 2]); UV.append([(p[0], p[2]) for p in A])
        V = np.array(V) @ R.T + c; col = k.pop('collide', True); surf = k.pop('surf', None); s.raw(V, F, mat, uv=np.array(UV) + o, collide=False, **k)
        if col: B = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * h @ R.T + c; s.collider(B, [[0, 1, 3], [0, 3, 2], [4, 6, 7], [4, 7, 5], [0, 4, 5], [0, 5, 1], [2, 3, 7], [2, 7, 6], [0, 2, 6], [0, 6, 4], [1, 5, 7], [1, 7, 3]], surf or MATS[mat][1])
        return s
    def plank(s, a, b, w, t, mat='planks', up=(0, 0, 1), roll=0., **k):
        """Board from a to b."""
        a, b = np.asarray(a, float), np.asarray(b, float); x = unit(b - a); y = unit(np.cross(up, x)) if abs(x @ unit(up)) < .99 else unit(np.cross([0, 1, 0], x)); z = np.cross(x, y); R = np.stack([x, y, z], 1) @ rot(rx=roll); return s.box((a + b) / 2, (np.linalg.norm(b - a), w, t), mat, R=R, **k)
    def tube(s, pts, radii, mat, sides=8, caps=True, uvs=1., csides=None, collide=True, surf=None, **k):
        """Swept round section along a path, with a non-twisting frame."""
        P = np.asarray(pts, float); n = len(P); r = np.broadcast_to(np.asarray(radii, float), (n,)); T = np.gradient(P, axis=0) if n > 2 else np.tile(P[1] - P[0], (2, 1)); T = unit(T); u = unit(np.cross(T[0], [0, 0, 1] if abs(T[0][2]) < .9 else [1, 0, 0])); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
        def build(sd, vis):
            V, N = [], []; uu = u.copy()
            for i in range(n):
                uu = unit(uu - T[i] * (uu @ T[i])); w = np.cross(T[i], uu); a = np.linspace(0, 2 * np.pi, sd + 1); d = np.outer(np.cos(a), uu) + np.outer(np.sin(a), w); V.append(P[i] + d * r[i]); N.append(d)
            V = np.vstack(V); N = np.vstack(N); F, UV = [], []; circ = 2 * np.pi * r.max(); rep = max(1, round(circ / MATS[mat][0] / k.get('scale', 1.))) * MATS[mat][0] * k.get('scale', 1.) if vis else 1
            for i in range(n - 1):
                for j in range(sd): a0 = i * (sd + 1) + j; q = (a0, a0 + 1, a0 + sd + 2, a0 + sd + 1); uq = [(j / sd * rep, L[i] * uvs), ((j + 1) / sd * rep, L[i] * uvs), ((j + 1) / sd * rep, L[i + 1] * uvs), (j / sd * rep, L[i + 1] * uvs)]; F += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]; UV += [[uq[0], uq[1], uq[2]], [uq[0], uq[2], uq[3]]]
            return V, np.array(F), np.array(UV), N
        V, F, UV, N = build(sides, True); s.raw(V, F, mat, uv=UV + s.rng.random(2) * [0, 8], N=N, smooth=True, collide=False, **k)
        if caps:
            for i, sg in ((0, -1), (n - 1, 1)):
                if r[i] > .012: ring = V[i * (sides + 1):(i + 1) * (sides + 1) - 1]; m = len(ring); f = [[0, j, j + 1] if sg > 0 else [0, j + 1, j] for j in range(1, m - 1)]; s.raw(ring, f, mat, collide=False, **k)
        if collide:
            cs = csides or min(sides, 8); V, F, _, _ = build(cs, False); s.collider(V, F, surf or MATS[mat][1])
            for i, sg in ((0, -1), (n - 1, 1)):
                if caps and r[i] > .02: ring = V[i * (cs + 1):(i + 1) * (cs + 1) - 1]; s.collider(ring, [[0, j, j + 1] if sg > 0 else [0, j + 1, j] for j in range(1, len(ring) - 1)], surf or MATS[mat][1])
        return s
    def cyl(s, base, r, h, mat, sides=16, r2=None, axis=(0, 0, 1), **k): b = np.asarray(base, float); return s.tube([b, b + unit(axis) * h], [r, r2 if r2 is not None else r], mat, sides, **k)
    def poly(s, pts, mat, thick=0., normal=None, **k):
        """Flat polygon (convex), or a slab when thick > 0 extruded against its normal."""
        P = np.asarray(pts, float); n = unit(np.cross(P[1] - P[0], P[2] - P[0])); m = len(P); f = [[0, i, i + 1] for i in range(1, m - 1)]
        if thick <= 0: return s.raw(P, f, mat, **k)
        Q = P - n * thick; V = np.vstack([P, Q]); F = f + [[m, m + i + 1, m + i] for i in range(1, m - 1)] + [q for i in range(m) for q in ([i, m + i, m + (i + 1) % m], [i, m + (i + 1) % m, (i + 1) % m])]; return s.raw(V, F, mat, **k)
    def wall(s, a, b, z0, z1, mat, openings=(), n=None, th=0., trim=None, **k):
        """Vertical wall seen from its left side (normal = up x (b-a)). openings: (t0, t1, z0, z1) in metres along a->b."""
        a, b = np.asarray(a, float), np.asarray(b, float); L = np.linalg.norm(b - a); d = (b - a) / L; xs = sorted({0., L, *[o[0] for o in openings], *[o[1] for o in openings]}); zs = sorted({z0, z1, *[o[2] for o in openings], *[o[3] for o in openings]}); xs = [x for x in xs if 0 <= x <= L]; V, F, UV = [], [], []; o_ = s.rng.random() * 8
        for i in range(len(xs) - 1):
            for j in range(len(zs) - 1):
                mx, mz = (xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
                if any(o[0] < mx < o[1] and o[2] < mz < o[3] for o in openings): continue
                q = [(xs[i], zs[j]), (xs[i + 1], zs[j]), (xs[i + 1], zs[j + 1]), (xs[i], zs[j + 1])]; m = len(V); V += [[*(a[:2] + d[:2] * x), z] for x, z in q]; F += [[m, m + 1, m + 2], [m, m + 2, m + 3]]; UV += [[(q[t][0] + o_, q[t][1]) for t in f] for f in ((0, 1, 2), (0, 2, 3))]
        s.raw(V, np.array(F)[:, ::-1] if n == 'flip' else F, mat, uv=np.array(UV)[:, ::-1] if n == 'flip' else np.array(UV), **k); return s
    def floor(s, x0, x1, y0, y1, z, mat, up=True, holes=(), **k):
        xs = sorted({x0, x1, *[h[0] for h in holes], *[h[1] for h in holes]}); ys = sorted({y0, y1, *[h[2] for h in holes], *[h[3] for h in holes]}); V, F = [], []
        for i in range(len(xs) - 1):
            for j in range(len(ys) - 1):
                mx, my = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
                if any(h[0] < mx < h[1] and h[2] < my < h[3] for h in holes): continue
                m = len(V); V += [[xs[i], ys[j], z], [xs[i + 1], ys[j], z], [xs[i + 1], ys[j + 1], z], [xs[i], ys[j + 1], z]]; F += [[m, m + 1, m + 2], [m, m + 2, m + 3]] if up else [[m, m + 2, m + 1], [m, m + 3, m + 2]]
        return s.raw(V, F, mat, off=k.pop('off', (0, 0)), **k)
    def fence(s, x0, x1, y0, y1, z0, z1, ring=None):
        """Unseen walls at a map's rim: inward-facing, collision only. ring=(cx, cy, r) makes them round."""
        if ring: a = np.linspace(0, 2 * np.pi, 41); p = [(ring[0] + ring[2] * np.cos(t), ring[1] + ring[2] * np.sin(t)) for t in a][::-1]
        else: p = [(x0, y1), (x1, y1), (x1, y0), (x0, y0), (x0, y1)]
        for a, b in zip(p[:-1], p[1:]): s.collider([(*a, z0), (*b, z0), (*b, z1), (*a, z1)], [[0, 1, 2], [0, 2, 3]], 'Default')
        return s
    # ---- lights and markers ----------------------------------------------------------------------------------
    def light(s, kind, pos, power, color='#ffffff', size=(1.2, .3), dir=(0, 0, -1), group=0, angle=None, radius=.08): s.lights.append(dict(kind=kind, pos=list(map(float, pos)), power=power, color=color, size=size, dir=list(map(float, dir)), group=group, angle=angle, radius=radius)); return s
    def mark(s, kind, pos, yaw=0., **k): s.marks.append(dict(kind=kind, pos=list(map(float, pos)), yaw=float(yaw), **k)); return s
    def tris(s): return sum(len(p['P']) for p in s.p), sum(len(c[0]) for c in s.col)
