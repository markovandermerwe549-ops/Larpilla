"""Every wearable in the catalogue, modelled around the standing ape: cardboard, duct tape, bedsheets and pride.

A piece is a set of named groups. Each group hangs from one bone; groups that move carry their own pivot. Garments that
bend with the body are grown from the ape's own skin, so they fit and deform exactly like it does.
"""
from . import paths
import sys, os, json, numpy as np
from . import ape_shape as A
from .kit import Kit, rot, unit, lin, MATS
from .sdf import Sculpt
from . import nature as N
TILES = ['cardboard', 'fabric', 'planks', 'plywood', 'steel', 'rubber', 'rope', 'plain', 'tape', 'wool', 'paper', 'gold', 'leather', 'checker', 'feather', 'crystal']
for t, s in (('plain', 'Plastic'), ('tape', 'Cardboard'), ('wool', 'Fabric'), ('paper', 'Cardboard'), ('gold', 'Metal'), ('leather', 'Fabric'), ('checker', 'Fabric'), ('feather', 'Fabric')): MATS.setdefault(t, (1.0, s))
TEAL, BONE, HAZ, RED, INK, STEEL, CARD = '#17a596', '#e9ddc6', '#e9b51b', '#e3281d', '#1d2127', '#8d949c', '#b98a55'
EYE = A.EYE; HEADC = np.array([0, .004, .80])

class Piece:
    def __init__(s, key, hide=False, hat=False, preset=''): s.key, s.hide, s.hat, s.preset = key, hide, hat, preset; s.groups = {}; s.motions = []; s.skins = []; s.anchors = []; s.k = None
    def on(s, bone, name=None, pivot=(0, 0, 0)):
        """Following geometry belongs to this bone, in ape space."""
        n = name or bone; 
        if n not in s.groups: s.groups[n] = dict(bone=bone, pivot=np.array(pivot, float), kit=Kit(s.key + n, TILES))
        s.k = s.groups[n]['kit']; return s.k
    def spin(s, name, axis, speed): s.motions.append(dict(name=name, axis=axis, speed=speed, swing=0.)); return s
    def sway(s, name, axis, speed, swing): s.motions.append(dict(name=name, axis=axis, speed=speed, swing=swing)); return s

def lathe(k, prof, mat, sides=28, c=(0, 0), sq=(1, 1), y=0., two=True, th=.004, wob=None, **q):
    """Surface of revolution about Z from (radius, z) points. sq squashes X and Y. two adds the inside."""
    P = np.array(prof, float); a = np.linspace(0, 2 * np.pi, sides + 1); R = np.array([[[r * np.cos(t) * sq[0] + c[0], r * np.sin(t) * sq[1] + c[1], z] for t in a] for r, z in P])
    if wob is not None: R = wob(R)
    n, m = R.shape[:2]; V = R.reshape(-1, 3); F = np.array([f for i in range(n - 1) for j in range(m - 1) for f in ([i * m + j, i * m + j + 1, (i + 1) * m + j + 1], [i * m + j, (i + 1) * m + j + 1, (i + 1) * m + j])]); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; U = np.array([[(j / sides * 2 * np.pi * P[:, 0].max(), L[i]) for j in range(m)] for i in range(n)]).reshape(-1, 2)
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); mid = V[F].mean(1); axis = np.array([c[0], c[1], 0]); out = mid - axis; out[:, 2] = 0
    if (fn * out).sum() < 0: F = F[:, ::-1]
    Nn = N.smooth_normals(V, F); s0 = np.arange(n) * m; Nn[s0] = Nn[s0 + m - 1] = unit(Nn[s0] + Nn[s0 + m - 1]); k.raw(V, F, mat, uv=U[F], N=Nn, smooth=True, collide=False, **q)
    if two: V2 = V - Nn * th; k.raw(V2, F[:, ::-1], mat, uv=U[F][:, ::-1], N=-Nn, smooth=True, collide=False, **{**q, 'lm': .3})
    return k
def sheet(k, fn, nu, nv, mat, th=.004, two=True, **q):
    """A cloth or card surface from fn(u, v) with u, v in 0..1."""
    G = np.array([[fn(i / nu, j / nv) for i in range(nu + 1)] for j in range(nv + 1)], float); V = G.reshape(-1, 3); w = nu + 1; F = np.array([f for j in range(nv) for i in range(nu) for f in ([j * w + i, j * w + i + 1, (j + 1) * w + i + 1], [j * w + i, (j + 1) * w + i + 1, (j + 1) * w + i])]); Nn = N.smooth_normals(V, F)
    du = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G[nv // 2], axis=0), axis=1))]; dv = np.r_[0, np.cumsum(np.linalg.norm(np.diff(G[:, nu // 2], axis=0), axis=1))]; U = np.array([[(du[i], dv[j]) for i in range(w)] for j in range(nv + 1)]).reshape(-1, 2); k.raw(V, F, mat, uv=U[F], N=Nn, smooth=True, collide=False, **q)
    if two: k.raw(V - Nn * th, F[:, ::-1], mat, uv=U[F][:, ::-1], N=-Nn, smooth=True, collide=False, **q)
    return k
def blob(k, key, s, lo, hi, h, tris, mat, relief=None, **q):
    V, F = N.shaped(s, np.array(lo, float), np.array(hi, float), h, relief or (lambda V, Nn: V), tris, ('cos', key)); return k.raw(V, F, mat, N=N.smooth_normals(V, F), smooth=True, collide=False, **q)
def card(k, pts, th=.006, mat='cardboard', **q): return k.poly(pts, mat, thick=th, collide=False, **q)
def disc(k, c, n, r, th, mat, sides=18, **q): n = unit(n); return k.tube([np.array(c) - n * th / 2, np.array(c) + n * th / 2], r, mat, sides, collide=False, **q)
def ball(k, c, r, mat, sub=(12, 8), sq=(1, 1, 1), **q):
    a = np.linspace(0, 2 * np.pi, sub[0] + 1); b = np.linspace(-np.pi / 2, np.pi / 2, sub[1] + 1); V = np.array([[np.cos(p) * np.cos(t), np.cos(p) * np.sin(t), np.sin(p)] for p in b for t in a]); w = sub[0] + 1; F = np.array([f for j in range(sub[1]) for i in range(sub[0]) for f in ([j * w + i, j * w + i + 1, (j + 1) * w + i + 1], [j * w + i, (j + 1) * w + i + 1, (j + 1) * w + i])]); U = np.array([[t * r, p * r] for p in b for t in a]); return k.raw(V * r * np.array(sq) + c, F, mat, uv=U[F], N=unit(V / np.array(sq)), smooth=True, collide=False, **q)
def ring(k, pts, r, mat, sides=8, **q): return k.tube(pts, r, mat, sides, caps=False, collide=False, **q)
def skull(z, grow=.0, a=None):
    """A ring round the head at height z: list of points, front first."""
    t = np.linspace(0, 2 * np.pi, 41) if a is None else np.asarray(a); c, q = A.H(0, .012, .826), A.hs(.158, .150, .142); h = np.clip((z - c[2]) / q[2], -1, .999); s = np.sqrt(1 - h * h); return np.stack([np.sin(t) * (q[0] * s + grow), c[1] - np.cos(t) * (q[1] * s + grow), np.full_like(t, z)], 1)
def tape(k, a, b, w=.03, n=(0, 0, 1), tint='#a7adb3', lift=.003): a, b = np.array(a, float), np.array(b, float); k.plank(a, b, w, .0025, 'tape', up=n, tint=tint, collide=False)
C = {}
def piece(key, **kw):
    def d(f): C[key] = (f, kw); return f
    return d

# ---- heads ---------------------------------------------------------------------------------------------------------
def crown_points(k, n, z0, z1, z2, grow, mat, tint, th=.007, gem=None, lean=.10):
    for i in range(n):
        t0, t1 = i * 2 * np.pi / n, (i + 1) * 2 * np.pi / n; a, m, b = skull(z0, grow, [t0, (t0 + t1) / 2, t1]); up = lambda p, z: np.array([p[0] * (1 + lean * (z - z0) / .12), .002 + (p[1] - .002) * (1 + lean * (z - z0) / .12), z]); A0, B0, A1, B1, T = a, b, up(a, z1), up(b, z1), up(m, z2); mid0, mid1 = m, up(m, z1)
        for q in ([A0, mid0, mid1, A1], [mid0, B0, B1, mid1], [A1, mid1, T], [mid1, B1, T]): card(k, q, th, mat, tint=tint)
        if gem: c = up(m, (z0 + z1) / 2 + .008); nrm = unit([m[0], m[1], 0]); disc(k, c + nrm * .003, nrm, .017, .010, 'plain', 12, tint=gem[i % len(gem)]); 
@piece('crown_cardboard')
def _(p):
    k = p.on('Head'); crown_points(k, 9, .848, .905, .985, .012, 'cardboard', '#ffffff', gem=[RED, TEAL, HAZ]); t = skull(.856, .0165); ring(k, t, .0045, 'tape', 6, tint='#b9bec4'); a, b = skull(.875, .021, [2.6, 3.1]); tape(k, a, b, .035, unit([a[0], a[1], 0]))
@piece('crown_gold')
def _(p):
    k = p.on('Head'); n = 7; z0, z1, z2 = .846, .888, .985; ring(k, skull(z0, .013), .0095, 'gold', 9, tint='#ffd86a'); ring(k, skull(z1, .016), .0065, 'gold', 8, tint='#ffd86a'); sheet(k, lambda u, v: skull(z0 + (z1 - z0) * v, .010 + .003 * v, [u * 2 * np.pi])[0], 40, 2, 'gold', tint='#f2b93a')
    for i in range(n):
        t = i * 2 * np.pi / n; a, m, b = skull(z1, .014, [t - .34, t, t + .34]); T = np.array([m[0] * 1.10, m[1] * 1.10, z2 + (.02 if i == 0 else 0)]); lo = np.array([m[0] * 1.03, m[1] * 1.03, z1 + .045]); L, R_ = np.array([*(a[:2] * .985), z1 + .012]), np.array([*(b[:2] * .985), z1 + .012])
        for q in ([a, m, lo], [a, lo, L], [m, b, lo], [b, R_, lo], [L, lo, T], [lo, R_, T]): card(k, q, .005, 'gold', tint='#f2b93a')
        ball(k, T, .0125, 'gold', (10, 7), tint='#ffe28a'); g = skull((z0 + z1) / 2, .018, [t + np.pi / n])[0]; ball(k, g, .0125, 'crystal', (8, 5), sq=(1, 1, 1.2), tint=['#e3281d', '#17a596', '#3f7bff'][i % 3], emit=.8); g = skull((z0 + z1) / 2, .018, [t])[0]; ball(k, g, .0075, 'plain', (8, 5), tint='#ffffff')
@piece('helm_bucket', hat=True)
def _(p):
    k = p.on('Head'); q = dict(c=(0, .004), sq=(1.02, 1)); lathe(k, [(.194, .830), (.200, .832), (.200, .840), (.194, .844), (.186, .895), (.182, .899), (.184, .905), (.172, .972), (.174, .980), (.164, .984), (.04, .986), (0, .986)], 'steel', 30, tint='#cdd3d8', **q); ring(k, [(np.sin(t) * .206, .004 - np.cos(t) * .203, .836) for t in np.linspace(0, 2 * np.pi, 33)], .006, 'steel', 7, tint='#aab1b8')
    for s in (-1, 1): disc(k, (s * .200, .004, .866), (s, 0, 0), .017, .010, 'steel', 12, tint='#8d949c')
    ring(k, [(np.sin(t) * .208, .004, .866 - np.cos(t) * .262) for t in np.linspace(-np.pi / 2, np.pi / 2, 17)], .0045, 'steel', 6, tint='#8d949c')
    for i, (a, l, c) in enumerate(((-.25, .24, RED), (.05, .28, '#f4efe2'), (.32, .22, HAZ))): sheet(k, lambda u, v, a=a, l=l: np.array([.012 * i + np.sin(a) * l * v + (u - .5) * .050 * np.sin(np.pi * (v * .9 + .08)), .05 + .16 * v * v, .984 + l * v * (1 - .35 * v)]), 3, 8, 'feather', tint=c)
    k.box((0, .055, .988), (.05, .04, .02), 'tape', tint='#a7adb3', collide=False)
@piece('hat_wizard', hat=True)
def _(p):
    k = p.on('Head'); bend = lambda R: R + np.stack([.075 * np.clip((R[..., 2] - .98) / .30, 0, 1) ** 1.6, .055 * np.clip((R[..., 2] - .95) / .33, 0, 1) ** 1.5, -.05 * np.clip((R[..., 2] - 1.12) / .16, 0, 1) ** 2 + .010 * np.sin(np.arctan2(R[..., 1], R[..., 0]) * 3) * np.clip((np.hypot(R[..., 0], R[..., 1]) - .17) / .07, 0, 1)], -1)
    lathe(k, [(.262, .846), (.255, .853), (.20, .866), (.165, .872), (.150, .885), (.140, .92), (.128, .955), (.120, .965), (.108, 1.01), (.100, 1.02), (.075, 1.09), (.052, 1.16), (.030, 1.22), (.012, 1.275), (0, 1.285)], 'fabric', 32, c=(0, .004), wob=bend, tint='#3b3f8f'); ring(k, [(np.cos(t) * .156, .004 + np.sin(t) * .156, .883) for t in np.linspace(0, 2 * np.pi, 33)], .010, 'rope', 8, tint=HAZ)
    rng = np.random.default_rng(4)
    for i in range(9):
        t, z = rng.uniform(0, 6.28), rng.uniform(.91, 1.12); r = np.interp(z, [.885, .92, .965, 1.02, 1.09, 1.16], [.150, .140, .120, .100, .075, .052]) + .004; c = bend(np.array([[np.cos(t) * r, .004 + np.sin(t) * r, z]]))[0]; n = unit([np.cos(t), np.sin(t), .3]); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); s = rng.uniform(.013, .024); card(k, [c + n * .003 + (u * np.cos(a) + w * np.sin(a)) * s * (1 if j % 2 == 0 else .45) for j, a in enumerate(np.linspace(0, 2 * np.pi, 11)[:-1])], .003, 'paper', tint=HAZ)
