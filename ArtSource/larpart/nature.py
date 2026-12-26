"""Organic scenery: trees grown as one implicit surface, sculpted rock, terrain, foliage and rope work."""
from . import paths
import numpy as np
from .sdf import Sculpt, _eval
from .kit import unit, rot, lin, MATS
from .ape_shape import noise3

def fbm(P, f=1., o=4, seed=0): P = np.asarray(P, float); return sum((noise3(P * f * 2 ** i + seed * 17.3 + i * 5.1) - .5) * .5 ** i for i in range(o))
def fbm2(x, y, f=1., o=4, seed=0): return fbm(np.c_[np.ravel(x), np.ravel(y), np.full(np.size(x), seed * 3.7)], f, o, seed).reshape(np.shape(x))

def simplify(V, F, n):
    """Quadric reduction through Blender; keeps silhouettes far better than vertex clustering."""
    if len(F) <= n: return V, F
    import bpy; from . import bl; o = bl.mesh_obj('s', V, np.asarray(F)); bl.apply_mod(o, 'DECIMATE', ratio=n / len(F)); v = bl.coords(o); t, _ = bl.tris(o); me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me); return v, t
CACHE = paths.CACHE + '/shape_cache'
def shaped(s, lo, hi, g, relief, tris, key):
    """Meshes, roughens and reduces a sculpt, remembering the result for unchanged shapes."""
    import hashlib, os; q, gk = s.table(); h = hashlib.sha1(np.round(np.r_[q.ravel(), gk, lo, hi, g, tris], 6).tobytes() + repr(key).encode()).hexdigest()[:20]; f = f'{CACHE}/{h}.npz'
    if os.path.exists(f): d = np.load(f); return d['V'].astype(float), d['F'].astype(int)
    V, F = s.mesh(lo, hi, g); V = relief(V, s.grad(V, .01)); V, F = simplify(V, F, tris); os.makedirs(CACHE, exist_ok=True); np.savez(f, V=V.astype(np.float32), F=F.astype(np.int32)); return V, F
def smooth_normals(V, F): N = np.zeros_like(V); np.add.at(N, F.ravel(), np.repeat(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), 3, 0)); return unit(N)

def curve(a, b, sag=0., n=6, wob=0., rng=None, lift=0.):
    """Points from a to b with a parabolic bend and optional wander."""
    a, b = np.array(a, float), np.array(b, float); t = np.linspace(0, 1, n)[:, None]; P = a + (b - a) * t; P[:, 2] += (-sag + lift) * 4 * (t * (1 - t))[:, 0]
    if wob and rng is not None: w = rng.normal(0, wob, (n, 3)); w[0] = w[-1] = 0; P += w
    return P

