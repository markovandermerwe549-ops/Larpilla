"""Larpilla Forest. The home map: a dusk clearing, a plywood fort, eleven giants to climb and one very old tree.

Routes, easiest first
  Ramp loop    clearing ramp -> fort walls -> Knuckle Tree deck -> log beam -> Post Tree
  Bridge ring  Post Tree -> Owl Tree -> Old Tree ring -> Lookout -> down the rope ladder
  Branch line  Owl -> Bent -> Cliff trees by leaping branch to branch, 3 to 4.5 m at a time
  Crown run    pegs and hand holds up the Old Tree to the crow's nest at 16 m
  Under road   waterfall -> cave -> tunnel -> up inside the hollow of the Old Tree
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from .. import props as P, nature as N
from ..ape_shape import noise3

POOL = np.array([17.0, 29.0]); FIRE = np.array([-1.5, -5.5]); OLD = np.array([0., 11.])
ss = lambda a, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(a, float) - lo) / (hi - lo), 0, 1))
STREAM = np.array([[17, 29], [12.5, 23.5], [8.5, 17.5], [8.2, 11], [9.5, 4.5], [8.5, -1.5], [4.5, -11.5], [-3, -15.5], [-13, -13.5], [-24, -16.5], [-36, -14]], float)
PATH = np.array([[0, -40], [0.5, -30], [-1.5, -20], [-1.5, -8], [-3, 0], [-7, 7], [-10.5, 14], [-10, 22]], float)
def seg_dist(x, y, pts):
    P_ = np.stack([np.ravel(x), np.ravel(y)], 1); d = np.full(len(P_), 1e9)
    for a, b in zip(pts[:-1], pts[1:]): v = b - a; t = np.clip(((P_ - a) @ v) / (v @ v), 0, 1); d = np.minimum(d, np.linalg.norm(P_ - a - t[:, None] * v, axis=1))
    return d.reshape(np.shape(x))
def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); r = np.hypot(x, y); z = N.fbm2(x, y, .055, 4, 1) * 4.2 + N.fbm2(x, y, .35, 2, 2) * .34; z += 4.6 * np.exp(-(((x + 27) / 9) ** 2 + ((y - 7) / 10) ** 2)) + 3.2 * np.exp(-(((x - 27) / 8) ** 2 + ((y + 3) / 9) ** 2))
    fl = 1 - ss(np.hypot(x - FIRE[0], y - FIRE[1]), 6.5, 12.5); z = z * (1 - fl) + .02 * fl; ot = 1 - ss(np.hypot(x - OLD[0], y - OLD[1]), 2.6, 6); z = z * (1 - ot) + .30 * ot; en = 1 - ss(np.hypot(x, (y + 38) * .7), 3, 9); z = z * (1 - en)
    s = seg_dist(x, y, STREAM); z = z - (1 - ss(s, .7, 3.0)) * (1.15 + z * .72); p = np.hypot(x - POOL[0], y - POOL[1]); z = z * ss(p, 3.6, 6.4) - 1.75 * (1 - ss(p, 2.6, 5.4)); pt = seg_dist(x, y, PATH); z = z - .07 * (1 - ss(pt, .5, 1.5)); return z + 2.6 * ss(r, 36, 43)

def build():
    k = Kit('Forest', LAYERS['nature']); k.flags.update(atlas='nature', pulse='fire', probe_step=(3.6, 3.6, 2.8), probe_floor=-5., probe_top=19., lm_res=4096, sky=('#6f8fa8', .85), sky_top='#33668f', sky_low='#e9b48c', exposure=1.45, fog=('#8f98a4', .0095), fog_sun=('#f0a868', (.80, .42, -.36))); k.fol = N.Foliage(); T = N.Terrain(height, -46, 46, -46, 46, 1.3); k.terrain = T; Z = T.at
    ground(k, T); trees = plant(k, Z); decks(k, trees, Z); fort(k, Z); water(k, Z); caves(k, Z); rocks(k, Z); edge(k, Z); green(k, Z, trees); lights(k, trees, Z); return k

def ground(k, T):
    def paint(x, y, z, nz):
        l = np.full(len(x), 'grass', object); n = N.fbm2(x, y, .16, 3, 7); l[(n > .10)] = 'litter'; r = np.hypot(x, y); l[(nz < .80)] = 'rock'; l[(r > 33) & (n > -.12)] = 'moss'; l[seg_dist(x, y, PATH) < 1.25 + n] = 'dirt'; l[np.hypot(x - FIRE[0], y - FIRE[1]) < 5.6 + n * 5] = 'dirt'; l[seg_dist(x, y, STREAM) < 1.7] = 'boulder'; l[np.hypot(x - POOL[0], y - POOL[1]) < 5.4] = 'boulder'; return l
    def tint(V, Nn): g = .86 + .5 * N.fbm(V * [1, 1, 0], .22, 3, 11); w = ss(seg_dist(V[:, 0], V[:, 1], STREAM), .8, 3.0)[:, None]; return (np.ones((len(V), 3)) * g[:, None]) * (.62 + .38 * w)
    T.emit(k, paint, hole=lambda x, y: (np.hypot(x - OLD[0], y - OLD[1]) < 1.25) | ((np.abs(x) < 2.6) & (y < -38.2)), tint=tint)

def plant(k, Z):
    b = lambda x, y: (x, y, Z(x, y)); t = {}
    # name: (x, y, radius, height, branches[(height, yaw, length, rise, radius)])
    G = dict(old=(0, 11, 2.35, 19.5, [(6.6, 200, 5.0, .7, .46), (7.2, -20, 4.6, .8, .44), (10.6, 60, 4.8, 1.0, .40), (11.2, 170, 4.4, 1.0, .38), (12.6, -70, 4.4, 1.2, .36), (14.6, 20, 3.6, 1.2, .30), (15.2, 130, 3.4, 1.2, .28), (16.8, 250, 3.0, 1.2, .24)]),
             owl=(-11.5, 1.5, 1.12, 15.5, [(5.0, 100, 4.6, .5, .30), (6.2, 215, 4.4, .6, .30), (7.8, 60, 4.2, .9, .26), (9.8, 320, 3.8, 1.0, .24), (11.6, 150, 3.2, 1.0, .20)]),
             bent=(-16.5, 13.5, 1.0, 14.5, [(4.4, -75, 4.4, .3, .29), (5.8, 45, 4.4, .6, .28), (7.6, 190, 3.6, .8, .24), (9.4, 100, 3.6, 1.0, .22)]),
             cliff=(-7, 23.5, 1.05, 15.5, [(5.4, 205, 4.4, .4, .29), (6.8, 10, 4.8, .6, .30), (8.6, -80, 4.0, .8, .25), (10.6, 120, 3.4, 1.0, .22)]),
             fern=(8, 25, .92, 13.5, [(5.2, 175, 4.6, .5, .28), (6.6, -60, 4.4, .6, .27), (8.4, 60, 3.4, .9, .22)]),
             look=(15.5, 11, 1.15, 16.5, [(5.6, 110, 4.6, .5, .30), (7.0, 230, 4.2, .6, .28), (8.8, -50, 4.4, .8, .27), (10.8, 20, 3.6, 1.0, .23), (12.4, 160, 3.0, 1.0, .19)]),
             knuckle=(12.5, -6, 1.05, 14.5, [(4.0, 80, 4.4, .5, .29), (5.6, 200, 4.4, .5, .28), (7.2, -20, 4.0, .8, .25), (9.0, 110, 3.4, 1.0, .21)]),
             post=(3.5, -20.5, .95, 13.5, [(4.4, 25, 4.2, .4, .27), (5.8, 160, 4.4, .6, .27), (7.4, -90, 3.4, .8, .22)]),
             south=(-10, -17.5, 1.05, 15.0, [(4.8, 20, 4.6, .3, .29), (6.4, 120, 4.6, .6, .28), (8.2, 230, 3.8, .9, .24), (10.0, -30, 3.2, 1.0, .20)]),
             moon=(-22.5, -4.5, 1.0, 14.0, [(4.6, 40, 4.6, .4, .29), (6.2, -60, 4.2, .6, .27), (8.0, 100, 3.8, .9, .23)]),
             east=(24.5, -14, .98, 13.5, [(4.4, 145, 4.6, .4, .28), (6.4, 60, 3.8, .7, .25), (8.2, 210, 3.4, .9, .21)]),
             high=(27, 17, .95, 13.0, [(4.6, 215, 4.6, .4, .28), (6.4, 110, 3.8, .7, .24), (8.0, -60, 3.2, .9, .20)]))
    for i, (n, (x, y, r, h, br)) in enumerate(G.items()):
        hol = [((x, y, -1.2), (x, y, 5.2), 1.12, .95), ((x, y + 1.0, 1.05), (x, y + 3.6, 1.0), .82, .95)] if n == 'old' else None; t[n] = N.tree(k, b(x, y), r, h, br, roots=8 if n == 'old' else 6, seed=40 + i, tris=5200 if n == 'old' else 2100, hollow=hol, top=.38 if n == 'old' else .32)
    slim = [(-5.5, -11, .27, 9), (6.5, -13.5, .25, 8.5), (-16, -10.5, .29, 10), (-17, 4.5, .26, 9), (-22.5, 9.5, .28, 9.5), (-13, 20, .30, 10), (.5, 26.5, .27, 9), (3.2, 20.5, .24, 8), (12.5, 16, .27, 9.5), (20.5, 5.5, .28, 9), (19, -9, .26, 9), (18.5, -20, .29, 10), (9.5, -26, .30, 10), (-4, -27.5, .28, 9.5), (-18, -24, .27, 9), (-29, 18, .28, 9), (30, 4, .29, 9.5), (22, 23, .26, 9)]
    for i, (x, y, r, h) in enumerate(slim): rng = np.random.default_rng(300 + i); y0 = rng.uniform(0, 360); t[f'slim{i}'] = N.tree(k, b(x, y), r, h, [(h * .52, y0, 1.9, .6, .10), (h * .68, y0 + 140, 1.7, .7, .09), (h * .82, y0 + 250, 1.3, .6, .07)], roots=4, seed=300 + i, tris=430, mat='bark_pale' if i % 3 == 0 else 'bark', lean=(rng.uniform(-.6, .6), rng.uniform(-.6, .6)), top=.40, res=.05)
    return t

def decks(k, t, Z):
    top = lambda T, z: T['base'][2] + z
    N.platform(k, t['knuckle'], 3.3, 2.5, rail=[0, 1, 6], seed=1); N.platform(k, t['post'], 4.3, 2.2, rail=[2, 3], seed=2); N.platform(k, t['south'], 5.4, 2.4, rail=[4, 5], seed=3); N.platform(k, t['owl'], 5.9, 2.5, rail=[3, 4, 5], seed=4, skip=[2]); N.platform(k, t['old'], 8.2, 4.0, sides=12, rail=[2, 3, 8, 9], seed=5); N.platform(k, t['look'], 7.6, 2.6, rail=[0, 7], seed=6, skip=[1]); N.platform(k, t['bent'], 7.0, 2.3, rail=[3, 4], seed=7, skip=[1]); N.platform(k, t['cliff'], 8.2, 2.3, rail=[1, 2], seed=8, skip=[7]); N.platform(k, t['old'], 15.9, 2.35, sides=10, rail=[0, 2, 4, 6], seed=9, tint='#e9d9b8', skip=[8, 9]); N.platform(k, t['moon'], 4.2, 2.0, rail=[4], seed=10, skip=[2])
    def edge_pt(T, z, R, toward): c = T['at'](top(T, z)); d = unit((np.array(toward[:2]) - c[:2])); return np.array([*(c[:2] + d * (R - .12)), top(T, z) - .02])
    def link(a, za, Ra, b, zb, Rb, **kw): N.bridge(k, edge_pt(t[a], za, Ra, t[b]['base']), edge_pt(t[b], zb, Rb, t[a]['base']), **kw)
    link('south', 5.4, 2.4, 'owl', 5.9, 2.5, sag=1.3, seed=1, broken=(14, 15, 27)); link('owl', 5.9, 2.5, 'old', 8.2, 4.0, sag=.5, seed=2); link('old', 8.2, 4.0, 'look', 7.6, 2.6, sag=.8, seed=3, broken=(9, 10)); link('bent', 7.0, 2.3, 'cliff', 8.2, 2.3, sag=.8, seed=4, broken=(12, 20, 21))
    # log beam from the Knuckle deck to the Post deck, and rope swings where a jump alone is too far
    a, b = edge_pt(t['knuckle'], 3.3, 2.3, t['post']['base']), edge_pt(t['post'], 4.3, 2.0, t['knuckle']['base']); k.tube(N.curve(a - [0, 0, .12], b - [0, 0, .12], .25, 7), np.linspace(.27, .21, 7), 'bark', 10, csides=8)
    for n, i, L in (('knuckle', 0, 3.0), ('moon', 0, 3.2), ('fern', 1, 3.4), ('east', 0, 3.1), ('high', 0, 3.2)): q = t[n]['tips'][min(i * 2, len(t[n]['tips']) - 1)]; q = q + (t[n]['base'] * [1, 1, 0] + [0, 0, q[2]] - q) * .18; k.mark('ropeswing', q, length=L)
    # ways up
    N.pegs(k, t['owl'], .7, 5.2, -60, 170, seed=1); N.pegs(k, t['look'], .7, 6.9, 200, 230, seed=2); N.pegs(k, t['bent'], .7, 6.3, -120, 200, seed=3); N.pegs(k, t['old'], 9.0, 15.4, 40, 292, step=.62, out=.62, seed=4); N.pegs(k, t['cliff'], .8, 7.5, 90, 250, seed=5); N.pegs(k, t['moon'], .7, 3.6, 0, 120, seed=6)
    c = t['south']['at'](top(t['south'], 5.4)); N.ladder(k, c + [2.45, .3, 0], [c[0] + 2.6, c[1] + .5, Z(c[0] + 2.6, c[1] + .5) + .1]); c = t['old']['at'](top(t['old'], 8.2)); N.ladder(k, [c[0] - 2.4, c[1] - 3.35, top(t['old'], 8.2)], [c[0] - 2.5, c[1] - 3.6, Z(c[0] - 2.5, c[1] - 3.6) + .1])
    # ramp from the clearing to the Knuckle deck
    a = np.array([4.6, -7.4, Z(4.6, -7.4) - .05]); b = edge_pt(t['knuckle'], 3.3, 2.5, (0, -7.2)); n = 15
    for i in range(n): p, q = a + (b - a) * i / n, a + (b - a) * (i + .93) / n; m = (p + q) / 2; k.box(m, (np.linalg.norm(q - p), 1.35, .07), 'weathered', R=rot(ry=-np.degrees(np.arctan2(b[2] - a[2], np.hypot(*(b - a)[:2])))) if abs(b[1] - a[1]) < .1 else np.stack([unit(b - a), unit(np.cross([0, 0, 1], b - a)), unit(np.cross(b - a, np.cross([0, 0, 1], b - a)))], 1), lm=.7, collide=False)
    s = unit(np.cross([0, 0, 1], b - a)) * .67; k.collider([a - s, b - s, b + s, a + s, a - s - [0, 0, .1], b - s - [0, 0, .1], b + s - [0, 0, .1], a + s - [0, 0, .1]], [[0, 1, 2], [0, 2, 3], [4, 6, 5], [4, 7, 6], [0, 4, 5], [0, 5, 1], [2, 6, 7], [2, 7, 3]], 'Wood')
    for f in (.35, .72): p = a + (b - a) * f; [k.box((p[0] + s[0] * sg * .9, p[1] + s[1] * sg * .9, (p[2] + Z(p[0], p[1])) / 2 - .1), (.13, .13, p[2] - Z(p[0], p[1]) + .1), 'planks', tint='#7d6242', lm=.5) for sg in (-1, 1)]
    # treehouse on the Lookout and a hut on the Owl deck
    for n, z, w, col in (('look', 7.6, 2.5, '#17a596'), ('owl', 5.9, 2.3, '#8f1d2a')): treehouse(k, t[n], z, w, col)
    c = t['old']['at'](top(t['old'], 15.9)); k.mark('crown', c + [1.5, 0, .6]); P.banner(k, c + [-1.6, -1.6, 3.0], 1.0, 1.2, '#e9b51b', yaw=45); k.tube([c + [-1.6, -1.6, 0], c + [-1.6, -1.6, 3.1]], .05, 'planks', 6, tint='#7a5a3a', lm=.3); P.sign(k, 'crown', c + [0, -1.75, 1.0], (.8, .8), tilt=3)

def treehouse(k, T, z, w, col):
    """Half-open shack hugging the trunk: a roof to stand on, a window to dive through."""
    z0 = T['base'][2] + z; c = T['at'](z0); a = np.arctan2(-c[1], -c[0]) + np.pi; R = rot(rz=np.degrees(a) - 90); f = lambda x, y, h: np.array([c[0], c[1], z0]) + R @ np.array([x, y, h]); D = 2.35; r = T['r'](z0) + .15
    for i in range(6): y = r + .1 + i * .30; [k.box(f(s * w / 2, y, .95), (.05, .285, 1.9 - .02 * i), 'weathered', R=R, tint='#d5b98e', lm=.6, collide=False) for s in (-1, 1)]
    for s in (-1, 1): k.collider(np.array([f(s * w / 2 + e, y, h) for e in (-.03, .03) for y in (r, r + 1.75) for h in (0, 1.9)]), [[0, 1, 3], [0, 3, 2], [4, 6, 7], [4, 7, 5], [0, 4, 5], [0, 5, 1], [2, 3, 7], [2, 7, 6], [1, 5, 7], [1, 7, 3]], 'Wood')
    for x, ww in ((-w * .36, w * .28), (w * .36, w * .28)): k.box(f(x, r + 1.78, .95), (ww, .06, 1.9), 'plywood', R=R, tint='#e6cfa4', lm=.7)
    k.box(f(0, r + 1.78, .32), (w * .44, .06, .64), 'plywood', R=R, tint='#e6cfa4', lm=.6); k.box(f(0, r + 1.78, 1.72), (w * .44, .06, .36), 'plywood', R=R, tint='#e6cfa4', lm=.6); k.box(f(0, r + .98, 2.06), (w + .5, 2.35, .10), 'plywood', R=R @ rot(rx=-9), tint='#b99b6c', lm=.8, bevel=.015)
    for i in range(-2, 3): k.box(f(i * w * .22, r + .98, 2.14), (.07, 2.4, .05), 'planks', R=R @ rot(rx=-9), tint='#6f5434', lm=.3, collide=False)
    P.lantern(k, f(w / 2 - .25, r + 1.45, 1.66), power=50); P.banner(k, f(-w * .36, r + 1.86, 1.8), .55, .85, col, yaw=np.degrees(a) + 90 + 180)

def fort(k, Z):
    """Fort Plywood: the social stage, and the best place in the forest to hold off a chase."""
    c = np.array([-7.6, -8.6, 0]); z = .02; W, D = 5.6, 4.4; f = lambda x, y, h=0: c + [x, y, z + h]
    for i in range(int(W / .31)): k.box(f(-W / 2 + .155 + i * .31, 0, .35), (.295, D, .07), 'weathered', tint='#d9c8a6', lm=.7, collide=False)
    k.collider([[*(f(x, y, h))] for x in (-W / 2, W / 2) for y in (-D / 2, D / 2) for h in (0, .385)], [[1, 5, 7], [1, 7, 3], [0, 4, 5], [0, 5, 1], [2, 3, 7], [2, 7, 6], [0, 1, 3], [0, 3, 2], [4, 6, 7], [4, 7, 5]], 'Wood'); [k.box(f(0, s * D / 2, .17), (W, .05, .34), 'planks', tint='#7d6242', lm=.4, collide=False) for s in (-1, 1)]; [k.box(f(s * W / 2, 0, .17), (.05, D, .34), 'planks', tint='#7d6242', lm=.4, collide=False) for s in (-1, 1)]
    for x in (-W / 2, W / 2):  # two cardboard-clad towers you can stand on
        k.box(f(x, D / 2 - .6, 1.35), (1.5, 1.4, 2.0), 'plywood', tint='#e6cfa4', bevel=.02, lm=.9); k.box(f(x, D / 2 - .6, 2.38), (1.75, 1.65, .10), 'planks', tint='#a98a5e', lm=.7)
        for i, (a, b) in enumerate(((-.72, -.68), (0, -.68), (.72, -.68), (-.72, .68), (0, .68), (.72, .68), (-.76, 0), (.76, 0))): k.box(f(x + a, D / 2 - .6 + b, 2.62), (.34 if abs(b) > .1 else .12, .12 if abs(b) > .1 else .34, .40), 'cardboard', lm=.4, bevel=.01)
        k.tube([f(x, D / 2 - .6, 2.4), f(x, D / 2 - .6, 4.7)], .045, 'planks', 6, tint='#7a5a3a', lm=.3); P.banner(k, f(x + .02, D / 2 - .62, 4.6), .75, 1.0, '#17a596' if x < 0 else '#8f1d2a', yaw=20)
    k.box(f(0, D / 2 - .10, 1.10), (W - 1.5, .10, 1.45), 'cardboard', lm=.9)
    for i in range(6): k.box(f(-W / 2 + 1.15 + i * .66, D / 2 - .10, 1.96), (.36, .11, .30), 'cardboard', lm=.4)
    P.sign(k, 'larp', f(-.95, D / 2 - .18, 1.18), (1.0, 1.0), tilt=-3); P.sign(k, 'crown', f(.95, D / 2 - .18, 1.18), (.9, .9), tilt=4); k.box(f(0, D / 2 - .95, .72), (1.0, .85, .66), 'cardboard', bevel=.012); k.box(f(0, D / 2 - .55, 1.4), (1.1, .13, 1.5), 'cardboard', bevel=.012); k.box(f(0, D / 2 - .98, 1.09), (.8, .7, .07), 'fabric', tint='#8f1d2a', lm=.5)
    k.box(f(0, -D / 2 - .32, .12), (1.7, .6, .24), 'planks', tint='#b5976a', lm=.6); k.box(f(W / 2 + 1.25, -.7, .30), (2.4, 1.1, .08), 'plywood', R=rot(ry=16), tint='#d9c39a', lm=.7)
    P.lantern(k, f(-W / 2 + .9, -D / 2 + .1, 1.5), power=55); P.lantern(k, f(W / 2 - .9, -D / 2 + .1, 1.5), power=55); [k.tube([f(s * (W / 2 - .9), -D / 2 + .1, .38), f(s * (W / 2 - .9), -D / 2 + .1, 1.75)], .04, 'planks', 6, tint='#7a5a3a', lm=.3) for s in (-1, 1)]
    # fire ring with log seats
    fx, fy = FIRE; rng = np.random.default_rng(5)
    for i in range(11): a = i * 2 * np.pi / 11; N.rock(k, (fx + .82 * np.cos(a), fy + .82 * np.sin(a), .10), (.42, .36, .34), seed=700 + i, tris=60, moss=.1, lm=.3)
    for i in range(6): a = i * 1.05; k.tube([(fx + .50 * np.cos(a), fy + .50 * np.sin(a), .06), (fx - .06 * np.cos(a), fy - .06 * np.sin(a), .52)], [.075, .055], 'bark', 7, tint='#4a3a30', lm=.3)
    for i in range(4): a = .5 + i * 1.35; p = np.array([fx + 2.7 * np.cos(a), fy + 2.7 * np.sin(a), .22]); d = np.array([-np.sin(a), np.cos(a), 0]); k.tube([p - d * .85, p - d * .3, p + d * .3, p + d * .85], [.21, .23, .22, .20], 'bark', 10, csides=8, lm=.6)
    k.mark('campfire', (fx, fy, .15)); k.light('POINT', (fx, fy, .85), 230, '#ff9a3c', group=1, radius=.35); k.mark('board', f(W / 2 + .2, D / 2 + 1.6, 1.2), 25); k.mark('computer', f(-1.55, D / 2 - .62, .385), 180)

def water(k, Z):
    """Water is its own mesh with its own shader; here we lay out the pool, the stream and the fall."""
    c = np.array([*POOL, -.62]); a = np.linspace(0, 2 * np.pi, 25)[:-1]; V = [c]; F = []; R = 5.6; V += [c + [R * np.cos(x), R * np.sin(x), 0] for x in a]; F = [[0, 1 + i, 1 + (i + 1) % 24] for i in range(24)]; k.flags.setdefault('water', []).append(('pool', np.array(V), np.array(F), np.array(V)[:, :2] * .3))
    P_ = np.vstack([np.linspace(a_, b_, 5)[:-1] for a_, b_ in zip(STREAM[:-1], STREAM[1:])] + [STREAM[-1:]]); T = unit(np.gradient(P_, axis=0)); S = np.c_[-T[:, 1], T[:, 0]]; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P_, axis=0), axis=1))]; zz = np.interp(L, [0, 8, L[-1]], [-.62, -.60, -.74]); V = np.vstack([np.c_[P_ - S * 1.9, zz], np.c_[P_ + S * 1.9, zz]]); n = len(P_); F = np.array([q for i in range(n - 1) for q in ([i, i + 1, n + i + 1], [i, n + i + 1, n + i])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F[fn[:, 2] < 0] = F[fn[:, 2] < 0][:, ::-1]; k.flags['water'].append(('stream', V, F, np.r_[np.c_[np.zeros(n), L], np.c_[np.ones(n) * 1.2, L]] * [1, .3])); k.mark('watervolume', (*POOL, -.62), r=5.4, depth=1.2); [k.mark('watervolume', (*p, -.62), r=1.8, depth=.7) for p in P_[4::3]]
    k.mark('waterfall', (16.6, 32.9, 10.6), w=3.6, h=11.3)

def caves(k, Z):
    """Behind the fall: a cavern, then a tunnel that climbs back up inside the Old Tree."""
    pts = np.array([[17, 32.4, .55], [16.2, 36.0, .2], [12.5, 38.6, -.8], [7.5, 36.5, -2.4], [3.8, 31.0, -3.7], [1.2, 25.0, -4.3], [.2, 18.5, -4.2], [0, 13.0, -3.6], [0, 11.0, -2.8], [0, 11.0, .6]]); R = np.array([1.75, 2.5, 2.7, 1.9, 1.5, 1.45, 1.4, 1.35, 1.2, 1.15]); T_, m, V = [], 14, []; s = np.linspace(0, len(pts) - 1, 46); P_ = np.stack([np.interp(s, range(len(pts)), pts[:, i]) for i in range(3)], 1)
    for _ in range(3): P_[1:-1] = P_[1:-1] * .5 + (P_[:-2] + P_[2:]) * .25
    r = np.interp(s, range(len(R)), R); T_ = unit(np.gradient(P_, axis=0)); rng = np.random.default_rng(12); u = np.array([1., 0, 0]); a = np.linspace(0, 2 * np.pi, m + 1)[:-1]
    for i in range(len(P_)):
        u = unit(u - T_[i] * (u @ T_[i])); w = np.cross(T_[i], u); d = np.outer(np.cos(a), u) + np.outer(np.sin(a), w); q = P_[i] + d * r[i]; q = q + d * (N.fbm(q, .9, 3, 6) * .75)[:, None]; fl = P_[i][2] - r[i] * .62; q[:, 2] = np.where((q[:, 2] < fl) & (abs(T_[i][2]) < .8), fl + (q[:, 2] - fl) * .15, q[:, 2]); V.append(q)
    V = np.vstack(V); n = len(P_); F = np.array([q for i in range(n - 1) for j in range(m) for q in ([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m], [i * m + j, (i + 1) * m + (j + 1) % m, (i + 1) * m + j])]); c = V[F].mean(1); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); inside = P_[np.linalg.norm(c[:, None] - P_[None], axis=2).argmin(1)] - c
    if ((fn * inside).sum(1) > 0).mean() < .5: F = F[:, ::-1]
    k.raw(V, F, 'cave', smooth=True, tint='#b9b2a6', lm=.8); [N.rock(k, c, z, seed=940 + i, tris=130, mat='boulder', lm=.6) for i, (c, z) in enumerate((((18.7, 33.7, 2.7), (2.6, 1.7, 2.0)), ((19.5, 33.5, 1.2), (1.5, 1.6, 2.2)), ((14.9, 34.0, 2.6), (1.8, 1.5, 1.8)), ((17.2, 34.2, 3.35), (4.2, 1.7, 1.9))))]
    for i, (x, y, z, s_) in enumerate(((14.4, 37.6, .1, .8), (11.2, 40.0, -.6, 1.0), (13.6, 40.6, -.4, .7), (6.0, 35.2, -3.0, .55), (2.2, 28.6, -4.9, .6), (.9, 21.0, -5.0, .5), (16.6, 38.4, .2, .5), (4.9, 33.6, -4.0, .6), (-.7, 24.2, -5.1, .45), (.8, 16.4, -4.9, .55))): crystal(k, (x, y, z), s_, seed=i, color=('#58e0f0', '#8a7bff')[i % 2])
    for i in range(6): ang = i * 1.05; p = np.array([1.0 * np.cos(ang), 11 + 1.0 * np.sin(ang), -2.6 + i * .62]); k.box(p, (.75, .5, .12), 'weathered', R=rot(rz=np.degrees(ang) + 90), bevel=.015, lm=.4)
    P.lantern(k, (.72, 11.9, -1.9), power=85); P.lantern(k, (-.70, 10.6, .9), power=70); P.lantern(k, (.55, 11.6, 3.4), power=60); P.lantern(k, (12.9, 38.6, .9), power=150, color='#ffd27a'); P.lantern(k, (2.9, 28.9, -2.95), power=80); P.lantern(k, (.35, 19.4, -3.35), power=75)
    k.box((12.6, 39.2, -1.35), (1.0, .8, .35), 'planks', tint='#a9824f', bevel=.02); k.mark('secret', (12.6, 39.2, -.95), item='golden_banana')

def crystal(k, c, s=1., seed=0, color='#58e0f0', n=5, power=None, group=0):
    rng = np.random.default_rng(900 + seed); c = np.array(c, float)
    for i in range(n): d = unit([rng.uniform(-.7, .7), rng.uniform(-.7, .7), 1]); L = s * rng.uniform(.5, 1.25); r = L * rng.uniform(.13, .20); k.tube([c - d * .1, c + d * L * .72, c + d * L], [r, r * .92, r * .06], 'crystal', 6, tint=color, emit=1.1, group=group, lm=.4, caps=False)
    k.light('POINT', c + [0, 0, s * .8], (power or 120) * s, color, group=group, radius=.2)

def rocks(k, Z):
    rng = np.random.default_rng(21); R = [(23.5, -3.5, 5.6, 4.6, 5.4, .86), (27.5, -6.5, 4.2, 4.0, 4.0, .8), (20.0, -1.5, 2.8, 2.4, 2.2, .7), (-26.5, 4.5, 5.0, 4.4, 4.6, .85), (-23.6, 8.0, 3.0, 2.6, 2.6, .7), (-29.0, 9.5, 4.0, 4.0, 6.2, .85), (11.5, 28.5, 3.2, 2.6, 2.6, .8), (22.4, 27.5, 3.6, 3.0, 3.4, .8), (13.2, 32.6, 3.0, 2.4, 5.2, .8), (20.4, 32.8, 2.8, 2.6, 5.6, .8), (17.4, 34.7, 5.0, 2.6, 3.0, 0), (15.0, 34.4, 3.0, 2.4, 3.6, 0), (-19, -18.5, 3.4, 2.8, 2.6, .8), (14, -17, 3.0, 2.6, 2.0, .8), (-2.8, 29.5, 3.4, 2.8, 3.6, .8), (6.5, 7.0, 1.7, 1.4, 1.0, .7), (10.6, 1.0, 1.6, 1.5, 1.1, .7), (1.6, -13.2, 1.9, 1.6, 1.2, .7), (-7.8, -13.4, 1.8, 1.5, 1.1, .7), (-31, -8, 3.6, 3.2, 3.0, .8), (30, 11, 3.2, 3.0, 2.8, .8)]
    for i, (x, y, w, d, h, fl) in enumerate(R): N.rock(k, (x, y, Z(x, y) + h * .28 if fl else 3.9), (w, d, h), seed=60 + i, tris=int(np.clip(120 * w, 180, 620)), flat=fl, mat='boulder' if i % 3 else 'rock', lm=.8)
    for i in range(46):
        a, r = rng.uniform(0, 6.28), rng.uniform(9, 33); x, y = r * np.cos(a), r * np.sin(a); s = rng.uniform(.25, .7)
        if seg_dist(x, y, PATH) > 1.6: N.rock(k, (x, y, Z(x, y) + s * .12), (s * 1.3, s, s * .8), seed=200 + i, tris=44, lm=.35)
    for i, (u, off) in enumerate(((.18, 0), (.30, .3), (.42, -.2), (.55, .1), (.68, .2))): j = u * (len(STREAM) - 1); q = STREAM[int(j)] + (STREAM[int(j) + 1] - STREAM[int(j)]) * (j % 1); [N.rock(k, (q[0] + e * .95 + off, q[1] + e * .5, -.55), (1.0, .9, .62), seed=500 + i * 3 + int(e), tris=90, flat=.55, lm=.4, moss=.5) for e in (-1, 0, 1)]

def edge(k, Z):
    """Cliff ring. Leans inward at the top so the forest has a horizon and players keep to it."""
    n, m = 96, 9; a = np.linspace(0, 2 * np.pi, n + 1)[:-1]; V = []; h = 9.5 + 3.2 * np.sin(a * 3 + 1) + 2.0 * np.sin(a * 7) + 4.2 * np.exp(-((a - 1.10) / .30) ** 2)
    for j in range(m): t = j / (m - 1); r = 40.5 + 1.6 * np.sin(a * 5 + 2) - 2.2 * t ** 2 * 1.3 + np.where(np.abs(a - 1.10) < .40, -5.2 * np.cos((a - 1.10) / .40 * np.pi / 2), 0); z = -1.8 + (h + 1.8) * t; p = np.c_[r * np.cos(a), r * np.sin(a), z]; d = np.c_[np.cos(a), np.sin(a), np.zeros(n)]; V.append(p + d * (N.fbm(p, .16, 4, 31) * 4.4)[:, None] + d * ((np.floor(t * 4.99) % 2) * .5)); 
    V = np.vstack(V); F = np.array([q for j in range(m - 1) for i in range(n) for q in ([j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n], [j * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n])]); c = V[F].mean(1); ent = (np.abs(c[:, 0]) < 2.9) & (c[:, 1] < -30) & (c[:, 2] < 4.2); fall = (np.hypot(c[:, 0] - 17, c[:, 2] - .7) < 2.1) & (c[:, 1] > 28); F = F[~(ent | fall)]; band = .80 + .34 * np.sin(V[:, 2] * 1.7 + N.fbm(V, .12, 2, 4) * 6) * .5 + N.fbm(V, .22, 3, 14) * .7; col = np.ones((len(V), 3)) * np.clip(band, .45, 1.3)[:, None]; g = np.clip(N.fbm(V, .3, 3, 8) * 2 + .15 - np.clip(V[:, 2] - 6, 0, 9) * .02, 0, 1)[:, None] * .7; col = col * (1 - g) + lin('#7f8f45') * g; pick = N.fbm(V[F].mean(1), .20, 3, 40) > .02; k.raw(V, F[pick], 'rock', tint=col, smooth=True, lm=.45, scale=2.4, N=N.smooth_normals(V, F)); k.raw(V, F[~pick], 'boulder', tint=col, smooth=True, lm=.45, scale=2.2, N=N.smooth_normals(V, F))
    k.fence(0, 0, 0, 0, -6, 45, ring=(0, 0, 42.6))
    # rim of dark firs beyond the cliff, seen only against the sky
    rng = np.random.default_rng(3)
    for i in range(64): x = i * 2 * np.pi / 64 + rng.uniform(-.04, .04); r = 41.5 + rng.uniform(0, 5); H = rng.uniform(6, 11); zz = np.interp(x % (2 * np.pi), a, h, period=2 * np.pi) - 1.2; [k.fol.add(*cone_tree((r * np.cos(x), r * np.sin(x), zz + H * f), H * w, H * .42, 7), lin('#2f4a3a') * rng.uniform(.7, 1.1), 0.04, rng.random()) for f, w in ((.12, .30), (.36, .23), (.60, .15))]
    # entrance portal from the Den: the bunker mouth, half swallowed by the hill
    for s in (-1, 1): k.box((s * 2.75, -38.2, 1.9), (.9, 1.4, 4.2), 'concrete', tint='#9da39b', bevel=.05); k.box((s * 4.3, -37.6, 1.2), (2.6, 1.0, 3.2), 'concrete', R=rot(rz=-s * 28), tint='#8f9690', bevel=.05)
    k.box((0, -38.2, 4.15), (6.4, 1.5, 1.0), 'concrete', tint='#9da39b', bevel=.05); k.box((0, -37.42, 4.1), (4.4, .06, .34), 'concrete', tint='#e9b51b', lm=.5); k.mark('gate', (0, -38.0, 0), 180, map='Den', w=4.6, h=3.6, at=(0, -38, 0)); [k.tube(N.curve((s * 2.4, -37.4, 4.4), (s * (2.6 + i * .25), -37.2, .4 + i * .5), 0, 5, .08, rng), .05 - .008 * i, 'bark', 6, csides=5, lm=.3) for s in (-1, 1) for i in range(3)]
    k.mark('entry', (0, -35.5, .8), 0); [k.mark('spawn', (x, y, Z(x, y) + .8), np.degrees(np.arctan2(-(FIRE[0] - x), FIRE[1] - y)) * -1) for x, y in ((-4, -2.5), (1.5, -2.2), (2.5, -6.5), (-1.5, -10), (-4.5, -4.8), (.5, -9))]
def cone_tree(c, r, h, n): a = np.linspace(0, 2 * np.pi, n + 1)[:-1]; V = np.vstack([np.c_[r * np.cos(a), r * np.sin(a), np.zeros(n)], [[0, 0, h]]]) + np.array(c); F = np.array([[i, (i + 1) % n, n] for i in range(n)]); return V, F, unit(np.vstack([np.c_[np.cos(a), np.sin(a), np.full(n, .5)], [[0, 0, 1]]]))

def green(k, Z, t):
    rng = np.random.default_rng(77); f = k.fol
    pal = ('#6f9038', '#86a13f', '#4f7a3a', '#9a9a3c'); gold = ('#b08f36', '#a8963a', '#86a13f')
    for i_, (n, T) in enumerate(t.items()):
        big = not n.startswith('slim'); tips = T['tips']; top = T['at'](T['base'][2] + T['h']); pl = gold if i_ % 5 == 2 else pal; S_ = 1.0 if big else .56
        for p in tips:
            c = T['at'](p[2]); v = (p - c) * [1, 1, .3]
            for f_, dz in ((1.0, .30), (.80, .55), (1.12, .05)) if big else ((1.0, .15),): f.cluster(c + v * f_ + [rng.normal(0, .3), rng.normal(0, .3), dz + (p[2] - c[2]) * .7 * f_], rng, 1.45 * S_ * rng.uniform(.85, 1.15), 64 if big else 40, .34 if big else .25, pal=pl)
        for i in range(11 if big else 4): a = i * 2.4; q = (2.5 if big else .75) * np.sqrt((i + .5) / (11 if big else 4)); f.cluster(top + [q * np.cos(a), q * np.sin(a), (1.0 if big else .4) - q * .42], rng, 1.65 if big else .85, 70 if big else 40, .36 if big else .26, pal=pl)
    a, r = rng.uniform(0, 2 * np.pi, 9000), 36 * np.sqrt(rng.random(9000)); x, y = r * np.cos(a), r * np.sin(a)
    ok = (seg_dist(x, y, PATH) > 1.35) & (seg_dist(x, y, STREAM) > 2.3) & (np.hypot(x - FIRE[0], y - FIRE[1]) > 5.4) & (np.hypot(x - POOL[0], y - POOL[1]) > 5.8) & (np.hypot(x - OLD[0], y - OLD[1]) > 3.2) & (N.fbm2(x, y, .16, 3, 7) < .12) & (N.fbm2(x, y, .3, 2, 19) > -.12); x, y = x[ok][:2100], y[ok][:2100]; P_ = np.c_[x, y, height(x, y) - .02]
    f.grass(P_, rng, .36, blades=4)
    for i in range(120):
        a, r = rng.uniform(0, 6.28), rng.uniform(8, 35); x, y = r * np.cos(a), r * np.sin(a)
        if seg_dist(x, y, PATH) > 1.7 and seg_dist(x, y, STREAM) > 2.0 and np.hypot(x - FIRE[0], y - FIRE[1]) > 6.5: f.fern((x, y, Z(x, y)), rng, rng.uniform(.5, 1.0), 7, ('#4f7a33', '#688a3a')[i % 2])
    for x, y in ((-14, -4), (-20, 2), (18, 2), (6, -23), (-15, -21), (20, 20), (-12, 28), (4, 28), (-27, -14), (27, -9), (-6.5, 18), (10.5, -12.5)):  # bushes thick enough to hide in
        for j in range(5): a = j * 1.26; f.cluster((x + .85 * np.cos(a), y + .85 * np.sin(a), Z(x, y) + .55 + .25 * (j % 2)), rng, .82, 52, .24, pal=('#4a6d2f', '#5f8a34'), flat=.85)
        k.mark('hide', (x, y, Z(x, y) + .5))
    for i in range(34):  # mushrooms: small ones for charm, a few big enough to bounce on
        a, r = rng.uniform(0, 6.28), rng.uniform(9, 32); x, y = r * np.cos(a), r * np.sin(a); s = rng.uniform(.08, .2)
        if seg_dist(x, y, STREAM) > 2 and seg_dist(x, y, PATH) > 1.4: mushroom(k, (x, y, Z(x, y)), s, i)
    for x, y, s in ((-24.5, 13.5, .95), (21, -11.5, .85), (-4.5, 19.5, .8), (13.5, 20.5, .9), (-15, -7, .75)): mushroom(k, (x, y, Z(x, y)), s, 1, bounce=True)

def mushroom(k, c, s, i=0, bounce=False):
    c = np.array(c, float); col = ('#c9532f', '#d98a2b', '#b9a27a')[i % 3]; n = 10 if not bounce else 18; k.tube([c - [0, 0, .05], c + [0, 0, s * .75], c + [0, 0, s * 1.05]], [s * .20, s * .15, s * .20], 'fabric', 6 if not bounce else 10, tint='#e6dcc2', lm=.3, caps=False, collide=bounce)
    t = np.linspace(0, 1, 6); r = s * np.array([.12, .62, .74, .66, .40, .03]); z = s * np.array([.98, .92, 1.02, 1.20, 1.38, 1.45]); k.tube([c + [0, 0, q] for q in z], r, 'fabric', n, tint=col, lm=.5, caps=False, collide=bounce, surf='Rubber', csides=10)

def lights(k, t, Z):
    k.light('SUN', (0, 0, 40), 5.6, '#ffbe80', dir=(.80, .42, -.36), angle=.03)
    for n, z, a in (('knuckle', 3.3, 150), ('post', 4.3, 60), ('south', 5.4, 60), ('bent', 7.0, -60), ('cliff', 8.2, -90), ('moon', 4.2, 0), ('old', 8.2, -100), ('old', 8.2, 80), ('old', 15.9, -60)):
        T = t[n]; c = T['at'](T['base'][2] + z); r = T['r'](T['base'][2] + z) + .30; d = np.radians(a); p = np.array([c[0] + r * np.cos(d), c[1] + r * np.sin(d), T['base'][2] + z + 1.75]); k.box(p + [0, 0, .33], (.5, .05, .05), 'planks', R=rot(rz=a), tint='#6f5434', lm=.2, collide=False); P.lantern(k, p, power=30)
    for x, y in ((-2.9, -14), (1.6, -23), (-1.2, -31.5), (-5.6, 3.6), (-9.0, 11.0)): z = Z(x, y); k.tube([(x, y, z - .1), (x, y, z + 1.95)], .05, 'planks', 6, tint='#6f5434', lm=.3); k.box((x + .16, y, z + 1.9), (.42, .05, .05), 'planks', tint='#6f5434', lm=.2, collide=False); P.lantern(k, (x + .32, y, z + 1.62), power=45)
    k.light('AREA', (16.6, 31.5, 6), 160, '#9fd8e8', (3.5, 9), dir=(0, -1, -.1)); k.mark('ambience', (0, 0, 2), clip='forest'); k.mark('ambience', (*POOL, 1), clip='waterfall')
    for x, y, z in ((-14, -9, 9), (4, 2, 11), (-4, 17, 12), (18, -1, 10), (-20, 9, 10), (9, 15, 11)): k.mark('sunshaft', (x, y, z), h=11, w=1.8)
    k.mark('fireflies', (0, 0, 1.5), r=26, n=70); k.mark('leaves', (0, 0, 9), r=24)

CAMS = [((.6, -33, 2.0), (-1.5, 4, 4.6), 20), ((6.0, -14.5, 1.7), (-5.5, 2.5, 4.2), 19), ((-3.4, 5.4, 9.6), (15.5, 11.5, 7.6), 19), ((9.8, 19.0, 1.4), (17.5, 32, 4.4), 20), ((11.5, -8.5, 5.2), (-6, 2, 3.4), 20), ((-20, 20, 11), (4, 2, 4), 20),
        ((9.0, 36.6, -1.6), (15.5, 38.2, .2), 17), ((.2, 14.2, -3.4), (0, 10.6, .4), 16), ((9.0, 4.5, 9.4), (15.0, 10.0, 8.9), 24), ((2.0, 9.6, 17.6), (-6, -12, 6), 17)]
