"""Larpilla Caves. One enormous cavern called the Throat, a black lake, and tunnels that always lead somewhere worth going.

  Upper road   gate -> ledge -> rope bridge -> far shelf -> chimney
  Spiral       a staircase of slabs winds down the Throat to the lake
  Echo Hall    a round, bare dome off the lake; sound carries
  The Squeeze  a crawl that opens on the Dragon: cardboard, egg boxes, and a very real hoard of bottle caps
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from ..sdf import Sculpt
from .. import props as P, nature as N
from .forest import crystal

T = np.array([0., -33., -11.])           # centre of the Throat
def build():
    k = Kit('Caves', LAYERS['nature']); k.flags.update(atlas='nature', pulse='crystal', lm_res=2048, sky=('#05080c', .0), exposure=1.6, fog=('#0a1c26', .017), probe_step=(3.2, 3.2, 2.6)); shell(k); spiral(k); lake(k); upper(k); echo(k); dragon(k); gems(k); return k

def shell(k):
    """All the air in the map as one implicit volume, turned inside out."""
    s = Sculpt(); s.ell(T + [0, 0, 1.2], (17, 15.6, 15.0), 3.).ell(T + [6, -7, -2], (11, 9, 9), 3.).ell(T + [-8, 5, 3], (10, 9, 8), 3.)
    s.chain([(0, 1.2, 1.15), (0, -5, 1.2), (.8, -10, 1.0), (.4, -16, 1.2), (0, -22, 1.4)], [1.55, 1.7, 1.8, 2.2, 3.0], .6)              # way in
    s.ell((.2, -24.5, .6), (6.4, 5.5, 3.6), 1.6).ell((3.4, -45.6, .2), (6.6, 4.6, 3.6), 1.6)                                               # a hall at each end of the bridge
    s.chain([T + [-12, -4, -8.6], (-19, -42, -20.0), (-25, -45, -20.0)], [2.3, 1.7, 2.0], .8).ell((-32, -47, -16.5), (8.2, 8.2, 6.6), 1.5)   # Echo Hall
    s.chain([(-33, -41, -14.5), (-31, -34, -8), (-25, -27, -2.6), (-15, -23, -.6), (-8, -22.4, .3), (-4, -22.4, .6)], [1.35, 1.25, 1.3, 1.5, 1.9, 2.2], .7)     # chimney back to the ledge
    s.chain([T + [13, -8, -7.0], (20, -46, -17.8), (24, -51, -16.4), (28, -54, -15.4)], [1.6, .95, .85, 1.3], .5).ell((36, -57, -13.2), (9.0, 7.6, 6.4), 1.4)  # the Squeeze and the Dragon's den
    s.chain([(36, -50, -9.6), (31, -41, -5.4), (22, -33, -3.4), (13, -29, -2.6)], [1.4, 1.3, 1.4, 2.0], .7)                                  # way out of the den, high on the wall
    lo, hi = np.array([-42, -68, -26.]), np.array([47, 2.2, 6.]); F0 = ((T[2] - 9.6, lambda V: np.hypot(V[:, 0] - T[0], V[:, 1] - T[1]) < 24), (-20.9, lambda V: V[:, 0] < -24), (-17.0, lambda V: V[:, 0] > 27.5))
    ways = [np.array(q, float) for q in ([(-33, -41, -14.5), (-31, -34, -8), (-25, -27, -2.6), (-15, -23, -.6), (-8, -22.4, .3)], [(13, -41, -18.0), (20, -46, -17.8), (24, -51, -16.4), (28, -54, -15.4)], [(36, -50, -9.6), (31, -41, -5.4), (22, -33, -3.4), (13, -29, -2.6)])]
    def narrow(V):  # rock relief that suits a cavern would choke a crawlway
        d = np.full(len(V), 99.)
        for q in ways:
            for a, b in zip(q[:-1], q[1:]): t = np.clip(((V - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1); d = np.minimum(d, np.linalg.norm(V - a - t[:, None] * (b - a), axis=1))
        return .25 + .75 * np.clip((d - 1.8) / 2.4, 0, 1)
    def relief(V, Nn):
        d = N.fbm(V, .22, 4, 3) * 2.4 + np.abs(N.fbm(V, .5, 3, 9)) * -1.3; near = np.clip((-V[:, 1] - 1.0) / 5, .08, 1); V = V + Nn * (d * near * narrow(V))[:, None]
        for z, m in F0: q = m(V) & (V[:, 2] < z) & (V[:, 1] < -14); V[q, 2] = z + (V[q, 2] - z) * .16
        f = V[:, 1] > -20; V[f, 2] = np.where(V[f, 2] < -.05, -.05 + (V[f, 2] + .05) * .15, V[f, 2]); return V
    V, F = N.shaped(s, lo, hi, .52, relief, 30000, ('caves', 5)); c = V[F].mean(1); F = F[~((c[:, 1] > -.05))][:, ::-1]; Nn = N.smooth_normals(V, F); up = np.clip(Nn[:, 2], 0, 1)[:, None]; g = (.80 + .7 * N.fbm(V, .16, 3, 21))[:, None]; col = np.ones((len(V), 3)) * g * (1 - up * .25) + up * lin('#6d7f86') * .35; fm = V[F].mean(1); wet = N.fbm(fm, .13, 2, 5) > .10; k.raw(V, F[~wet], 'cave', tint=col, N=Nn, smooth=True, lm=.8, scale=1.5); k.raw(V, F[wet], 'cave', tint=col * lin('#c9b9a4') * 1.3, N=Nn, smooth=True, lm=.8, scale=2.3)
    k.poly([(-1.9, -.1, 2.9), (-1.9, -.1, -.4), (-1.2, -.1, -.4), (-1.2, -.1, 2.9)][::-1], 'concrete'); k.poly([(1.2, -.1, 2.9), (1.2, -.1, -.4), (1.9, -.1, -.4), (1.9, -.1, 2.9)][::-1], 'concrete'); k.poly([(-1.9, -.1, 3.2), (-1.9, -.1, 2.1), (1.9, -.1, 2.1), (1.9, -.1, 3.2)][::-1], 'concrete'); k.floor(-1.3, 1.3, -1.6, 0, -.02, 'dirt'); k.mark('gate', (0, -.25, 0), 0, map='Den', w=2.4, h=2.1, at=(0, 0, 0)); k.mark('entry', (0, -3, .8), 180); [k.mark('spawn', (x, y, .9), 180) for x, y in ((0, -6), (.6, -9), (.3, -13))]

def slab(k, c, size, yaw, seed, mat='cave', tint='#a9a6a4'): N.rock(k, np.array(c) - [0, 0, size[2] * .32], size, seed=seed, tris=130, mat=mat, flat=.35, moss=.12, tint=tint, lm=.6)
def spiral(k):
    n = 25
    for i in range(n): a = np.radians(95 + i * 24.5); z = -1.7 - i * .74; r = np.interp(z, [-20, -14, -8, -3, 0], [10.5, 13.6, 14.6, 12.2, 9.5]); slab(k, (T[0] + r * np.cos(a), T[1] + r * .88 * np.sin(a), z), (3.1, 2.8, 1.3), 0, 800 + i)
    for i, (x, y, z0, z1, r) in enumerate(((5.5, -39, -20.6, -9.0, 1.15), (-6.0, -29.5, -20.6, -12.5, .9), (9.5, -27.5, -20.6, -6.0, .8), (-2.5, -43, -20.6, -14.8, .75))):  # columns to leap between
        h = z1 - z0; s = np.linspace(0, 1, 7); k.tube([(x + .35 * np.sin(q * 5 + i), y + .3 * np.cos(q * 4), z0 + h * q) for q in s], r * np.array([1.7, 1.2, 1.0, .95, 1.0, 1.1, 1.15]), 'cave', 10, tint='#b9b4ae', lm=.6, csides=8); slab(k, (x, y, z1 + .2), (r * 2.9, r * 2.7, .8), 0, 860 + i)
    rng = np.random.default_rng(5)
    for i in range(34):  # stalactites
        a, r = rng.uniform(0, 6.28), rng.uniform(2, 13); x, y = T[0] + r * np.cos(a), T[1] + .85 * r * np.sin(a); L = rng.uniform(1.0, 3.6); z = T[2] + 12.2 * np.sqrt(max(.05, 1 - (r / 17) ** 2)) + .6; k.tube([(x, y, z), (x + .1, y, z - L * .5), (x, y + .1, z - L)], [L * .16, L * .08, .02], 'cave', 7, tint='#a39d98', lm=.3, collide=False)

def lake(k):
    z = -20.15; a = np.linspace(0, 2 * np.pi, 33)[:-1]; V = [np.array([T[0] + 2, T[1] - 2, z])] + [np.array([T[0] + 2 + 13.5 * np.cos(x), T[1] - 2 + 11 * np.sin(x), z]) for x in a]; k.flags.setdefault('water', []).append(('lake', np.array(V), np.array([[0, 1 + i, 1 + (i + 1) % 32] for i in range(32)]), np.array(V)[:, :2] * .25)); k.mark('watervolume', (T[0] + 2, T[1] - 2, z), r=12.5, depth=1.4)
    for i, (x, y, s) in enumerate(((-3, -37, 1.6), (0, -39.5, 1.3), (3.2, -41.5, 1.7), (6.4, -34, 1.5), (2.4, -31.5, 1.3), (-2, -33.4, 1.4))): slab(k, (x, y, z + .28), (s * 1.3, s * 1.2, .9), 0, 880 + i)
    k.mark('ambience', (*T[:2], -12), clip='cave'); k.mark('drips', (*T[:2], -4), r=12, n=9)

def upper(k):
    """Ledge at the mouth, a swaying bridge over the drop, and the apes' old mining camp."""
    slab(k, (0, -20.6, -.65), (7.4, 4.6, 1.9), 0, 900); slab(k, (-6.5, -21.6, -.75), (4.6, 3.2, 1.6), 0, 901); slab(k, (3.2, -45.8, -2.3), (6.6, 4.2, 2.0), 0, 902); N.bridge(k, (.4, -22.4, -.12), (2.6, -44.4, -1.75), w=1.25, sag=1.7, seed=6, broken=(17, 18, 40)); slab(k, (10.6, -29.6, -4.6), (4.4, 3.4, 1.5), 0, 903); slab(k, (8.6, -44.2, -4.3), (3.2, 3.0, 1.3), 0, 904); slab(k, (12.9, -39.0, -6.3), (3.6, 3.4, 1.4), 0, 905); slab(k, (13.5, -33.6, -5.1), (3.3, 3.0, 1.3), 0, 906); [slab(k, q, (2.5, 2.2, .9), 0, 907 + i) for i, q in enumerate(((30.6, -53.6, -15.5), (31.4, -51.6, -14.0), (33.6, -51.0, -12.7), (35.4, -51.6, -11.6)))]; [k.mark('way', q) for q in ((1.4, -33, -2.6), (3.2, -45.8, -1.6), (-12, -22.8, -1.6), (-31, -34, -8.6), (10.6, -29.6, -4.0), (22, -33, -4.2), (31, -41, -6.2), (5.5, -39, -8.6), (-11, -40, -5.2))]
    for x, y, z in ((-1.7, -20.3, .15), (2.4, -21.4, .15), (3.4, -45.9, -1.5)): k.tube([(x, y, z), (x, y, z + 1.7)], .05, 'planks', 6, tint='#6f5434', lm=.3); k.box((x + .16, y, z + 1.65), (.42, .05, .05), 'planks', tint='#6f5434', lm=.2, collide=False); P.lantern(k, (x + .32, y, z + 1.38), power=70)
    P.crate(k, (-2.7, -19.6, .1), (.8, .8, .7), 12, mat='planks'); P.sign(k, 'danger', (1.9, -18.2, 1.5), (.75, .75), yaw=180); rng = np.random.default_rng(2)
    for y in np.arange(-1.6, -15, -2.6): [k.tube([(s * 1.42 + .3 * (y < -8), y, -.05), (s * 1.30 + .3 * (y < -8), y, 2.35)], .10, 'bark', 7, csides=6, lm=.4) for s in (-1, 1)]; k.tube([(-1.55 + .3 * (y < -8), y, 2.42), (1.55 + .3 * (y < -8), y, 2.42)], .11, 'bark', 7, csides=6, lm=.4)
    for y in (-4.2, -9.4, -14.6): P.lantern(k, (.95, y, 2.05), power=26)