@piece('hat_propeller', hat=True)
def _(p):
    k = p.on('Head'); cols = [RED, HAZ, TEAL, '#3f7bff', RED, HAZ, TEAL, '#3f7bff']; f = lambda t, h: np.array([np.sin(t) * .192 * np.cos(h), .002 - np.cos(t) * .188 * np.cos(h), .832 + .132 * np.sin(h)])
    for i in range(8): t0 = i * np.pi / 4; sheet(k, lambda u, v, t0=t0: f(t0 + u * np.pi / 4, .10 + v * (np.pi / 2 - .10)), 5, 7, 'fabric', tint=cols[i]); ring(k, [f(t0, .10 + v * (np.pi / 2 - .1)) * 1.0 + [0, 0, .001] for v in np.linspace(0, 1, 8)], .0022, 'rope', 5, tint='#f4efe2')
    ring(k, [f(t, .09) for t in np.linspace(0, 2 * np.pi, 41)], .0075, 'fabric', 7, tint=INK); sheet(k, lambda u, v: np.array([(u - .5) * .22 * (1 - .15 * v), -.180 - .085 * v * (1 - (2 * u - 1) ** 2 * .55), .838 - .012 * v - .018 * (2 * u - 1) ** 2]), 9, 3, 'fabric', tint=RED, th=.006); k.tube([(0, .002, .958), (0, .002, .998)], .006, 'steel', 8, collide=False, tint=STEEL)
    b = p.on('Head', 'blades', (0, .002, .998)); disc(b, (0, 0, .004), (0, 0, 1), .017, .012, 'plain', 14, tint=HAZ); [sheet(b, lambda u, v, s=s: np.array([s * (.010 + .115 * v), s * (u - .5) * .045 * np.sin(np.pi * (.22 + .70 * v)), .006 + (u - .5) * .016]), 3, 6, 'plain', tint=RED if s > 0 else TEAL) for s in (-1, 1)]; p.spin('blades', (0, 0, 1), 520)
@piece('hat_hard', hat=True)
def _(p):
    k = p.on('Head'); q = dict(c=(0, .004), sq=(1, 1.06)); lathe(k, [(.186, .842), (.190, .846), (.183, .852), (.176, .856), (.172, .890), (.150, .930), (.110, .957), (.05, .970), (0, .972)], 'plain', 34, tint='#f0b51e', **q); sheet(k, lambda u, v: np.array([(u - .5) * .30, -.150 - .078 * v * (1 - (2 * u - 1) ** 2 * .75), .852 - .010 * v]), 10, 3, 'plain', tint='#f0b51e', th=.007)
    for s in (-1, 0, 1): k.tube([(s * .045 * (1 - .15 * abs(np.cos(t))), .004 - np.cos(t) * .150 * (1 - .06 * abs(s)), .868 + np.sin(t) * .110 * (1 - .06 * abs(s))) for t in np.linspace(.35, np.pi - .35, 13)], .0095, 'plain', 8, collide=False, tint='#ffc93c')
    n = unit([0, -1, .35]); c = np.array([0, -.183, .892]); disc(k, c, n, .034, .030, 'rubber', 18, tint=INK); disc(k, c + n * .016, n, .027, .006, 'plain', 18, tint='#fff3d0', emit=3.); k.box((.128, -.09, .895), (.05, .003, .034), 'paper', R=rot(rx=-24, rz=52), tint='#f4efe2', collide=False); k.box((.1295, -.0915, .895), (.034, .003, .008), 'plain', R=rot(rx=-24, rz=52), tint=RED, collide=False)
@piece('helm_horns')
def _(p):
    k = p.on('Head'); sheet(k, lambda u, v: skull(.842 + .036 * v, .010, [u * 2 * np.pi])[0], 40, 1, 'cardboard')
    for s in (-1, 1):
        P = np.array([(s * .140, .008, .868), (s * .195, .006, .885), (s * .240, -.006, .925), (s * .258, -.030, .985), (s * .240, -.055, 1.050)]); r = [.044, .040, .031, .020, .003]; t = np.linspace(0, 4, 13); Q = np.stack([np.interp(t, range(5), P[:, i]) for i in range(3)], 1)
        for _i in range(2): Q[1:-1] = Q[1:-1] * .5 + (Q[:-2] + Q[2:]) * .25
        k.tube(Q, np.interp(t, range(5), r) + .0015 * (np.arange(13) % 2), 'cardboard', 14, collide=False, tint='#fff1dc'); [ring(k, [Q[i] + (np.cos(a) * unit(np.cross(Q[i + 1] - Q[i], [0, 1, 0])) + np.sin(a) * unit(np.cross(Q[i + 1] - Q[i], np.cross(Q[i + 1] - Q[i], [0, 1, 0])))) * np.interp(t[i], range(5), r) * 1.02 for a in np.linspace(0, 2 * np.pi, 15)], .0045, 'tape', 5, tint='#a7adb3') for i in (0, 5, 9)]
    a, b = skull(.860, .015, [-.35, .35]); tape(k, a, b, .034, (0, -1, 0)); [disc(k, skull(.860, .016, [t])[0], unit([np.sin(t), -np.cos(t), 0]), .011, .008, 'steel', 10, tint=STEEL) for t in (-.9, -.6, .6, .9)]
@piece('hat_banana', hat=True)
def _(p):
    k = p.on('Head'); f = lambda t, h, g=0: np.array([np.sin(t) * (.178 + g) * np.cos(h), .002 - np.cos(t) * (.174 + g) * np.cos(h), .826 + (.128 + g) * np.sin(h)])
    for i in range(5):
        t0 = i * 2 * np.pi / 5 + .3; sheet(k, lambda u, v, t0=t0: (lambda w, h: f(t0 + (u - .5) * w, h, .004 + .030 * max(0, .35 - v) + .010 * (1 - (2 * u - 1) ** 2)))(1.36 * (np.sin(np.pi * np.clip(.10 + v * .62, 0, 1))) , -.38 + v * (np.pi / 2 + .30)), 8, 11, 'plain', tint='#f6c92a', th=.007)
        k.tube([f(t0 - .02, h, .016) for h in np.linspace(-.25, 1.2, 9)], .0028, 'plain', 5, collide=False, tint='#b98a1c')
    k.tube([(0, .002, .945), (.006, .002, .985), (.022, -.004, 1.020), (.034, -.008, 1.040)], [.030, .017, .013, .015], 'plain', 10, collide=False, tint='#c9b02a'); ball(k, (.036, -.009, 1.043), .015, 'plain', (9, 6), tint='#4a3a18')

# ---- faces ---------------------------------------------------------------------------------------------------------
def strap(k, z, g=.006, r=.006, mat='rubber', tint=INK, a=(.75, 5.53), tilt=0.): t = np.linspace(*a, 25); P = skull(z, g, t); P[:, 2] += tilt * (P[:, 1] + .1); k.tube(P, r, mat, 6, collide=False, tint=tint)
def lens(k, c, n, rx, rz, tint, th=.006, emit=0., sides=20, drop=0.): n = unit(n); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); a = np.linspace(0, 2 * np.pi, sides + 1)[:-1]; P = [c + u * np.cos(t) * rx + w * (np.sin(t) * rz - drop * np.cos(t) * np.sin(t)) for t in a]; card(k, P, th, 'plain', tint=tint, emit=emit); return P + P[:1]
@piece('glasses_aviator', hide=True)
def _(p):
    k = p.on('Head')
    for s in (-1, 1): c = EYE * [s, 1, 1] + [s * .004, -.070, -.004]; n = np.array([s * .22, -1, -.05]); P = lens(k, c, n, .056, .046, '#20262c', drop=.010 * s); ring(k, P, .0032, 'gold', 7, tint='#f2c55a'); k.tube([c + [s * .056, .010, .016], (s * .160, -.070, .800), (s * .196, .010, .806), (s * .200, .050, .790)], .0032, 'gold', 6, collide=False, tint='#f2c55a')
    [k.tube([(-.016, -.205, z), (0, -.210, z + .003), (.016, -.205, z)], .0030, 'gold', 6, collide=False, tint='#f2c55a') for z in (.784, .802)]
