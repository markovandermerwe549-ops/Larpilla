"""Larpilla Mountains. A bowl of snow with one great peak: climb it slowly, leave it very fast.

  Lodge road   gate -> ice tunnel -> lodge -> chairlift pylons, a jump line above the pines
  The Climb    broken cliff, ledges and a frozen fall with rock holds
  The Pipe     an ice half-pipe that corkscrews from the summit to the lake: 190 metres of it
  Blue Room    an ice cave under the peak with a back door halfway up
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from .. import props as P, nature as N
from .forest import crystal, cone_tree
ss = lambda a, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(a, float) - lo) / (hi - lo), 0, 1))
PEAK = np.array([62., -50.]); LODGE = np.array([26., -20.]); LAKE = np.array([33., -66.])
def height(x, y):
    x, y = np.asarray(x, float), np.asarray(y, float); r = np.hypot(x - PEAK[0], y - PEAK[1]); a = np.arctan2(y - PEAK[1], x - PEAK[0]); w = r * (1 + .13 * np.sin(a * 3 + .6) + .08 * np.sin(a * 5)); z = 34 * np.exp(-(w / 15.5) ** 1.55) + 6.5 * np.exp(-(w / 34) ** 2); z += N.fbm2(x, y, .05, 4, 51) * 6 + N.fbm2(x, y, .22, 3, 52) * 1.6 * np.clip(r / 14, .2, 1)
    for c, rad, h in ((LODGE, 10, 1.6), (LAKE, 12.5, -.7), (np.array([11., -5.]), 6.5, .0)): f = 1 - ss(np.hypot(x - c[0], y - c[1]), rad * .62, rad * 1.25); z = z * (1 - f) + h * f
    st = np.clip(1 - r / 27, 0, 1) ** .6; z = z + st * .95 * np.sin(z * 1.75 + N.fbm2(x, y, .10, 2, 53) * 7) + st * N.fbm2(x, y, .45, 3, 54) * 2.2; top = 1 - ss(r, 1.6, 4.2); z = z * (1 - top) + 38.6 * top; e = np.maximum(np.maximum(10.5 - x, x - 95), np.maximum(y + 6.5, -87 - y)); mouth = (1 - ss(np.hypot((x - 11.5) * .8, y), 2.2, 4.6)); return (z + 9.5 * ss(e, 0, 8)) * (1 - mouth) + .0 * mouth

def build():
    k = Kit('Mountains', LAYERS['nature']); k.flags.update(atlas='nature', pulse='fire', lm_res=2048, sky=('#9cc3e6', 1.0), sky_top='#3f79b4', sky_low='#d9ecf7', exposure=1.25, fog=('#b7d0e2', .0062), fog_sun=('#ffe3bd', (-.62, .50, -.45)), probe_step=(5.5, 5.5, 5.), probe_top=46.); k.fol = N.Foliage(); T = N.Terrain(height, 2, 101, -93, 4, 1.65); k.terrain = T; Z = T.at
    def paint(x, y, z, nz): n = N.fbm2(x, y, .12, 3, 60); l = np.full(len(x), 'snow', object); st = nz < .66 + n * .3; l[st] = 'rock'; l[st & (N.fbm2(x, y, .09, 3, 66) > .04)] = 'cave'; l[np.hypot(x - LAKE[0], y - LAKE[1]) < 9.2 + n * 5] = 'ice'; return l
    T.emit(k, paint, hole=lambda x, y: ((x < 10.4) & (x > 7.6) & (np.abs(y) < 1.7)) | cave_hole(x, y), tint=lambda V, Nn: np.ones((len(V), 3)) * (.92 + .75 * N.fbm(V, .09, 3, 12) + .30 * np.sin(V[:, 2] * 1.3) * (Nn[:, 2] < .7))[:, None], lm=.7)
    k.fence(-.8, 99.5, -91.5, 2.6, -8, 70); k.collider([(3.2, -91.5, 3.7), (3.2, 2.6, 3.7), (3.2, 2.6, 70), (3.2, -91.5, 70)], [[0, 1, 2], [0, 2, 3]], 'Default'); gate(k, Z); lodge(k, Z); climb(k, Z); pipe(k, Z); lift(k, Z); trees(k, Z); cave(k, Z); k.light('SUN', (0, 0, 60), 4.4, '#fff0d8', dir=(-.62, .50, -.45), angle=.02); k.mark('ambience', (*PEAK, 36), clip='wind'); k.mark('ambience', (*LODGE, 3), clip='mountain'); k.mark('snowfall', (45, -45, 18), r=30); return k
def cave_hole(x, y): return (np.hypot(x - 46.4, y + 43.0) < 1.7) | (np.hypot(x - 58.2, y + 62.4) < 1.7)

def gate(k, Z):
    """The cold store never had a back wall. Behind the shelves the ice starts."""
    n = 13; a = np.linspace(0, 2 * np.pi, n, endpoint=False); xs = np.linspace(0, 10.2, 9); V = []
    for i, x in enumerate(xs): r = np.array([1.42 + .5 * min(1, i / 5) + .22 * np.sin(q * 3 + i) * min(1, i / 2) for q in a]); z = 1.38 + r * np.sin(a); V.append(np.c_[np.full(n, x), r * np.cos(a), np.where(z < 0, z * .08, z)])
    F = [q for i in range(len(xs) - 1) for j in range(n) for q in ([i * n + j, (i + 1) * n + j, (i + 1) * n + (j + 1) % n], [i * n + j, (i + 1) * n + (j + 1) % n, i * n + (j + 1) % n])]; V = np.vstack(V); F = np.array(F); c = V[F].mean(1); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); inn = np.c_[np.zeros(len(c)), -c[:, 1], 1.4 - c[:, 2]]; F = F if ((fn * inn).sum(1) > 0).mean() > .5 else F[:, ::-1]; fl = V[F].mean(1)[:, 2] < .15; k.raw(V, F[~fl], 'ice', smooth=True, tint='#cfe8f6', lm=.8); k.raw(V, F[fl], 'snow', smooth=True, lm=.8); k.light('POINT', (5, 0, 2.2), 40, '#a9dcff', radius=.3)
    for i in range(9): q = i / 8 * np.pi; N.rock(k, (10.2, 2.5 * np.cos(q) * 1.05, 1.0 + 2.2 * np.sin(q)), (2.4, 2.0, 2.0), seed=1000 + i, tris=110, mat='rock', moss=0, tint='#c9d2da', lm=.5)
    k.mark('gate', (.3, 0, 0), -90, map='Den', w=2.8, h=2.8, at=(0, 0, 0)); k.mark('entry', (3.5, 0, .8), 90); [k.mark('spawn', (x, y, 2.65), 130) for x, y in ((25.0, -24.0), (27.4, -24.0), (26.2, -21.6), (24.6, -20.6))]
def lodge(k, Z):
    c = np.array([*LODGE, 1.6]); f = lambda x, y, h=0: c + [x, y, h]; W, D, H = 8.4, 6.2, 3.1
    k.box(f(0, 0, .12), (W + 3.0, D + 3.0, .26), 'weathered', tint='#d9c8a6'); [k.tube([f(-W / 2 - .3, s * D / 2, .42 + i * .40), f(W / 2 + .3, s * D / 2, .42 + i * .40)], .21, 'bark', 9, csides=8, tint='#b98f66', lm=.6) for i in range(7) for s in (1,)]
    for i in range(7):  # log walls with a door and two windows you can climb through
        z = .42 + i * .40; k.tube([f(-W / 2, -D / 2 - .3, z), f(-W / 2, D / 2 + .3, z)], .21, 'bark', 9, csides=8, tint='#b98f66', lm=.6)
        for a, b in (((-D / 2 - .3, D / 2 + .3),) if i in (0, 1, 5, 6) else ((-D / 2 - .3, -1.0), (1.0, D / 2 + .3))): k.tube([f(W / 2, a, z), f(W / 2, b, z)], .21, 'bark', 9, csides=8, tint='#b98f66', lm=.6)
        for a, b in (((-W / 2 - .3, -.9), (.9, W / 2 + .3)) if i < 6 else ((-W / 2 - .3, W / 2 + .3),)): k.tube([f(a, -D / 2, z), f(b, -D / 2, z)], .21, 'bark', 9, csides=8, tint='#b98f66', lm=.6)
    for s in (-1, 1): R = rot(rx=-s * 31); k.box(f(0, s * 1.95, H + 1.02), (W + 1.8, 4.9, .14), 'weathered', R=R, tint='#8f7a5c'); k.box(f(0, s * 1.95, H + 1.16) , (W + 2.0, 4.8, .22), 'snow', R=R, bevel=.08)
    for x in (-W / 2, W / 2): k.poly([f(x, -D / 2, H + .0), f(x, D / 2, H + .0), f(x, 0, H + 1.95)] if x > 0 else [f(x, D / 2, H + .0), f(x, -D / 2, H + .0), f(x, 0, H + 1.95)], 'weathered', tint='#b99b6c'); k.poly([f(x, D / 2, H), f(x, -D / 2, H), f(x, 0, H + 1.95)] if x > 0 else [f(x, -D / 2, H), f(x, D / 2, H), f(x, 0, H + 1.95)], 'weathered', tint='#b99b6c')
    [k.tube([f(x, -D / 2, H - .1), f(x, D / 2, H - .1)], .14, 'bark', 8, csides=7, tint='#a07c56', lm=.4) for x in (-2.4, 0, 2.4)]; k.box(f(0, 2.55, .95), (2.6, .8, 1.7), 'rock', tint='#b9b2a6', bevel=.05); k.box(f(0, 2.1, .72), (1.3, .3, .9), 'cave', tint='#3a2f2a', collide=False); k.box(f(0, 2.7, 3.6), (1.2, .9, 4.2), 'rock', tint='#b9b2a6', bevel=.05); k.light('POINT', f(0, 1.75, .75), 190, '#ff9440', group=1, radius=.25); [k.tube([f(-.35 + i * .3, 2.02, .42), f(-.1 + i * .16, 1.98, .92)], [.07, .05], 'bark', 6, tint='#ff8a3a', emit=1.6, group=1, collide=False, lm=.2) for i in range(3)]
    P.lantern(k, f(2.4, -.6, 2.6), power=90); P.lantern(k, f(-2.4, -.6, 2.6), power=90); P.lantern(k, f(1.3, -D / 2 - .7, 2.4), power=50); k.box(f(-2.6, .9, .62), (1.9, .9, .10), 'planks', tint='#a9824f'); [k.box(f(-2.6 + s * .8, .9, .42), (.1, .7, .36), 'planks', tint='#7d6242', lm=.3) for s in (-1, 1)]; k.box(f(2.7, .6, .55), (.95, 2.2, .55), 'fabric', tint='#8f1d2a', bevel=.09); k.box(f(3.15, .6, 1.0), (.22, 2.2, .6), 'fabric', tint='#8f1d2a', bevel=.08); P.banner(k, f(0, -D / 2 - .26, 3.15), 2.3, .8, '#17a596', point=False); P.sign(k, 'quest', f(-W / 2 + .3, .2, 1.8), (.8, .8), yaw=90); k.mark('board', f(-3.6, -D / 2 - 1.0, 1.4), 180); k.mark('hearth', f(0, 1.92, .40), 180); [P.crate(k, f(5.0, -1.8 + i * 1.0, .25), (.8, .8, .7), 7 * i) for i in range(3)]

def climb(k, Z):
    rng = np.random.default_rng(31); n = 58
    for i in range(n):  # a broken stair of ledges winding once and a half round the peak
        t = i / (n - 1); a = np.radians(205 - t * 520); r = 24.5 * (1 - t) ** .86 + 3.6; x, y = PEAK[0] + r * np.cos(a), PEAK[1] + r * np.sin(a); z = Z(x, y); s = rng.uniform(2.0, 3.0); N.rock(k, (x, y, z + .20), (s, s * .85, 1.5), seed=1100 + i, tris=110, mat='rock' if i % 3 else 'boulder', flat=.42, moss=0, tint='#cdd6de', lm=.55)
        if i % 6 == 3: k.box((x, y, z + .92), (s * .55, s * .5, .10), 'snow', bevel=.04, lm=.4)
    c = np.array([48.5, -56.5]); d = unit(PEAK - c); side = np.array([-d[1], d[0]])
    for j in range(-3, 4):  # frozen fall: slick columns with rock holds between them
        p = c + side * j * 1.05; q = c + d * 6.4 + side * j * .95; a0 = np.array([*p, Z(*p) - .4]); b0 = np.array([*q, Z(*q) + .5]); m = (a0 + b0) / 2 - [*(d * 1.0), -1.6]; k.tube([a0, m, b0], [.62, .55, .42], 'ice', 9, csides=8, tint='#d3eefb', lm=.6)
        for i in range(5): t = (i + .5 + (j % 2) * .4) / 5.4; w = (1 - t) ** 2 * a0 + 2 * t * (1 - t) * m + t * t * b0 - np.array([*(d * .55), 0]); N.rock(k, w, (.75, .65, .55), seed=1200 + j * 7 + i, tris=36, mat='rock', moss=0, lm=.3)
    k.mark('crown', (*PEAK, 39.4)); k.tube([(*(PEAK + [1.5, 1.2]), 38.4), (*(PEAK + [1.5, 1.2]), 41.6)], .05, 'planks', 6, tint='#7a5a3a', lm=.3); P.banner(k, (*(PEAK + [1.5, 1.2]), 41.5), 1.1, 1.1, '#e9b51b', yaw=30)

def pipe(k, Z):
    """The half-pipe. Steep out of the gate, banked through the corkscrew, flat across the lake."""
    P_ = []; n = 70
    for i in range(n): t = i / (n - 1); a = np.radians(-18 - t * 455); r = 5.2 + 24.5 * t ** .82; x, y = PEAK[0] + r * np.cos(a), PEAK[1] + r * np.sin(a) * .94; P_.append([x, y, 37.6 - 34.4 * t ** .80])
    e = np.array(P_[-1]); [P_.append((e * (1 - t) + np.array([LAKE[0] + 3, LAKE[1] + 1, -.35]) * t)) for t in np.linspace(.12, 1, 9)]; P_ = np.array(P_)
    for _ in range(4): P_[1:-1] = (P_[:-2] + 2 * P_[1:-1] + P_[2:]) / 4
    g = np.array([Z(x, y) for x, y in P_[:, :2]]); P_[:, 2] = np.maximum(P_[:, 2], g + .35); P_[:, 2] = np.minimum.accumulate(P_[:, 2] - .0) if False else P_[:, 2]
    for _ in range(6): P_[1:-1, 2] = (P_[:-2, 2] + 2 * P_[1:-1, 2] + P_[2:, 2]) / 4; P_[:, 2] = np.maximum(P_[:, 2], g + .28)
    T = unit(np.gradient(P_, axis=0)); S = unit(np.cross(T, [0, 0, 1])); m = 9; th = np.linspace(-1.32, 1.32, m); R = 1.75; V, U = [], []; L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P_, axis=0), axis=1))]; crv = np.r_[0, T[:-1, 0] * T[1:, 1] - T[:-1, 1] * T[1:, 0]]; bank = np.clip(-crv * 2.4, -.42, .42)
    for _ in range(4): bank[1:-1] = (bank[:-2] + 2 * bank[1:-1] + bank[2:]) / 4
    for p, t, s, b, l in zip(P_, T, S, bank, L): up = np.cross(s, t); s2 = s * np.cos(b) + up * np.sin(b); u2 = up * np.cos(b) - s * np.sin(b); V += [p + s2 * R * np.sin(q) + u2 * R * (1 - np.cos(q)) for q in th]; U += [(q * R, l) for q in th]
    V, U = np.array(V), np.array(U); F = np.array([f for i in range(len(P_) - 1) for j in range(m - 1) for f in ([i * m + j, i * m + j + 1, (i + 1) * m + j + 1], [i * m + j, (i + 1) * m + j + 1, (i + 1) * m + j])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); mid = np.repeat(np.arange(len(P_) - 1), (m - 1) * 2); inward = P_[mid] + np.cross(S[mid], T[mid]) * R - V[F].mean(1); F = np.where(((fn * inward).sum(1) > 0)[:, None], F, F[:, ::-1]); k.raw(V, F, 'ice', uv=U[F], smooth=True, tint='#d8f1fc', lm=.9, off=(0, 0)); V2 = V - np.repeat(np.cross(S, T), m, 0) * .16; k.raw(V2, F[:, ::-1], 'snow', smooth=True, lm=.4)
    for i in range(0, len(P_), 4):
        for j in (0, m - 1): q = V[i * m + j]; k.box(q, (.35, .35, .22), 'snow', bevel=.07, lm=.2, collide=False)
        if P_[i][2] - g[i] > 1.6: [k.tube([P_[i] + S[i] * s * 1.1 - [0, 0, .1], np.array([*(P_[i] + S[i] * s * 1.5)[:2], g[i] - .4])], .10, 'planks', 6, tint='#7d6242', csides=5, lm=.3) for s in (-1, 1)]
    k.mark('slide', P_[0] + [0, 0, .5], length=float(L[-1]))

def lift(k, Z):
    """Dead chairlift. The cable is a zip line down and a jump line up."""
    a, b = np.array([31., -24.]), PEAK + [-3.2, 2.2]; q = [a + (b - a) * t for t in (0, .27, .54, .80, 1)]; H = [6.2, 7.4, 7.6, 6.0, 3.0]; tops = []
    for p, h in zip(q, H): z = Z(*p); tops.append(np.array([*p, z + h])); k.tube([(*p, z - .4), (*p, z + h)], [.24, .17], 'steel', 9, tint='#8a929b', csides=7, lm=.6); k.box((*p, z + h - .1), (.35, 2.8, .18), 'concrete', R=rot(rz=np.degrees(np.arctan2(*(b - a)[::-1]))), tint='#5b636c', lm=.5); [k.box((*p, z + i * .75 + .8), (.62, .14, .10), 'weathered', R=rot(rz=i * 34), lm=.2) for i in range(int(h / .75) - 1)]; k.box((*p, z + h + .06), (1.5, 1.5, .10), 'weathered', R=rot(rz=20), lm=.5)
    d = unit(b - a); s = np.array([-d[1], d[0], 0]) * 1.2
    for sg in (-1, 1):
        for u, v in zip(tops[:-1], tops[1:]): N.rope(k, u + s * sg, v + s * sg, sag=.55, r=.03, n=7, tint='#6a6f76')
    for i, t in enumerate((.12, .40, .66, .9)): j = int(t * 4); p = tops[j] + (tops[j + 1] - tops[j]) * (t * 4 - j) + s; k.tube([p, p - [0, 0, 1.6]], .03, 'concrete', 6, tint='#5b636c', lm=.2); k.box(p - [0, 0, 1.85], (.55, 1.5, .08), 'planks', R=rot(rz=np.degrees(np.arctan2(d[1], d[0]))), tint='#8f2c22', lm=.4); k.box(p - [*(d * .28), 1.5], (.07, 1.5, .55), 'planks', R=rot(rz=np.degrees(np.arctan2(d[1], d[0]))), tint='#8f2c22', lm=.4)
    k.mark('zipline', tops[-1] - s + [0, 0, -.55], item=','.join(f'{v:.2f}' for v in (tops[0] - s + [0, 0, -.55])))

def trees(k, Z):
    rng = np.random.default_rng(41); n = 0
    while n < 54:
        x, y = rng.uniform(9, 94), rng.uniform(-86, -9); r = np.hypot(x - PEAK[0], y - PEAK[1])
        if r < 27 or np.hypot(x - LODGE[0], y - LODGE[1]) < 8.6 or np.hypot(x - LAKE[0], y - LAKE[1]) < 11.5 or np.hypot(x - 11, y + 5) < 5: continue
        z = Z(x, y); h = rng.uniform(5.5, 10); n += 1; k.tube([(x, y, z - .3), (x, y, z + h * .92)], [h * .036, .03], 'bark', 7, csides=6, lm=.4)
        for j in range(5): f = .16 + j * .17; w = h * (.235 - j * .038); V, F, Nn = cone_tree((x, y, z + h * f), w, h * .27, 8); k.fol.add(V, F, Nn, lin('#355846') * rng.uniform(.8, 1.15), .05, rng.random()); V, F, Nn = cone_tree((x, y, z + h * f + h * .075), w * .74, h * .205, 8); k.fol.add(V, F, Nn, lin('#eaf3fb') * .92, .05, rng.random()); a = np.linspace(0, 2 * np.pi, 7)[:-1] + j; [k.tube([(x, y, z + h * f + .12), (x + w * .8 * np.cos(q), y + w * .8 * np.sin(q), z + h * f + .02)], [.06, .03], 'bark', 5, csides=4, lm=.1, caps=False) for q in a[::2]]

def cave(k, Z):
    """The Blue Room."""
    from ..sdf import Sculpt; s = Sculpt(); a = np.array([46.4, -43.0]); b = np.array([58.2, -62.4]); za, zb = Z(*a), Z(*b); s.chain([(*a, za + 2.2), (*a, za - .8), (49, -45.5, za - 3.2), (54, -50, 2.2)], [1.5, 1.55, 1.6, 2.6], .7).ell((59, -51.5, 4.4), (8.0, 6.6, 4.6), 1.4).chain([(60, -56, 5.4), (59.5, -59.5, (4 + zb) / 2), (*b, zb - 1.0), (*b, zb + 2.2)], [1.9, 1.5, 1.45, 1.4], .7)
    def relief(V, Nn): V = V + Nn * (N.fbm(V, .35, 3, 71) * 1.2)[:, None]; q = (V[:, 2] < 1.5) & (np.hypot(V[:, 0] - 59, V[:, 1] + 51.5) < 10); V[q, 2] = 1.5 + (V[q, 2] - 1.5) * .15; return V
    V, F = N.shaped(s, (42, -68, -3), (70, -39, max(za, zb) + 4), .34, relief, 6500, ('blueroom', 2)); c = V[F].mean(1); g = height(c[:, 0], c[:, 1]); F = F[c[:, 2] < g - .05][:, ::-1]; k.raw(V, F, 'ice', smooth=True, tint='#a9d8f0', lm=.8)
    for i, (x, y, z, s_) in enumerate(((53, -47.5, 1.2, 1.2), (64.5, -49, 1.3, 1.7), (61, -56, 1.4, 1.2), (56, -55.5, 1.3, 1.5), (49.5, -46.5, za - 4.4, .8))): crystal(k, (x, y, z), s_, seed=70 + i, color='#8fdcff', n=6, power=230)
    for i in range(9): t = i / 8; p = np.array([np.interp(t, [0, 1], [54, 49.5]), np.interp(t, [0, 1], [-50, -45.6]), 1.2 + (za - 3.6 - 1.2) * t]); N.rock(k, p, (1.7, 1.5, .8), seed=1300 + i, tris=60, mat='rock', flat=.3, moss=0, lm=.3)
    for i in range(7): t = i / 6; p = np.array([b[0] + 1.0 * np.cos(i * 2.2), b[1] + 1.2 + 1.0 * np.sin(i * 2.2), 5.0 + (zb - 5.6) * t]); N.rock(k, p, (1.4, 1.3, .7), seed=1320 + i, tris=50, mat='rock', flat=.3, moss=0, lm=.3)
    for i in range(5): N.rock(k, (a[0] + .95 * np.cos(i * 1.7), a[1] + .95 * np.sin(i * 1.7), za - 3.0 + i * .72), (1.1, 1.0, .6), seed=1340 + i, tris=44, mat='rock', flat=.3, moss=0, lm=.3)
    k.mark('secret', (59, -51.5, 2.2), item='ice_throne'); k.box((59, -51.5, 1.75), (1.4, 1.2, .6), 'ice', bevel=.08, tint='#d8f1fc'); k.box((59.5, -51.5, 2.7), (.3, 1.2, 1.8), 'ice', bevel=.08, tint='#d8f1fc'); [k.mark('hide', (x, y, Z(x, y) + .6)) for x, y in ((40, -30), (18, -40), (74, -78), (86, -30), (28, -80))]

CAMS = [((13, -7, 3.4), (56, -46, 15), 19), ((20, -30, 4.6), (28, -19, 3.4), 20), ((61, -46, 40.6), (34, -40, 14), 17), ((55, -47.4, 3.4), (62, -54, 4.2), 17), ((40, -74, 4.5), (58, -52, 20), 19), ((78, -40, 21), (56, -56, 17), 19)]