def tree(k, base, r, h, branches=(), roots=6, seed=0, tris=2400, mat='bark', lean=(0, 0), tint='#ffffff', top=.34, res=None, hollow=None, moss=True):
    """One continuous trunk. branches: (height, yaw degrees, length, rise, radius). Returns branch tip positions."""
    rng = np.random.default_rng(seed); base = np.array(base, float); s = Sculpt(); n = 8; t = np.linspace(0, 1, n); sway = np.cumsum(rng.normal(0, .10 * r + .05, (n, 2)), 0) * t[:, None]; sway -= sway[0]
    path = np.c_[base[0] + sway[:, 0] + np.array(lean)[0] * t ** 1.5, base[1] + sway[:, 1] + np.array(lean)[1] * t ** 1.5, base[2] - .6 + (h + .6) * t]; rad = r * (1 - (1 - top) * t ** .85); rad[0] *= 1.12; seg = [(path[i], path[i + 1], rad[i]) for i in range(n - 1)]; s.chain(path, rad, .12 * r + .05)
    at = lambda z: np.array([np.interp(z, path[:, 2], path[:, i]) for i in range(3)]); rz = lambda z: np.interp(z, path[:, 2], rad); tips = []
    for i in range(roots):
        a = i * 2 * np.pi / roots + rng.uniform(-.3, .3); d = np.array([np.cos(a), np.sin(a), 0]); L = r * rng.uniform(1.5, 2.4); p = [base + d * r * .35 + [0, 0, r * rng.uniform(.9, 1.5)], base + d * r * 1.05 + [0, 0, r * .34], base + d * (r + L * .55) + [0, 0, .02], base + d * (r + L) + [0, 0, -.32]]; q = [r * .34, r * .30, r * .21, r * .09]; s.base().chain(p, q, .20 * r + .03); seg += [(p[j], p[j + 1], q[j]) for j in range(3)]
    for z, yaw, L, rise, br in branches:
        a = np.radians(yaw); o = at(base[2] + z); d = np.array([np.cos(a), np.sin(a), 0]); m = 6; u = np.linspace(0, 1, m); side = np.array([-d[1], d[0], 0]) * rng.normal(0, .07 * L); p = [o + d * L * x + side * np.sin(x * np.pi) + [0, 0, rise * x ** 1.4 + .05 * L * np.sin(x * np.pi)] for x in u]; q = br * (1 - .58 * u ** 1.1); q[0] = min(br * 1.25, rz(base[2] + z) * .8); s.limb(.16 * r + .10).chain(p, q, .05); seg += [(p[j], p[j + 1], q[j]) for j in range(m - 1)]; tips.append(p[-1])
        if L > 2.6 and br > .12: b2 = a + rng.choice([-1, 1]) * rng.uniform(.6, .95); e = p[3] + np.array([np.cos(b2), np.sin(b2), .28]) * L * .36; s.limb(.10).chain([p[3], (p[3] + e) / 2 + [0, 0, .04], e], [q[3] * .8, q[3] * .55, q[3] * .28], .03); seg += [(p[3], e, q[3] * .5)]; tips.append(e)
    if hollow: s.base(); [s.cone(np.array(a, float), np.array(b, float), r1, r2, .10, carve=True) for a, b, r1, r2 in hollow]
    lo = np.min([np.minimum(a, b) - q for a, b, q in seg], 0) - .15; hi = np.max([np.maximum(a, b) + q for a, b, q in seg], 0) + .15; lo[2] = max(lo[2], base[2] - .55); g = res or np.clip(r * .095, .05, .14); V, F = shaped(s, lo, hi, g, lambda V, N: V + N * (fbm(V * [1, 1, .35], 2.6 / max(r, .3), 3, seed) * .16 * min(r, 1.))[:, None], tris, ('tree', seed))
    # bark follows each limb: angle around it and distance along it, solved per face so no triangle spans the wrap
    A = np.array([x[0] for x in seg]); B = np.array([x[1] for x in seg]); R = np.array([x[2] for x in seg]); D = B - A; LL = np.linalg.norm(D, axis=1); D = D / LL[:, None]; c = V[F].mean(1); w = c[:, None] - A; u = np.clip(np.einsum('ijk,jk->ij', w, D), 0, LL); dist = np.linalg.norm(w - u[..., None] * D, axis=2) - R * .9; j = dist.argmin(1); X = np.cross(D, [.0, .0, 1.]); X[np.linalg.norm(X, axis=1) < .2] = [1, 0, 0]; X = unit(X - D * (X * D).sum(1, keepdims=True)); Y = np.cross(D, X); P = V[F] - A[j][:, None]; ang = np.arctan2((P * Y[j][:, None]).sum(2), (P * X[j][:, None]).sum(2)); ang[:, 1:] = ang[:, :1] + (ang[:, 1:] - ang[:, :1] + np.pi) % (2 * np.pi) - np.pi; m = MATS[mat][0]; rep = np.maximum(1, np.round(2 * np.pi * R[j] / m)); UV = np.stack([ang / (2 * np.pi) * rep[:, None] * m, (P * D[j][:, None]).sum(2)], -1)
    N = smooth_normals(V, F); col = np.ones((len(V), 3)) * lin(tint)
    if moss: g_ = np.clip(N[:, 2] * 1.3 + fbm(V, 1.4, 3, seed + 5) * 1.6 - .25 + np.clip(1.6 - (V[:, 2] - base[2]), 0, 1) * .35, 0, 1)[:, None]; col = col * (1 - g_ * .75) + lin('#8fa045') * 1.35 * g_ * .75
    k.raw(V, F, mat, uv=UV, tint=col, N=N, smooth=True, lm=1.0); return dict(path=path, at=at, r=rz, tips=tips, base=base, h=h)