@piece('glasses_goggles', hide=True)
def _(p):
    k = p.on('Head'); strap(k, .800, .007, .011, 'leather', '#6b4327')
    for s in (-1, 1): c = EYE * [s, 1, 1] + [s * .002, -.030, 0]; n = unit([s * .20, -1, 0]); k.tube([c, c + n * .050], [.064, .060], 'steel', 22, caps=False, collide=False, tint='#7a8088'); ring(k, [c + n * .050 + (unit(np.cross([0, 0, 1], n)) * np.cos(t) + np.cross(n, unit(np.cross([0, 0, 1], n))) * np.sin(t)) * .060 for t in np.linspace(0, 2 * np.pi, 25)], .0072, 'gold', 8, tint='#c98a3a'); disc(k, c + n * .046, n, .056, .006, 'plain', 22, tint='#0f3a30', emit=.25); [disc(k, c + n * .028 + (unit(np.cross([0, 0, 1], n)) * np.cos(t) + np.cross(n, unit(np.cross([0, 0, 1], n))) * np.sin(t)) * .062, unit(np.cross([0, 0, 1], n)) * np.cos(t) + np.cross(n, unit(np.cross([0, 0, 1], n))) * np.sin(t), .006, .006, 'gold', 7, tint='#e0a24a') for t in np.linspace(0, 2 * np.pi, 9)[:-1]]
    k.box((0, -.176, .773), (.030, .020, .016), 'leather', tint='#6b4327', bevel=.004, collide=False)
@piece('glasses_3d', hide=True)
def _(p):
    k = p.on('Head'); w = lambda x: -.196 + .55 * x * x * 1.2
    fr = lambda x0, x1, z0, z1: [card(k, [(a, w(a), z0), (b, w(b), z0), (b, w(b), z1), (a, w(a), z1)], .004, 'paper', tint='#f4efe2') for a, b in zip(np.linspace(x0, x1, 5)[:-1], np.linspace(x0, x1, 5)[1:])]
    fr(-.130, .130, .806, .822); fr(-.130, .130, .728, .742); [fr(a, b, .742, .806) for a, b in ((-.130, -.114), (-.016, .016), (.114, .130))]
    for s, c in ((1, '#e0202a'), (-1, '#19b6d8')): [card(k, [(a, w(a) + .0015, .740), (b, w(b) + .0015, .740), (b, w(b) + .0015, .808), (a, w(a) + .0015, .808)], .002, 'plain', tint=c, emit=.5) for a, b in zip(np.linspace(s * .016, s * .114, 4)[:-1] if s > 0 else np.linspace(-.114, -.016, 4)[:-1], np.linspace(.016, .114, 4)[1:] if s > 0 else np.linspace(-.114, -.016, 4)[1:])]; card(k, [(s * .130, w(.130), .806), (s * .198, .020, .806), (s * .198, .020, .790), (s * .130, w(.130), .790)][::s], .004, 'paper', tint='#f4efe2')
def face_shell(grow, zlo, zhi, ylim=.02, res=.010, tris=1500, key='', cut=None):
    """A mask grown from the ape's own face: the head surface pushed outward, kept only in front."""
    from .ape_shape import Mirrored; s = Mirrored(A.sculpt(fur=False, carve_mouth=False)); from skimage import measure; lo, hi = np.array([-.26, -.30, zlo - .02]), np.array([.26, ylim + .02, zhi + .02]); n = np.ceil((hi - lo) / res).astype(int) + 1; X = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * res for i in range(3)], indexing='ij'), -1).reshape(-1, 3); f = np.concatenate([s(q) for q in np.array_split(X, 40)]).reshape(n) - grow; V, F, _, _ = measure.marching_cubes(f, 0); V = V * res + lo; c = V[F].mean(1); ok = (c[:, 2] > zlo) & (c[:, 2] < zhi) & (c[:, 1] < ylim); ok &= cut(c) if cut else True; F = F[ok]
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); g = s.grad(V[F].mean(1)); F = F if (fn * g).sum() > 0 else F[:, ::-1]; u, ix = np.unique(F, return_inverse=True); V, F = V[u], ix.reshape(-1, 3); e = np.unique(np.sort(np.vstack([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); import bpy; from . import bl
    for _ in range(9): a = np.zeros_like(V); n = np.zeros(len(V)); np.add.at(a, e[:, 0], V[e[:, 1]]); np.add.at(a, e[:, 1], V[e[:, 0]]); np.add.at(n, e[:, 0], 1); np.add.at(n, e[:, 1], 1); V = V * .5 + a / np.maximum(n, 1)[:, None] * .5
    o = bl.mesh_obj('f', V, F); bl.apply_mod(o, 'DECIMATE', ratio=min(1., tris / len(F))); V = bl.coords(o); F, _ = bl.tris(o); bpy.data.objects.remove(o); return V, F, s
def shell(k, V, F, mat, th=.006, **q): Nn = N.smooth_normals(V, F); k.raw(V, F, mat, N=Nn, smooth=True, collide=False, **q); k.raw(V - Nn * th, F[:, ::-1], mat, N=-Nn, smooth=True, collide=False, **q)
@piece('mask_bandana', hide=True)
def _(p):
    k = p.on('Head'); V, F, s = face_shell(.020, .604, .765, .06, .010, 900, cut=lambda c: (np.abs(c[:, 0]) < .172) & (c[:, 2] < .742) & (c[:, 2] > .604 + .55 * np.clip(np.abs(c[:, 0]) - .095, 0, 1)) & ((c[:, 2] > .625) | (c[:, 1] < -.05))); V[:, 2] += .003 * np.sin(V[:, 0] * 90); shell(k, V, F, 'fabric', .005, tint='#d6332b'); strap(k, .728, .012, .013, 'fabric', '#d6332b', (1.15, 5.13)); ball(k, (0, .172, .735), .022, 'fabric', (9, 6), tint='#d6332b'); [sheet(k, lambda u, v, s_=s_: np.array([s_ * (.014 + .055 * v) + (u - .5) * .038 * (.6 + v), .178 + .035 * v, .735 - .10 * v]), 2, 5, 'fabric', tint='#d6332b') for s_ in (-1, 1)]
    rng = np.random.default_rng(2)
    for i in rng.choice(len(V), 26, replace=False):
        if V[i, 2] < .725 and V[i, 1] < -.03: n = unit(s.grad(V[i:i + 1])[0]); disc(k, V[i] + n * .001, n, .0055, .002, 'plain', 8, tint='#f4efe2')
@piece('mask_plague', hide=True)
def _(p):
    k = p.on('Head'); P = np.array([(0, -.150, .735), (0, -.225, .722), (0, -.300, .700), (0, -.365, .668), (0, -.410, .630)]); r = np.array([.098, .070, .046, .025, .005]); t = np.linspace(0, 4, 15); Q = np.stack([np.interp(t, range(5), P[:, i]) for i in range(3)], 1); R_ = np.interp(t, range(5), r); Q[1:-1] = Q[1:-1] * .5 + (Q[:-2] + Q[2:]) * .25; k.tube(Q, R_ + .002 * (np.arange(15) % 2), 'paper', 16, collide=False, tint='#e9dfc9')
    [ring(k, [Q[i] + np.array([np.cos(a), 0, np.sin(a)]) * (R_[i] + .001) for a in np.linspace(0, 2 * np.pi, 17)], .003, 'rope', 5, tint='#3a2f28') for i in (2, 5, 8)]; [disc(k, Q[i] + [s * R_[i] * .98, 0, .012], (s, -.2, .2), .006, .004, 'plain', 8, tint=INK) for i in (6, 7) for s in (-1, 1)]
    for s in (-1, 1): c = EYE * [s, 1, 1] + [s * .003, -.040, 0]; n = unit([s * .22, -1, 0]); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); ring(k, [c + n * .022 + (u * np.cos(a) + w * np.sin(a)) * .058 for a in np.linspace(0, 2 * np.pi, 23)], .0095, 'leather', 8, tint='#4a3226'); k.tube([c - n * .02, c + n * .022], [.068, .060], 'paper', 22, caps=False, collide=False, tint='#e9dfc9')
    strap(k, .79, .006, .008, 'leather', '#4a3226', (.95, 5.33)); strap(k, .70, .006, .008, 'leather', '#4a3226', (1.25, 5.03))
@piece('mask_dragon', hide=True)
def _(p):
    k = p.on('Head'); g, g2 = '#3f9c55', '#2f7d43'; V, F, s = face_shell(.018, .690, .885, .00, .009, 1100, cut=lambda c: (np.hypot((np.abs(c[:, 0]) - .063) / .060, (c[:, 2] - .773) / .052) > 1.0) & (c[:, 1] < -.02 - .0 * c[:, 0])); shell(k, V, F, 'paper', .005, tint=g)
    rows = [(x, z) for z in (.725, .752) for x in (-.05, 0, .05)]; k.box((0, -.262, .728), (.150, .105, .058), 'paper', tint=g, bevel=.014, collide=False); [k.tube([(s_ * .038, -.290, .752), (s_ * .042, -.296, .778)], [.021, .013], 'paper', 9, collide=False, tint=g2) for s_ in (-1, 1)]; [disc(k, (s_ * .042, -.297, .779), (0, -.2, 1), .008, .003, 'plain', 8, tint=INK) for s_ in (-1, 1)]
    for i in range(7): x = -.063 + i * .021; k.poly([(x - .008, -.314, .700), (x + .008, -.314, .700), (x, -.312, .672)], 'paper', thick=.004, collide=False, tint='#f7f2e4')
    for s_ in (-1, 1): k.tube([(s_ * .062, -.160, .846), (s_ * .066, -.176, .872)], [.034, .026], 'paper', 12, collide=False, tint=g2); ball(k, (s_ * .066, -.186, .880), .021, 'plain', (10, 7), tint='#ffcf3a', emit=.5); ball(k, (s_ * .068, -.203, .882), .009, 'plain', (8, 5), tint=INK); k.tube([(s_ * .120, -.070, .872), (s_ * .150, -.050, .915), (s_ * .158, -.040, .950)], [.022, .014, .003], 'paper', 9, collide=False, tint='#e9ddc6')
    [k.poly([(-.004, -.150 + i * .045, .880 + i * .010), (.004, -.150 + i * .045, .880 + i * .010), (0, -.128 + i * .045, .930 + i * .008)], 'paper', thick=.012, collide=False, tint=RED) for i in range(3)]; strap(k, .80, .008, .007, 'rubber', INK, (1.15, 5.13))
@piece('ears_headphones')
def _(p):
    k = p.on('Head'); arc = [(np.sin(t) * .218, .004, .775 + np.cos(t) * .186) for t in np.linspace(-1.50, 1.50, 23)]; k.tube(arc, .0095, 'plain', 8, collide=False, tint=INK); k.tube([(a[0] * .955, a[1], .775 + (a[2] - .775) * .955) for a in arc[5:18]], .013, 'leather', 8, collide=False, tint='#3a3f47')
    for s in (-1, 1): c = np.array([s * .222, .004, .775]); k.tube([c + [-s * .036, 0, 0], c + [-s * .010, 0, 0]], [.050, .054], 'leather', 20, collide=False, tint='#2b2f36'); k.tube([c + [-s * .010, 0, 0], c + [s * .014, 0, 0], c + [s * .020, 0, 0]], [.056, .054, .044], 'plain', 22, collide=False, tint=TEAL); ring(k, [c + [s * .016, np.cos(t) * .047, np.sin(t) * .047] for t in np.linspace(0, 2 * np.pi, 25)], .0030, 'plain', 6, tint='#4df2c8', emit=3.); disc(k, c + [s * .022, 0, 0], (s, 0, 0), .022, .004, 'gold', 16, tint=HAZ)

# ---- body ----------------------------------------------------------------------------------------------------------
BODY = {}
def body_half(grow, h=.0125):
    """The bald ape's surface pushed outward, +X half only."""
    key = (grow, h)
    if key not in BODY:
        from skimage import measure; s = A.sculpt(fur=False, carve_mouth=False); lo, hi = np.array([-h * 1.5, -.30, .10]), np.array([.72, .24, .70]); n = np.ceil((hi - lo) / h).astype(int) + 1; X = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * h for i in range(3)], indexing='ij'), -1).reshape(-1, 3); X2 = X.copy(); X2[:, 0] = np.abs(X2[:, 0]); f = np.concatenate([s(q) for q in np.array_split(X2, 60)]).reshape(n) - grow; V, F, _, _ = measure.marching_cubes(f, 0); V = V * h + lo; V[:, 0] = np.maximum(V[:, 0], 0); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); g = s.grad(V[F].mean(1)); F = F if (fn * g).sum() > 0 else F[:, ::-1]; BODY[key] = (V, F, s)
    return BODY[key]