def echo(k):
    for i in range(7): a = i * .9; slab(k, (-32 + 5.2 * np.cos(a), -47 + 5.2 * np.sin(a), -20.4 + i * .95), (2.8, 2.6, 1.1), 0, 920 + i)
    for i in range(10): z = -14.8 + i * 1.32; q = np.array([np.interp(z, [-14.5, -8, -2.6], [-33, -31, -25]), np.interp(z, [-14.5, -8, -2.6], [-41, -34, -27]), z - .9]); a = i * 2.1; slab(k, q + [.85 * np.cos(a), .85 * np.sin(a), 0], (1.5, 1.4, .7), 0, 940 + i)
    k.mark('ambience', (-32, -47, -16), clip='echo'); k.mark('echo', (-32, -47, -17), r=8)

def dragon(k):
    """Everyone who gets here thinks it is real for about a second."""
    c = np.array([39.0, -58.5, -16.9]); cb = dict(lm=.6); body = [c + p for p in np.array([[-1.2, 4.6, .3], [1.6, 4.0, .5], [2.8, 1.8, .8], [1.8, -.6, 1.2], [-.6, -1.2, 1.7], [-1.9, .2, 2.5], [-2.3, 1.4, 3.3], [-3.0, 2.0, 3.5]])]; r = [.12, .35, .62, .82, .80, .58, .46, .40]; k.tube(body, r, 'cardboard', 9, csides=7, tint='#cfa873', **cb)
    for i in range(1, 7):
        for t in (.25, .75): p = body[i] + (body[min(i + 1, 7)] - body[i]) * t; h = .55 * min(1, r[i] * 1.6); k.poly([p + [0, 0, r[i] * .8], p + [.28, .10, r[i] * .8], p + [.10, 0, r[i] + h]], 'cardboard', tint='#8f2c22', collide=False, lm=.3); k.poly([p + [.28, .10, r[i] * .8], p + [0, 0, r[i] * .8], p + [.10, 0, r[i] + h]], 'cardboard', tint='#8f2c22', collide=False, lm=.3)
    h = body[-1]; R = rot(rz=62) @ rot(ry=8); f = lambda *q: h + R @ np.array(q, float); k.box(f(0, 0, .12), (1.2, .95, .70), 'cardboard', R=R, bevel=.06, tint='#cfa873', **cb); k.box(f(-1.0, 0, -.02), (1.15, .66, .36), 'cardboard', R=R, bevel=.05, tint='#cfa873', **cb); k.box(f(-.95, 0, -.38), (1.0, .56, .16), 'cardboard', R=R @ rot(ry=-14), bevel=.03, tint='#b98f5c', **cb)
    for s in (-1, 1):
        k.tube([f(.25, s * .32, .45), f(.75, s * .55, .95), f(1.2, s * .60, 1.05)], [.13, .08, .015], 'cardboard', 7, tint='#e9ddc6', lm=.3); k.tube([f(-.36, s * .36, .30), f(-.46, s * .47, .34)], [.17, .15], 'crystal', 10, tint='#ffb52e', emit=2.4, group=1, collide=False, lm=.3); [k.tube([f(-.65 - i * .22, s * .24, -.16), f(-.65 - i * .22, s * .24, -.33)], [.05, .008], 'fabric', 5, tint='#f3efe6', collide=False, lm=.1) for i in range(4)]
        w = body[3] + [0, 0, .7]; tip = [w + [s * 1.6 - .6, -.6, 2.1], w + [s * 3.2 - 1.0, .2, 1.7], w + [s * 2.9 - .9, 1.6, .7], w + [s * 1.6 - .6, 2.0, .3]]
        for i in range(3): k.tube([w, tip[i]], [.09, .03], 'planks', 6, tint='#7a5a3a', lm=.2); k.poly([w, tip[i], tip[i + 1]], 'fabric', tint='#8f2c22', collide=False, lm=.5); k.poly([w, tip[i + 1], tip[i]], 'fabric', tint='#8f2c22', collide=False, lm=.5)
    k.light('POINT', f(-1.6, 0, .4), 420, '#ff9a3c', group=1, radius=.3); rng = np.random.default_rng(8)
    for i in range(16): a, q = rng.uniform(0, 6.28), rng.uniform(0, 2.3) ** .9; p = c + [-3.4 + q * np.cos(a), 2.6 + q * .8 * np.sin(a), 0]; N.rock(k, p + [0, 0, .25 * (2.4 - q) / 2.4], (rng.uniform(.6, 1.2), rng.uniform(.6, 1.1), .5), seed=960 + i, tris=40, mat='boulder', tint='#e9b51b', moss=0, lm=.3)
    P.barrel(k, c + [-1.8, 5.0, 0], .3, .9, '#8f2c22'); P.crate(k, c + [-5.6, 3.0, 0], (.9, .7, .6), 20); k.mark('secret', c + [-3.4, 2.6, .9], item='dragon_hoard'); [slab(k, (36 + 4.6 * np.cos(a), -55.5 + 4.2 * np.sin(a), z), (2.4, 2.2, 1.0), 0, 980 + i) for i, (a, z) in enumerate(((2.6, -15.8), (2.1, -14.7), (1.6, -13.5), (1.2, -12.2), (1.45, -10.9)))]