def rock(k, c, size, seed=0, tris=420, mat='boulder', tint='#ffffff', flat=.0, moss=.4, res=None, lm=.8, sharp=.5):
    """Weathered boulder: a few fused lumps, faceted by noise, optionally flattened on top for landing."""
    rng = np.random.default_rng(seed); c = np.array(c, float); z = np.array(size, float) / 2; s = Sculpt()
    for i in range(5): o = rng.uniform(-.42, .42, 3) * z; s.ell(c + o, z * rng.uniform(.55, .82, 3), .22 * z.min(), rot(*rng.uniform(-30, 30, 3)))
    g = res or np.clip(z.min() / 11, .035, .3)
    def relief(V, N):
        W = V - c; V = V + N * (fbm(W, 1.1 / z.min(), 4, seed) * .34 * z.min() - sharp * np.abs(fbm(W, .8 / z.min(), 2, seed + 9)) * .4 * z.min())[:, None]; top = c[2] + z[2] * flat; return V if not flat else np.c_[V[:, :2], np.where(V[:, 2] > top, top + (V[:, 2] - top) * .10, V[:, 2])]
    V, F = shaped(s, c - z * 1.35, c + z * 1.35, g, relief, tris, ('rock', seed, flat, sharp)); N = smooth_normals(V, F); fn = unit(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])); col = np.ones((len(V), 3)) * lin(tint); m = np.clip(N[:, 2] * 1.5 - .7 + fbm(V, 1.2, 3, seed + 3) * 1.8, 0, 1)[:, None] * moss; col = col * (1 - m) + lin('#8a9a4a') * m; k.raw(V, F, mat, tint=col, N=N, smooth=True, lm=lm); return k

class Terrain:
    """Heightfield with painted ground. height(x, y) -> z; paint(x, y, z, slope) -> layer name per cell."""
    def __init__(s, height, x0, x1, y0, y1, step): s.f = height; s.x = np.arange(x0, x1 + 1e-6, step); s.y = np.arange(y0, y1 + 1e-6, step); s.X, s.Y = np.meshgrid(s.x, s.y); s.Z = height(s.X, s.Y); s.step = step
    def at(s, x, y): return float(s.f(np.array([float(x)]), np.array([float(y)]))[0])
    def emit(s, k, paint, hole=lambda x, y: np.zeros(np.shape(x), bool), tint=None, lm=.75, jitter=.0):
        ny, nx = s.Z.shape; V = np.c_[s.X.ravel(), s.Y.ravel(), s.Z.ravel()]; e = s.step * .5; N = unit(np.c_[(s.f(s.X - e, s.Y) - s.f(s.X + e, s.Y)).ravel(), (s.f(s.X, s.Y - e) - s.f(s.X, s.Y + e)).ravel(), np.full(nx * ny, 2 * e)]); i = np.arange((ny - 1) * nx).reshape(ny - 1, nx)[:, :-1].ravel(); alt = ((i // nx) + (i % nx)) % 2 == 0
        F = np.where(alt[:, None], np.c_[i, i + 1, i + nx + 1, i, i + nx + 1, i + nx], np.c_[i, i + 1, i + nx, i + 1, i + nx + 1, i + nx]).reshape(-1, 3); c = V[F].mean(1); F = F[~hole(c[:, 0], c[:, 1])]; c = V[F].mean(1); fn = unit(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])); lay = paint(c[:, 0], c[:, 1], c[:, 2], fn[:, 2]); col = np.ones((len(V), 3)) if tint is None else tint(V, N)
        for m in np.unique(lay): f = F[lay == m]; k.raw(V, f, m, uv=None if m == 'rock' else V[f][:, :, :2], off=(0, 0), scale=1.7 if m == 'rock' else 1., tint=col, N=N, smooth=True, lm=lm)  # steep rock is box-mapped so it never stretches
        return s