def cut_along(V, W, F, d):
    """Splits a mesh where the field d (one value per vertex) crosses zero, so a colour can end exactly there."""
    d = np.where(np.abs(d) < 1e-5, 1e-5, d); s = d > 0; k = s[F].sum(1); mix = (k == 1) | (k == 2)
    if not mix.any(): return V, W, F
    T = F[mix]; one = np.where((k[mix] == 1)[:, None], s[T], ~s[T]).argmax(1); r = np.arange(len(T)); a, b, c = T[r, one], T[r, (one + 1) % 3], T[r, (one + 2) % 3]
    E = np.sort(np.vstack([np.c_[a, b], np.c_[a, c]]), 1); u, ix = np.unique(E, axis=0, return_inverse=True); ix = ix.reshape(-1); t = (d[u[:, 0]] / (d[u[:, 0]] - d[u[:, 1]]))[:, None]; nV = V[u[:, 0]] * (1 - t) + V[u[:, 1]] * t; nW = W[u[:, 0]] * (1 - t) + W[u[:, 1]] * t; ab, ac = ix[:len(T)] + len(V), ix[len(T):] + len(V)
    return np.vstack([V, nV]), np.vstack([W, nW]), np.vstack([F[~mix], np.c_[a, ab, ac], np.c_[ab, b, c], np.c_[ab, c, ac]])
def hand_half(grow):
    """The ape's own hand and arm pushed outward: gloves made from it bend with every finger."""
    from . import ape; d = np.load(ape.CACHE + '/half_6200.npz'); V, T = d['closed'].astype(float), d['t']; n = N.smooth_normals(V, T); return V + n * grow, T, None
