"""Larpilla Lake. One valley with every kind of water in it.

South   Landing: tackle shop, fish market, the long dock
Middle  the lake, and the island with the Old Tree: a house in its crown, a secret under its roots
West    camp, river, waterfall; the cave behind the fall and the climb out of it
North   the snow shelf: frozen pond, slide back down
East    beach, pier, fishing boat, lighthouse, open sea
Ways round: bridges and branches along the shore, stones across the narrows, two zip lines, ropes up every cliff.
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from ..sdf import Sculpt
from .. import props as P, nature as N

ISLE = np.array([9., 2.]); FALL = np.array([-35.5, 18.5]); POND = np.array([6., 48.]); HEAD = np.array([49.5, 17.]); TOWN = np.array([-2., -37.]); CAMP = np.array([-33., -22.])
RIVER = np.array([[-35.5, 18.5], [-37, 12.5], [-34, 7], [-29.5, 3.5], [-24, 1.5]], float)
ROADS = [np.array(p, float) for p in ([[-2, -50], [-2, -43], [-2, -37], [-2, -27]], [[-2, -37], [-14, -30], [-24, -25], [-33, -21], [-38, -10], [-40.5, 0], [-41, 9], [-39.5, 15]], [[-2, -37], [12, -34], [24, -28], [33, -19], [37, -12]], [[37, -12], [36, 0], [38, 9], [44, 14]])]
ROCK_TOP = 11.2
ss = lambda a, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(a, float) - lo) / (hi - lo), 0, 1))
def seg(x, y, pts):
    Q = np.stack([np.ravel(x), np.ravel(y)], 1).astype(float); d = np.full(len(Q), 1e9)
    for a, b in zip(pts[:-1], pts[1:]): v = b - a; t = np.clip(((Q - a) @ v) / (v @ v), 0, 1); d = np.minimum(d, np.linalg.norm(Q - a - t[:, None] * v, axis=1))
    return d.reshape(np.shape(x))
def road(x, y): return np.minimum.reduce([seg(x, y, r) for r in ROADS])
def shore(x, y):
    """1 on the waterline of the lake, less inside, more outside."""
    x, y = np.asarray(x, float), np.asarray(y, float); t = np.arctan2(y, x); return np.hypot(x, y) / (1 / np.sqrt((np.cos(t) / 30) ** 2 + (np.sin(t) / 22) ** 2) * (1 + .09 * np.sin(2 * t + .6) + .06 * np.sin(3 * t - 1) + .035 * np.sin(5 * t + 2)))
def massif(x, y): return np.maximum(np.abs(np.asarray(x) + 47) / 15.5, np.abs(np.asarray(y) - 34.5) / 14.5)
def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); m = 1.45 + N.fbm2(x, y, .05, 3, 1) * 2.0 + N.fbm2(x, y, .28, 2, 2) * .22; d = shore(x, y)
    m = m + 7.5 * ss(-y, 46, 59) + 8. * ss(-x, 47, 60) * (1 - ss(y, 12, 20)); m = .16 + (m - .16) * ss(d, 1.0, 1.30)
    k = 1 - ss(np.hypot((x - TOWN[0]) / 1.7, y - TOWN[1]), 7, 12); m = m * (1 - k) + 1.35 * k; k = 1 - ss(np.hypot(x - CAMP[0], y - CAMP[1]), 5, 9); m = m * (1 - k) + 1.7 * k; r = road(x, y); m = m - .06 * (1 - ss(r, .6, 1.6))
    e = x + 2.2 * np.sin(y * .09 + 1); s = ss(e, 33, 46) * .55 + ss(e, 42, 62) * .9; m = m * (1 - ss(e, 33, 45)) - 5.2 * ss(e, 41, 64) + .30 * ss(e, 33, 40) * (1 - ss(e, 40, 47))
    py = y + 2.2 * np.sin(x * .12 + .5) + N.fbm2(x, y, .10, 2, 5) * 5; t = ss(py, 30.5, 35.2) * (1 - ss(x + 1.5 * np.sin(y * .3), 31, 35.5)); shelf = 9.9 + N.fbm2(x, y, .09, 3, 6) * 1.5; k = 1 - ss(np.hypot(x - POND[0], y - POND[1]), 9.5, 14); shelf = shelf * (1 - k) + 9.75 * k; shelf = shelf + 5 * ss(y, 57, 63); m = m * (1 - t) + shelf * t
    w = ss(d, .965, 1.05); m = m * w + (1 - w) * (-.30 - 4.3 * ss(1 - d, .0, .62)); q = 1 - ss(seg(x, y, RIVER), 1.7, 3.6); m = m * (1 - q) - 1.15 * q; q = 1 - ss(np.hypot(x - FALL[0], y - FALL[1]), 3.6, 6.4); m = m * (1 - q) - 1.7 * q
    q = 1 - ss(np.hypot(x - ISLE[0], y - ISLE[1]) + .7 * np.sin(np.arctan2(y - ISLE[1], x - ISLE[0]) * 3), 4.4, 8.2); m = m * (1 - q) + 1.45 * q; q = 1 - ss(np.hypot(x - HEAD[0], y - HEAD[1]) + .8 * np.sin(np.arctan2(y - HEAD[1], x - HEAD[0]) * 4 + 1), 5.0, 9.5); m = np.maximum(m, m * (1 - q) + 2.7 * q)
    u = massif(x, y); return np.where(u < .86, np.minimum(m, -3.2), m)

def build():
    k = Kit('Lake', LAYERS['lake']); k.flags.update(atlas='lake', pulse='steady', probe_step=(4.6, 4.6, 3.2), probe_floor=-13.5, probe_top=20., lm_res=4096, sky=('#9cc9ec', 1.0), sky_top='#3f86d6', sky_low='#e6f2f8', exposure=1.0, fog=('#b9d6e6', .0027), fog_sun=('#ffe3b0', tuple(-np.array(SUN, float)))); k.fol = N.Foliage(); T = N.Terrain(height, -62, 64, -60, 62, 1.3); k.terrain = T; Z = T.at
    ground(k, T); water(k, T); cliffs(k, Z); trees = plant(k, Z); island(k, trees, Z); town(k, Z); camp(k, Z); shelf(k, Z); coast(k, Z); routes(k, trees, Z); stones(k, Z); green(k, Z, trees); far(k); light(k, Z); edge(k); return k

# ---- ground and water ------------------------------------------------------------------------------------------------
def ground(k, T):
    def paint(x, y, z, nz):
        n = N.fbm2(x, y, .13, 3, 7); l = np.full(len(x), 'lawn', object); d = shore(x, y); r = road(x, y); l[(n > .14)] = 'leafy'; l[(n < -.20)] = 'cushion'; e = x + 2.2 * np.sin(y * .09 + 1); l[(d < 1.075) & (z < .55)] = 'beach'; l[(z < -.35)] = 'pebbles'; l[(z < -2.2)] = 'beach'; l[(e > 31.5) & (z < 2.4) & (y < 34)] = 'beach'; l[r < 1.25 + n * .8] = 'trail'
        l[np.hypot((x - TOWN[0]) / 1.5, y - TOWN[1]) < 5.4 + n * 4] = 'trail'; l[np.hypot(x - CAMP[0], y - CAMP[1]) < 4.6 + n * 4] = 'trail'; l[(seg(x, y, RIVER) < 2.9)] = 'pebbles'; l[(z > 7.4)] = 'powder'; l[(nz < .74)] = 'cliff'; l[(np.hypot(x - HEAD[0], y - HEAD[1]) < 9) & (nz < .9)] = 'cliff'; return l
    def tint(V, Nn): g = 1.0 + .34 * N.fbm(V * [1, 1, 0], .16, 3, 11); c = np.ones((len(V), 3)) * g[:, None]; w = ss(-V[:, 2], .0, 3.6)[:, None]; return c * (1 - w * [.55, .30, .22])
    T.emit(k, paint, hole=lambda x, y: (np.hypot(x - ISLE[0], y - ISLE[1]) < 1.35) | (massif(x, y) < .72), tint=tint, lm=.62)

def sheet(k, name, T, mask, uv=None):
    """The surface of some water: every cell of the ground that lies below it, and how deep it is there."""
    ny, nx = T.Z.shape; q = T.Z; low = np.minimum.reduce([q[:-1, :-1], q[1:, :-1], q[:-1, 1:], q[1:, 1:]]); cx, cy = (T.X[:-1, :-1] + T.X[1:, 1:]) / 2, (T.Y[:-1, :-1] + T.Y[1:, 1:]) / 2; on = (low < .06) & mask(cx, cy); j, i = np.where(on); a = j * nx + i; F = np.vstack([np.c_[a, a + 1, a + nx + 1], np.c_[a, a + nx + 1, a + nx]]); u, ix = np.unique(F, return_inverse=True); V = np.c_[T.X.ravel()[u], T.Y.ravel()[u], np.zeros(len(u))]; dep = np.clip(-T.Z.ravel()[u] / 3.6, 0, 1); U = V[:, :2] * .3 if uv is None else uv(V); k.flags.setdefault('water', []).append((name, V, ix.reshape(-1, 3), U, dep))
def along(V):
    """Across and along the river, so its ripples run downstream."""
    out = np.zeros((len(V), 2)); best = np.full(len(V), 1e9); L = 0.
    for a, b in zip(RIVER[:-1], RIVER[1:]): v = b - a; n = np.linalg.norm(v); t = np.clip(((V[:, :2] - a) @ v) / (v @ v), 0, 1); p = a + t[:, None] * v; d = np.linalg.norm(V[:, :2] - p, axis=1); s = ((V[:, :2] - p) @ np.array([-v[1], v[0]]) / n); m = d < best; best[m] = d[m]; out[m] = np.c_[s, L + t * n][m]; L += n
    return out * [.33, .3]
def disc(k, name, c, r, n=28, depth=1.): a = np.linspace(0, 2 * np.pi, n + 1)[:-1]; V = np.vstack([[c], np.array(c) + np.c_[r * .8 * np.cos(a), r * .8 * np.sin(a), 0 * a], np.array(c) + np.c_[r * np.cos(a), r * np.sin(a), 0 * a]]); F = [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)] + [q for i in range(n) for q in ([1 + i, 1 + n + i, 1 + n + (i + 1) % n], [1 + i, 1 + n + (i + 1) % n, 1 + (i + 1) % n])]; k.flags.setdefault('water', []).append((name, V, np.array(F), V[:, :2] * .3, np.r_[np.full(n + 1, depth), np.zeros(n)]))
in_river = lambda x, y: (seg(x, y, RIVER) < 4.6) & (shore(x, y) > .99) & (np.hypot(x - FALL[0], y - FALL[1]) > 4.6) & (y < 17)
in_sea = lambda x, y: (x > 34) & (shore(x, y) > 1.1) & (y < 33)
def water(k, T):
    sheet(k, 'lake', T, lambda x, y: ~in_sea(x, y) & ~in_river(x, y) & (massif(x, y) > .70)); sheet(k, 'stream', T, in_river, along); sheet(k, 'sea', T, in_sea); x1, y0, y1 = T.x[-1], T.y[0], T.y[-1]
    V, F, D = [], [], []; xs = [x1, x1 + 14, x1 + 40, x1 + 110, x1 + 330]; ys = [-330, -140, y0, -30, 0, 30, y1, 140, 330]  # open sea to the horizon
    for y in ys: V += [(x, y, 0.) for x in xs]; D += [1.] * len(xs)
    n = len(xs); F = [q for j in range(len(ys) - 1) for i in range(n - 1) for q in ([j * n + i, j * n + i + 1, (j + 1) * n + i + 1], [j * n + i, (j + 1) * n + i + 1, (j + 1) * n + i])]; k.flags['water'].append(('far_sea', np.array(V), np.array(F), np.array(V)[:, :2] * .3, np.array(D)))
    m = len(V); V2 = [(34., y0, 0.), (x1, y0, 0.), (x1, -330., 0.), (34., -330., 0.), (34., y1, 0.), (x1, y1, 0.), (x1, 330., 0.), (34., 330., 0.)]; k.flags['water'].append(('side_sea', np.array(V2), np.array([[3, 2, 1], [3, 1, 0], [4, 5, 6], [4, 6, 7]]), np.array(V2)[:, :2] * .3, np.ones(8)))
    disc(k, 'cave', (-47, 33.5, .0), 7.0, depth=.8); disc(k, 'moon', (9, 2, -12.6), 5.4, depth=.9); k.mark('waterfall', (-36.6, 22.4, ROCK_TOP - .25), w=4.2, h=ROCK_TOP)
    k.mark('ambience', (*FALL, 1), clip='waterfall'); k.mark('ambience', (0, 0, 2), clip='forest'); k.mark('ambience', (56, -14, 1), clip='waves')

def mesh(s, lo, hi, g, relief, tris, key): return N.shaped(s, np.array(lo, float), np.array(hi, float), g, relief, tris, key)
def cliffs(k, Z):
    """The massif in the north-west with the cave inside, cut from one block."""
    s = Sculpt(); s.box((-47, 34.5, 3.6), (14.2, 13.4, 7.6), 3., 1.); s.ell((-37.5, 25.5, 6.2), (6.0, 5.5, 5.6), 2.); s.ell((-58, 26, 5), (6, 8, 7), 2.); s.ell((-44, 21.5, 4.2), (6.5, 3.4, 6.2), 2.); s.ell((-33.5, 37, 6), (5, 9, 5.4), 2.); s.ell((-51, 38, 11.0), (7, 6, 4.4), 2.)
    air = Sculpt(); 
    for q, kw in ((s, dict(carve=True)), (air, {})): [q.cone(np.array(a, float), np.array(b, float), r1, r2, .9, **kw) for a, b, r1, r2 in (((-35.6, 17.8, 1.7), (-38.2, 23.5, 1.7), 2.2, 2.1), ((-38.2, 23.5, 1.7), (-43, 29.5, 1.9), 2.1, 2.5), ((-44.6, 38.0, 3.0), (-42.5, 43.0, 6.4), 1.8, 1.6), ((-42.5, 43.0, 6.4), (-35.5, 47.5, 11.2), 1.6, 1.9))]; q.ell((-47, 33.5, 4.0), (9.0, 8.2, 5.6), 1.2, **kw); q.ell((-50, 37, 6.2), (4.5, 4, 4), 1.2, **kw)
    def relief(V, Nn): i = air(V) < 1.4; a = N.fbm(V, .22, 4, 31); b = np.abs(N.fbm(V, .16, 2, 33)); V = V + Nn * np.where(i, .55 * a + .25 * N.fbm(V, .7, 2, 35), 1.9 * a - 1.4 * b)[:, None]; top = ROCK_TOP; return np.c_[V[:, :2], np.where(V[:, 2] > top, top + (V[:, 2] - top) * (.08 if True else 1), V[:, 2])]
    V, F = mesh(s, (-64, 15, -4), (-26, 54, 17), .55, relief, 9000, 'massif'); Nn = N.smooth_normals(V, F); c = V[F].mean(1); fn = unit(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])); inside = air(c) < 1.0; keep = c[:, 2] > -3.4; up = fn[:, 2] > .70
    g = np.clip(.98 + .5 * N.fbm(V, .18, 3, 14) + .10 * np.sin(V[:, 2] * 1.5 + N.fbm(V, .1, 2, 4) * 6), .7, 1.3)[:, None] * np.ones(3)
    for m, sel in (('grotto', inside), ('powder', ~inside & up & (c[:, 1] > 30)), ('lawn', ~inside & up & (c[:, 1] <= 30)), ('cliff', ~inside & ~up)): f = F[sel & keep]; k.raw(V, f, m, tint=g, N=Nn, smooth=True, lm=.62)
    # crystals, a small landing, and light in the cave
    for i, (x, y, z, q) in enumerate(((-54.0, 33.0, 1.2, 1.5), (-51.0, 27.6, 1.3, 1.1), (-42.0, 38.4, 1.9, .9), (-52.5, 39.0, 3.0, 1.3), (-46.5, 26.0, 1.6, .8), (-41.0, 33.5, 1.6, .9), (-55.0, 37.0, 4.2, 1.0), (-43.0, 41.6, 4.7, .6), (-38.6, 26.6, .4, .5))): crystal(k, (x, y, z), q, i, ('#4ff0ff', '#9a7bff', '#ff7bd8')[i % 3])
    for i, (x, y, q) in enumerate(((-50.5, 37.0, 2.4), (-44.5, 32.0, 1.8), (-47.5, 30.0, 2.0), (-52.0, 32.0, 1.6))): N.rock(k, (x, y, 9.1 - q * .6), (q * .55, q * .5, q * 1.7), seed=820 + i, tris=90, mat='grotto', moss=0, lm=.4)
    dock(k, (-42.6, 30.2), (-45.2, 32.2), 1.9, .42, posts=False, lamps=False); k.mark('echo', (-47, 33.5, 3), r=11); k.mark('drips', (-47, 33.5, 8.6), r=6, n=14); k.mark('label', (-39.3, 17.35, 3.55), 180 + 28, item='CRYSTAL CAVE', w=2., h=.36, index=0)
    # ropes and ledges up the outside
    for x, y, a in ((-31.2, 30.5, 0), (-24.0, 30.2, 0), (-9., 29.4, 0), (16, 29.6, 0)): z = Z(x, y + 5.5); k.tube([(x, y + 3.2, z + .5), (x, y + 1.8, z + .1), (x + .05, y + .4, z - 2.6), (x, y - .1, .5 + Z(x, y - .1))], .05, 'rope', 7, csides=5, lm=.3); k.tube([(x - .5, y + 3.3, z + .1), (x - .5, y + 3.3, z + .9)], .10, 'boards', 8, lm=.3); k.tube([(x - .7, y + 3.25, z + .5), (x + .4, y + 3.25, z + .5)], .05, 'rope', 6, lm=.2)

def crystal(k, c, s=1., seed=0, color='#58e0f0', n=6, power=None, group=1):
    rng = np.random.default_rng(900 + seed); c = np.array(c, float)
    for i in range(n): d = unit([rng.uniform(-.7, .7), rng.uniform(-.7, .7), 1]); L = s * rng.uniform(.5, 1.25); r = L * rng.uniform(.14, .21); k.tube([c - d * .15, c + d * L * .72, c + d * L], [r, r * .92, r * .06], 'crystal', 6, tint=color, emit=.9, group=1, lm=.4, caps=False)
    k.light('POINT', c + [0, 0, s * .9], (power or 190) * s, color, group=1, radius=.3)

# ---- trees -----------------------------------------------------------------------------------------------------------
GIANTS = dict(west=(-20.5, -21.5, 1.05, 13.5, [(4.6, 60, 4.6, .4, .29), (6.2, 170, 4.4, .6, .28), (7.9, -40, 4.0, .8, .25), (9.6, 80, 3.4, 1.0, .21)]), bank=(-29.5, -9.5, 1.0, 13.0, [(4.6, -70, 4.6, .4, .29), (6.0, 60, 4.4, .6, .28), (7.8, 180, 3.8, .8, .24), (9.4, 20, 3.4, .9, .20)]), ford=(-24.8, 11.2, 1.05, 14.0, [(5.0, -100, 4.4, .4, .29), (6.6, 20, 4.6, .6, .28), (8.4, 130, 3.8, .9, .24), (10.2, -30, 3.2, 1.0, .20)]), under=(-7.5, 27.0, .95, 13.0, [(5.0, -90, 4.4, .5, .28), (6.8, 40, 4.0, .7, .26), (8.6, 170, 3.4, .9, .22)]), east=(27.5, 17.5, 1.0, 13.5, [(4.8, 200, 4.6, .4, .29), (6.4, 100, 4.0, .7, .27), (8.2, -40, 3.8, .8, .24), (9.8, 150, 3.0, 1.0, .19)]), hill=(29.5, -9.0, 1.05, 13.5, [(4.6, 150, 4.6, .4, .29), (6.2, 30, 4.2, .6, .27), (8.0, 260, 3.8, .8, .24), (9.8, 120, 3.2, 1.0, .20)]), gate=(14.5, -27.5, 1.0, 13.0, [(4.6, 110, 4.4, .4, .28), (6.2, -30, 4.2, .6, .27), (8.0, 200, 3.6, .8, .23), (9.6, 60, 3.0, 1.0, .19)]))
SLIM = [(-10, -25.5), (-27, -30), (-40, -29), (-44, -17), (-36, -3), (-46, -5), (-47, 8), (-15, 24.5), (4, 27.5), (21.5, 24), (33, 24.5), (22, -21.5), (31, -30), (25, -38), (11, -47), (-13, -47), (-28, -43), (34, -40), (-52, -28), (-50, -45), (18, -50), (-38, -50), (3, -54), (42, -50), (-31, -36)]
CHERRY = [(-8.5, -44.5, .34, 6.2), (6.4, -46.0, .34, 6.0), (-20.5, -37.5, .32, 5.8), (18.5, -33.0, .32, 5.6)]
def plant(k, Z):
    t = {}; b = lambda x, y: (x, y, Z(x, y)); c = b(*ISLE)
    t['old'] = N.tree(k, c, 2.0, 21.0, [(6.8, 195, 5.0, .7, .42), (7.6, 60, 4.8, .8, .40), (9.8, -40, 4.8, 1.0, .38), (11.4, 140, 4.4, 1.0, .34), (12.8, 20, 4.2, 1.2, .32), (14.6, 250, 3.8, 1.2, .28), (16.2, 90, 3.4, 1.2, .24), (17.6, -20, 2.8, 1.2, .20)], roots=9, seed=41, tris=5000, mat='trunk', top=.36, hollow=[((9, 2, -1.6), (9, 2, 4.6), 1.08, .90), ((9, 3.0, 2.45), (9, 5.6, 2.3), .86, 1.0)], moss=False)
    for i, (n, (x, y, r, h, br)) in enumerate(GIANTS.items()): t[n] = N.tree(k, b(x, y), r, h, br, roots=6, seed=50 + i, tris=1900, mat='trunk', top=.34, moss=False)
    for i, (x, y) in enumerate(SLIM): rng = np.random.default_rng(300 + i); y0 = rng.uniform(0, 360); h = rng.uniform(8, 11); t[f'slim{i}'] = N.tree(k, b(x, y), .30 + .04 * rng.random(), h, [(h * .45, y0, 2.1, .6, .12), (h * .62, y0 + 140, 1.9, .7, .10), (h * .78, y0 + 250, 1.4, .6, .07)], roots=4, seed=300 + i, tris=420, mat='trunk', lean=(rng.uniform(-.6, .6), rng.uniform(-.6, .6)), top=.42, res=.055, moss=False)
    for i, (x, y, r, h) in enumerate(CHERRY): y0 = i * 77.; t[f'cherry{i}'] = N.tree(k, b(x, y), r, h, [(h * .34, y0, 2.4, .8, .15), (h * .42, y0 + 120, 2.4, .8, .14), (h * .55, y0 + 240, 2.0, .8, .12), (h * .70, y0 + 60, 1.6, .7, .09)], roots=5, seed=380 + i, tris=560, mat='trunk', tint='#c9a08a', lean=(.5 * (-1) ** i, .3), top=.45, res=.055, moss=False)
    return t
def puff(f, c, r, rng, pal, n=60, size=.36, flat=.8):
    """A cushion of leaves around a smooth heart that is dark below and bright on top, so crowns look full from every side."""
    c = np.array(c, float); A = 10; e = (-.62, -.10, .42, .95); a = np.linspace(0, 2 * np.pi, A + 1)[:-1]; D = np.vstack([[[0, 0, -1.]], [[np.cos(q) * np.cos(b), np.sin(q) * np.cos(b), np.sin(b)] for b in e for q in a], [[0, 0, 1.]]]); m = len(D) - 1; F = [[0, 1 + (i + 1) % A, 1 + i] for i in range(A)] + [t for j in range(3) for i in range(A) for t in ([1 + j * A + i, 1 + j * A + (i + 1) % A, 1 + (j + 1) * A + (i + 1) % A], [1 + j * A + i, 1 + (j + 1) * A + (i + 1) % A, 1 + (j + 1) * A + i])] + [[m, 1 + 3 * A + i, 1 + 3 * A + (i + 1) % A] for i in range(A)]
    ph = rng.random(); lo, mi, hi = (lin(x) for x in pal); u = ss(D[:, 2], -.9, .9)[:, None]; col = lo * .50 * (1 - u) + mi * .95 * u; f.add(c + D * [r * .80, r * .80, r * .80 * flat] * rng.uniform(.93, 1.05, (len(D), 1)), np.array(F), D, col, .22, ph)
    i = np.arange(n) + rng.random(n) * .8; z = 1 - 2 * i / n; z = np.clip(z * .86 + .12, -.8, 1); t = i * 2.39996; q = np.sqrt(1 - z * z); d = np.c_[np.cos(t) * q, np.sin(t) * q, z]; P = c + d * [r, r, r * flat] * rng.uniform(.80, 1.02, (n, 1)); side = unit(np.cross(d, rng.normal(size=(n, 3)))); w = unit(side + d * .28 + [0, 0, -.30]); b = unit(np.cross(w, d)); L = size * rng.uniform(.8, 1.3, n); h = L * .34; V = np.stack([P - w * (L * .5)[:, None], P + b * h[:, None] * .9 + d * (L * .10)[:, None], P + w * (L * .5)[:, None] - d * (L * .10)[:, None], P - b * h[:, None] * .9 + d * (L * .10)[:, None]], 1).reshape(-1, 3); k = np.arange(n) * 4; G = np.stack([np.c_[k, k + 1, k + 2], np.c_[k, k + 2, k + 3]], 1).reshape(-1, 3)
    v = ss(d[:, 2], -.8, .8)[:, None]; cc = (lo * .62 * (1 - v) + mi * v) * rng.uniform(.85, 1.15, (n, 1)); top = rng.random(n) < .30 * ss(d[:, 2], 0, .7); cc[top] = hi * rng.uniform(.9, 1.1, (top.sum(), 1)); f.add(V, G, np.repeat(unit(d + [0, 0, .25]), 4, 0), np.repeat(cc, 4, 0), np.repeat(np.full(n, .55), 4), np.repeat((ph + rng.random(n) * .15) % 1, 4))
LEAF = [('#4f9a3a', '#6fbb46', '#8fd052'), ('#3f8f46', '#5cae4c', '#7cc957'), ('#5aa63a', '#84c446', '#a8d858')]
def green(k, Z, t):
    rng = np.random.default_rng(77); f = k.fol
    for j, (n, T) in enumerate(t.items()):
        big = n in GIANTS or n == 'old'; pal = ('#f08ab4', '#f7a8c8', '#ffd0e0') if n.startswith('cherry') else ('#e08a2c', '#f0a83c', '#f6c85a') if n in ('slim3', 'slim11', 'slim19', 'slim5') else LEAF[j % 3]; top = T['at'](T['base'][2] + T['h']); s = 1. if big else .74
        for p in T['tips']:
            c = T['at'](p[2]); v = (p - c) * [1, 1, .3]
            for q, dz in ((1.0, .25), (.74, .50)) if big else ((1.0, .15),): puff(f, c + v * q + [rng.normal(0, .25), rng.normal(0, .25), dz + (p[2] - c[2]) * .7 * q], 1.45 * s * rng.uniform(.9, 1.15), rng, pal, 52 if big else 36, .38 if big else .30)
        m = 10 if n == 'old' else 7 if big else 4
        for i in range(m): a = i * 2.4; q = (3.2 if n == 'old' else 2.2 if big else .95) * np.sqrt((i + .5) / m); puff(f, top + [q * np.cos(a), q * np.sin(a), (1.2 if big else .5) - q * .42], (2.0 if n == 'old' else 1.7 if big else 1.15) * rng.uniform(.9, 1.1), rng, pal, 60 if big else 40, .42 if big else .31)
    n = 16000; x, y = rng.uniform(-56, 40, n), rng.uniform(-54, 30, n); d = shore(x, y); z = height(x, y); ok = (d > 1.09) & (road(x, y) > 1.6) & (np.hypot((x - TOWN[0]) / 1.5, y - TOWN[1]) > 8.5) & (np.hypot(x - CAMP[0], y - CAMP[1]) > 5.6) & (seg(x, y, RIVER) > 3.4) & (z < 6) & (z > .5) & (x < 30) & (massif(x, y) > 1.05) & (N.fbm2(x, y, .3, 2, 19) > -.05); x, y, z = x[ok][:2600], y[ok][:2600], z[ok][:2600]; f.grass(np.c_[x, y, z - .02], rng, .34, pal=('#5aa63a', '#84c446', '#a8d858'), blades=4)
    for i in range(150):  # flowers in patches
        q = rng.integers(14); g = np.random.default_rng(600 + q); cx, cy = g.uniform(-48, 26), g.uniform(-48, 26); x, y = cx + rng.normal(0, 1.5), cy + rng.normal(0, 1.5)
        if shore(x, y) > 1.12 and road(x, y) > 1.5 and Z(x, y) < 5 and massif(x, y) > 1.05 and x < 30 and seg(x, y, RIVER) > 3.4: flower(f, (x, y, Z(x, y)), rng, ('#ffffff', '#ffd23a', '#ff7aa8', '#8a7bff', '#ff8a3a')[q % 5])
    for i in range(260):  # reeds along the shore
        a = rng.uniform(0, 2 * np.pi); r = rng.uniform(.98, 1.05); q = 1 / np.sqrt((np.cos(a) / 30) ** 2 + (np.sin(a) / 22) ** 2) * (1 + .09 * np.sin(2 * a + .6) + .06 * np.sin(3 * a - 1) + .035 * np.sin(5 * a + 2)) * r; x, y = q * np.cos(a), q * np.sin(a)
        if N.fbm2(np.array([x]), np.array([y]), .12, 2, 44)[0] > .02 and np.hypot(x + 2, y + 24) > 5 and seg(x, y, RIVER) > 3: f.grass(np.array([[x, y, Z(x, y) - .05]]), rng, 1.05, pal=('#6f9a3f', '#8fb24a', '#c9b25a'), blades=5, w=.05)
    for i in range(110):  # weed on the bottom
        x, y = rng.uniform(-24, 26), rng.uniform(-17, 17); z = Z(x, y)
        if z < -1.3 and np.hypot(x - ISLE[0], y - ISLE[1]) > 8: weed(f, (x, y, z), rng, min(1.9, -z - .5))
    for x, y in ((-12, -29.8), (9.5, -30), (-25, -15), (-31.5, 12), (24, 10), (20, -30), (-6, -51), (-42, -24)):
        for j in range(5): a = j * 1.26; puff(f, (x + .85 * np.cos(a), y + .85 * np.sin(a), Z(x, y) + .5 + .25 * (j % 2)), .85, rng, LEAF[j % 3], 34, .27, .85)
def flower(f, c, rng, col):
    c = np.array(c, float); h = rng.uniform(.18, .34); a = rng.uniform(0, 6.28); r = rng.uniform(.045, .07); n = 6; b = np.arange(n) * 2 * np.pi / n + a; V = np.vstack([[c + [0, 0, h + .012]], c + np.c_[np.cos(b) * r, np.sin(b) * r, np.full(n, h)]]); f.add(V, np.array([[0, 1 + i, 1 + (i + 1) % n] for i in range(n)]), np.tile([0, 0, 1.], (n + 1, 1)), np.vstack([[lin('#ffd84a')], np.tile(lin(col), (n, 1))]), .5, a); s = .006; f.add(np.array([c + [-s, 0, 0], c + [s, 0, 0], c + [0, 0, h]]), np.array([[0, 1, 2]]), np.tile([0, 0, 1.], (3, 1)), lin('#5aa63a'), np.array([0, 0, .5]), a)
def weed(f, c, rng, h):
    c = np.array(c, float); col = lin(('#3f9a5a', '#6ab84a', '#9a5aa8')[int(rng.integers(3))])
    for i in range(4): a = rng.uniform(0, 6.28); d = np.array([np.cos(a), np.sin(a), 0]); b = np.array([-d[1], d[0], 0]); t = np.linspace(0, 1, 6); L = h * rng.uniform(.6, 1.); sp = c + d * rng.uniform(0, .25) + np.outer(np.sin(t * 6 + a) * .10 * h, b) + np.outer(t * L, [0, 0, 1.]); w = .07 * np.sin(np.pi * np.clip(t * .9 + .1, 0, 1)) + .01; V = np.vstack([sp - d * w[:, None], sp + d * w[:, None]]); m = 6; f.add(V, np.array([q for j in range(m - 1) for q in ([j, j + 1, m + j + 1], [j, m + j + 1, m + j])]), np.tile(b, (2 * m, 1)), col * rng.uniform(.8, 1.2), np.tile(t, 2) * .9, a)

# ---- building blocks -------------------------------------------------------------------------------------------------
def facing(yaw):
    """Marks count their turn clockwise, frames the other way. This is the mark on the front, the -y side, of something turned by yaw."""
    return 180 - yaw
def frame(c, yaw): R = rot(rz=yaw); c = np.array(c, float); return R, lambda x, y, z=0.: c + R @ np.array([x, y, z], float)
def slab(k, a, b, w, z, th=.10, surf='Wood'):
    """A walkable strip from a to b, as collision."""
    a, b = np.array([*a[:2], z], float), np.array([*b[:2], z], float); s = unit(np.cross([0, 0, 1], b - a)) * w / 2; q = [a - s, b - s, b + s, a + s]; q += [p - [0, 0, th] for p in q]; k.collider(q, [[0, 1, 2], [0, 2, 3], [4, 6, 5], [4, 7, 6], [0, 4, 5], [0, 5, 1], [2, 6, 7], [2, 7, 3], [1, 5, 6], [1, 6, 2], [3, 7, 4], [3, 4, 0]], surf)
def lamppost(k, p, h=2.3, power=70, arm=.42, yaw=0.):
    p = np.array(p, float); d = rot(rz=yaw) @ np.array([arm, 0, 0]); k.box(p + [0, 0, .12], (.30, .30, .24), 'masonry', lm=.3, bevel=.03); k.tube([p, p + [0, 0, h]], [.075, .055], 'boards', 8, tint='#7a5230', csides=6, lm=.3); k.plank(p + [0, 0, h - .12], p + d + [0, 0, h - .06], .07, .07, 'boards', tint='#7a5230', lm=.2); P.lantern(k, p + d + [0, 0, h - .42], power=power, group=1, scale=1.25)
def dock(k, a, b, w, z, posts=True, lamps=True, seed=0, rails=(), skip=()):
    clear(k, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z), np.degrees(np.arctan2(b[1] - a[1], b[0] - a[0])), np.hypot(b[0] - a[0], b[1] - a[1]) + .2, w + .3, -.35, 1.6)
    """Boards on posts, a little uneven, the way docks are."""
    rng = np.random.default_rng(seed); a, b = np.array([*a, z], float), np.array([*b, z], float); d = unit(b - a); s = np.array([-d[1], d[0], 0]); L = np.linalg.norm(b - a); bw = .30; n = int(L / (bw + .02))
    for i in range(n): m = a + d * (i + .5) * L / n; R = np.stack([s, d, np.cross(s, d)], 1) @ rot(rz=rng.uniform(-1.2, 1.2)); k.box(m + [0, 0, -.035 + rng.uniform(-.006, .006)], (w * rng.uniform(.985, 1.03), bw, .07), 'decking', R=R, tint=('#ffffff', '#efe2cc', '#e2d2b4')[int(rng.integers(3))], lm=.8, collide=False)
    for q in (-.36, .36): k.plank(a + s * w * q - [0, 0, .15], b + s * w * q - [0, 0, .15], .14, .16, 'boards', tint='#8f6a44', lm=.3, collide=False)
    slab(k, a, b, w, z, .12)
    if posts:
        m = max(2, int(L / 3.2) + 1)
        for i in range(m):
            c = a + d * L * (i + .06) / (m - 1 + .12)
            for g in (-1, 1): p = c + s * g * (w / 2 + .06); up = .55 if (i % 2 == 0 or i == m - 1) else .10; low = height(p[0], p[1]); k.tube([p + [0, 0, min(-.3, low - z - .3)], p + [0, 0, up]], .115, 'trunk', 9, tint='#d8b48a', csides=6, lm=.35); up > .3 and k.tube([p + [0, 0, up - .06], p + [0, 0, up + .02]], [.128, .10], 'canvas', 9, tint='#f3ead8', collide=False, lm=.1)
        for g in rails: k.tube(N.curve(a + s * g * (w / 2 + .06) + [0, 0, .5], b + s * g * (w / 2 + .06) + [0, 0, .5], .25, 10), .028, 'rope', 6, csides=4, lm=.2)
    if lamps: lamppost(k, b - d * .35 + s * (w / 2 - .22), power=80, yaw=np.degrees(np.arctan2(-s[1], -s[0])))
def roof(k, f, R, W, D, z, rise=1.25, over=.45, tint='#ffffff', mat='shingles'):
    """Gable roof you can stand on. Ridge along x."""
    for g in (-1, 1): e = np.array([[-W / 2 - over, g * (D / 2 + over), z - rise * over / (D / 2)], [W / 2 + over, g * (D / 2 + over), z - rise * over / (D / 2)], [W / 2 + over, 0, z + rise], [-W / 2 - over, 0, z + rise]]); q = np.array([f(*p) for p in (e if g < 0 else e[::-1])]); sl = np.hypot(D / 2 + over, rise * (1 + over / (D / 2))); u = np.array([[0, 0], [W + 2 * over, 0], [W + 2 * over, sl], [0, sl]]) if g < 0 else np.array([[0, sl], [W + 2 * over, sl], [W + 2 * over, 0], [0, 0]]); n = unit(np.cross(q[1] - q[0], q[2] - q[0])); V = np.vstack([q, q - n * .11]); k.raw(V, [[0, 1, 2], [0, 2, 3]], mat, uv=np.array([[u[0], u[1], u[2]], [u[0], u[2], u[3]]]), tint=tint, lm=.9); k.raw(V, [[4, 6, 5], [4, 7, 6], [0, 4, 5], [0, 5, 1], [2, 6, 7], [2, 7, 3], [1, 5, 6], [1, 6, 2], [3, 7, 4], [3, 4, 0]], 'boards', tint='#8f6238', lm=.4)
    k.plank(f(-W / 2 - over, 0, z + rise + .03), f(W / 2 + over, 0, z + rise + .03), .22, .10, 'boards', tint='#7a5230', lm=.3)
def clear(k, c, yaw, w, d, lo=-1.5, hi=3.2):
    """Nothing grows here: floors, decks and doorsteps."""
    k.flags.setdefault('clear', []).append((*map(float, c), float(yaw), w, d, lo, hi))
def cabin(k, c, yaw, W, D, H=2.7, front='open', wall='#ffffff', trim='#7a5230', roof_tint='#ffffff', chimney=True, sign=None, awning=None):
    """A lake cabin: plank walls on a stone foot, one side open or with a door, windows, and a roof to climb on."""
    clear(k, c, yaw, W + .5, D + .5); R, f = frame(c, yaw); B = lambda x, y, z, s, m='boards', **q: k.box(f(x, y, z), s, m, R=R, **q); B(0, 0, .06, (W + .3, D + .3, .36), 'masonry', lm=.5, bevel=.03); B(0, 0, .26, (W, D, .05), 'decking', lm=.9)
    def wallrun(a, b, holes=()):
        a, b = np.array(a, float), np.array(b, float); L = np.linalg.norm(b - a); d = (b - a) / L; n = int(H / .30)
        for i in range(n):
            z0, z1 = .28 + i * H / n, .28 + (i + 1) * H / n; cuts = [(0., L)]
            for h0, h1, l, u in holes:
                if z0 + .02 < u and z1 - .02 > l: cuts = [q for s, e in cuts for q in ((s, min(e, h0)), (max(s, h1), e)) if q[1] - q[0] > .05]
            for s, e in cuts: m = (a + d * (s + e) / 2); B(*m, (z0 + z1) / 2, (e - s if abs(d[0]) > .5 else .10, .10 if abs(d[0]) > .5 else e - s, H / n - .012), tint=wall if (i % 2) else tuple(np.clip(lin(wall) ** (1 / 2.2) * .93, 0, 1)) if not isinstance(wall, str) else wall, lm=.7, collide=False)
        for s0, s1, l, u in [(0, L, .28, .28 + H)] if not holes else [(0, holes[0][0], .28, .28 + H), (holes[0][1], L, .28, .28 + H), (holes[0][0], holes[0][1], .28, holes[0][2]), (holes[0][0], holes[0][1], holes[0][3], .28 + H)]:
            if s1 - s0 < .05 or u - l < .05: continue
            q = [f(*(a + d * s), z) for z in (l, u) for s in (s0, s1)]; nrm = R @ np.array([-d[1], d[0], 0]) * .05; V = np.array([p + nrm * g for g in (-1, 1) for p in q]); k.collider(V, [[0, 1, 3], [0, 3, 2], [4, 7, 5], [4, 6, 7], [2, 3, 7], [2, 7, 6], [0, 5, 1], [0, 4, 5], [0, 2, 6], [0, 6, 4], [1, 7, 3], [1, 5, 7]], 'Wood')
        for h0, h1, l, u in holes:
            for s, e, z0, z1 in ((h0 - .07, h1 + .07, u, u + .10), (h0 - .07, h1 + .07, l - .10, l), (h0 - .08, h0, l - .1, u + .1), (h1, h1 + .08, l - .1, u + .1)): m = a + d * (s + e) / 2; B(*m, (z0 + z1) / 2, (e - s if abs(d[0]) > .5 else .16, .16 if abs(d[0]) > .5 else e - s, z1 - z0), tint=trim, lm=.25, collide=False)
    w, h = W / 2, D / 2; win = lambda L: [(L * .32, L * .68, 1.15, 2.15)]
    wallrun((-w, h), (w, h), win(W)); wallrun((-w, -h), (-w, h), win(D)); wallrun((w, -h), (w, h), win(D))
    if front == 'door': wallrun((-w, -h), (w, -h), [(W * .36, W * .64, .28, 2.35)])
    else: B(0, -h, H + .10, (W, .12, .36), tint=trim, lm=.4); [B(x, -h, .28 + H / 2, (.20, .20, H), tint=trim, lm=.3) for x in (-w + .02, w - .02)]
    [B(x, y, .28 + H / 2, (.18, .18, H), tint=trim, lm=.3) for x in (-w, w) for y in (-h, h)]
    for x in (-w, w): e = np.array([[x, -h, H + .28], [x, h, H + .28], [x, 0, H + .28 + 1.25]]); q = np.array([f(*p) for p in e]); k.raw(q, [[0, 1, 2]] if x > 0 else [[0, 2, 1]], 'boards', tint=wall, lm=.5, two=True); k.raw(q, [[0, 2, 1]] if x > 0 else [[0, 1, 2]], 'boards', tint=wall, lm=.3)
    roof(k, f, R, W, D, H + .28, tint=roof_tint)
    if chimney: B(w - .7, h * .4, H + 1.5, (.62, .62, 2.0), 'masonry', lm=.4, bevel=.04); B(w - .7, h * .4, H + 2.55, (.78, .78, .14), 'masonry', lm=.2)
    if awning:
        for i in range(int(W / .5)): x = -w + .25 + i * W / int(W / .5); q = np.array([f(x - .25, -h - .02, H - .05), f(x + .25, -h - .02, H - .05), f(x + .25, -h - 1.35, H - .62), f(x - .25, -h - 1.35, H - .62)]); [k.raw(q + [0, 0, g], F, 'canvas', tint=awning if i % 2 else '#fff6e6', lm=.6, collide=False) for F, g in (([[0, 1, 2], [0, 2, 3]], -.012), ([[0, 2, 1], [0, 3, 2]], .012))]; v = np.array([f(x - .25, -h - 1.35, H - .62), f(x + .25, -h - 1.35, H - .62), f(x + .2, -h - 1.36, H - .80), f(x, -h - 1.36, H - .86), f(x - .2, -h - 1.36, H - .80)]); [k.raw(v + R @ np.array([0, g, 0]), F, 'canvas', tint=awning if i % 2 else '#fff6e6', lm=.3, collide=False) for F, g in (([[0, 1, 2], [0, 2, 3], [0, 3, 4]], .008), ([[0, 2, 1], [0, 3, 2], [0, 4, 3]], -.008))]
        for x in (-w + .1, w - .1): k.tube([f(x, -h - 1.3, 0), f(x, -h - 1.3, H - .62)], .05, 'boards', 7, tint=trim, lm=.2)
    if sign: B(0, -h - .10, H + .55, (min(W * .8, 3.4), .10, .72), tint='#2f3a44', lm=.4, bevel=.02); k.mark('label', f(0, -h - .165, H + .55), facing(yaw), item=sign, w=2., h=.40, index=1)
    return R, f
def bunting(k, a, b, sag=.7, n=12, seed=0):
    p = N.curve(a, b, sag, 13); k.tube(p, .012, 'rope', 4, collide=False, lm=.05, caps=False); d = unit((np.array(b, float) - a) * [1, 1, 0])
    for i in range(n): t = (i + .5) / n * 12; j = int(t); c = p[j] + (p[min(j + 1, 12)] - p[j]) * (t - j); q = np.array([c - d * .13, c + d * .13, c - [0, 0, .32]]); [k.raw(q + g * np.array([-d[1], d[0], 0]) * .006, F, 'canvas', tint=('#e3281d', '#ffcf3a', '#17a596', '#ffffff', '#3f8af0')[(i + seed) % 5], lm=.2, collide=False) for F, g in (([[0, 1, 2]], -1), ([[0, 2, 1]], 1))]
def boat(k, c, yaw, L=3.6, W=1.35, H=.55, tint='#d8432a', inner='#e9d3a8', seats=2, tilt=0.):
    """An open boat, planked inside and out."""
    R = rot(rz=yaw) @ rot(rx=tilt); c = np.array(c, float); n, m = 14, 9; t = np.linspace(0, 1, n + 1)
    def rib(u, v, g=0.): w = np.sin(np.pi * np.clip(.10 + .90 * u, 0, 1)) ** .62 * W / 2 - g; a = np.pi * v; x = L * (u - .5) * (1 - g * .3); keel = H * (.55 * (2 * u - 1) ** 4); y = -np.cos(a) * w * (np.sin(a) * .06 + 1); z = H * (1 - np.sin(a) ** .55) + .20 * H * (2 * u - 1) ** 2 + g * np.sin(a) + keel * np.sin(a); return np.array([x, y, z])
    for g, flip, col in ((0., False, tint), (.05, True, inner)):
        V = np.array([rib(u, v, g) for u in t for v in np.linspace(0, 1, m + 1)]) @ R.T + c; F = np.array([q for i in range(n) for j in range(m) for q in ([i * (m + 1) + j, (i + 1) * (m + 1) + j, (i + 1) * (m + 1) + j + 1], [i * (m + 1) + j, (i + 1) * (m + 1) + j + 1, i * (m + 1) + j + 1])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); out = V[F].mean(1) - (c + R @ np.array([0, 0, H * 1.2])); good = (fn * out).sum(1).mean() > 0; F = F if good != flip else F[:, ::-1]; k.raw(V, F, 'boards', tint=col, smooth=True, lm=.6, collide=g == 0. or True)
    for s in (0, 1): k.tube(np.array([rib(u, s) for u in t]) @ R.T + c + [0, 0, .02], .035, 'boards', 6, tint='#fff6e6', lm=.2, csides=4)
    for i in range(seats): u = .34 + .30 * i; w = W * .84; k.box(c + R @ np.array([L * (u - .5), 0, H * .66]), (.24, w, .05), 'boards', R=R, tint='#c98f56', lm=.3)
def crate(k, c, s=.7, yaw=0, tint='#ffffff'): P.crate(k, c, (s, s, s * .92), yaw, tint=tint)
def fishsign(k, c, yaw, text, i=0): R, f = frame(c, yaw); k.tube([f(0, 0, -.2), f(0, 0, 1.75)], .06, 'trunk', 7, tint='#d8b48a', lm=.2); k.box(f(0, -.06, 1.45), (1.5, .06, .52), 'boards', R=R @ rot(ry=(-1) ** i * 2.), tint='#c98f56', bevel=.015, lm=.4); k.mark('label', f(0, -.098, 1.45), facing(yaw), item=text, w=1.4, h=.23, index=2)

# ---- places ----------------------------------------------------------------------------------------------------------
def island(k, t, Z):
    T = t['old']; b = T['base'][2]; N.platform(k, T, 7.0, 4.4, sides=12, rail=[1, 2, 5, 6, 9], seed=5); N.platform(k, T, 13.6, 2.9, sides=10, rail=[0, 1, 2, 5, 6, 7], seed=6, skip=(8, 9)); N.pegs(k, T, .8, 6.6, -20, 200, seed=4); N.pegs(k, T, 7.6, 13.3, 120, 222, step=.6, seed=9); c = T['at'](b + 7.0)
    R, f = frame((*(c[:2] + [-2.9, -1.3]), b + 7.0), 24); hut(k, R, f); N.ladder(k, [c[0] + 3.4, c[1] - 2.7, b + 7.0], [c[0] + 3.6, c[1] - 2.9, Z(c[0] + 3.6, c[1] - 2.9) + .1]); k.mark('crown', T['at'](b + 13.6) + [1.9, .2, .7]); k.mark('label', T['at'](b + 13.6) + [-1.55, -1.55, 1.1], 225, item='TOP OF THE LAKE', w=1.4, h=.16, index=2)
    # down the hollow trunk: shaft and moon pool, one skin seen from inside
    s = Sculpt(); s.cone((9, 2, 2.2), (9, 2, -7.6), 1.02, 1.05, .1); s.ell((9, 2, -10.9), (7.4, 6.8, 4.4), 1.1); s.ell((12.5, 5.0, -10.4), (3.6, 3.4, 3.0), 1.0)
    V, F = mesh(s, (.5, -6, -16), (18, 10.5, 1.5), .42, lambda V, Nn: V + Nn * ((N.fbm(V, .5, 3, 51) * .9) * np.clip((-V[:, 2] - 6.4) / 1.2, .06, 1))[:, None], 3000, 'moon'); F = F[V[F][:, :, 2].max(1) < 1.38][:, ::-1]; g = np.clip(1.0 + .5 * N.fbm(V, .3, 3, 14), .7, 1.3)[:, None] * np.ones(3); k.raw(V, F, 'grotto', tint=g, N=-N.smooth_normals(V, F[:, ::-1]), smooth=True, lm=.7)
    for i in range(13): a = i * 1.15; k.box((9 + .80 * np.cos(a), 2 + .80 * np.sin(a), 1.0 - i * .66), (.60, .46, .10), 'decking', R=rot(rz=np.degrees(a) + 90), bevel=.012, lm=.4)
    for i, (x, y, z, q, col) in enumerate(((3.2, .5, -11.9, 1.3, '#a8c8ff'), (14.6, 6.4, -11.4, 1.5, '#c8a8ff'), (10.5, -3.6, -12.0, 1.0, '#8af0ff'), (5.2, 6.4, -11.6, .9, '#a8c8ff'), (14.8, .2, -11.9, .8, '#ffd0f4'))): crystal(k, (x, y, z), q, 40 + i, col, power=230)
    for i in range(9): a = i * .7; k.box((9 + (6.1) * np.cos(a - 1.9), 2 + (5.5) * np.sin(a - 1.9), -12.35), (1.05, 1.5, .24), 'masonry', R=rot(rz=np.degrees(a - 1.9)), lm=.6, bevel=.05)
    k.mark('secret', (13.9, 5.4, -11.75), item='golden_banana'); k.mark('echo', (9, 2, -10.5), r=8); k.light('POINT', (9, 2, -8.6), 380, '#bcd4ff', group=1, radius=.8); P.lantern(k, (9.55, 2.4, -.4), power=60, group=1); k.mark('label', (9.0, 8.55, -10.2), 180, item='MOON POOL', w=2., h=.40, index=2)
def hut(k, R, f):
    B = lambda x, y, z, s, m='boards', **q: k.box(f(x, y, z), s, m, R=R, **q); W, D, H = 2.8, 2.3, 2.1
    for x in (-W / 2, W / 2): B(x, 0, H / 2, (.09, D, H), tint='#e8c18a', lm=.7)
    B(0, D / 2, H / 2, (W, .09, H), tint='#d8ae74', lm=.7); B(-W * .36, -D / 2, H / 2, (W * .28, .09, H), tint='#e8c18a', lm=.7); B(W * .36, -D / 2, H / 2, (W * .28, .09, H), tint='#e8c18a', lm=.7); B(0, -D / 2, H - .15, (W * .5, .09, .3), tint='#e8c18a', lm=.4); roof(k, f, R, W, D, H, .85, .35, tint='#8ad0c0'); B(.6, .55, .22, (1.3, .8, .16), 'canvas', tint='#e3281d', bevel=.04, lm=.5); P.lantern(k, f(-.9, -.8, 1.7), power=50, group=1); B(-.95, .8, .45, (.6, .5, .06), tint='#9a6a3c', lm=.4)

def town(k, Z):
    z = 1.35; R, f = cabin(k, (-13.5, -36.0, z), 62, 7.4, 5.0, 2.8, 'open', '#f2d2a0', sign='TACKLE SHOP', awning='#17a596', roof_tint='#ffffff'); B = lambda x, y, h, s, m='boards', **q: k.box(f(x, y, h), s, m, R=R, **q)
    B(0, 1.55, .78, (5.6, .62, .10), tint='#9a6a3c', lm=.7, bevel=.02); B(0, 1.75, .52, (5.4, .16, .48), tint='#c98f56', lm=.4); k.mark('rodrack', f(-.1, 2.40, .28), facing(62), w=5.2, h=2.4); k.mark('baitbar', f(1.6, 1.38, .84), facing(62), w=1.8, h=.6); P.lantern(k, f(-2.2, .2, 2.55), power=120, group=1, scale=1.3); P.lantern(k, f(2.2, .2, 2.55), power=120, group=1, scale=1.3)
    for x, y, r in ((-3.2, -2.0, .32), (3.1, -2.3, .30)): P.barrel(k, f(x, y, .28), r, .85, tint='#8f5a30', mat='boards')
    # the fish market: scale, chilled counter, and the wall with the fish book
    c = (10.8, -36.2, z); clear(k, c, -58, 7.7, 5.5); R, f = frame(c, -58); B = lambda x, y, h, s, m='boards', **q: k.box(f(x, y, h), s, m, R=R, **q); B(0, 0, .06, (7.4, 5.2, .28), 'masonry', lm=.6, bevel=.03)
    for x in (-3.4, 0, 3.4): [k.tube([f(x, y, .1), f(x, y, 2.95)], .12, 'trunk', 9, tint='#d8b48a', csides=6, lm=.3) for y in (-2.3, 2.3)]
    roof(k, f, R, 7.4, 5.2, 2.95, 1.2, .5, tint='#8fd0ff'); B(-1.9, .25, .62, (2.6, .95, .86), 'boards', tint='#3f8ab0', lm=.7, bevel=.02); B(-1.9, .25, 1.08, (2.75, 1.10, .08), 'sheetmetal', lm=.6, bevel=.015); B(0, 2.42, 1.75, (6.9, .10, 2.5), tint='#c98f56', lm=.7); k.mark('scale', f(1.75, .1, .20), facing(-58), w=1.2, h=1.2); k.mark('fishbook', f(-1.7, 2.355, 1.65), facing(-58), w=3.2, h=2.0); k.mark('fishwall', f(1.8, 2.355, 1.65), facing(-58), w=3.0, h=2.0); k.box(f(0, -2.75, 3.35), (3.6, .10, .74), 'boards', R=R, tint='#2f3a44', lm=.4, bevel=.02); k.mark('label', f(0, -2.815, 3.35), facing(-58), item='FISH MARKET', w=2., h=.42, index=1)
    [P.lantern(k, f(x, 0, 2.6), power=130, group=1, scale=1.3) for x in (-1.9, 1.8)]; [crate(k, f(x, y, .20), .62, a) for x, y, a in ((-3.0, -1.7, 8), (-2.3, -1.75, -14), (-2.65, -1.7, 4))][:0]; crate(k, f(3.0, -1.6, .20), .62, 12); crate(k, f(2.35, -1.75, .20), .55, -9); P.barrel(k, f(-3.0, -1.7, .2), .33, .8, tint='#3f8ab0', mat='boards')
    # two homes, shut for the day
    cabin(k, (18.0, -42.2, Z(18.0, -42.2) + .1), -32, 5.4, 4.2, 2.5, 'door', '#a8d0e8', trim='#fff6e6', roof_tint='#8fb0d8'); cabin(k, (-20.5, -44.0, Z(-20.5, -44.0) + .1), 38, 5.0, 4.4, 2.5, 'door', '#f0a89a', trim='#fff6e6', roof_tint='#c8e0a8')
    # the square
    for x, y, a in ((-6.4, -31.5, 0), (2.4, -31.5, 180), (-7.5, -42.5, 0), (3.5, -42.5, 180)): lamppost(k, (x, y, Z(x, y)), yaw=a, power=95)
    bunting(k, (-6.4, -31.5, 3.6), (2.4, -31.5, 3.6), .45, 14, 0); bunting(k, (-6.4, -31.5, 3.5), (-7.5, -42.5, 3.5), .7, 16, 1); bunting(k, (2.4, -31.5, 3.5), (3.5, -42.5, 3.5), .7, 16, 3)
    k.mark('lesson', (1.9, -29.0, Z(1.9, -29.0) + 1.12), 190); k.mark('questboard', frame((-6.9, -45.6, z), 158)[1](0, -.125, 1.25), facing(158), w=2.4, h=1.5); board(k, (-6.9, -45.6, z), 158, 2.4, 1.5); k.mark('scoreboard', frame((3.4, -45.6, z), 202)[1](0, -.125, 1.25), facing(202), w=2.4, h=1.7); board(k, (3.4, -45.6, z), 202, 2.4, 1.7)
    arch(k, (-2, -49.6, Z(-2, -49.6)), 0); k.mark('portal', (-2, -49.55, Z(-2, -49.6) + .05), 0, map='Den', w=2.5, h=3.0); k.mark('label', (-2, -49.05, Z(-2, -49.6) + 3.62), 0, item='BACK HOME', w=2., h=.34, index=0)
    [k.mark('spawn', (x, y, Z(x, y) + .85), 0) for x, y in ((-2, -44), (-4, -43), (0, -43), (-3, -41), (-1, -41), (-5, -40), (1, -40), (-2, -39))]
    # the long dock
    dock(k, (-2, -26.4), (-2, -7.6), 3.0, .78, seed=1, rails=(1, -1)); dock(k, (-8.2, -7.4), (4.2, -7.4), 2.6, .78, seed=2, lamps=True); dock(k, (-9.8, -17.0), (-3.4, -17.0), 1.5, .66, seed=3, lamps=False); k.box((-2, -26.9, .62), (3.0, 1.5, .10), 'decking', R=rot(rx=10), lm=.6); boat(k, (-7.2, -15.3, -.16), 4, tint='#d8432a'); boat(k, (-7.4, -18.9, -.16), -7, tint='#2f86d8'); boat(k, (5.6, -10.4, -.14), 82, tint='#2fae6a'); [k.mark('fishspot', p, 0) for p in ((-2, -7.2, .8), (-6.5, -7.2, .8), (3, -7.2, .8))]
    bench(k, (-5.6, -36.6, z), 90); bench(k, (1.8, -36.6, z), -90); planter(k, (-2, -37, z)); [P.barrel(k, (x, y, .78), .28, .7, tint='#8f5a30', mat='boards') for x, y in ((-3.1, -12.0), (3.6, -8.3))]; crate(k, (-1.0, -12.4, .78), .55, 14); fishsign(k, (-4.4, -26.6, Z(-4.4, -26.6)), 0, 'THE LAKE', 0)
def board(k, c, yaw, w, h): R, f = frame(c, yaw); [k.tube([f(x, -.05, -.3), f(x, -.05, 1.25 + h / 2 + .25)], .085, 'trunk', 8, tint='#d8b48a', csides=6, lm=.3) for x in (-w / 2 - .12, w / 2 + .12)]; k.box(f(0, -.06, 1.25), (w + .16, .08, h + .16), 'boards', R=R, tint='#7a5230', lm=.5); roof(k, lambda x, y, z: f(x, y, z), R, w + .3, .5, 1.25 + h / 2 + .30, .24, .12, tint='#ffffff')
def bench(k, c, yaw): R, f = frame(c, yaw); [k.box(f(0, y, .46), (1.9, .17, .06), 'boards', R=R, tint='#d9a566', lm=.4, collide=False) for y in (-.20, 0, .20)]; [k.box(f(x, 0, .22), (.12, .5, .44), 'masonry', R=R, lm=.2) for x in (-.7, .7)]; slab(k, f(-.95, 0), f(.95, 0), .58, c[2] + .49, .08)
def planter(k, c):
    c = np.array(c, float); a = np.linspace(0, 2 * np.pi, 13)
    for i in range(12): m = (a[i] + a[i + 1]) / 2; k.box(c + [1.35 * np.cos(m), 1.35 * np.sin(m), .24], (.34, .74, .52), 'masonry', R=rot(rz=np.degrees(m)), lm=.4, bevel=.04)
    k.poly([c + [1.25 * np.cos(x), 1.25 * np.sin(x), .40] for x in a[:-1]], 'cushion', lm=.6); rng = np.random.default_rng(8); [flower(k.fol, c + [q * np.cos(b), q * np.sin(b), .38], rng, col) for q, b, col in zip(rng.uniform(.2, 1.1, 60), rng.uniform(0, 6.28, 60), ['#ff7aa8', '#ffd23a', '#ffffff', '#ff5a3a', '#8a7bff'] * 12)]
def arch(k, c, yaw):
    """A gate of old stones."""
    R, f = frame(c, yaw); rng = np.random.default_rng(4)
    for s in (-1, 1): [k.box(f(s * 1.72, 0, .30 + i * .58), (.92 + rng.uniform(-.08, .08), .95 + rng.uniform(-.06, .06), .56), 'masonry', R=R @ rot(rz=rng.uniform(-4, 4)), lm=.6, bevel=.06) for i in range(6)]
    for i in range(7): a = np.pi * (i + .5) / 7; k.box(f(np.cos(a) * 1.72, 0, 3.45 + np.sin(a) * .85), (.86, .98, .62), 'masonry', R=R @ rot(ry=-np.degrees(a) + 90), lm=.6, bevel=.06)
    [k.box(f(0, .9 + i * .55, .02 - i * .0), (3.4 + i * .5, .55, .16 - i * .05), 'masonry', R=R, lm=.5, bevel=.03) for i in range(2)]

def camp(k, Z):
    c = np.array([*CAMP, 1.7]); [N.rock(k, c + [.85 * np.cos(a), .85 * np.sin(a), .08], (.44, .38, .34), seed=700 + i, tris=60, moss=0, lm=.3) for i, a in enumerate(np.arange(11) * 2 * np.pi / 11)]; [k.tube([c + [.50 * np.cos(a), .50 * np.sin(a), .06], c + [-.06 * np.cos(a), -.06 * np.sin(a), .52]], [.075, .055], 'trunk', 7, tint='#8a6a58', lm=.3) for a in np.arange(6) * 1.05]; k.mark('campfire', c + [0, 0, .12]); k.light('POINT', c + [0, 0, .85], 420, '#ff9a3c', group=1, radius=.35)
    for i in range(4): a = .5 + i * 1.35; p = c + [2.8 * np.cos(a), 2.8 * np.sin(a), .22]; d = np.array([-np.sin(a), np.cos(a), 0]); k.tube([p - d * .9, p - d * .3, p + d * .3, p + d * .9], [.23, .25, .24, .22], 'trunk', 11, csides=8, lm=.6)
    for i, (x, y, yaw, col) in enumerate(((-38.6, -21.0, 70, '#e8a23c'), (-35.5, -27.6, 10, '#3f9ad8'))): tent(k, (x, y, Z(x, y)), yaw, col)
    x, y = -29.0, -17.8; fishsign(k, (x, y, Z(x, y)), 150, 'CAMP', 1); lamppost(k, (-29.6, -25.0, Z(-29.6, -25.0)), power=80, yaw=150); fishsign(k, (-40.9, 12.4, Z(-40.9, 12.4)), 60, 'THE RIVER', 0); [k.mark('fishspot', (*p, .6), 0) for p in ((-39, 8), (-31, 10))]; crate(k, (-30.6, -27.0, Z(-30.6, -27)), .6, 20)
def tent(k, c, yaw, col):
    R, f = frame(c, yaw); W, D, H = 2.6, 3.0, 1.75
    for g in (-1, 1): q = np.array([f(g * W / 2, -D / 2, 0), f(g * W / 2, D / 2, 0), f(0, D / 2, H), f(0, -D / 2, H)]); n = unit(np.cross(q[1] - q[0], q[2] - q[0])); o = 1 if n @ (R @ np.array([g, 0, .5])) > 0 else -1; F = [[0, 1, 2], [0, 2, 3]] if o > 0 else [[0, 2, 1], [0, 3, 2]]; k.raw(q, F, 'canvas', tint=col, lm=.7); k.raw(q - n * o * .03, [x[::-1] for x in F], 'canvas', tint='#fff2d8', lm=.4)
    q = np.array([f(-W / 2, D / 2, 0), f(W / 2, D / 2, 0), f(0, D / 2, H)]); k.raw(q, [[0, 1, 2]], 'canvas', tint=col, lm=.4); k.raw(q, [[0, 2, 1]], 'canvas', tint='#fff2d8', lm=.3); k.tube([f(0, -D / 2 - .15, H + .02), f(0, D / 2 + .15, H + .02)], .035, 'boards', 6, lm=.1); k.box(f(0, .2, .07), (1.7, 2.3, .12), 'canvas', R=R, tint='#6a5acd', bevel=.04, lm=.5)

def shelf(k, Z):
    """The snow shelf: a pond under ice with holes to fish in, a hut, a snow ape, and the slide."""
    z = 9.95; a = np.linspace(0, 2 * np.pi, 33)[:-1]; r = 9.2 + .7 * np.sin(a * 3) + .4 * np.sin(a * 5 + 1); c = np.array([*POND, z]); V = np.vstack([[c], c + np.c_[r * np.cos(a), r * np.sin(a), 0 * a]]); k.raw(V, [[0, 1 + i, 1 + (i + 1) % 32] for i in range(32)], 'glaze', uv=None, lm=.9)
    for i, (x, y) in enumerate(((2.2, 45.6), (9.4, 46.0), (6.4, 51.8), (1.6, 50.6))):
        for j in range(9): b = j * 2 * np.pi / 9; N.rock(k, (x + .62 * np.cos(b), y + .62 * np.sin(b), z + .04), (.42, .36, .24), seed=860 + i * 9 + j, tris=40, mat='powder', moss=0, lm=.2)
        disc(k, f'hole{i}', (x, y, z + .02), .56, 14, 1.); k.mark('icehole', (x, y, z + .02), r=.56); k.mark('fishspot', (x, y - 1.2, z), 0)
    R, f = cabin(k, (18.2, 50.2, Z(18.2, 50.2)), -62, 4.4, 3.4, 2.3, 'open', '#b9d8e6', sign='ICE HUT', roof_tint='#eaf4fa', chimney=True); P.lantern(k, f(0, .2, 2.05), power=110, group=1); k.box(f(0, 1.1, .75), (3., .5, .08), 'boards', R=R, tint='#9a6a3c', lm=.5)
    x, y = -4.5, 41.8; q = Z(x, y); [ball(k, (x, y, q + h), s, 'powder', tint='#ffffff') for h, s in ((.62, .82), (1.72, .60))]; ball(k, (x, y - .02, q + 2.52), .44, 'powder'); [ball(k, (x + g * .46, y, q + 2.60), .15, 'powder') for g in (-1, 1)]; ball(k, (x, y - .30, q + 2.44), .25, 'powder', tint='#f0d8b8'); [ball(k, (x + g * .16, y - .37, q + 2.66), .055, 'sheetmetal', tint='#15181c') for g in (-1, 1)]; [k.tube([(x + g * .5, y, q + 1.95), (x + g * 1.15, y - .2, q + 2.35 + .2 * g), (x + g * 1.5, y - .25, q + 2.25 + .5 * g)], [.05, .04, .02], 'trunk', 6, lm=.1) for g in (-1, 1)]; k.tube(N.curve((x - .42, y - .15, q + 2.18), (x + .42, y - .15, q + 2.18), .0, 6, lift=-.0) + np.array([[0, -.35 * np.sin(np.pi * t), 0] for t in np.linspace(0, 1, 6)]), .085, 'canvas', 7, tint='#e3281d', lm=.1, collide=False)
    pines = [(-24, 44), (-19, 51), (-27, 53), (-13, 46), (-9, 54), (22, 40.5), (27, 46), (25.5, 54), (15, 57), (-4, 58), (30, 39), (10, 59), (-30.5, 40), (28, 58), (-17, 40), (-20, 58)]; [pine(k, (x, y, Z(x, y)), 5.6 + 2.6 * ((i * 37) % 10) / 10, i) for i, (x, y) in enumerate(pines)]
    lamppost(k, (-5.5, 39.0, Z(-5.5, 39.0)), power=95); lamppost(k, (13.5, 41.5, Z(13.5, 41.5)), power=95, yaw=180); fishsign(k, (10.5, 39.0, Z(10.5, 39.0)), 0, 'ICE POND', 1); slide(k, Z); k.mark('snowfall', (6, 47, 19), r=26)
def ball(k, c, r, mat, tint='#ffffff', n=(16, 10)):
    a = np.linspace(0, 2 * np.pi, n[0] + 1)[:-1]; b = np.linspace(-np.pi / 2, np.pi / 2, n[1] + 1)[1:-1]; V = np.vstack([[[0, 0, -1]], [[np.cos(p) * np.cos(t), np.cos(p) * np.sin(t), np.sin(p)] for p in b for t in a], [[0, 0, 1]]]); m = n[0]; e = len(V) - 1; F = [[0, 1 + (i + 1) % m, 1 + i] for i in range(m)] + [q for j in range(len(b) - 1) for i in range(m) for q in ([1 + j * m + i, 1 + j * m + (i + 1) % m, 1 + (j + 1) * m + (i + 1) % m], [1 + j * m + i, 1 + (j + 1) * m + (i + 1) % m, 1 + (j + 1) * m + i])] + [[e, 1 + (len(b) - 1) * m + i, 1 + (len(b) - 1) * m + (i + 1) % m] for i in range(m)]; k.raw(V * r + np.array(c, float), F, mat, N=V, smooth=True, tint=tint, lm=.4)
def pine(k, c, h, seed=0, snow=True, lm=.35):
    """Stacked skirts of needles with snow on their shoulders."""
    rng = np.random.default_rng(seed + 40); c = np.array(c, float); k.tube([c - [0, 0, .3], c + [0, 0, h * .35]], [h * .035, h * .026], 'trunk', 8, csides=6, lm=.3, caps=False); n, L = 11, 5
    for j in range(L):
        t = j / L; z0, z1 = h * (.16 + .70 * t), h * (.16 + .70 * t + .30); r = h * .27 * (1 - t * .80); a = np.linspace(0, 2 * np.pi, n + 1)[:-1] + j * .4; dr = np.where(np.arange(n) % 2 == 0, 1., .80) * rng.uniform(.94, 1.06, n); lo = np.c_[np.cos(a) * r * dr, np.sin(a) * r * dr, z0 - h * .03 * (dr > .9)]; mi = np.c_[np.cos(a) * r * .56, np.sin(a) * r * .56, np.full(n, z0 + (z1 - z0) * .40)]; tip = np.array([[0, 0, z1]]); V = np.vstack([lo, mi, tip, [[0, 0, z0 + h * .05]]]) + c
        F = [q for i in range(n) for q in ([i, (i + 1) % n, n + (i + 1) % n], [i, n + (i + 1) % n, n + i])] + [[n + i, n + (i + 1) % n, 2 * n] for i in range(n)] + [[2 * n + 1, (i + 1) % n, i] for i in range(n)]; g = lin('#3f8a5e'); w = lin('#ffffff'); col = np.vstack([np.tile(g * .85, (n, 1)), np.tile(g * .4 + w * .6 if snow else g * 1.15, (n, 1)), [w if snow else g * 1.4], [g * .35]]); k.raw(V, F, 'cushion', tint=np.clip(col, 0, 1.6), smooth=True, lm=lm, collide=j < 4, surf='Leaves')
def slide(k, Z):
    """An ice chute from the shelf to the shore."""
    q = np.array([[22.5, 41.5, 10.9], [23.5, 37.5, 10.4], [25.5, 33.5, 8.6], [25.0, 29.5, 6.2], [21.0, 27.2, 4.2], [16.5, 25.8, 2.6], [13.5, 23.0, 1.5], [12.6, 20.4, 1.2]]); s = np.linspace(0, len(q) - 1, 44); C = np.stack([np.interp(s, range(len(q)), q[:, i]) for i in range(3)], 1)
    for _ in range(6): C[1:-1] = C[1:-1] * .5 + (C[:-2] + C[2:]) * .25
    T = unit(np.gradient(C, axis=0)); S = unit(np.cross(T, [0, 0, 1])); U = np.cross(S, T); m = 9; a = np.linspace(-1.15, 1.15, m); w = 1.25; ins = np.array([[C[i] + S[i] * np.sin(b) * w + U[i] * (1 - np.cos(b)) * w * 1.15 for b in a] for i in range(len(C))]); V = ins.reshape(-1, 3); F = np.array([x for i in range(len(C) - 1) for j in range(m - 1) for x in ([i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1], [i * m + j, (i + 1) * m + j + 1, i * m + j + 1])]); n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F = F if (n @ np.array([0, 0, 1.])).mean() > 0 else F[:, ::-1]; k.raw(V, F, 'glaze', smooth=True, lm=.8); o = np.array([[C[i] + S[i] * np.sin(b) * (w + .16) + U[i] * ((1 - np.cos(b)) * w * 1.15 - .18) for b in a] for i in range(len(C))]).reshape(-1, 3); k.raw(o, F[:, ::-1], 'powder', smooth=True, lm=.5)
    for g in (0, m - 1): k.tube(V[g::m], .10, 'powder', 7, csides=5, lm=.2)
    for i in range(6, 40, 8):
        if C[i][2] - Z(*C[i][:2]) > .8: k.tube([(*C[i][:2], Z(*C[i][:2]) - .4), C[i] - [0, 0, .2]], .16, 'trunk', 8, csides=6, lm=.3)
    k.mark('slide', C[0], 0)

def coast(k, Z):
    dock(k, (37.5, -12), (57.5, -12), 2.8, 1.15, seed=7, rails=(1, -1)); dock(k, (57.6, -15.6), (57.6, -8.4), 5.0, 1.15, seed=8, lamps=False); lamppost(k, (59.7, -15.0, 1.15), power=95, yaw=180); lamppost(k, (59.7, -9.0, 1.15), power=95, yaw=180); [k.mark('fishspot', p, 0) for p in ((59.8, -12, 1.2), (57.6, -8.6, 1.2), (48, -10.8, 1.2))]; crate(k, (56.0, -14.8, 1.15), .7, 8); crate(k, (56.8, -14.9, 1.15), .6, -12); P.barrel(k, (55.8, -9.2, 1.15), .32, .85, tint='#e8a23c', mat='boards'); fishsign(k, (38.4, -14.2, Z(38.4, -14.2)), 80, 'SEA PIER', 0); trawler(k, (51.5, -19.6, -.55), 4)
    c = np.array([*HEAD, 2.6]); n = 20; a = np.linspace(0, 2 * np.pi, n + 1); H = 12.5; prof = [(2.75, -.8), (2.75, .5), (2.35, .7), (2.15, 3.4), (1.98, 6.2), (1.85, 9.0), (1.78, 11.4)]
    for i, ((r0, z0), (r1, z1)) in enumerate(zip(prof[:-1], prof[1:])): V = np.vstack([c + np.c_[np.cos(a) * r0, np.sin(a) * r0, np.full(n + 1, z0)], c + np.c_[np.cos(a) * r1, np.sin(a) * r1, np.full(n + 1, z1)]]); F = np.array([q for j in range(n) for q in ([j, j + 1, n + 2 + j], [j, n + 2 + j, n + 1 + j])]); u = np.vstack([np.c_[a * 2.2, np.full(n + 1, z0)], np.c_[a * 2.2, np.full(n + 1, z1)]]); k.raw(V, F, 'masonry', uv=u[F], N=np.vstack([np.c_[np.cos(a), np.sin(a), 0 * a]] * 2), smooth=True, tint=('#c9c0b0', '#c9c0b0', '#e8452a', '#fff8ec', '#e8452a', '#fff8ec')[i], lm=.7)
    top = c + [0, 0, 11.4]; ring(k, top, 3.1, 'decking', gap=(2.05, 3.10)); [k.tube([top + [2.95 * np.cos(b), 2.95 * np.sin(b), 0], top + [2.95 * np.cos(b), 2.95 * np.sin(b), .95]], .04, 'sheetmetal', 6, tint='#e8452a', lm=.1) for b in np.arange(12) * 2 * np.pi / 12]; k.tube([top + [2.95 * np.cos(b), 2.95 * np.sin(b), .95] for b in np.linspace(.5, 2 * np.pi - .1, 24)], .05, 'sheetmetal', 7, tint='#e8452a', csides=5, lm=.1); [k.tube([top + [1.25 * np.cos(b), 1.25 * np.sin(b), 0], top + [1.25 * np.cos(b), 1.25 * np.sin(b), 1.9]], .06, 'sheetmetal', 6, tint='#2f3a44', lm=.1) for b in np.arange(8) * 2 * np.pi / 8]
    k.tube([top + [0, 0, .25], top + [0, 0, .5], top + [0, 0, 1.4], top + [0, 0, 1.65]], [.25, .55, .55, .25], 'crystal', 14, tint='#fff2b0', emit=2.2, group=1, lm=.2); k.light('POINT', top + [0, 0, 1.0], 2600, '#ffe6a0', group=1, radius=.6); k.tube([top + [0, 0, 1.9], top + [0, 0, 2.1], top + [0, 0, 2.9], top + [0, 0, 3.3]], [1.75, 1.75, .35, .05], 'shingles', 16, tint='#ffffff', csides=10, lm=.5, surf='Metal')
    for i in range(17): b = .9 + i * .52; r = 2.45 - .62 * i / 17; k.box(c + [np.cos(b) * (r + .30), np.sin(b) * (r + .30), .9 + i * .63], (.72, .56, .10), 'decking', R=rot(rz=np.degrees(b)), bevel=.012, lm=.4)
    b = -2.2; k.tube([c + [3.0 * np.cos(b), 3.0 * np.sin(b), 11.4], c + [3.02 * np.cos(b), 3.02 * np.sin(b), 5.], c + [3.0 * np.cos(b), 3.0 * np.sin(b), .3]], .05, 'rope', 7, csides=5, lm=.2); fishsign(k, (42.6, 12.2, Z(42.6, 12.2)), 60, 'LIGHTHOUSE', 1); lamppost(k, (40.0, 5.0, Z(40, 5)), power=80)
    for i, (x, y, col) in enumerate(((37.5, -26, '#ff7a3a'), (38.8, -33, '#17a596'), (37.2, -4.5, '#ffcf3a'))): umbrella(k, (x, y, Z(x, y)), col, i)
    boat(k, (39.6, -20.5, Z(39.6, -20.5) + .12), 62, tint='#ffcf3a', tilt=16); k.mark('secret', (52.0, -6.8, height(52.0, -6.8) + .45), item='golden_token'); wreck(k, (51.2, -5.0, float(height(51.2, -5.0)) + .15))
def ring(k, c, R, mat, r=1.7, n=20, gap=(0, 0)):
    """A round balcony, with a hatch where the stairs come up."""
    a = np.linspace(gap[1], gap[0] + 2 * np.pi, n + 1); V = np.vstack([c + np.c_[np.cos(a) * r, np.sin(a) * r, 0 * a], c + np.c_[np.cos(a) * R, np.sin(a) * R, 0 * a]]); F = np.array([q for j in range(n) for q in ([j, n + 1 + j, n + 2 + j], [j, n + 2 + j, j + 1])]); k.raw(V, F, mat, lm=.7); k.raw(V - [0, 0, .14], F[:, ::-1], mat, lm=.3); W = np.vstack([V[n + 1:], V[n + 1:] - [0, 0, .14]]); k.raw(W, np.array([q for j in range(n) for q in ([j, n + 1 + j, n + 2 + j], [j, n + 2 + j, j + 1])]), 'boards', lm=.2)
    if gap[1] > gap[0]: [k.box(c + [np.cos(b) * (r + R) / 2, np.sin(b) * (r + R) / 2, -.07], (R - r, .07, .17), 'boards', R=rot(rz=np.degrees(b)), lm=.1) for b in gap]
def umbrella(k, c, col, seed=0):
    c = np.array(c, float); top = c + [.25, .1, 2.35]; k.tube([c - [0, 0, .3], top], .035, 'sheetmetal', 7, tint='#ffffff', lm=.2); n = 10; a = np.linspace(0, 2 * np.pi, n + 1)[:-1]; V = np.vstack([[top], top + np.c_[1.5 * np.cos(a), 1.5 * np.sin(a), np.full(n, -.55)]])
    for i in range(n): q = V[[0, 1 + i, 1 + (i + 1) % n]]; k.raw(q, [[0, 1, 2]], 'canvas', tint=col if i % 2 else '#ffffff', lm=.5); k.raw(q - [0, 0, .02], [[0, 2, 1]], 'canvas', tint=col if i % 2 else '#ffffff', lm=.3, collide=False)
    R = rot(rz=seed * 40.); k.box(c + [1.0, -.9, .05], (1.1, 2.1, .05), 'canvas', R=R, tint=('#3f9ad8', '#ff7aa8', '#8a7bff')[seed % 3], lm=.5)
def wreck(k, c): boat(k, c, 34, 4.2, 1.6, .7, tint='#6a8a80', inner='#5a7a6a', tilt=24); c = np.array(c, float); [k.plank(c + [.6 + i * .5, .8, .1], c + [1.1 + i * .5, 1.5, .18], .22, .05, 'boards', tint='#6a8a80', lm=.2) for i in range(3)]
def trawler(k, c, yaw):
    """The Lucky Banana: nine metres, one cabin, a mast to climb."""
    R, f = frame(c, yaw); boat(k, f(0, 0, 0), yaw, 9.4, 3.3, 1.75, tint='#1f7fb8', inner='#f0dcb4', seats=0); B = lambda x, y, z, s, m='boards', **q: k.box(f(x, y, z), s, m, R=R, **q); B(-.2, 0, .98, (7.4, 2.7, .08), 'decking', lm=.8)
    for x in (-2.5, -.7): B(x, 0, 1.95, (.10, 1.9, 1.9), tint='#fff6e6', lm=.5) if x < -1 else [B(x, y, 1.95, (.10, .5, 1.9), tint='#fff6e6', lm=.4) for y in (-.7, .7)]
    [B(-1.6, y, 1.45, (1.8, .10, .9), tint='#fff6e6', lm=.5) for y in (-.95, .95)]; [B(-1.6, y, 2.75, (1.8, .10, .30), tint='#fff6e6', lm=.3) for y in (-.95, .95)]; B(-1.6, 0, 2.96, (2.5, 2.4, .12), tint='#e8452a', lm=.7, bevel=.03); k.tube([f(.9, 0, 1.0), f(.9, 0, 6.2)], [.10, .06], 'boards', 9, tint='#c98f56', csides=6, lm=.3); k.tube([f(.9, 0, 4.4), f(3.9, 0, 3.6)], .055, 'boards', 7, tint='#c98f56', lm=.2); [k.tube([f(.9, 0, 6.0), f(*p)], .022, 'rope', 5, csides=4, lm=.05) for p in ((4.5, 0, 2.2), (-4.4, 0, 2.2), (-.2, 1.5, 1.8), (-.2, -1.5, 1.8))]; P.lantern(k, f(-.55, 0, 2.55), power=90, group=1); k.mark('label', f(1.9, -1.66, 1.42), facing(yaw), item='LUCKY BANANA', w=2., h=.22, index=2); crate(k, f(2.4, .5, 1.02), .6, yaw + 10); P.barrel(k, f(1.6, -.75, 1.02), .28, .7, tint='#e8a23c', mat='boards'); k.tube([f(-4.5, 0, 1.6), f(-4.5, 0, 3.4)], .035, 'boards', 6, lm=.1); q = np.array([f(-4.5, 0, 3.35), f(-5.5, .1, 3.2), f(-4.5, 0, 2.75)]); [k.raw(q, F, 'canvas', tint='#ffcf3a', lm=.2, collide=False) for F in ([[0, 1, 2]], [[0, 2, 1]])]

def routes(k, t, Z):
    top = lambda T, z: T['base'][2] + z
    for i, (n, z, R, rail) in enumerate((('west', 4.6, 2.4, [4, 5]), ('bank', 5.4, 2.3, [3, 4]), ('ford', 6.2, 2.4, [2, 3]), ('east', 5.8, 2.4, [0, 1]), ('hill', 5.0, 2.4, [6, 7]), ('gate', 4.6, 2.3, [5, 6]), ('under', 6.0, 2.2, [1, 2]))): N.platform(k, t[n], z, R, rail=rail, seed=20 + i); N.pegs(k, t[n], .7, z - .2, 30 * i, 170, seed=30 + i); q = t[n]['at'](top(t[n], z)); P.lantern(k, q + [np.cos(i) * 1.4, np.sin(i) * 1.4, 1.75], power=60, group=1); k.tube([q + [np.cos(i) * 1.4, np.sin(i) * 1.4, 2.4], q + [np.cos(i) * .5, np.sin(i) * .5, 2.7]], .04, 'boards', 6, lm=.1)
    def rim(T, z, R, to): c = T['at'](top(T, z)); d = unit(np.array(to[:2]) - c[:2]); return np.array([*(c[:2] + d * (R - .12)), top(T, z) - .02])
    def link(a, za, Ra, b, zb, Rb, **kw): N.bridge(k, rim(t[a], za, Ra, t[b]['base']), rim(t[b], zb, Rb, t[a]['base']), **kw)
    link('west', 4.6, 2.4, 'bank', 5.4, 2.3, sag=.9, seed=1, broken=(12, 13)); link('bank', 5.4, 2.3, 'ford', 6.2, 2.4, sag=1.4, seed=2, broken=(20, 21, 33)); link('ford', 6.2, 2.4, 'under', 6.0, 2.2, sag=1.5, seed=3, broken=(15, 30, 31)); link('gate', 4.6, 2.3, 'hill', 5.0, 2.4, sag=1.4, seed=4, broken=(22,)); link('hill', 5.0, 2.4, 'east', 5.8, 2.4, sag=1.6, seed=5, broken=(18, 19, 40)); link('old', 7.0, 4.4, 'east', 5.8, 2.4, sag=1.2, seed=6); link('ford', 6.2, 2.4, 'old', 7.0, 4.4, sag=2.4, seed=7, broken=(30, 55, 56))
    head = np.array([*HEAD, 2.6 + 11.4]); c = t['old']['at'](top(t['old'], 13.6)); a = head + [-2.7, -1.0, 1.9]; b = c + [2.2, .6, 2.0]; zip_(k, a, b); a = np.array([-8.0, 36.5, Z(-8.0, 36.5) + 2.3]); b = np.array([-6.5, -6.2, 3.0]); zip_(k, a, b); k.tube([(-8.0, 36.5, Z(-8, 36.5) - .3), a], .09, 'trunk', 8, tint='#d8b48a', csides=6, lm=.2); k.tube([(-6.5, -6.3, .7), b + [0, 0, .1]], .09, 'trunk', 8, tint='#d8b48a', csides=6, lm=.2); a = t['gate']['at'](top(t['gate'], 9.0)) + [-.9, .6, 0]; zip_(k, a, np.array([2.4, -31.5, 3.55])) if False else None
    for n, i, L in (('west', 2, 3.0), ('hill', 0, 3.0), ('ford', 0, 3.2), ('east', 1, 3.2)): q = t[n]['tips'][min(i * 2, len(t[n]['tips']) - 1)]; q = q + (t[n]['base'] * [1, 1, 0] + [0, 0, q[2]] - q) * .18; k.mark('ropeswing', q, length=L)
    for x, y, s in ((-16.0, -28.5, .95), (24.5, -24.5, .95), (-41.5, -14.0, .9), (22.5, 21.0, .9), (-28.0, 26.3, 1.05), (-13.5, 25.0, .85), (34.0, 6.5, .9)): mushroom(k, (x, y, Z(x, y)), s)
def zip_(k, a, b): a, b = np.array(a, float), np.array(b, float); k.mark('zipline', a, item=','.join(f'{v:.3f}' for v in b)); k.tube([a, b], .022, 'rope', 6, collide=False, lm=.02)
def mushroom(k, c, s, i=0):
    c = np.array(c, float); k.tube([c - [0, 0, .1], c + [0, 0, s * .75], c + [0, 0, s * 1.05]], [s * .24, s * .18, s * .24], 'canvas', 12, tint='#fff0d8', lm=.3, caps=False, csides=8); r = s * np.array([.12, .66, .80, .74, .46, .03]); z = s * np.array([.96, .90, 1.02, 1.20, 1.38, 1.45]); k.tube([c + [0, 0, q] for q in z], r, 'canvas', 20, tint='#e8452a', lm=.5, caps=False, surf='Rubber', csides=12)
    for j in range(7): a = j * 2.4; q = .62 * np.sqrt((j + .4) / 7); ball(k, c + [q * s * np.cos(a), q * s * np.sin(a), s * (1.42 - .55 * q ** 2)], s * (.10 - .006 * j), 'canvas', n=(8, 5)) if False else k.tube([c + [q * s * np.cos(a), q * s * np.sin(a), s * (1.40 - .62 * q ** 2)], c + [q * s * np.cos(a) * 1.02, q * s * np.sin(a) * 1.02, s * (1.45 - .62 * q ** 2)]], [s * .11, s * .07], 'canvas', 8, tint='#fff8ec', collide=False, lm=.05)
    k.mark('trampoline', c + [0, 0, s * 1.46], r=s * .8, h=7.6)

def stones(k, Z):
    rng = np.random.default_rng(21); R = [(-30.0, 26.5, 5.0, 4.0, 5.0), (-26.5, 28.5, 4.6, 3.6, 6.4), (-18.5, 30.5, 4.6, 3.4, 5.6), (-2.5, 30.8, 4.6, 3.2, 5.4), (9.5, 31.0, 4.8, 3.4, 6.2), (30.5, 31.5, 5.0, 4.6, 6.6), (34.5, 28.5, 4.4, 4.0, 4.2), (43.5, 21.5, 4.0, 3.6, 3.4), (55.0, 15.0, 4.2, 3.8, 2.8), (50.5, 24.5, 4.6, 3.6, 3.0), (-45.0, 17.3, 4.4, 3.6, 4.4), (-51.5, 17.5, 5.0, 4.4, 5.4), (-52.0, 6.0, 3.6, 3.2, 2.6), (35.5, -38.0, 4.2, 3.8, 3.4), (-19, -50, 4.6, 3.8, 3.2), (13.5, -50.5, 4.0, 3.4, 2.8), (-46, -36, 4.4, 4.0, 3.6)]
    for i, (x, y, w, d, h) in enumerate(R): N.rock(k, (x, y, max(Z(x, y), -.6) + h * .22), (w, d, h), seed=60 + i, tris=420, flat=.8, mat='cliff', moss=.5 if y < 28 and x < 34 else 0., lm=.7)
    for i, (x, y) in enumerate(((5.2, -7.0), (6.6, -5.6), (7.6, -4.2), (18.0, 2.6), (20.4, 3.6), (22.8, 3.2), (25.2, 4.0), (-28.4, 6.8), (-30.6, 5.0), (-33.0, 9.8), (-36.0, 9.4))): N.rock(k, (x, y, -.10), (1.35, 1.25, 1.0), seed=500 + i, tris=110, flat=.42, mat='cliff', moss=.3, lm=.4); k.tube([(x, y, height(x, y) - .2), (x, y, -.2)], [.75, .55], 'cliff', 8, lm=.1)
    for i in range(70):
        x, y = rng.uniform(-54, 42), rng.uniform(-52, 30); s = rng.uniform(.22, .7)
        if shore(x, y) > 1.04 and road(x, y) > 1.6 and massif(x, y) > 1.05 and np.hypot((x - TOWN[0]) / 1.5, y - TOWN[1]) > 8 and seg(x, y, RIVER) > 2.6: N.rock(k, (x, y, Z(x, y) + s * .10), (s * 1.3, s, s * .8), seed=200 + i, tris=50, mat='cliff', moss=.3, lm=.3)
    for i, a in enumerate(np.linspace(0, 2 * np.pi, 15)[:-1]): x, y = FALL + np.array([np.cos(a), np.sin(a)]) * 5.4; abs(a - np.pi / 2) > .75 and abs(a - 4.5) > .5 and N.rock(k, (x, y, .05), (1.5, 1.3, 1.1), seed=560 + i, tris=100, flat=.5, mat='cliff', moss=.3, lm=.4)

def far(k):
    """Mountains, a fringe of pines, and islands out at sea: scenery nobody can reach."""
    rng = np.random.default_rng(9); n = 84; a = np.linspace(np.radians(52), np.radians(308), n); tag = k.tag
    for ring_, (r0, r1, hh, seed) in enumerate(((78, 120, 26, 3), (130, 205, 62, 5))):
        rows = 7; V = []
        for j in range(rows): t = j / (rows - 1); r = r0 + (r1 - r0) * t; p = np.c_[r * np.cos(a), r * np.sin(a)]; h = hh * np.sin(np.pi * np.clip(t * .62, 0, 1)) * (.55 + 1.5 * np.clip(N.fbm2(p[:, 0], p[:, 1], .030 if ring_ == 0 else .018, 4, seed) + .30, 0, 1)); fade = np.minimum(1, np.minimum(np.arange(n), n - 1 - np.arange(n)) / 9.); V.append(np.c_[p, (h - 1.5 if j else np.full(n, 3.0)) * fade - 3 * (1 - fade)])
        V = np.vstack(V); V[:, :2] += rng.normal(0, 1.2, (len(V), 2)); F = np.array([q for j in range(rows - 1) for i in range(n - 1) for q in ([j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1], [j * n + i, (j + 1) * n + i + 1, j * n + i + 1])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F = np.where((fn[:, 2] < 0)[:, None], F[:, ::-1], F); c = V[F].mean(1); hi = c[:, 2] > (15 + 4 * np.sin(c[:, 0] * .2) if ring_ == 0 else 26 + 5 * np.sin(c[:, 1] * .13))
        k.raw(V, F[hi], 'powder', tint='#e2eaf4', lm=.06, collide=False, scale=6.); k.raw(V, F[~hi], 'cushion' if ring_ == 0 else 'cliff', tint='#8fb080' if ring_ == 0 else '#b8c4d2', lm=.06, collide=False, scale=6.)
    for i in range(120): b = rng.uniform(np.radians(58), np.radians(302)); r = rng.uniform(66, 84); x, y = r * np.cos(b), r * np.sin(b); (np.abs(x) > 60 or np.abs(y) > 58) and pine_far(k, (x, y, 6.5 + (r - 66) * .25), rng.uniform(7, 12), rng)
    for x, y, s in ((150, 60, 17), (190, -70, 24), (120, -120, 13), (235, 20, 20)): V, F = [], []; m = 11; b = np.linspace(0, 2 * np.pi, m + 1)[:-1]; V = np.vstack([np.c_[x + s * np.cos(b) * rng.uniform(.8, 1.2, m), y + s * np.sin(b) * rng.uniform(.8, 1.2, m), np.full(m, -2.)], np.c_[x + s * .55 * np.cos(b), y + s * .55 * np.sin(b), s * rng.uniform(.35, .6, m)], [[x, y, s * .8]]]); F = [q for i in range(m) for q in ([i, (i + 1) % m, m + (i + 1) % m], [i, m + (i + 1) % m, m + i])] + [[m + i, m + (i + 1) % m, 2 * m] for i in range(m)]; k.raw(V, F, 'cliff', tint='#a8b8a8', lm=.05, collide=False, scale=4.)
def pine_far(k, c, h, rng):
    c = np.array(c, float); n = 6
    for f_, w in ((.05, .26), (.32, .20), (.58, .13)): a = np.linspace(0, 2 * np.pi, n + 1)[:-1] + rng.random(); r = h * w; V = np.vstack([np.c_[r * np.cos(a), r * np.sin(a), np.full(n, h * f_)], [[0, 0, h * (f_ + .42)]]]) + c; k.raw(V, [[i, (i + 1) % n, n] for i in range(n)], 'cushion', tint=np.clip(lin('#4f8a68') * rng.uniform(.8, 1.15), 0, 1), lm=.05, collide=False, scale=3.)
def edge(k):
    """Where the world ends for hands and feet."""
    k.fence(-60.5, 62.5, -58.5, 60.5, -8, 60)
SUN = (-.52, -.50, .69)
def light(k, Z):
    d = -np.array(SUN); k.light('SUN', (0, 0, 60), 4.6, '#fff0d2', dir=d, angle=.02); k.mark('fireflies', (-8, -14, 1.6), r=30, n=80); k.mark('butterflies', (-2, -34, 1.6), r=26, n=26); k.mark('rain', (0, 0, 14), r=30)
    for p in ((-33, 30, 6), (-52, 29, 8)): pass

CAMS = [((-2, -43.5, 2.6), (-2, 0, 3.2), 20), ((-9.5, -28.5, 3.4), (9, 2, 6.5), 22), ((3.5, -9.5, 2.0), (-36, 20, 6), 24), ((9, -36, 9.5), (-14, -35, 1.0), 20), ((52, -30, 5), (47, 12, 6), 20), ((-4, 37.5, 13.2), (8, 50, 9.5), 20),
        ((-41.0, 29.0, 2.2), (-52, 35, 2.2), 15), ((9.5, 6.8, -10.0), (8, -4, -12.2), 14), ((5.5, -1.8, 10.4), (-2, -36, 1.5), 22), ((30, -48, 22), (-6, 8, 0), 18), ((-46, -12, 5.5), (-34, 24, 5), 20), ((46, -10.5, 2.4), (62, -14, 2.0), 20)]
def waters():
    """What swims where: pools of cells in map space. Codes are the fish book's: shore 1, deep 2, river 4, cave 8, ice 16, cove 32, sea 64, moon 128."""
    c = 1.0; xs, ys = np.arange(-60, 110, c) + c / 2, np.arange(-58, 60, c) + c / 2; X, Y = np.meshgrid(xs, ys); Zz = height(X, Y); m = np.zeros(X.shape, np.uint8); wet = Zz < -.12; sea = in_sea(X, Y) | (X > 64); riv = (in_river(X, Y) | (np.hypot(X - FALL[0], Y - FALL[1]) < 5.4)) & ~sea; m[wet & ~sea & ~riv] = 1; m[wet & ~sea & ~riv & (Zz < -2.4)] = 2; m[wet & riv] = 4; m[wet & sea] = 32; m[(X > 60.5)] = 64; Zz = np.where(X > 64, -8., Zz); m[massif(X, Y) < .72] = 0
    pools = [dict(level=0., top=1.5, bottom=-9., x=-60., y=-58., cell=c, place=m, depth=np.clip(-Zz, 0, 12))]
    def round_(cx, cy, rx, ry, level, code, deep, cell=.4): u, v = np.arange(-rx, rx, cell) + cell / 2, np.arange(-ry, ry, cell) + cell / 2; U, W = np.meshgrid(u, v); q = np.hypot(U / rx, W / ry); return dict(level=level, top=level + 1.5, bottom=level - deep - 1, x=cx - rx, y=cy - ry, cell=cell, place=np.where(q < .97, code, 0).astype(np.uint8), depth=deep * np.sqrt(np.clip(1 - q ** 2, 0, 1)))
    return pools + [round_(-47, 33.5, 5.6, 5.0, 0., 8, 1.5), round_(9, 2, 5.0, 4.6, -12.6, 128, 2.0)] + [round_(x, y, .56, .56, 9.97, 16, 1.0, .14) for x, y in ((2.2, 45.6), (9.4, 46.0), (6.4, 51.8), (1.6, 50.6))]