def leaf_cluster(rng, r=1.2, n=80, size=.30, flat=.7):
    """A puff of real leaves. Normals point out from the middle so light wraps the whole crown softly."""
    d = unit(rng.normal(size=(n, 3))); d[:, 2] = np.abs(d[:, 2]) * .75 + d[:, 2] * .25; d = unit(d); rad = r * rng.uniform(.62, 1.0, n) ** .6; p = d * rad[:, None] * [1, 1, flat]; u = unit(np.cross(d, rng.normal(size=(n, 3)))); w = unit(d * .55 + u + [0, 0, -.35]); b = unit(np.cross(w, d)); L = size * rng.uniform(.75, 1.3, n); h = L * .30; q = np.stack([p, p + w * (L * .5)[:, None] + b * h[:, None] + d * (L * .10)[:, None], p + w * L[:, None] - d * (L * .06)[:, None], p + w * (L * .5)[:, None] - b * h[:, None] + d * (L * .10)[:, None]], 1); V = q.reshape(-1, 3); i = np.arange(n) * 4; F = np.stack([np.c_[i, i + 1, i + 2], np.c_[i, i + 2, i + 3]], 1).reshape(-1, 3); N = np.repeat(d, 4, 0); wind = np.tile([.45, .8, 1., .8], n); ph = np.repeat(rng.random(n), 4); return V, F, N, wind, ph

class Foliage:
    """Vertex-lit greenery, kept apart from lightmapped geometry."""
    def __init__(s): s.V, s.F, s.N, s.C, s.W, s.H, s.n = [], [], [], [], [], [], 0
    def add(s, V, F, N, col, wind, phase): s.V.append(V); s.F.append(F + s.n); s.N.append(N); s.C.append(np.broadcast_to(col, (len(V), 3)).copy()); s.W.append(np.broadcast_to(wind, (len(V),)).copy()); s.H.append(np.broadcast_to(phase, (len(V),)).copy()); s.n += len(V)
    def cluster(s, c, rng, r=1.2, n=70, size=.30, pal=('#5f8a34', '#7fa53c', '#46722f'), flat=.7):
        V, F, N, w, ph = leaf_cluster(rng, r, n, size, flat); base = lin(pal[int(rng.integers(len(pal)))]); v = np.repeat(rng.uniform(.75, 1.2, n), 4)[:, None]; tip = np.tile([.8, 1., 1.15, 1.], n)[:, None]; s.add(V + np.array(c, float), F, N, base * v * tip, w * .6, ph)
    def grass(s, P, rng, h=.34, pal=('#5d7d2e', '#7d9a3d', '#8f9a4a'), blades=4, w=.045):
        P = np.asarray(P, float); m = len(P) * blades; o = np.repeat(P, blades, 0) + np.c_[rng.normal(0, .075, (m, 2)), np.zeros(m)]; a = rng.uniform(0, 2 * np.pi, m); d = np.c_[np.cos(a), np.sin(a), np.zeros(m)]; b = np.c_[-d[:, 1], d[:, 0], np.zeros(m)]; H = h * rng.uniform(.55, 1.25, m); l = rng.uniform(.15, .55, m) * H; ww = w * rng.uniform(.7, 1.2, m)
        V = np.stack([o - b * ww[:, None], o + b * ww[:, None], o + d * (l * .4)[:, None] + [0, 0, 1] * (H * .62)[:, None] + b * (ww * .62)[:, None], o + d * (l * .4)[:, None] + [0, 0, 1] * (H * .62)[:, None] - b * (ww * .62)[:, None], o + d * l[:, None] + [0, 0, 1] * H[:, None]], 1).reshape(-1, 3); i = np.arange(m) * 5; F = np.stack([np.c_[i, i + 1, i + 2], np.c_[i, i + 2, i + 3], np.c_[i + 3, i + 2, i + 4]], 1).reshape(-1, 3); C = np.array([lin(p) for p in pal])[rng.integers(len(pal), size=m)]; C = np.repeat(C, 5, 0) * np.tile([.42, .42, .9, .9, 1.25], m)[:, None]; s.blades = getattr(s, 'blades', []) + [(s.n, m)]; s.add(V, F, np.tile([0, 0, 1.], (len(V), 1)), C, np.tile([0, 0, .4, .4, 1.], m) * .5, np.repeat(rng.random(m), 5))
    def fern(s, c, rng, r=.7, n=7, col='#4f7a33'):
        for i in range(n):
            a = i * 2 * np.pi / n + rng.uniform(-.3, .3); d = np.array([np.cos(a), np.sin(a), 0]); b = np.array([-d[1], d[0], 0]); L = r * rng.uniform(.8, 1.2); m = 5; t = np.linspace(0, 1, m + 1); z = L * (.75 * np.sin(t * 2.2)); w = .17 * L * np.sin(np.clip(t * 1.15 + .12, 0, 1) * np.pi) ** .7; sp = np.array(c) + d * (L * t)[:, None] + [0, 0, 1] * z[:, None]; V = np.vstack([sp - b * w[:, None] - [0, 0, .035], sp, sp + b * w[:, None] - [0, 0, .035]]); q = m + 1; F = [f for j in range(m) for f in ([j, q + j, q + j + 1], [j, q + j + 1, j + 1], [q + j, 2 * q + j, 2 * q + j + 1], [q + j, 2 * q + j + 1, q + j + 1])]; s.fronds = getattr(s, 'fronds', []) + [(s.n, len(V))]; s.add(V, np.array(F), np.tile(unit([d[0] * .3, d[1] * .3, 1]), (len(V), 1)), lin(col) * rng.uniform(.8, 1.2) * np.tile(.6 + .6 * t, 3)[:, None], np.tile(t, 3) * .5, np.full(len(V), rng.random()))
    def settle(s, light):
        """Blade roots sit in the soil and bake black, so each blade takes the light found at its tip."""
        for a, m in getattr(s, 'blades', []): q = light[a:a + m * 5].reshape(m, 5, 3); q[:] = q[:, 4:5]
        for a, m in getattr(s, 'fronds', []): light[a:a + m] = np.maximum(light[a:a + m], np.percentile(light[a:a + m], 85, axis=0) * .8)
        return light
    def arrays(s): return dict(V=np.vstack(s.V), F=np.vstack(s.F), N=np.vstack(s.N), C=np.vstack(s.C), W=np.concatenate(s.W), H=np.concatenate(s.H)) if s.V else None