def garment(p, name, grow, keep, tris, tint, shape=None, mat='cloth', smooth=8, cuts=(), hand=False):
    """Cloth grown from the ape's skin, trimmed by keep(centres), smoothed so it drapes, and weighted like the body beneath."""
    import bpy; from . import bl, ape; V, F, s = hand_half(grow) if hand else body_half(grow); c = V[F].mean(1); F = F[keep(c)]; u, ix = np.unique(F, return_inverse=True); V = V[u].copy(); F = ix.reshape(-1, 3)
    e = np.unique(np.sort(np.vstack([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); mid = V[:, 0] < 1e-6
    for _ in range(smooth):  # umbrella smoothing; the centre line stays on the centre
        a = np.zeros_like(V); n = np.zeros(len(V)); np.add.at(a, e[:, 0], V[e[:, 1]]); np.add.at(a, e[:, 1], V[e[:, 0]]); np.add.at(n, e[:, 0], 1); np.add.at(n, e[:, 1], 1); V = V * .5 + a / np.maximum(n, 1)[:, None] * .5; V[mid, 0] = 0
    if shape: V = shape(V); V[mid, 0] = 0
    o = bl.mesh_obj('g', V, F); bl.apply_mod(o, 'DECIMATE', ratio=min(1., tris / 2 / len(F))); V = bl.coords(o); F, _ = bl.tris(o); bpy.data.objects.remove(o); V[V[:, 0] < .004, 0] = 0
    from scipy.spatial import cKDTree; d = np.load(ape.CACHE + '/half_6200.npz'); src = d['tag'] == 0; dd, ii = cKDTree(d['closed'][src]).query(V, k=4); w = 1 / (dd + 1e-4) ** 2; w /= w.sum(1, keepdims=True); W = (d['W'][src][ii] * w[..., None]).sum(1)
    from . import ape_export as X; r = X.full(d, None, V, F, np.zeros((len(F), 3, 2)), W, {}); V, F, W, bn = r[0], r[1], r[3], r[4]
    for f in cuts: V, W, F = cut_along(V, W, F, f(V))
    Nn = N.smooth_normals(V, F); C = None
    if cuts and callable(tint):  # one colour per face, and the vertices divided where two colours meet
        t = tint(V[F].mean(1), Nn[F].mean(1)); names, ti = np.unique(t.astype(str), return_inverse=True); key, inv = np.unique(np.c_[F.ravel(), np.repeat(ti.reshape(-1), 3)], axis=0, return_inverse=True); V, W, Nn, F = V[key[:, 0]], W[key[:, 0]], Nn[key[:, 0]], inv.reshape(-1, 3); C = np.array([lin(q) for q in names])[key[:, 1]]
    fn = np.abs(unit(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]))); U = np.empty((len(F), 3, 2)); ax = fn.argmax(1)
    for a, (i, j) in enumerate(((1, 2), (0, 2), (0, 1))): m = ax == a; U[m] = V[F[m]][:, :, [i, j]]
    p.skins.append(dict(name=name, V=V, F=F, U=U / .16, W=W, bn=bn, N=Nn, C=C if C is not None else np.array([lin(t) for t in tint(V, Nn)]) if callable(tint) else np.tile(lin(tint), (len(V), 1)), mat=mat)); return V, F
def fuse(*parts):
    """Paints by region: (mask function, colour) in order, later wins."""
    def f(V, Nn): T = np.array([parts[0][1]] * len(V), object); [T.__setitem__(m(V), c) for m, c in parts[1:]]; return T
    return f
neck = lambda c: (c[:, 2] > .572) & (np.hypot(c[:, 0], (c[:, 1] - .012) * 1.1) < .152)   # the hole a head goes through
sleeve = lambda c, t: (arm(c) > t) & ((c[:, 0] > .245) | (c[:, 2] > .475))   # where a sleeveless thing stops
arm = lambda c: (c - A.S) @ A.ARM; fore = lambda c: (c - A.E) @ A.FORE; X_ = lambda V: np.abs(V[:, 0])
@piece('torso_tunic')
def _(p):
    skirt = lambda V: V + np.stack([np.sign(V[:, 0]) * .040 * np.clip((.385 - V[:, 2]) / .10, 0, 1), np.sign(V[:, 1] - .01) * .034 * np.clip((.385 - V[:, 2]) / .10, 0, 1), 0 * V[:, 0]], 1)
    garment(p, 'tunic', .033, lambda c: (c[:, 2] > .292) & (c[:, 2] < .640) & ~sleeve(c, .062) & ~neck(c), 1900, fuse((None, '#c23a30'), (lambda V: V[:, 0] > 0, '#f1e8d3'), (lambda V: V[:, 2] < .318, HAZ)), skirt)
    k = p.on('Hips'); ring(k, [(np.sin(t) * .218, -.008 - np.cos(t) * .200, .388 + .005 * np.sin(t * 5)) for t in np.linspace(0, 2 * np.pi, 37)], .0095, 'rope', 8, tint='#c9a878'); ball(k, (.05, -.210, .386), .018, 'rope', (9, 6), tint='#c9a878'); [k.tube([(.05, -.212, .382), (.05 + s * .014, -.226, .334), (.05 + s * .02, -.232, .296)], [.008, .008, .010], 'rope', 7, collide=False, tint='#c9a878') for s in (-1, 1)]
    k = p.on('Chest'); c = np.array([0, -.202, .455]); u, w = np.array([1, 0, 0]), np.array([0, .10, 1]); pts = [(-.052, .055), (.052, .055), (.052, .0), (.028, -.045), (0, -.062), (-.028, -.045), (-.052, 0)]; card(k, [c + u * a + w * b for a, b in pts][::-1][::-1], .005, 'cardboard', tint='#f4efe2'); q = c + np.array([0, -.005, 0]); [card(k, [q + u * a + w * b for a, b in z], .002, 'paper', tint=RED) for z in ([(-.008, -.048), (.008, -.048), (.008, .046), (-.008, .046)], [(-.036, .008), (.036, .008), (.036, .024), (-.036, .024)])]
@piece('torso_hoodie')
def _(p):
    garment(p, 'hoodie', .032, lambda c: (c[:, 2] > .276) & (c[:, 2] < .660) & (np.where(c[:, 0] > .40, fore(c) < .150, True)) & ~neck(c), 3000, fuse((None, '#3a4a63'), (lambda V: V[:, 2] < .306, '#2a3648'), (lambda V: (X_(V) > .40) & (((np.c_[X_(V), V[:, 1:]] - A.E) @ A.FORE) > .125), '#2a3648')))
    s = Sculpt(); s.torus((0, .080, .592), .140, .038, .02, rot(28, 0, 0)).ell((0, .185, .545), (.115, .050, .080), .05); s.ell((0, .06, .655), (.145, .125, .06), .02, None, carve=True); k = p.on('Chest'); blob(k, 'hood', s, (-.22, -.12, .42), (.22, .29, .72), .012, 700, 'fabric', tint='#33425a')
    for x in (-1, 1): k.tube([(x * .045, -.160, .565), (x * .047, -.208, .520), (x * .044, -.213, .440)], .0045, 'rope', 6, collide=False, tint='#f4efe2'); k.tube([(x * .044, -.213, .440), (x * .044, -.213, .424)], .0065, 'steel', 6, collide=False, tint=STEEL)
    k = p.on('Spine'); sheet(k, lambda u, v: np.array([(u - .5) * (.23 - .06 * v), -.196 - .018 * np.sin(np.pi * u) - .004, .338 + .080 * v]), 8, 4, 'fabric', tint='#2f3d53', th=.006); k = p.on('Chest'); c = np.array([0, -.211, .455]); [card(k, [c + [a, 0, b] for a, b in z], .002, 'plain', tint=HAZ) for z in ([(-.045, -.015), (-.049, .018), (-.022, .002), (0, .028), (.022, .002), (.049, .018), (.045, -.015)],)] if False else [k.poly([c + [a, 0, b] for a, b in z], 'plain', thick=.003, collide=False, tint=HAZ) for z in ([(-.045, -.018), (.045, -.018), (.045, 0), (-.045, 0)], [(-.045, 0), (-.022, 0), (-.049, .024)], [(-.022, 0), (.022, 0), (0, .030)], [(.022, 0), (.045, 0), (.049, .024)])]
@piece('torso_jacket')
def _(p):
    garment(p, 'jacket', .034, lambda c: (c[:, 2] > .290) & (c[:, 2] < .660) & (np.where(c[:, 0] > .40, fore(c) < .165, True)) & ~neck(c) & ~((c[:, 1] < -.02) & (c[:, 0] < .050 + .10 * np.clip(.50 - c[:, 2], 0, 1) * .3)), 2700, fuse((None, '#7a4a2c'), (lambda V: V[:, 2] < .320, '#5a3520'), (lambda V: (X_(V) > .40) & (((np.c_[X_(V), V[:, 1:]] - A.E) @ A.FORE) > .140), '#5a3520')))
    k = p.on('Chest'); s = Sculpt(); s.torus((0, .014, .596), .160, .030, .015, rot(14, 0, 0)); s.box((0, -.19, .585), (.056, .10, .09), .01, .015, None, carve=True); blob(k, 'collar', s, (-.24, -.24, .5), (.24, .24, .70), .011, 620, 'wool', tint='#e9ddc6')
    for x, z, y, c, n in ((.105, .470, -.152, RED, 5), (-.112, .440, -.158, TEAL, 4), (-.095, .500, -.140, HAZ, 3)): nrm = unit([x * 2.2, -1, .1]); u = unit(np.cross([0, 0, 1], nrm)); w = np.cross(nrm, u); q = np.array([x, y - .042, z]); a = np.linspace(0, 2 * np.pi, n + 1)[:-1] + .4; card(k, [q + (u * np.cos(t) + w * np.sin(t)) * .026 for t in a], .004, 'fabric', tint=c)
    q = np.array([0, .206, .455]); a = np.linspace(0, 2 * np.pi, 15)[:-1]; card(k, [q + np.array([-np.cos(t), .02 * np.sin(t), np.sin(t)]) * .075 for t in a][::1], .005, 'fabric', tint=INK); k.poly([q + [.040 * s_, .006, b] for s_, b in ((1, -.028), (-1, -.028), (-1, .010), (1, .010))], 'paper', thick=.003, collide=False, tint=HAZ)
@piece('torso_armor')
def _(p):
    k = p.on('Chest'); V, F, s = body_half(.038, .017); c = V[F].mean(1)
    for front in (True, False):
        m = (c[:, 2] > .325) & (c[:, 2] < .572) & ~sleeve(c, .018) & ((c[:, 1] < -.030) if front else (c[:, 1] > .045)); f = F[m]; u, ix = np.unique(f, return_inverse=True); v = V[u]; f = ix.reshape(-1, 3); import bpy; from . import bl; o = bl.mesh_obj('a', v, f); bl.apply_mod(o, 'DECIMATE', ratio=min(1., 96 / len(f))); v = bl.coords(o); f, _x = bl.tris(o); bpy.data.objects.remove(o); v[v[:, 0] < .01, 0] = 0
        for sg in (1, -1): vv = v * [sg, 1, 1]; ff = f if sg > 0 else f[:, ::-1]; k.raw(vv, ff, 'cardboard', collide=False, tint='#fff4e4'); k.raw(vv * [1, .955, 1], ff[:, ::-1], 'cardboard', collide=False, tint='#c9a878')
    for s_ in (-1, 1): k.plank((s_ * .118, -.130, .600), (s_ * .120, .120, .605), .045, .006, 'cardboard', tint='#e9cda0', collide=False); tape(k, (s_ * .118, -.170, .566), (s_ * .118, -.105, .607), .05, unit([0, -.55, .8])); ring(k, [(s_ * (.185 + .010 * np.cos(t)), -.10 + (t / np.pi) * .19, .400) for t in np.linspace(0, np.pi, 9)], .009, 'rope', 7, tint='#c9a878')
    q = np.array([0, -.216, .455]); [k.poly([q + [a, 0, b] for a, b in z], 'paper', thick=.004, collide=False, tint=RED) for z in ([(0, -.040), (.038, .006), (0, .016)], [(0, -.040), (0, .016), (-.038, .006)], [(.038, .006), (.030, .024), (.012, .026), (0, .016)], [(-.038, .006), (0, .016), (-.012, .026), (-.030, .024)])]

@piece('neck_medallion')
def _(p):
    k = p.on('Chest'); t = np.linspace(.40, 2 * np.pi - .40, 21); L = [(np.sin(a) * .150, .012 - np.cos(a) * .125, .592 - .030 * (1 + np.cos(a)) * .5) for a in t]
    for s in (0, 1): k.tube([L[0 if s else -1], ((.036 if s else -.036), -.168, .515), (0, -.190, .452)], .0075, 'fabric', 6, collide=False, tint=RED)
    k.tube(L, .0075, 'fabric', 6, collide=False, tint=RED); c = np.array([0, -.198, .420]); n = unit([0, -1, .12]); disc(k, c, n, .040, .010, 'gold', 21, tint=HAZ); ring(k, [c + n * .004 + np.array([np.cos(a), .12 * np.sin(a), np.sin(a)]) * (.041 + .0022 * (i % 2)) for i, a in enumerate(np.linspace(0, 2 * np.pi, 43))], .0042, 'gold', 5, tint='#ffd86a'); st = [(np.cos(a) * (.024 if j % 2 == 0 else .010), np.sin(a) * (.024 if j % 2 == 0 else .010)) for j, a in enumerate(np.linspace(np.pi / 2, 2.5 * np.pi, 11)[:-1])]; [k.poly([c + n * .008, c + n * .008 + [st[j][0], 0, st[j][1]], c + n * .008 + [st[(j + 1) % 10][0], 0, st[(j + 1) % 10][1]]], 'plain', thick=.003, collide=False, tint=RED) for j in range(10)]
@piece('neck_scarf')
def _(p):
    k = p.on('Chest'); s = Sculpt(); s.torus((0, .004, .592), .140, .040, .02, rot(8, 0, 0)).torus((0, -.004, .560), .150, .034, .02, rot(-6, 0, 6)).ell((.050, -.160, .560), (.046, .036, .040), .03); V, F = N.shaped(s, np.array([-.24, -.24, .48]), np.array([.24, .24, .66]), .010, lambda V, Nn: V + Nn * (.004 * np.sin(np.arctan2(V[:, 0], -V[:, 1]) * 22))[:, None], 1300, ('cos', 'scarf')); a = np.arctan2(V[:, 0], -V[:, 1]); col = np.where((np.floor((a + 9) / .42).astype(int) % 3 == 0)[:, None], lin('#f4efe2'), lin(RED)); k.raw(V, F, 'wool', N=N.smooth_normals(V, F), smooth=True, collide=False, tint=col)
    for i, (x, l, d) in enumerate(((.030, .25, .010), (.078, .20, .0))):
        for j in range(5): v0, v1 = j / 5, (j + 1) / 5; sheet(k, lambda u, v: (lambda q: np.array([x + (u - .5) * .062 + .016 * np.sin(q * 3 + i), -.186 - d - .022 * np.sin(q * np.pi), .555 - l * q]))(v0 + v * (v1 - v0)), 4, 2, 'wool', th=.010, tint='#f4efe2' if j % 2 else RED)
        [k.tube([(x + (q - 2) * .012 + .016 * np.sin(3 + i), -.190 - d, .555 - l), (x + (q - 2) * .013 + .016 * np.sin(3 + i), -.190 - d, .555 - l - .028)], .0035, 'wool', 5, collide=False, tint=RED) for q in range(5)]

# ---- backs, shoulders, hands ---------------------------------------------------------------------------------------
@piece('back_pack')
def _(p):
    k = p.on('Chest'); s = Sculpt(); s.box((0, .235, .415), (.125, .062, .130), .045, .03); s.ell((0, .235, .535), (.110, .062, .040), .04); blob(k, 'pack', s, (-.2, .10, .22), (.2, .36, .62), .013, 900, 'fabric', tint='#4d6b45'); s = Sculpt(); s.box((0, .312, .375), (.085, .030, .062), .026, .02); blob(k, 'pocket', s, (-.14, .24, .28), (.14, .38, .48), .011, 420, 'fabric', tint='#3c5636')
    sheet(k, lambda u, v: np.array([(u - .5) * .215, .300 + .012 * np.sin(np.pi * v) - .040 * max(0, v - .72) / .28, .455 + .130 * v]), 6, 6, 'fabric', tint='#3c5636', th=.007); [k.plank((x, .316, .480), (x, .318, .420), .022, .006, 'leather', up=(0, 1, 0), tint='#7a4a2c', collide=False) for x in (-.055, .055)]; [k.box((x, .324, .438), (.026, .008, .020), 'gold', tint='#e0a24a', bevel=.003, collide=False) for x in (-.055, .055)]
    k.tube([(-.165, .235, .600), (.165, .235, .600)], .050, 'wool', 16, collide=False, tint='#c9503a'); [ring(k, [(x, .235 + np.cos(a) * .0525, .600 + np.sin(a) * .0525) for a in np.linspace(0, 2 * np.pi, 17)], .0055, 'leather', 6, tint='#7a4a2c') for x in (-.09, .09)]; k.tube([(.150, .250, .300), (.150, .250, .390), (.150, .250, .400), (.150, .250, .425)], [.032, .032, .018, .018], 'steel', 14, collide=False, tint='#8fa3b0')
    for x in (-1, 1): k.tube([(x * .085, .185, .530), (x * .115, .080, .608), (x * .120, -.050, .592), (x * .118, -.150, .510), (x * .130, -.168, .420), (x * .185, -.080, .345), (x * .178, .080, .335), (x * .110, .190, .330)], .0125, 'leather', 7, collide=False, tint='#7a4a2c')
@piece('back_wings')
def _(p):
    c = p.on('Chest'); c.box((0, .170, .470), (.070, .030, .150), 'cardboard', bevel=.010, collide=False); [c.plank((-.05, .188, .47 + z), (.05, .188, .47 + z), .028, .003, 'tape', up=(0, 1, 0), tint='#a7adb3', collide=False) for z in (-.04, .04)]; [c.tube([(x * .035, .160, .540), (x * .115, .060, .605), (x * .122, -.060, .580), (x * .130, -.160, .470), (x * .185, -.060, .390), (x * .100, .160, .400)], .0065, 'rope', 6, collide=False, tint='#c9a878') for x in (-1, 1)]
    for s, nm in ((1, 'wing_l'), (-1, 'wing_r')):
        k = p.on('Chest', nm, (s * .035, .190, .490)); J = np.array([(0, 0, 0), (s * .17, .070, .150), (s * .40, .090, .170), (s * .56, .100, .060)]); k.tube(J, .0050, 'steel', 7, collide=False, tint='#aab1b8'); k.tube([J[0], (s * .16, .060, -.10), (s * .34, .085, -.20)], .0042, 'steel', 6, collide=False, tint='#aab1b8')
        for r, (n, l0, l1, c0, th) in enumerate(((13, .34, .24, '#f4efe2', 0), (11, .22, .16, '#e3dccb', .010), (8, .13, .10, '#e9b51b', .018))):
            for i in range(n):
                t = i / (n - 1); q = np.array([np.interp(t * 3, range(4), J[:, a]) for a in range(3)]); ang = np.radians(np.interp(t, [0, .45, 1], [-88, -72, -18])); l = l0 + (l1 - l0) * abs(t - .55) * 1.6; d = np.array([s * np.cos(ang), .05, np.sin(ang)]); w = np.array([s * np.sin(ang), 0, -np.cos(ang)]) * s
                sheet(k, lambda u, v: q + np.array([0, .004 + th, 0]) + d * l * v + w * (u - .5) * .082 * np.sin(np.pi * np.clip(.16 + v * .80, 0, 1)) + np.array([0, .012 * np.sin(v * 2.4) - .010 * (2 * u - 1) ** 2, 0]), 2, 5, 'feather', th=.002, tint=c0)
        p.sway(nm, (0, 0, 1), 1.7, 9 * s)
@piece('back_cape')
def _(p):
    c = p.on('Chest'); c.tube([(np.sin(a) * .158, .010 - np.cos(a) * .140, .572 + .012 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 33)], .015, 'fabric', 8, caps=False, collide=False, tint='#f4efe2'); disc(c, (0, -.142, .580), (0, -1, .2), .020, .012, 'gold', 14, tint=HAZ)
    k = p.on('Chest', 'cloth', (0, .100, .575)); f = lambda u, v: (lambda a, w: np.array([np.sin(a) * (.170 + .16 * v) * (1 + .05 * w), .03 + np.cos(a) * (.075 + .19 * v ** 1.4) + .020 * v * w, -.02 - .350 * v + .010 * w * v]))((u - .5) * 2.5, np.cos((u - .5) * 2.5 * 7)); nu, nv = 12, 8
    for i in range(nu):
        for j in range(nv): sheet(k, lambda u, v: f((i + u) / nu, (j + v) / nv), 2, 2, 'fabric', th=.004, tint='#d6332b' if (i + j) % 2 else '#f7f2e4')
    p.sway('cloth', (1, 0, 0), 1.3, 5)
@piece('shoulder_crow')
def _(p):
    o = np.array([.268, .022, .556]); k = p.on('UpperArm_L'); s = Sculpt(); s.ell(o + [0, .020, .070], (.050, .070, .056), .02, rot(-25, 0, 0)).cone(o + [0, .070, .060], o + [0, .150, .030], .032, .012, .02); blob(k, 'crow', s, o + [-.12, -.12, -.03], o + [.12, .22, .18], .0085, 620, 'wool', tint='#23262e')
    for x in (-1, 1): sheet(k, lambda u, v: o + [x * (.048 + .012 * np.sin(np.pi * v)), -.030 + .125 * v, .095 - .050 * v + (u - .5) * .060 * np.sin(np.pi * np.clip(.2 + v * .7, 0, 1))], 3, 6, 'feather', tint='#343946', th=.005); k.tube([o + [x * .018, .012, .022], o + [x * .020, .005, -.012]], .0045, 'plain', 6, collide=False, tint=HAZ); [k.tube([o + [x * .020, .005, -.010], o + [x * .020 + q * .012, -.022, -.014]], .0038, 'plain', 5, collide=False, tint=HAZ) for q in (-1, 0, 1)]
    h = p.on('UpperArm_L', 'head', o + [0, -.030, .118]); ball(h, (0, -.012, .026), .040, 'wool', (14, 10), tint='#23262e'); h.tube([(0, -.044, .024), (0, -.072, .018), (0, -.092, .008)], [.016, .011, .002], 'plain', 9, collide=False, tint=HAZ); [(disc(h, (x * .026, -.040, .038), unit([x * .7, -1, .25]), .0125, .005, 'plain', 14, tint='#f4efe2'), disc(h, (x * .0275, -.0435, .0385), unit([x * .7, -1, .25]), .0055, .004, 'plain', 8, tint=INK)) for x in (-1, 1)]; [sheet(h, lambda u, v: np.array([(i - 1) * .010 + (u - .5) * .012, .010 + .022 * v, .062 + .030 * v]), 1, 3, 'feather', tint='#343946') for i in range(3)]; p.sway('head', (0, 0, 1), 1.1, 24)
@piece('shoulder_pauldrons')
def _(p):
    for sg, sf in ((1, '_L'), (-1, '_R')):
        k = p.on('UpperArm' + sf); m = np.array([sg, 1, 1])
        for i, (g, w, a0) in enumerate(((.098, .150, -.055), (.090, .130, .010), (.080, .105, .065))): c = A.S + A.ARM * a0; up = unit(np.cross(A.ARM, [0, 1, 0]) * -1); up = up if up[2] > 0 else -up; sheet(k, lambda u, v: (c + A.ARM * (v * .085) + (up * np.cos((u - .5) * 2.5) + np.array([0, 1, 0]) * np.sin((u - .5) * 2.5)) * (g + .010 * (1 - v))) * m, 6, 1, 'cardboard', th=.006 if sg > 0 else -.006, tint='#fff4e4' if i % 2 == 0 else '#e0bd8c')
        c = (A.S + A.ARM * -.015 + up * .108) * m; disc(k, c, up * m, .034, .003, 'paper', 16, tint=RED); [k.poly([c + (up * .003 + A.ARM * a + np.array([0, 1, 0]) * b) * m for a, b in z][::sg], 'paper', thick=.002, collide=False, tint='#f7d36a') for z in ([(-.018, -.016), (-.018, .016), (.020, 0)],)]; k.tube([(A.S + A.ARM * .01 + np.array([0, -.092, -.03])) * m, (A.S + A.ARM * .01 + np.array([.0, 0, -.105])) * m, (A.S + A.ARM * .01 + np.array([0, .092, -.03])) * m], .006, 'rope', 6, collide=False, tint='#c9a878')
@piece('hands_gauntlets')
def _(p):
    for sg, sf in ((1, '_L'), (-1, '_R')):
        m = np.array([sg, 1, 1]); u, w = unit(np.cross(A.FORE, [0, 1, 0])), np.array([0, 1, 0]); w = np.cross(A.FORE, u); k = p.on('Forearm' + sf); f = lambda a, t, g=0: (A.E + A.FORE * t + (u * np.cos(a) + w * np.sin(a)) * (np.interp(t, [.06, .12, .20, .235], [.112, .100, .094, .104]) + g)) * m
        sheet(k, lambda a, v: f(a * 2 * np.pi, .065 + .170 * v), 18, 5, 'cardboard', th=.006 * sg, tint='#fff1dc'); [ring(k, [f(a, t, .004) for a in np.linspace(0, 2 * np.pi, 21)], .0062, 'tape', 6, tint='#b9bec4') for t in (.078, .118, .158, .198)]; [disc(k, f(a, .215, .006), unit((u * np.cos(a) + w * np.sin(a)) * m), .009, .008, 'steel', 8, tint=STEEL) for a in np.linspace(0, 2 * np.pi, 9)[:-1]]
        h = p.on('Hand' + sf); [h.poly([A.hand(x, y, n) * m for x, y, n in z][::sg], 'cardboard', thick=.006, collide=False, tint='#e9cda0') for z in ([(.012, -.036, .030), (.075, -.044, .027), (.075, .044, .027), (.012, .036, .030)],)]; [disc(h, A.hand(.070, y, .031) * m, A.HN * m, .010, .010, 'steel', 9, tint='#c4cad0') for y in (-.030, 0, .030)]; h.poly([A.hand(x, y, .0335) * m for x, y in ((.030, -.045), (.044, -.045), (.044, .045), (.030, .045))][::sg], 'tape', thick=.002, collide=False, tint='#a7adb3')
@piece('hands_mittens')
def _(p):
    from skimage import measure; s = A.sculpt(fur=False, carve_mouth=False); h = .0062; lo, hi = np.array([.50, -.16, -.02]), np.array([.78, .10, .29]); n = np.ceil((hi - lo) / h).astype(int) + 1; X = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * h for i in range(3)], indexing='ij'), -1).reshape(-1, 3); BODY[('mitt', 0)] = None; f = np.concatenate([s(q) for q in np.array_split(X, 30)]).reshape(n) - .0085; V, F, _, _ = measure.marching_cubes(f, 0); V = V * h + lo; fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); g = s.grad(V[F].mean(1)); F = F if (fn * g).sum() > 0 else F[:, ::-1]; BODY[(.0085, .0125)] = (V, F, s)
    garment(p, 'mittens', .0085, lambda c: (c - A.W) @ A.FORE > -.030, 2200, fuse((None, '#c9503a'), (lambda V: ((np.c_[X_(V), V[:, 1:]] - A.W) @ A.FORE) < .004, '#f4efe2')), mat='knit', smooth=5); del BODY[(.0085, .0125)]
    for sg, sf in ((1, '_L'), (-1, '_R')): k = p.on('Forearm' + sf); u = unit(np.cross(A.FORE, [0, 1, 0])); w = np.cross(A.FORE, u); m = np.array([sg, 1, 1]); [ring(k, [(A.W + A.FORE * t + (u * np.cos(a) + w * np.sin(a)) * .061) * m for a in np.linspace(0, 2 * np.pi, 21)], .0095, 'wool', 7, tint='#f4efe2' if i % 2 == 0 else '#c9503a') for i, t in enumerate((-.055, -.040, -.025))]