def gems(k):
    rng = np.random.default_rng(14); spots = [(T[0] + 15.5 * np.cos(a), T[1] + 13.0 * np.sin(a), z, s) for a, z, s in ((.4, -17.5, 1.7), (1.3, -12.5, 1.4), (2.3, -18.6, 1.6), (3.0, -9.0, 1.3), (3.9, -15.5, 1.5), (4.8, -18.8, 1.9), (5.6, -11.0, 1.4), (6.1, -5.5, 1.1), (1.9, -5.0, 1.0))] + [(-24, -45.5, -21, 1.0), (-38, -50, -20.5, 1.6), (-28, -52, -20.6, 1.3), (-32.5, -38, -12, .9), (-20, -25.2, -2.6, .9), (22, -47.6, -18.4, .7), (27, -54.8, -16.4, .7), (30.5, -41.4, -6.6, .8), (18.5, -31.6, -4.6, .8), (43, -53, -16.4, 1.4)]
    for i, (x, y, z, s) in enumerate(spots): crystal(k, (x, y, z), s, seed=20 + i, color=('#46d9ee', '#46d9ee', '#7d7bff', '#4ff0b8')[i % 4], n=6, power=1300, group=1 if i % 3 == 0 else 0)
    k.light('POINT', T + [0, 0, 5.5], 3800, '#6fb9cf', radius=1.2); k.light('POINT', T + [3, -4, -6.0], 3000, '#4fa9cc', radius=1.0); k.light('POINT', (-32, -47, -13.6), 1500, '#8da6ff', radius=.8); k.light('POINT', (36, -54.5, -10.5), 1100, '#ffc27a', radius=.8); k.light('POINT', (0, -19.5, 1.6), 260, '#ffc98a', radius=.4)

CAMS = [((0, -19.2, 1.4), (1.5, -42, -7.5), 18), ((11, -24.5, -17.5), (-3, -40, -11), 17), ((33.0, -52.6, -14.6), (39.6, -58.6, -14.8), 19), ((-27, -43, -18.6), (-36, -50, -16.6), 17)]