def rope(k, a, b, sag=.25, r=.028, n=9, **kw): P = curve(a, b, sag, n); k.tube(P, r, 'rope', 6, csides=5, lm=.3, **kw); return P
def bridge(k, a, b, w=1.15, sag=.9, seed=0, gap=.09, broken=()):
    """Plank bridge on two ropes, with hand lines you can actually grab. broken: plank indices left out."""
    rng = np.random.default_rng(seed); a, b = np.array(a, float), np.array(b, float); d = unit((b - a) * [1, 1, 0]); s = np.array([-d[1], d[0], 0]); L = np.linalg.norm(b - a); bw = .26; n = int(L / (bw + gap)); C = curve(a, b, sag, n + 1)
    for i in range(n):
        if i in broken: continue
        m = (C[i] + C[i + 1]) / 2; t = unit(C[i + 1] - C[i]); y = rng.uniform(-4, 4); R = np.stack([s, t, np.cross(s, t)], 1) @ rot(ry=rng.uniform(-3, 3), rz=y); k.box(m, (w * rng.uniform(.94, 1.06), bw, .05), 'weathered', R=R, lm=.7, collide=False)
    k.collider(np.vstack([C - s * w / 2 + [0, 0, .025], C + s * w / 2 + [0, 0, .025]]), [f for i in range(n) if i not in broken for f in ([i, n + 1 + i, n + 2 + i], [i, n + 2 + i, i + 1], [i, n + 2 + i, n + 1 + i], [i, i + 1, n + 2 + i])], 'Wood')
    for sg in (-1, 1):
        lo = C + s * sg * w * .46 + [0, 0, -.03]; k.tube(lo[::2] if n % 2 == 0 else np.vstack([lo[::2], lo[-1:]]), .03, 'rope', 6, csides=4, lm=.3); hi = curve(a + s * sg * w * .56 + [0, 0, .85], b + s * sg * w * .56 + [0, 0, .85], sag * .8, 9); k.tube(hi, .034, 'rope', 6, csides=5, lm=.3)
        for i in range(2, n, 4): p = C[i] + s * sg * w * .47; t = i / n; q = np.array([np.interp(t, np.linspace(0, 1, 9), hi[:, j]) for j in range(3)]); k.tube([p, q], .013, 'rope', 4, collide=False, lm=.1, caps=False)