@piece('wrist_watch')
def _(p):
    k = p.on('Forearm_L'); u = unit(np.cross(A.FORE, [0, 1, 0])); u = u if u @ A.HN > 0 else -u; w = np.cross(A.FORE, u); c = A.W - A.FORE * .062; sheet(k, lambda a, v: c + A.FORE * (v - .5) * .034 + (u * np.cos(a * 2 * np.pi) + w * np.sin(a * 2 * np.pi)) * .066, 22, 1, 'leather', th=.004, tint='#7a4a2c'); f = c + u * .072; disc(k, f, u, .034, .012, 'cardboard', 22, tint='#ffffff'); disc(k, f + u * .007, u, .029, .003, 'paper', 22, tint='#fdf8ea'); [k.plank(f + u * .0088 + (A.FORE * np.cos(a) + w * np.sin(a)) * .021, f + u * .0088 + (A.FORE * np.cos(a) + w * np.sin(a)) * .027, .003, .001, 'plain', up=u, tint=INK, collide=False) for a in np.linspace(0, 2 * np.pi, 13)[:-1]]
    k.plank(f + u * .0095, f + u * .0095 + (A.FORE * .5 + w * .8) * .015, .0045, .0015, 'plain', up=u, tint='#3f7bff', collide=False); h = p.on('Forearm_L', 'hand', f + u * .0105); h.plank(np.zeros(3) - (A.FORE * -.6 + w * .8) * .006, (A.FORE * -.6 + w * .8) * .024, .0025, .0015, 'plain', up=u, tint=RED, collide=False); disc(h, (0, 0, 0), u, .0035, .003, 'plain', 8, tint=RED); p.spin('hand', tuple(u), 30)
GRIP = A.hand(.058, 0, -.030); ACROSS = -A.HY   # held things lie across the palm and stick out on the thumb side
@piece('held_sword')
def _(p):
    k = p.on('Hand_R'); m = np.array([-1, 1, 1]); a, d, n = GRIP * m, ACROSS * m, A.HN * m; k.tube([a - d * .075, a + d * .055], .0150, 'rope', 10, collide=False, tint='#7a4a2c'); ball(k, a - d * .085, .022, 'gold', (10, 7), tint=HAZ); k.plank(a + d * .062 - A.HX * m * .075, a + d * .062 + A.HX * m * .075, .040, .030, 'fabric', up=n, tint=INK, bevel=.010, collide=False)
    P = [(0, .026), (.10, .030), (.50, .027), (.58, .017), (.62, .003)]; c = a + d * .075; e = A.HX * m
    for sd in (1, -1): V = np.array([[c + d * l - e * wd * 1.5, c + d * l + n * sd * .015 * (wd / .030), c + d * l + e * wd * 1.5] for l, wd in P]).reshape(-1, 3); F = np.array([q for i in range(len(P) - 1) for j in range(2) for q in ([i * 3 + j, i * 3 + j + 1, (i + 1) * 3 + j + 1], [i * 3 + j, (i + 1) * 3 + j + 1, (i + 1) * 3 + j])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F = F if (fn @ (n * sd)).sum() > 0 else F[:, ::-1]; k.raw(V, F, 'fabric', collide=False, tint='#d9dfe4')
    [k.plank(c + d * l - e * .035, c + d * l + e * .035, .030, .0265 - .0 * l, 'tape', up=n, tint='#a7adb3', collide=False) for l in (.02, .30)]
@piece('held_shield')
def _(p):
    k = p.on('Forearm_L'); n = unit(np.cross(A.FORE, [0, 1, 0])); n = n if n @ A.HN > 0 else -n; c = A.E + A.FORE * .150 + n * .085; u, w = A.FORE, np.cross(n, A.FORE); f = lambda r, h, a: c + (u * np.cos(a) + w * np.sin(a)) * r + n * h; prof = [(.232, -.020), (.238, -.012), (.236, -.004), (.200, .006), (.196, .012), (.110, .030), (.106, .036), (.04, .044), (0, .045)]; V = np.array([[f(r, h, a) for a in np.linspace(0, 2 * np.pi, 33)] for r, h in prof]); V2 = V.reshape(-1, 3); F = np.array([q for i in range(len(prof) - 1) for j in range(32) for q in ([i * 33 + j, i * 33 + j + 1, (i + 1) * 33 + j + 1], [i * 33 + j, (i + 1) * 33 + j + 1, (i + 1) * 33 + j])]); fn = np.cross(V2[F[:, 1]] - V2[F[:, 0]], V2[F[:, 2]] - V2[F[:, 0]]); F = F if (fn @ n).sum() > 0 else F[:, ::-1]; Nn = N.smooth_normals(V2, F); k.raw(V2, F, 'steel', N=Nn, smooth=True, collide=False, tint='#c4cad0'); k.raw(V2 - Nn * .005, F[:, ::-1], 'steel', N=-Nn, smooth=True, collide=False, tint='#8d949c')
    k.tube([c + n * .040 - w * .035, c + n * .075 - w * .030, c + n * .075 + w * .030, c + n * .040 + w * .035], .007, 'steel', 8, collide=False, tint='#8d949c'); [k.poly([c + n * (.0205 - .06 * 0) + (u * np.cos(a) + w * np.sin(a)) * r for a, r in ((t - .10, .125), (t + .10, .125), (t + .08, .185), (t - .08, .185))], 'paper', thick=.002, collide=False, tint=TEAL if i % 2 else HAZ) if False else None for i, t in enumerate(np.linspace(0, 2 * np.pi, 9)[:-1])]; [ring(k, [c - n * .010 + w * s * .055 + (u * 0 + w * np.cos(a) * .012 - n * np.sin(a) * .075) for a in np.linspace(0, np.pi, 9)], .007, 'leather', 6, tint='#7a4a2c') for s in (-1, 1)]
    st = [c + n * .034 + (u * np.cos(a) + w * np.sin(a)) * (.088 if j % 2 == 0 else .036) - n * (.012 if j % 2 == 0 else 0) for j, a in enumerate(np.linspace(0, 2 * np.pi, 11)[:-1])]; [k.poly([c + n * .046, st[j], st[(j + 1) % 10]], 'paper', collide=False, tint=RED) for j in range(10)]
@piece('held_lantern')
def _(p):
    a = GRIP; k = p.on('Hand_L'); k.tube([a - ACROSS * .05, a + ACROSS * .05], .008, 'planks', 8, collide=False, tint='#7a5a3a'); j = p.on('Hand_L', 'jar', a); d = np.array([0, 0, -1.]); j.tube([(0, 0, 0), (0, 0, -.035)], .003, 'steel', 6, collide=False, tint=STEEL); ring(j, [(np.sin(t) * .042, 0, -.075 + np.cos(t) * .040) for t in np.linspace(-1.5, 1.5, 13)], .003, 'steel', 6, tint=STEEL); j.tube([(0, 0, -.066), (0, 0, -.084)], .037, 'gold', 16, collide=False, tint='#c98a3a'); j.tube([(0, 0, -.084), (0, 0, -.094), (0, 0, -.160), (0, 0, -.170)], [.034, .044, .044, .036], 'plain', 18, collide=False, tint='#cfe8c0', emit=.55); [ball(j, (np.sin(i * 2.4) * .036, np.cos(i * 2.4) * .036, -.100 - i * .008), .0062, 'plain', (6, 4), tint='#e9ff9a', emit=3.) for i in range(7)]; p.sway('jar', (0, 1, 0), 2.1, 9)
@piece('held_staff')
def _(p):
    k = p.on('Hand_R'); m = np.array([-1, 1, 1]); a, d = GRIP * m, ACROSS * m; u = A.HX * m; w = np.cross(d, u); k.tube([a - d * .36, a - d * .1, a + d * .30, a + d * .52], [.0125, .0135, .0130, .0120], 'planks', 10, collide=False, tint='#a9824f'); [ring(k, [a + d * (.05 * i - .06) + (u * np.cos(t) + w * np.sin(t)) * .0145 for t in np.linspace(0, 2 * np.pi, 11)], .004, 'tape', 5, tint='#a7adb3') for i in range(4)]
    for i in range(30): t = i * 2.4; r = .010 + .022 * ((i * 7) % 5) / 5; o = (u * np.cos(t) + w * np.sin(t)); k.tube([a - d * .34 + o * .010, a - d * .42 + o * (r + .012), a - d * .54 + o * (r * 1.9 + .016)], [.0050, .0045, .0030], 'rope', 4, collide=False, tint='#d9b56a')
    ring(k, [a - d * .375 + (u * np.cos(t) + w * np.sin(t)) * .026 for t in np.linspace(0, 2 * np.pi, 13)], .0055, 'rope', 6, tint=RED); c = a + d * .57
    for i in range(6): t = i * np.pi / 3 + .3; o = u * np.cos(t) + w * np.sin(t); k.tube([a + d * .50 + o * .012, a + d * .545 + o * .034, a + d * .61 + o * .026], [.0045, .0045, .003], 'planks', 5, collide=False, tint='#7a5a3a')
    k.tube([c - d * .030, c + d * .015, c + d * .060], [.006, .022, .002], 'crystal', 6, collide=False, tint='#58e0f0', emit=2.4)
@piece('aura_fireflies', preset='fireflies')
def _(p): pass
@piece('aura_sparkle', preset='sparkle')
def _(p): pass
@piece('aura_staff', preset='staff')
def _(p): pass

# ---- textures, export, preview -------------------------------------------------------------------------------------
OUT = paths.ASSETS + '/Cosmetics/Models'; TEX = paths.ASSETS + '/Textures'; WORK = paths.CACHE + '/cosmetics'
def textures(n=512):
    import cv2; L = paths.CACHE + '/tex/layers/'; rng = np.random.default_rng(1); y, x = np.mgrid[0:n, 0:n] / n; fine = cv2.GaussianBlur(rng.random((n, n)), (0, 0), 1.2); fine = (fine - fine.mean()) / fine.std(); soft = cv2.GaussianBlur(rng.random((n, n)), (0, 0), 22, borderType=cv2.BORDER_WRAP if False else cv2.BORDER_REFLECT); soft = (soft - soft.mean()) / soft.std(); T = {}
    g = lambda v: np.repeat(np.clip(v, 0, 1)[..., None], 3, 2)
    for t in ('cardboard', 'planks', 'plywood', 'steel', 'rubber', 'rope', 'crystal'): im = cv2.resize(cv2.imread(L + t + '_c.png'), (n, n), interpolation=cv2.INTER_AREA)[..., ::-1] / 255.; T[t] = im
    for t in ('steel', 'rubber', 'crystal', 'rope'): T[t] = np.clip(T[t] / T[t].mean() * .80, 0, 1)   # tints carry the colour
    T['planks'] = np.clip(T['planks'] / T['planks'].mean() * .72, 0, 1); T['plain'] = g(.93 + .012 * fine + .015 * soft); weave = .5 + .5 * np.sin(x * np.pi * 2 * 96) * np.sin(y * np.pi * 2 * 96); T['fabric'] = g(.84 + .10 * weave + .02 * fine + .03 * soft); T['tape'] = g(.86 + .05 * np.sin(y * np.pi * 2 * 60) + .03 * np.sin(x * np.pi * 2 * 60) + .04 * soft - .25 * (np.abs(soft) < .04))
    kx, ky = x * 22, y * 26; v = np.abs((kx % 1) - .5) * 2; stitch = np.sin(np.pi * (((ky + v * .5) % 1))) ** .7 * (1 - .35 * v); T['wool'] = g(.52 + .42 * stitch + .03 * fine); T['paper'] = g(.88 + .03 * fine + .05 * soft); T['gold'] = np.clip(np.stack([.98 + .03 * soft, .93 + .03 * soft, .80 + .04 * soft], -1) + .02 * fine[..., None], 0, 1); T['leather'] = g(.80 + .06 * cv2.GaussianBlur(fine, (0, 0), 2) * 2 + .05 * soft); T['checker'] = g(.95 - .75 * (((np.floor(x * 8) + np.floor(y * 8)) % 2) == 1)); T['feather'] = g(.86 + .09 * np.sin((y * 40 + np.abs(x - .5) * 34) * np.pi) - .20 * (np.abs(x - .5) < .02) + .02 * fine)
    A_ = np.zeros((n * 4, n * 4, 3)); [A_.__setitem__((slice(i // 4 * n, i // 4 * n + n), slice(i % 4 * n, i % 4 * n + n)), T[t]) for i, t in enumerate(TILES)]; w = lambda p_, a: cv2.imwrite(p_, (np.clip(a, 0, 1)[..., ::-1] * 255).astype(np.uint8)); w(TEX + '/T_Props.png', A_); w(TEX + '/T_Cloth.png', T['fabric'][:256, :256]); w(TEX + '/T_Knit.png', T['wool']); return A_
def flat(kit):
    """Kit parts -> arrays with atlas UVs. Each part gets its own window inside its tile, so nothing ever bleeds."""
    P, Nn, U, C = [], [], [], []; rng = np.random.default_rng(3)
    for q in kit.p:
        t = TILES.index({v: k for k, v in kit.atlas.items()}[q['L']]); uv = q['UV'] * MATS[TILES[t]][0]; lo, hi = uv.min((0, 1)), uv.max((0, 1)); s = min(1.8, .94 / max((hi - lo).max(), 1e-4)); w = (hi - lo) * s; o = .03 + rng.random(2) * np.maximum(0, .94 - w); uv = (uv - lo) * s + o; col, row = t % 4, t // 4; uv = np.stack([(col + uv[..., 0]) / 4, 1 - (row + 1 - uv[..., 1]) / 4], -1); P.append(q['P']); Nn.append(q['N']); U.append(uv); c = np.ones((*q['P'].shape[:2], 4)); c[..., :3] = np.sqrt(np.clip(q['C'][..., :3] / 2, 0, 1)); c[..., 3] = 1 - min(1., q['E'] / 3.); C.append(c)
    return (np.concatenate(P), np.concatenate(Nn), np.concatenate(U), np.concatenate(C)) if P else None
def make(key): f, kw = C[key]; p = Piece(key, **kw); f(p); return p
def shade(P, Nn, occ):
    """Soft contact shadow baked into the paint: hemisphere rays against everything else in the piece and the ape."""
    from mathutils import Vector; i = np.arange(24) + .5; ph = np.arccos(1 - i / 24 * .96); th = np.pi * (1 + 5 ** .5) * i; D = np.c_[np.cos(th) * np.sin(ph), np.sin(th) * np.sin(ph), np.cos(ph)]; key = np.round(np.c_[P.reshape(-1, 3) * 1500, Nn.reshape(-1, 3) * 8]).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); p_, n_ = P.reshape(-1, 3)[first], Nn.reshape(-1, 3)[first]; out = np.empty(len(p_))
    for j, (a, n) in enumerate(zip(p_, n_)): u = unit(np.cross(n, [0, 0, 1] if abs(n[2]) < .9 else [1, 0, 0])); w = np.cross(n, u); d = D[:, :1] * u + D[:, 1:2] * w + D[:, 2:] * n; o = Vector(a + n * .0025); out[j] = np.mean([1. if occ.ray_cast(o, Vector(q), .085)[0] is None else 0. for q in d])
    return (.42 + .58 * out)[inv.ravel()].reshape(P.shape[:2])
def export(keys=None):
    import bpy; from . import bl, ape, ape_export as X; from mathutils.bvhtree import BVHTree; from mathutils import Vector; os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True); d = np.load(ape.CACHE + '/half_6200.npz'); hv, ht = d['closed'], d['t']; bodyV = np.vstack([hv, hv * [-1, 1, 1]]); bodyF = np.vstack([ht, ht[:, ::-1] + len(hv)]); U = lambda v: [round(float(a), 5) for a in (-v[0], v[2], -v[1])]; index = []
    for key in keys or C:
        p = make(key); bl.reset(); mt = bl.mat('M_Cosmetic'); mc = bl.mat('M_Cloth'); objs = []; info = dict(key=key, hideFromWearer=p.hide, preset=p.preset, parts=[], motions=[], skins=[], anchors=[dict(name=n, position=dict(zip('xyz', U(q))), forward=dict(zip('xyz', U(f_))), up=dict(zip('xyz', U(u_)))) for n, q, f_, u_ in p.anchors]); tri = 0; arrays = {n: flat(g['kit']) for n, g in p.groups.items()}; every = [a[0] + p.groups[n]['pivot'] for n, a in arrays.items() if a]
        if every: Q = np.concatenate([bodyV[bodyF]] + every); occ = BVHTree.FromPolygons([Vector(v) for v in Q.reshape(-1, 3)], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(Q))])
        for n, a in arrays.items():
            g = p.groups[n]; P, Nn, UV, Cc = a; Cc[..., :3] *= np.sqrt(shade(P + g['pivot'], Nn, occ))[..., None]; key4 = np.round(np.c_[P.reshape(-1, 3) * 2e4, Nn.reshape(-1, 3) * 200, UV.reshape(-1, 2) * 8192, Cc.reshape(-1, 4) * 255]).astype(np.int64); _, first, inv = np.unique(key4, axis=0, return_index=True, return_inverse=True); F = inv.reshape(-1, 3); o = bl.mesh_obj(n, P.reshape(-1, 3)[first], F, uvs={'UVMap': UV.reshape(-1, 2)}, colors=Cc.reshape(-1, 4), mat=mt); o.data.normals_split_custom_set_from_vertices(Nn.reshape(-1, 3)[first].astype(np.float32).tolist()); objs.append(o); info['parts'].append(dict(name=n, bone=g['bone'], pivot=dict(zip('xyz', U(g['pivot']))))); tri += len(P)
        for m in p.motions: info['motions'].append(dict(name=m['name'], axis=dict(zip('xyz', U(np.array(m['axis'], float)))), speed=float(m['speed']), swing=float(m['swing'])))
        np.savez(f'{WORK}/{key}.npz', **{f'{n}|{x}': (v + p.groups[n]['pivot'] if x == 'P' else v) for n, a in arrays.items() for x, v in zip('PNUC', a)}, **{f'skin{i}|{x}': s[x] for i, s in enumerate(p.skins) for x in ('V', 'F', 'C')})
        opt = dict(use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR')
        if objs: bl.active(objs[0]); [o.select_set(True) for o in objs]; bpy.ops.export_scene.fbx(filepath=f'{OUT}/{key}.fbx', object_types={'MESH'}, bake_space_transform=True, **opt)
        if p.skins:
            bl.reset(); rig = X.armature(); so = []
            for s in p.skins:
                mm = bl.mat('M_' + s['mat'].capitalize()); o = X.skinned(s['name'], s['V'], s['F'], s['U'], s['W'], s['bn'], rig, mm); o.data.normals_split_custom_set_from_vertices(s['N'].astype(np.float32).tolist()); ca = o.data.color_attributes[0]; c = np.ones((len(s['F']) * 3, 4), np.float32); c[:, :3] = np.sqrt(np.clip(s['C'] / 2, 0, 1))[s['F']].reshape(-1, 3); ca.data.foreach_set('color', c.ravel()); so.append(o); info['skins'].append(dict(name=s['name'], material=s['mat'])); tri += len(s['F'])
            bl.active(rig); [o.select_set(True) for o in so]; bpy.ops.export_scene.fbx(filepath=f'{OUT}/{key}_skin.fbx', object_types={'ARMATURE', 'MESH'}, primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False, **opt)
        json.dump(info, open(f'{OUT}/{key}.json', 'w'), indent=1); index.append((key, tri))
    print(' '.join(f'{k}:{t}' for k, t in index)); return index
def preview(keys, out, cols=6, size=300):
    """A contact sheet of the ape wearing each piece, from the side it is best seen."""
    import bpy, cv2; from . import bl, ape, ape_export as X; bl.reset(); rig, objs, _ = X.assemble(lods=False); bl.world('#59636e', .9); bl.area((1.2, -1.6, 1.9), (0, 0, .6), 1.2, 55); bl.area((-1.6, -.6, 1.0), (0, 0, .6), 1.0, 20, '#9fd0ff'); bl.area((.2, 1.7, 1.5), (0, 0, .6), 1.0, 40, '#ffd9b0'); atlas = bpy.data.images.load(TEX + '/T_Props.png'); ims = []; tiles = {}
    def mat(img, name):
        m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .62; t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(vc.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs['Base Color']); nt.links.new(mx.outputs[2], b.inputs['Emission Color']); inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; nt.links.new(vc.outputs[1], inv.inputs[1]); mu = nt.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; mu.inputs[1].default_value = 3; nt.links.new(inv.outputs[0], mu.inputs[0]); nt.links.new(mu.outputs[0], b.inputs['Emission Strength']); return m
    HALF = lambda k: any(k.startswith(x) for x in ('gloves', 'watch', 'bracelet', 'computer', 'bracers', 'mittens', 'band_medic'))
    m1 = mat(atlas, 'props'); m2 = mat(bpy.data.images.load(TEX + '/T_Cloth.png'), 'cloth'); ape0 = next(o for o in objs if o.name.startswith('Ape_LOD0')); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 10; s.cycles.use_denoising = False; s.render.resolution_x = s.render.resolution_y = size; s.render.threads_mode = 'FIXED'; s.render.threads = 2; s.view_settings.view_transform = 'AgX'
    for key in keys:
        d = dict(np.load(f'{WORK}/{key}.npz')); info = json.load(open(f'{OUT}/{key}.json')); made = []; up = key.startswith('held_') and key not in ('held_shield', 'held_lantern')
        for o in objs: o.hide_render = up or not o.name.startswith('Ape_LOD0')
        if up:  # stand it upright in front of the camera
            m = np.array([-1, 1, 1.]); z = ACROSS * m; x = unit(A.HX * m - z * (A.HX * m @ z)); R = np.stack([x, np.cross(z, x), z], 1); R = R @ rot(rz=-60)
            for q in list(d): d[q] = (d[q] - GRIP * m) @ R + [0, 0, .55] if q.endswith('|P') else d[q] @ R if q.endswith('|N') else d[q]
        for n in {k.split('|')[0] for k in d}:
            if n.startswith('skin'): V, F, c = d[n + '|V'], d[n + '|F'], np.c_[d[n + '|C'], np.ones(len(d[n + '|C']))]; o = bl.mesh_obj(n, V, F, uvs={'UVMap': (V[F][:, :, [0, 2]] / .16).reshape(-1, 2)}, mat=m2); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', c.astype(np.float32).ravel())
            else: P, Nn, UV, Cc = (d[f'{n}|{x}'] for x in 'PNUC'); o = bl.mesh_obj(n, P.reshape(-1, 3), np.arange(P.size // 3).reshape(-1, 3), uvs={'UVMap': UV.reshape(-1, 2)}, mat=m1); o.data.normals_split_custom_set(Nn.reshape(-1, 3).astype(np.float32).tolist()); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); q = Cc.reshape(-1, 4).copy(); q[:, :3] = q[:, :3] ** 2 * 2; a.data.foreach_set('color', q.astype(np.float32).ravel())
            made.append(o)
        al = np.concatenate([bl.coords(o) for o in made]) if made else np.zeros((1, 3)); c = (al.min(0) + al.max(0)) / 2; r = max(.24, np.linalg.norm(al.max(0) - al.min(0)) * .62); view = np.array([.55, 1., .30]) if key.startswith(('back', 'wings', 'cape_', 'tail')) and key != 'cape_shirt_hero' else np.array([.55, -1., .28]); view /= np.linalg.norm(view); bl.camera(tuple(c + view * r * 3.4), tuple(c), 50); s.render.filepath = f'{WORK}/_{os.getpid()}.png'; bpy.ops.render.render(write_still=True); im = cv2.imread(s.render.filepath)[..., :3]; cv2.putText(im, key, (6, 14), 0, .42, (255, 255, 255), 1); ims.append(im); [bpy.data.objects.remove(o) for o in made]
    os.path.exists(f'{WORK}/_{os.getpid()}.png') and os.remove(f'{WORK}/_{os.getpid()}.png')
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    cv2.imwrite(out, np.vstack([np.hstack(ims[i:i + cols]) for i in range(0, len(ims), cols)]))
if __name__ == '__main__':
    cmd = sys.argv[1]; ks = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else [k for k in C]
    if cmd == 'textures': textures()
    if cmd == 'export': export(ks)
    if cmd == 'preview': preview([k for k in ks if not k.startswith('aura')], sys.argv[3])