def platform(k, T, z, R=2.1, sides=8, rail=None, seed=0, tint='#ffffff', th=.09, start=0., skip=()):
    """Ring deck around a trunk, on braces. rail: list of side indices that get a fence."""
    c = T['at'](T['base'][2] + z); r0 = T['r'](T['base'][2] + z) * .86; z0 = T['base'][2] + z; a = np.linspace(0, 2 * np.pi, sides + 1) + start; rng = np.random.default_rng(seed)
    for i in range(sides):
        if i in skip: continue
        p = [np.array([c[0] + q * np.cos(x), c[1] + q * np.sin(x), z0]) for q, x in ((r0, a[i]), (R, a[i]), (R, a[i + 1]), (r0, a[i + 1]))]; m = (a[i] + a[i + 1]) / 2; d = np.array([np.cos(m), np.sin(m), 0]); t = np.array([-d[1], d[0], 0]); nb = max(3, int((R - r0) / .30))
        for j in range(nb): q0, q1 = r0 + (R - r0) * j / nb + .008, r0 + (R - r0) * (j + 1) / nb - .008; h = np.pi / sides; w0, w1 = q0 * np.tan(h), q1 * np.tan(h); zz = z0 + rng.uniform(-.006, .006); cc = np.array([c[0], c[1], zz]); k.poly([cc + d * q0 - t * w0, cc + d * q1 - t * w1, cc + d * q1 + t * w1, cc + d * q0 + t * w0], 'weathered', thick=th, tint=tint, collide=False, lm=.8)
        h = np.pi / sides; w0, w1 = r0 * np.tan(h), R * np.tan(h); cc = np.array([c[0], c[1], z0]); q = [cc + d * r0 - t * w0, cc + d * R - t * w1, cc + d * R + t * w1, cc + d * r0 + t * w0]; V = np.array(q + [x - [0, 0, th] for x in q]); k.collider(V, [[0, 1, 2], [0, 2, 3], [4, 6, 5], [4, 7, 6], [1, 5, 6], [1, 6, 2], [0, 4, 5], [0, 5, 1], [2, 6, 7], [2, 7, 3]], 'Wood')
        e = np.array([c[0] + (R - .18) * np.cos(a[i]), c[1] + (R - .18) * np.sin(a[i]), z0 - th]); f = np.array([c[0] + r0 * .95 * np.cos(a[i]), c[1] + r0 * .95 * np.sin(a[i]), z0 - 1.25]); k.plank(f, e, .12, .12, 'planks', tint='#7d6242', lm=.5)
        if rail and i in rail:
            g = [np.array([c[0] + (R - .06) * np.cos(x), c[1] + (R - .06) * np.sin(x), z0]) for x in (a[i], a[i + 1])]
            for q in g: k.box(q + [0, 0, .38], (.09, .09, .76), 'planks', tint='#7d6242', lm=.4)
            for zz in (.40, .74): k.plank(g[0] + [0, 0, zz], g[1] + [0, 0, zz], .10, .045, 'weathered', lm=.4)
def pegs(k, T, z0, z1, yaw0, turn=150, step=.62, out=.42, seed=0):
    """Boards nailed up a trunk in a spiral: the beginner's way up."""
    rng = np.random.default_rng(seed); n = max(2, int((z1 - z0) / step)); b = T['base'][2]
    for i in range(n + 1): z = b + z0 + (z1 - z0) * i / n; a = np.radians(yaw0 + turn * i / n); c = T['at'](z); r = T['r'](z); d = np.array([np.cos(a), np.sin(a), 0]); k.box(np.array([c[0], c[1], z]) + d * (r + out / 2 - .10), (out + .2, .52, .075), 'weathered', R=rot(rz=np.degrees(a)) @ rot(rx=rng.uniform(-7, 7), ry=rng.uniform(-3, 3)), bevel=.012, lm=.5)
def ladder(k, a, b, w=.62, step=.42, seed=0):
    """Rope ladder."""
    a, b = np.array(a, float), np.array(b, float); d = unit(b - a); s = unit(np.cross(d, [0, 1, 0] if abs(d[1]) < .7 else [1, 0, 0])); [k.tube([a + s * x * w / 2, b + s * x * w / 2], .022, 'rope', 6, csides=4, lm=.2) for x in (-1, 1)]; n = int(np.linalg.norm(b - a) / step); [k.tube([a + (b - a) * (i + .5) / n - s * w * .56, a + (b - a) * (i + .5) / n + s * w * .56], .034, 'planks', 6, tint='#8f7550', csides=5, lm=.2) for i in range(n)]
