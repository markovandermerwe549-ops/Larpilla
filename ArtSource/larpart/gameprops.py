"""Things the game places and moves: the computer, shutters, toys, fuse boxes, the Understudy, the logo."""
from . import paths
import sys, numpy as np
from . import cosmetics as C_, nature as N
from .cosmetics import Piece, lathe, sheet, blob, card, disc, ball, ring, tape, TEAL, BONE, HAZ, RED, INK, STEEL
from .kit import rot, unit
from .sdf import Sculpt
G = {}; OUT = paths.ASSETS + '/Prefabs/Models'
def prop(key):
    def d(f): G[key] = (f, {}); return f
    return d
def root(p, name='body', pivot=(0, 0, 0)): return p.on('Root', name, pivot)
def bolt(k, c, n, r=.008, tint=STEEL): disc(k, c, n, r, .006, 'steel', 8, tint=tint)

@prop('computer')
def _(p):
    """A console an ape can stand at: a fat old monitor, a steep key panel and a colour desk with three sliders."""
    k = root(p); q = dict(collide=False); cream, tan, dark = '#f1e6cf', '#cdb98f', '#20262d'
    # the slope: x along the desk, u up the slope, n out of the keys
    R = rot(rx=47); c0 = np.array([0, -.250, .180]); s = lambda x, y, z: c0 + R @ np.array([x, y, z]); n, u = R @ np.array([0, 0, 1.]), R @ np.array([0, 1., 0])
    k.box((0, .035, .10), (1.18, .50, .20), 'plain', tint=tan, bevel=.018, **q); k.box((0, -.345, .034), (1.18, .035, .068), 'plain', tint=tan, bevel=.008, **q)
    for x in (-.59, .59): V = [(x, -.362, 0), (x, -.10, 0), (x, -.10, .30), (x, -.140, .300), (x, -.362, .062)]; k.poly(V if x > 0 else V[::-1], 'plain', tint=tan, collide=False)
    k.box(s(0, 0, -.020), (1.20, .350, .040), 'plain', R=R, tint=cream, bevel=.014, **q); k.box(s(-.230, 0, .001), (.680, .310, .006), 'plain', R=R, tint=dark, **q); k.box(s(.370, 0, .001), (.430, .310, .006), 'plain', R=R, tint=dark, **q); [bolt(k, s(x, y, .002), n, .009) for x in (-.582, .125, .583) for y in (-.155, .155)]
    # monitor
    T = rot(rx=-8); c = np.array([-.170, .060, .555]); f = lambda x, y, z: c + T @ np.array([x, y, z]); front = T @ np.array([0, -1., 0])
    k.box(f(0, .03, 0), (.74, .10, .52), 'plain', R=T, tint=cream, bevel=.028, **q)
    for (x, z, w, h) in ((-.342, 0, .056, .52), (.342, 0, .056, .52), (0, .236, .66, .048), (0, -.236, .66, .048)): k.box(f(x, -.035, z), (w, .06, h), 'plain', R=T, tint=cream, bevel=.014, **q)
    k.box(f(0, .16, .005), (.64, .20, .44), 'plain', R=T, tint=cream, bevel=.045, **q); k.box(f(0, .28, .005), (.44, .12, .32), 'plain', R=T, tint=tan, bevel=.04, **q); [k.box(f(0, .10 + i * .032, .227), (.36, .012, .014), 'rubber', R=T, tint=INK, **q) for i in range(5)]
    g = root(p, 'glass'); sheet(g, lambda a, b: f((a - .5) * .632, -.034 - .014 * (1 - (2 * a - 1) ** 2) * (1 - (2 * b - 1) ** 2), (b - .5) * .428), 10, 8, 'plain', two=False, tint='#071210')
    disc(k, f(.335, -.068, -.236), front, .010, .010, 'plain', 12, tint='#4df2c8', emit=3.); k.box(f(-.335, -.067, .150), (.044, .004, .058), 'paper', R=T @ rot(ry=6), tint='#ffe27a', **q); tape(k, f(.27, -.066, .262), f(.36, -.066, .205), .040, front); [k.tube([f(t * .02, .10, .24), f(t * .13, .13, .37), f(t * .18, .14, .44)], .0045, 'steel', 6, tint=STEEL, **q) for t in (-1, 1)]; [ball(k, f(t * .18, .14, .445), .013, 'plain', tint=RED) for t in (-1, 1)]
    # the colour lamp
    m = np.array([.390, .060, .515]); k.box(m, (.350, .34, .43), 'plain', tint=cream, bevel=.03, **q); k.box(m + [0, -.171, .010], (.262, .012, .262), 'plain', tint=dark, bevel=.004, **q); [bolt(k, m + [x, -.172, z], (0, -1, 0), .008) for x in (-.145, .145) for z in (-.185, .185)]; [k.box(m + [-.10 + i * .10, -.176, -.170], (.062, .008, .030), 'plain', tint=t, bevel=.003, **q) for i, t in enumerate((RED, '#3fc84e', '#3b82f6'))]
    k.tube([(-.36, .24, .05), (-.52, .33, .02), (-.70, .36, .012)], .012, 'rubber', 7, tint=INK, **q)
    p.anchors = [('screen', f(0, -.0515, 0), front, T @ np.array([0, 0, 1.])), ('keyBed', s(-.230, 0, .005), n, u), ('sliders', s(.370, 0, .005), n, u), ('swatch', m + [0, -.178, .010], (0, -1, 0), (0, 0, 1))]
@prop('campad')
def _(p):
    """The camera: a chunky tablet with a lens on its back, one on its front, and a handle on each side."""
    k = root(p); q = dict(collide=False); body, grip = '#2c333c', '#14181d'
    k.box((0, 0, 0), (.460, .036, .280), 'plain', tint=body, bevel=.012, **q); [k.box((x * .214, 0, z * .124), (.044, .046, .044), 'rubber', tint=TEAL, bevel=.012, **q) for x in (-1, 1) for z in (-1, 1)]
    for x in (-1, 1): k.tube([(x * .222, 0, .095), (x * .262, 0, .088), (x * .272, 0, .060), (x * .272, 0, -.060), (x * .262, 0, -.088), (x * .222, 0, -.095)], .0165, 'rubber', 10, tint=grip, **q)
    k.box((-.055, -.0185, .026), (.322, .004, .186), 'plain', tint='#05080a', **q)                      # surround of the picture
    k.tube([(0, .016, .035), (0, .050, .035)], [.056, .050], 'plain', 20, tint=grip, **q); k.tube([(0, .044, .035), (0, .054, .035)], [.052, .052], 'plain', 20, tint=HAZ, **q); disc(k, (0, .0555, .035), (0, 1, 0), .036, .004, 'plain', 20, tint='#16324a'); disc(k, (.010, .058, .046), (0, 1, 0), .009, .002, 'plain', 10, tint='#bfe4ff', emit=.6)
    disc(k, (-.055, -.0205, .1285), (0, -1, 0), .0095, .004, 'plain', 14, tint=grip); disc(k, (-.055, -.0228, .1285), (0, -1, 0), .0055, .002, 'plain', 12, tint='#3a6f9a', emit=.4); tape(k, (.12, .0195, -.08), (.20, .0195, -.03), .032, (0, 1, 0)); k.box((-.13, .0205, -.06), (.10, .003, .055), 'paper', R=rot(ry=-7), tint='#ffe27a', **q)
    l = root(p, 'lamp'); disc(l, (.090, .021, .100), (0, 1, 0), .011, .006, 'plain', 12, tint='#ffffff', emit=3.); disc(l, (-.020, -.0205, .1285), (0, -1, 0), .0060, .004, 'plain', 12, tint='#ffffff', emit=3.)
    p.anchors = [('screen', (-.055, -.0212, .026), (0, -1, 0), (0, 0, 1)), ('controls', (0, -.0182, 0), (0, -1, 0), (0, 0, 1)), ('back', (0, .060, .035), (0, 1, 0), (0, 0, 1)), ('front', (-.055, -.026, .1285), (0, -1, 0), (0, 0, 1))]
@prop('shutter')
def _(p):
    k = root(p); n = 24
    for i in range(n): z = (i + .5) / n * 3.0; k.poly([(-1.6, -.030, z - .055), (1.6, -.030, z - .055), (1.6, -.052, z), (-1.6, -.052, z)], 'steel', collide=False, tint='#6f7a86'); k.poly([(-1.6, -.052, z), (1.6, -.052, z), (1.6, -.030, z + .062), (-1.6, -.030, z + .062)], 'steel', collide=False, tint='#86929e'); k.poly([(1.6, .030, z - .062), (-1.6, .030, z - .062), (-1.6, .030, z + .062), (1.6, .030, z + .062)], 'steel', collide=False, tint='#5a636d')
    k.box((0, 0, .075), (3.2, .13, .15), 'steel', tint='#4a525c', bevel=.01, collide=False); [k.poly([(-1.6 + i * .32, -.067, .005), (-1.44 + i * .32, -.067, .005), (-1.34 + i * .32, -.067, .145), (-1.50 + i * .32, -.067, .145)], 'plain', collide=False, tint=HAZ) for i in range(10)]; [k.tube([(x - .09, -.066, .10), (x - .09, -.115, .10), (x + .09, -.115, .10), (x + .09, -.066, .10)], .011, 'steel', 7, collide=False, tint=INK) for x in (-.8, .8)]
@prop('gate_lamp')
def _(p): k = root(p, 'cage'); lathe(k, [(.075, 0), (.080, .010), (.075, .025)], 'steel', 14, two=False, tint=INK); [k.tube([(np.cos(a) * .062, np.sin(a) * .062, .02), (np.cos(a) * .060, np.sin(a) * .060, .11), (0, 0, .145)], .005, 'steel', 5, collide=False, tint=INK) for a in np.linspace(0, np.pi * 2, 5)[:-1]]; g = root(p, 'lamp'); lathe(g, [(.048, .02), (.048, .09), (.035, .118), (0, .128)], 'plain', 14, two=False, tint='#ffffff', emit=3.)
@prop('swing')
def _(p):
    k = root(p); L = 5.2; k.box((0, 0, -L), (.62, .30, .055), 'planks', tint=RED, bevel=.012, collide=False)
    for x in (-.27, .27): [k.tube([(x, 0, -i * .13), (x, 0, -i * .13 - .13)], .012 if i % 2 else .009, 'steel', 6, collide=False, tint='#9aa3ad' if i % 2 else '#7a838d') for i in range(int(L / .13))]; bolt(k, (x, 0, -L + .032), (0, 0, 1), .02)
@prop('rope')
def _(p): k = root(p); L = 4.0; k.tube([(0, 0, -z) for z in np.linspace(0, L, 21)], .026, 'rope', 9, collide=False, tint='#d9b98a'); [ball(k, (0, 0, -z), .062, 'rope', (12, 8), sq=(1, 1, .8), tint='#c9a878') for z in (L * .55, L * .70, L * .85, L)]; k.tube([(0, 0, -L), (0, 0, -L - .22)], [.036, .055], 'rope', 9, collide=False, tint='#e3c79a')
@prop('basketball')
def _(p): k = root(p); r = .122; ball(k, (0, 0, 0), r, 'rubber', (24, 16), tint='#e0702a'); t = np.linspace(0, 2 * np.pi, 33); [ring(k, P, .0022, 'plain', 4, tint=INK) for P in ([(np.cos(a) * r, np.sin(a) * r, 0) for a in t], [(np.cos(a) * r, 0, np.sin(a) * r) for a in t], [(np.cos(a) * r * .80, r * .60 * np.sign(1) * (.55 + .45 * np.cos(a * 2) * 0), np.sin(a) * r * .80) for a in t], [(np.cos(a) * r * .80, -r * .60, np.sin(a) * r * .80) for a in t])]
@prop('toy_crate')
def _(p):
    k = root(p); h = .24
    k.box((0, 0, 0), (h * 1.9, h * 1.9, h * 1.9), 'planks', tint='#c98a54', collide=False)
    for a in range(3):
        for u in (-1, 1):
            for v in (-1, 1): c = np.zeros(3); c[(a + 1) % 3], c[(a + 2) % 3] = u * h * .92, v * h * .92; s = np.full(3, .055); s[a] = h * 2; k.box(c, s, 'planks', tint='#8a5a34', bevel=.006, collide=False)
@prop('toy_cushion')
def _(p): k = root(p); s = Sculpt(); s.box((0, 0, 0), (.30, .30, .05), .05, .02); blob(k, 'cushion', s, (-.4, -.4, -.16), (.4, .4, .16), .022, 700, 'fabric', relief=lambda V, Nn: V * [1, 1, 1] + np.c_[V[:, :2] * 0, np.sign(V[:, 2]) * .045 * np.clip(1 - (np.hypot(V[:, 0], V[:, 1]) / .42) ** 2, 0, 1)], tint='#7a3a8a'); ball(k, (0, 0, .098), .020, 'plain', (8, 6), sq=(1, 1, .5), tint=HAZ)
@prop('toy_ramp')
def _(p): k = root(p); w, l, h = .55, .95, .42; A, B, C, D, E, F = (-w, -l, -h / 2), (w, -l, -h / 2), (w, l, -h / 2), (-w, l, -h / 2), (-w, l, h / 2), (w, l, h / 2); [k.poly(z, 'plywood', collide=False, tint=t) for z, t in (([A, B, F, E], '#ffe2b8'), ([B, A, D, C], '#c9a070'), ([C, D, E, F], '#d8b48a'), ([B, C, F], '#d8b48a'), ([D, A, E], '#d8b48a'))]; [k.plank((x, -l + .06, -h / 2 + .022), (x, l - .02, h / 2 + .006), .05, .02, 'plain', tint=TEAL, collide=False) for x in (-w + .04, w - .04)]
@prop('toy_barrel')
def _(p): k = root(p); lathe(k, [(0, -.45), (.27, -.45), (.29, -.43), (.285, -.16), (.302, -.145), (.285, -.13), (.285, .13), (.302, .145), (.285, .16), (.29, .43), (.27, .45), (0, .45)], 'steel', 22, two=False, tint='#3a6fa0'); disc(k, (.12, 0, .455), (0, 0, 1), .035, .016, 'steel', 10, tint=INK); sheet(k, lambda u, v: np.array([np.sin((u - .5) * .9) * .2875, -np.cos((u - .5) * .9) * .2875, -.08 + .17 * v]), 6, 1, 'paper', two=False, tint=HAZ)
@prop('toy_duck')
def _(p):
    k = root(p); s = Sculpt(); s.ell((0, .02, 0), (.155, .20, .125), .05).ell((0, .20, .06), (.05, .07, .035), .05, rot(35, 0, 0)).ell((0, -.13, .185), (.105, .105, .10), .035); [s.ell((x * .135, .04, .03), (.035, .11, .06), .03, rot(0, x * 12, 0)) for x in (-1, 1)]; blob(k, 'duck', s, (-.25, -.35, -.2), (.25, .35, .35), .016, 1100, 'plain', tint='#ffd23a'); s = Sculpt(); s.ell((0, -.245, .165), (.055, .055, .018), .01).ell((0, -.235, .148), (.042, .042, .014), .01); blob(k, 'beak', s, (-.1, -.35, .1), (.1, -.15, .22), .008, 260, 'plain', tint='#f07a1e'); [(ball(k, (x * .060, -.205, .220), .021, 'plain', (10, 7), tint=INK), ball(k, (x * .066, -.220, .228), .007, 'plain', (6, 4), tint='#ffffff', emit=.5)) for x in (-1, 1)]
@prop('fusebox')
def _(p):
    k = root(p); q = dict(collide=False); k.box((0, .02, 0), (.56, .16, .78), 'steel', tint='#5d6974', bevel=.012, **q); k.box((0, -.062, 0), (.48, .012, .70), 'steel', tint='#39424b', **q); k.box((-.40, -.10, 0), (.26, .014, .76), 'steel', R=rot(rz=-52), tint='#6f7a86', bevel=.004, **q); k.poly([(-.10, -.072, .24), (.10, -.072, .24), (0, -.072, .335)], 'plain', collide=False, tint=HAZ); k.poly([(-.012, -.075, .262), (.018, -.075, .262), (-.004, -.075, .312)], 'plain', collide=False, tint=INK); [k.box((x, -.078, -.27), (.055, .03, .10), 'plain', tint='#d8cdb4', bevel=.006, **q) for x in (-.15, -.05, .05, .15)]; [k.tube([(x, .02, .39), (x, .02, .62)], .022, 'steel', 8, tint='#4a525c', **q) for x in (-.14, .14)]; k.box((0, -.075, .0), (.16, .03, .26), 'rubber', tint=INK, bevel=.006, **q)
    [(k.tube([(x, .03, -.38), (x, .03, -.99)], .024, 'steel', 8, tint='#4a525c', **q), k.box((x, .03, -.985), (.14, .22, .03), 'steel', tint='#39424b', **q)) for x in (-.19, .19)]
    l = root(p, 'lever', (0, -.085, 0)); l.tube([(-.055, 0, 0), (.055, 0, 0)], .022, 'steel', 10, tint=STEEL, **q); l.tube([(0, -.01, 0), (0, -.135, 0)], .013, 'steel', 8, tint=STEEL, **q); l.tube([(-.05, -.145, 0), (.05, -.145, 0)], .022, 'rubber', 10, tint=RED, **q); g = root(p, 'lamp'); disc(g, (.18, -.078, .27), (0, -1, 0), .030, .03, 'plain', 14, tint='#ffffff', emit=3.)
@prop('understudy')
def _(p):
    paper, ink = '#d9cfba', '#2a2420'; k = root(p, 'body'); rng = np.random.default_rng(6); q = dict(collide=False)
    for s in (-1, 1): k.tube([(s * .10, .02, 1.02), (s * .15, -.02, .55), (s * .12, .05, .06)], [.050, .034, .030], 'paper', 9, tint=paper, **q); k.box((s * .12, -.03, .025), (.10, .24, .05), 'paper', tint=paper, bevel=.012, **q)
    S = Sculpt(); S.ell((0, .02, 1.08), (.17, .13, .16), .08).ell((0, 0, 1.42), (.20, .15, .26), .10).cone((-.20, .0, 1.62), (.20, .0, 1.62), .075, .075, .08).cone((0, .02, 1.6), (0, -.05, 1.83), .06, .05, .05); blob(k, 'under', S, (-.4, -.3, .85), (.4, .3, 1.95), .026, 900, 'paper', relief=lambda V, Nn: V + Nn * (.012 * np.sin(V[:, 2] * 46 + np.sin(V[:, 0] * 14) * 2))[:, None], tint=paper)
    for i in range(38): a, z = rng.uniform(0, 6.28), rng.uniform(.95, 1.62); r = .17 + .05 * np.sin((z - .9) * 3); o = np.array([np.sin(a) * r, -np.cos(a) * r * .78, z]); d = np.array([rng.normal(0, .05), rng.normal(0, .03), -rng.uniform(.16, .42)]); w = np.array([np.cos(a), np.sin(a), 0]) * .022; sheet(k, lambda u, v: o + d * v + w * (u - .5) * 2 + np.array([np.sin(a), -np.cos(a), 0]) * .05 * v * (1 - .3 * v), 1, 3, 'paper', th=.002, tint=paper if i % 3 else '#bfb49c')
    h = root(p, 'head', (0, -.05, 1.84)); S = Sculpt(); S.ell((0, -.02, .12), (.17, .15, .18), .05).ell((0, -.13, .04), (.11, .09, .075), .05); [S.ell((s * .18, .0, .14), (.035, .05, .055), .02) for s in (-1, 1)]; blob(h, 'uhead', S, (-.3, -.3, -.12), (.3, .22, .36), .018, 900, 'paper', relief=lambda V, Nn: V + Nn * (.004 * np.sin(V[:, 0] * 60) * np.sin(V[:, 2] * 55))[:, None], tint='#ece3cf')
    from .sdf import Sculpt as _S
    face = lambda x, z: np.array([x, -.155 - .060 * np.exp(-((x / .12) ** 2 + ((z - .04) / .08) ** 2)) + .55 * x * x * 2.0, z])
    for s in (-1, 1): e = face(s * .066, .165) + [0, .012, 0]; disc(h, e, unit([s * .35, -1, .1]), .042, .012, 'plain', 16, tint='#0c0a09'); disc(h, e + [0, -.008, -.004], unit([s * .35, -1, .1]), .007, .006, 'plain', 8, tint='#fff6d0', emit=3.); h.tube([face(s * .030, .232) + [0, -.004, 0], face(s * .066, .244) + [0, -.004, 0], face(s * .106, .226) + [0, .004, 0]], .006, 'plain', 5, tint=ink, **q)
    m = [face(x, .035 - .055 * np.cos(x / .13 * 1.5) + .0) + [0, -.012 + .30 * abs(x) * .4, 0] for x in np.linspace(-.125, .125, 15)]; h.tube(m, .0105, 'plain', 6, tint='#a8201a', **q); [h.box(m[i] + np.array([0, -.004, .012]), (.012, .006, .018), 'plain', tint='#f7f2e4', **q) for i in range(2, 13)]; [disc(h, m[i], (0, -1, 0), .012, .006, 'plain', 8, tint='#a8201a') for i in (0, 14)]; ring(h, [(np.sin(a) * .185, -.02 - np.cos(a) * .165, .10) for a in np.linspace(.9, 2 * np.pi - .9, 21)], .005, 'rubber', 5, tint=INK)
    for s, nm in ((-1, 'left'), (1, 'right')):   # Blender +X becomes Unity -X, so its left arm is on this side after export
        s = -s; u = root(p, nm + 'Upper', (s * .24, 0, 1.62)); u.tube([(0, 0, 0), (s * .05, .02, -.30), (s * .06, .03, -.62)], [.055, .036, .030], 'paper', 9, tint=paper, **q); ring(u, [(s * .03 + np.cos(a) * .046, np.sin(a) * .046, -.16) for a in np.linspace(0, 2 * np.pi, 11)], .006, 'tape', 5, tint='#a7adb3')
        l = root(p, nm + 'Lower', (s * .30, .03, 1.00)); l.tube([(0, 0, 0), (s * .01, -.03, -.36), (0, -.05, -.66)], [.032, .028, .022], 'paper', 9, tint=paper, **q); [l.tube([(x * .4, -.05, -.65), (x, -.07, -.80), (x * 1.2, -.10 - abs(x), -.95)], [.014, .011, .002], 'paper', 6, tint=ink if i % 2 else paper, **q) for i, x in enumerate((-.055, -.02, .02, .055))]
@prop('ring')
def _(p): k = root(p); ring(k, [(np.sin(a), 0, np.cos(a)) for a in np.linspace(0, 2 * np.pi, 49)], .050, 'plain', 10, tint='#ffffff', emit=3.); f = root(p, 'frame'); ring(f, [(np.sin(a) * 1.085, .0, np.cos(a) * 1.085) for a in np.linspace(0, 2 * np.pi, 41)], .036, 'steel', 7, tint='#4a525c')
def hard(k, outline, half, r, mat, holes=(), x0=0., cuts=(), seg=2, crease=34, **q):
    """A hard-edged solid: a drawing seen from the side as (y, z), given thickness and rounded edges, then boxes (centre, size, tilt) cut out of it."""
    import bpy, bmesh; from .bl import reset; area = lambda z: sum(z[i][0] * z[(i + 1) % len(z)][1] - z[(i + 1) % len(z)][0] * z[i][1] for i in range(len(z)))
    cu = bpy.data.curves.new('hard', 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = max(half - r, 1e-5); cu.bevel_depth = r; cu.bevel_resolution = seg; cu.offset = -r
    for i, z in enumerate((outline, *holes)):
        z = list(z) if (area(z) < 0) == (i == 0) else list(z)[::-1]; sp = cu.splines.new('POLY'); sp.points.add(len(z) - 1); sp.use_cyclic_u = True
        for a, b in zip(sp.points, z): a.co = (b[0], b[1], 0, 1)
    o = bpy.data.objects.new('hard', cu); bpy.context.scene.collection.objects.link(o); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-6); bmesh.ops.recalc_face_normals(b, faces=b.faces); [setattr(v, 'co', (x0 + v.co.z, v.co.x, v.co.y)) for v in list(b.verts)]; b.to_mesh(me); b.free()
    if cuts:
        c = bmesh.new()
        for at, size, tilt in cuts: g = bmesh.ops.create_cube(c, size=1.)['verts']; R = rot(rx=tilt); [setattr(v, 'co', tuple(np.array(at) + R @ (np.array(v.co) * size))) for v in g]
        cm = bpy.data.meshes.new('cut'); c.to_mesh(cm); c.free(); o = bpy.data.objects.new('a', me); d = bpy.data.objects.new('b', cm); [bpy.context.scene.collection.objects.link(x) for x in (o, d)]; m = o.modifiers.new('b', 'BOOLEAN'); m.object = d; m.operation = 'DIFFERENCE'; m.solver = 'EXACT'
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); [bpy.data.objects.remove(x) for x in (o, d)]
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces); bmesh.ops.dissolve_degenerate(b, edges=b.edges, dist=1e-6); bmesh.ops.triangulate(b, faces=b.faces); b.verts.index_update(); V = np.array([v.co for v in b.verts]); F = np.array([[v.index for v in f.verts] for f in b.faces]); b.free()
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); u = unit(fn); at = [[] for _ in V]; [at[v].append(i) for i, f in enumerate(F) for v in f]; lim = np.cos(np.radians(crease)); Nn = np.array([[sum((fn[j] for j in at[v] if u[j] @ u[i] > lim), np.zeros(3)) for v in f] for i, f in enumerate(F)]); n = len(F) * 3
    return k.raw(V[F].reshape(-1, 3), np.arange(n).reshape(-1, 3), mat, N=unit(Nn.reshape(-1, 3)), smooth=True, collide=False, **q)

def dot(k, c, n, r, mat, sides=14, **q):
    """A flat round face, for things too small to be worth a rim."""
    n = unit(n); u = unit(np.cross(n, [0, 0, 1] if abs(n[2]) < .9 else [1, 0, 0])); w = np.cross(n, u); return k.poly([np.array(c) + (u * np.cos(a) + w * np.sin(a)) * r for a in np.linspace(0, 2 * np.pi, sides + 1)[:-1]], mat, collide=False, **q)

@prop('pistol')
def _(p):
    """The blocky service pistol everybody knows from its outline, a quarter larger than life so it reads in a big paw.
    Muzzle to the front, origin where the palm closes. The slide, trigger and magazine are separate so they can move."""
    S = 1.25; O = (24., -52.); f = lambda a, z: (-(a - O[0]) * S / 1000, (z - O[1]) * S / 1000); P = lambda x, a, z: (x * S / 1000, *f(a, z)); m = S / 1000; q = dict(collide=False); POLY, METAL, DARK = '#24272c', '#30353c', '#0c0e10'
    body = root(p)
    frame = [f(*v) for v in ((186, -1), (186, -13), (183, -16), (124, -16), (121, -19), (120, -38), (117, -43), (112, -44.5), (74, -43), (66, -39), (60, -34), (52, -30), (12, -24), (3, -16), (1, -1))]
    guard = [f(*v) for v in ((113, -20), (113.5, -36), (111, -38.5), (76, -37.5), (69, -33), (66, -26), (66, -18), (70, -16.5), (109, -16.5))]
    hard(body, frame, 11.6 * m, 2.6 * m, 'plain', [guard], cuts=[(P(0, 160, -16.4), (30 * m, 5 * m, 4 * m), 0), (P(0, 146, -16.4), (30 * m, 5 * m, 4 * m), 0)], tint=POLY)
    grip = [f(*v) for v in ((64, -12), (62.5, -31), (58, -38), (54.5, -48), (53.5, -56), (48.5, -62), (47, -72), (41.5, -78), (39, -89), (33, -106), (-23, -106), (-26, -99), (-24.5, -86), (-16.5, -67), (-8.5, -50), (-2.5, -37), (-1, -28), (-4, -19), (-10, -11), (-9, -6.5), (-3, -4), (50, -3.5))]
    hard(body, grip, 14.6 * m, 7.0 * m, 'plain', seg=3, crease=50, tint=POLY)
    for sg in (-1, 1):
        for v in range(8):
            for h in range(6): a = 40.5 - 6.6 * h - 2.7 * v + (3.3 if v % 2 else 0); z = -42 - 7.2 * v; body.box(P(sg * 14.5, a, z), (1.3 * m, 4.6 * m, 4.6 * m), 'rubber', tint='#15171a', R=rot(rx=19), bevel=.55 * m, skip='x' if sg > 0 else 'X', **q)
        body.box(P(sg * 12.0, 47, -6.6), (2.0 * m, 26 * m, 3.4 * m), 'steel', tint='#2b3036', bevel=.7 * m, **q) if sg < 0 else None; body.box(P(sg * 12.0, 101, -6.0), (1.6 * m, 9 * m, 4 * m), 'steel', tint='#2b3036', bevel=.6 * m, **q)
        dot(body, P(sg * 11.8, 86, -9.5), (sg, 0, 0), 2.1 * m, 'steel', 10, tint='#59616b')
    disc(body, P(-14.6, 59, -33), (-1, 0, 0), 4.0 * m, 3.0 * m, 'plain', 14, tint='#15171a'); dot(body, P(-16.1, 59, -33), (-1, 0, 0), 4.0 * m, 'plain', 14, tint='#1a1d21')                                   # magazine catch
    # A paper crown where a maker's mark would be.
    c = P(-14.95, 24, -27); r = 7.0 * m
    for t in (((-1, -.55), (1, -.55), (.5, .05)), ((-1, -.55), (.5, .05), (-.5, .05)), ((-.5, .05), (.5, .05), (0, .85)), ((-1, -.55), (-.5, .05), (-1.15, .6)), ((1, -.55), (1.15, .6), (.5, .05))): z = [(c[0], c[1] - a * r, c[2] + b * r) for a, b in t]; body.poly(z if np.cross(np.subtract(z[1], z[0]), np.subtract(z[2], z[0]))[0] < 0 else z[::-1], 'paper', tint=HAZ, **q)
    s = root(p, 'slide'); block = [f(*v) for v in ((186, 0), (187, 3), (187, 19), (184, 24), (3, 24), (0, 21), (0, 0))]
    port = [(P(6, 104, 17.5), (20 * m, 36 * m, 17 * m), 0)]; ribs = [(P(sg * 13.6, 10 + 5.2 * i, 11.5), (2.4 * m, 2.2 * m, 19 * m), 0) for i in range(8) for sg in (-1, 1)]
    hard(s, block, 12.75 * m, 1.9 * m, 'plain', cuts=port + ribs, tint=METAL, crease=30)
    s.box(P(1.5, 104, 14.5), (17.5 * m, 35 * m, 13 * m), 'steel', tint='#7d858f', bevel=1.2 * m, **q); s.box(P(9.4, 104, 7.8), (2.0 * m, 34 * m, 3.4 * m), 'steel', tint=DARK, **q); s.box(P(11.6, 83, 16), (2.2 * m, 6 * m, 5 * m), 'steel', tint='#59616b', bevel=.6 * m, **q)
    s.box(P(0, 5.5, 26.2), (22 * m, 8 * m, 5.4 * m), 'plain', tint=DARK, bevel=1.0 * m, **q); s.box(P(0, 177, 26.0), (4.2 * m, 7 * m, 5.6 * m), 'plain', tint=DARK, bevel=.8 * m, **q); dot(s, P(0, 173.4, 26.4), (0, 1, 0), 1.9 * m, 'plain', 12, tint='#35f0d8', emit=3.); [dot(s, P(x, 1.4, 26.4), (0, 1, 0), 1.8 * m, 'plain', 12, tint='#ffb52e', emit=3.) for x in (-6.6, 6.6)]
    s.box(P(0, -.3, 11.5), (19 * m, 1.6 * m, 18 * m), 'plain', tint='#06080a', bevel=.8 * m, **q)                              # the back plate, where the count glows
    b = root(p, 'barrel'); b.tube([P(0, 150, 12.5), P(0, 188.6, 12.5)], [7.0 * m, 7.0 * m], 'steel', 20, tint='#a9b2bc', caps=False, **q); dot(b, P(0, 188.6, 12.5), (0, -1, 0), 7.0 * m, 'steel', 20, tint='#a9b2bc'); dot(b, P(0, 188.8, 12.5), (0, -1, 0), 4.6 * m, 'plain', 18, tint='#010202'); dot(b, P(0, 187.4, 3.6), (0, -1, 0), 3.0 * m, 'steel', 12, tint='#7d858f')
    t = root(p, 'trigger', P(0, 88, -14)); hard(t, [(a - P(0, 88, -14)[1], z - P(0, 88, -14)[2]) for a, z in (f(*v) for v in ((92, -13), (84, -13), (83, -20), (84.5, -28), (89, -35.5), (92, -35), (89.5, -28), (89, -21)))], 3.6 * m, 1.2 * m, 'plain', crease=50, tint='#2b2f35')
    g = root(p, 'mag'); hard(g, [f(*v) for v in ((41.5, -106.4), (40, -113), (37, -114.5), (-19, -114.5), (-21, -112), (-20, -106.4))], 14.2 * m, 2.2 * m, 'plain', tint='#1a1c20'); g.box(P(0, 17, -68), (17 * m, 34 * m, 72 * m), 'steel', R=rot(rx=19), tint='#565e68', bevel=1.5 * m, **q); g.tube([P(0, 44, -30.5), P(0, 27, -32.5)], [2.2 * m, 4.4 * m], 'gold', 10, tint='#c98a3a', **q)
    p.anchors = [('muzzle', P(0, 189, 12.5), (0, -1, 0), (0, 0, 1)), ('port', P(11, 104, 20), (-.35, .25, .9), (0, -1, 0)), ('count', P(0, -1.6, 11.8), (0, 1, 0), (0, 0, 1)), ('sight', P(0, 5, 27.2), (0, -1, 0), (0, 0, 1))]
@prop('shell')
def _(p): k = root(p); m = .00125; k.tube([(0, 9.5 * m, 0), (0, 8.2 * m, 0), (0, 7.6 * m, 0), (0, -9.5 * m, 0)], [4.9 * m, 4.9 * m, 4.6 * m, 4.6 * m], 'gold', 12, tint='#d9a040', collide=False); dot(k, (0, 9.0 * m, 0), (0, 1, 0), 4.2 * m, 'plain', 12, tint='#1a1208'); dot(k, (0, -9.5 * m, 0), (0, -1, 0), 4.6 * m, 'gold', 12, tint='#c98f35')
@prop('gridcube')
def _(p):
    """Turns over the middle of the Grid: a cube of light in a cube of light."""
    k = root(p); C = [np.array([x, y, z]) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    for r, t, c in ((.55, .026, '#ffc23a'), (.26, .018, '#17e0cf')): [k.box((a + b) / 2 * r, np.where(a == b, t, 2 * r + t), 'plain', tint=c, emit=3., collide=False) for i, a in enumerate(C) for b in C[i + 1:] if (a != b).sum() == 1]
    [k.tube([v * .26, v * .55], .007, 'plain', 5, tint='#ff7a1f', emit=2.4, collide=False, caps=False) for v in C]
@prop('target')
def _(p):
    """A cardboard ape to shoot at. It hinges at its feet: the origin is the floor, it looks to the front."""
    k = root(p); q = dict(collide=False); k.box((0, .02, .03), (.42, .26, .06), 'plain', tint='#1b1f25', bevel=.015, **q); [k.box((x, .045, .075), (.03, .05, .05), 'steel', tint='#59616b', bevel=.006, **q) for x in (-.13, .13)]
    b = root(p, 'board', (0, .045, .08)); t = .022
    def shape(pts, tint, y, mat='cardboard', th=.022, **e): z = np.array(pts, float); b.poly([(x, y, h) for x, h in (z if sum(z[i][0] * z[(i + 1) % len(z)][1] - z[(i + 1) % len(z)][0] * z[i][1] for i in range(len(z))) > 0 else z[::-1])], mat, thick=th, tint=tint, **{**q, **e})
    oval = lambda cx, cz, rx, rz, n=26: [(cx + rx * np.cos(a), cz + rz * np.sin(a)) for a in np.linspace(0, 2 * np.pi, n + 1)[:-1]]; F = '#dcb887'
    shape([(-.17, 0), (.17, 0), (.225, .10), (.235, .24), (.19, .38), (.10, .46), (-.10, .46), (-.19, .38), (-.235, .24), (-.225, .10)], F, 0.); shape(oval(0, .60, .185, .175), F, -.003); [shape(oval(s * .195, .62, .062, .070, 14), F, .003) for s in (-1, 1)]
    for r, c in ((.150, '#f4ead2'), (.112, '#ff4a3a'), (.074, '#f4ead2'), (.036, '#ff4a3a')): shape(oval(0, .235, r, r, 24), c, -.0236 - (.150 - r) * .01, 'paper', 0.)
    shape(oval(0, .575, .125, .105), '#f4ead2', -.0236, 'paper', 0.); [shape(oval(s * .055, .635, .046, .054, 16), '#f4ead2', -.0238, 'paper', 0.) for s in (-1, 1)]; [shape(oval(s * .055, .625, .028, .034, 14), '#1d1712', -.0246, 'paper', 0.) for s in (-1, 1)]; [shape(oval(s * .020, .565, .008, .010, 8), '#1d1712', -.0246, 'paper', 0.) for s in (-1, 1)]; shape([(-.05, .520), (.05, .520), (.045, .508), (-.045, .508)], '#1d1712', -.0246, 'paper', 0.)
    b.box((0, .020, .30), (.05, .018, .56), 'planks', tint='#a5723f', bevel=.004, **q); p.anchors = [('centre', (0, .02, .38), (0, -1, 0), (0, 0, 1))]
@prop('launchpad')
def _(p):
    k = root(p); lathe(k, [(.95, 0), (.95, .05), (.90, .075), (0, .075)], 'steel', 28, two=False, tint='#3a4250'); b = root(p, 'bed'); lathe(b, [(.80, .070), (.80, .095), (.77, .105), (0, .105)], 'rubber', 28, two=False, tint='#20262e')
    for i in range(3): o = (i - 1) * .30; s = .9 - .18 * abs(i - 1) * 0; b.poly([(-.34, o - .18, .108), (0, o + .02, .108), (.34, o - .18, .108), (.34, o - .06, .108), (0, o + .14, .108), (-.34, o - .06, .108)][:3] + [(0, o + .14, .108)], 'plain', collide=False, tint='#ffb52e', emit=2.4) if False else [b.poly(z, 'plain', collide=False, tint='#ffb52e', emit=2.4) for z in ([(-.34, o - .17, .108), (0, o + .03, .108), (0, o + .15, .108), (-.34, o - .05, .108)], [(0, o + .03, .108), (.34, o - .17, .108), (.34, o - .05, .108), (0, o + .15, .108)])]
@prop('platform')
def _(p): k = root(p); q = dict(collide=False); k.box((0, 0, 0), (2.6, 2.6, .22), 'steel', tint='#59616b', bevel=.03, **q); k.box((0, 0, .125), (2.4, 2.4, .05), 'rubber', tint=HAZ, bevel=.02, **q); [k.box((x * 1.18, y * 1.18, .155), (.14, .14, .02), 'plain', tint=INK, **q) for x in (-1, 1) for y in (-1, 1)]; [k.tube([(x, -1.2, -.14), (x, 1.2, -.14)], .06, 'steel', 8, tint=INK, **q) for x in (-.8, .8)]
@prop('golden_banana')
def _(p): k = root(p); t = np.linspace(-1.25, 1.25, 15); P = [(np.sin(a) * .20, 0, -np.cos(a) * .20 + .12) for a in t]; k.tube(P, .046 * np.sqrt(np.clip(1 - (t / 1.42) ** 2, .05, 1)), 'gold', 7, collide=False, tint='#ffcf3a'); k.tube([P[-1], np.array(P[-1]) + [.020, 0, .045]], [.013, .010], 'gold', 6, collide=False, tint='#b98a2a'); disc(k, P[0], (-.3, 0, 1), .012, .012, 'plain', 7, tint='#4a3a18')
@prop('token')
def _(p): k = root(p); disc(k, (0, 0, 0), (0, 1, 0), .13, .022, 'gold', 30, tint='#ffd86a'); [ring(k, [(np.cos(a) * r, y, np.sin(a) * r) for a in np.linspace(0, 2 * np.pi, 33)], .006, 'gold', 6, tint='#ffe9a0') for r, y in ((.128, -.010), (.128, .010), (.098, -.012), (.098, .012))]; [k.poly([(x * .075, sg * -.0125, z * .075) for x, z in q_][::sg], 'gold', collide=False, tint='#c9862a') for sg in (1, -1) for q_ in ([(-1, -.6), (1, -.6), (1, -.1), (-1, -.1)], [(-1, -.1), (-.45, -.1), (-1.05, .7)], [(-.45, -.1), (.45, -.1), (0, .95)], [(.45, -.1), (1, -.1), (1.05, .7)])]
@prop('chest')
def _(p): k = root(p); q = dict(collide=False); k.box((0, 0, .16), (.62, .40, .30), 'planks', tint='#8a5a34', bevel=.012, **q); k.tube([(-.31, .03, .32), (.31, .03, .32)], .19, 'planks', 16, tint='#7a4a2c', **q); [disc(k, (x, .03, .32), (np.sign(x), 0, 0), .186, .014, 'planks', 18, tint='#8a5a34') for x in (-.314, .314)]; [k.box((x, 0, .17), (.05, .42, .33), 'gold', tint='#c98a3a', bevel=.004, **q) for x in (-.22, .22)]; rng = np.random.default_rng(2); [disc(k, (rng.uniform(-.34, .34), rng.uniform(-.42, -.22), .012 + i * .0006), unit([rng.normal(0, .3), rng.normal(0, .3), 1]), .026, .007, 'gold', 11, tint=[HAZ, RED, TEAL, '#c4cad0'][i % 4]) for i in range(40)]
@prop('flame')
def _(p):
    k = root(p)
    for i in range(3): a = i * np.pi / 3; u = np.array([np.cos(a), np.sin(a), 0]); k.poly([-u * .34, u * .34, u * .34 + [0, 0, .95], -u * .34 + [0, 0, .95]], 'plain', uv=np.array([[(0, 0), (1, 0), (1, 1)], [(0, 0), (1, 1), (0, 1)]], float), collide=False)
@prop('radio')
def _(p):
    k = root(p); q = dict(collide=False); k.box((0, 0, .15), (.46, .15, .25), 'plain', tint=RED, bevel=.022, **q); [(disc(k, (x, -.078, .125), (0, -1, 0), .080, .016, 'rubber', 20, tint=INK), disc(k, (x, -.088, .125), (0, -1, 0), .058, .006, 'steel', 18, tint=STEEL), disc(k, (x, -.093, .125), (0, -1, 0), .020, .008, 'plain', 12, tint=INK)) for x in (-.13, .13)]
    k.box((0, -.078, .235), (.36, .010, .048), 'plain', tint='#fff1c9', emit=1.1, **q); k.box((.05, -.085, .235), (.006, .006, .044), 'plain', tint=RED, **q); [k.box((x, 0, .285), (.035, .035, .018), 'plain', tint=c, bevel=.004, **q) for x, c in ((-.06, INK), (0, INK), (.06, TEAL))]; k.tube([(-.21, .0, .26), (-.19, .0, .36), (.19, .0, .36), (.21, .0, .26)], .012, 'plain', 8, tint=INK, **q); k.tube([(.19, .05, .27), (.33, .08, .56)], .005, 'steel', 6, tint=STEEL, **q); tape(k, (-.23, -.079, .06), (-.10, -.079, .03), .045, (0, -1, 0)); [k.box((x, 0, .012), (.05, .12, .025), 'rubber', tint=INK, **q) for x in (-.17, .17)]
@prop('notice')
def _(p):
    k = root(p); q = dict(collide=False); [k.box((x, .035, -.30), (.09, .06, 2.30), 'planks', tint='#8a5a34', bevel=.008, **q) for x in (-.62, .62)]; k.box((0, .012, 0), (1.44, .05, 1.06), 'planks', tint='#a9774a', bevel=.01, **q); [k.box((0, .0, z), (1.56, .08, .07), 'planks', tint='#7a4a2c', bevel=.008, **q) for z in (-.545, .545)]; [bolt(k, (x, -.016, z), (0, -1, 0), .012) for x in (-.66, .66) for z in (-.48, .48)]; k.poly([(-.80, .04, .62), (.80, .04, .62), (0, .04, .92)], 'planks', thick=.05, collide=False, tint='#7a4a2c')
@prop('plank')
def _(p): k = root(p); k.box((0, 0, 0), (1., .05, .10), 'planks', tint='#9a6a40', bevel=.008, collide=False)
@prop('exit_door')
def _(p):
    k = root(p); q = dict(collide=False); k.box((0, .03, 1.05), (1.02, .06, 2.10), 'steel', tint='#7a3a34', bevel=.008, **q); [k.box((x, .02, 1.07), (.09, .12, 2.24), 'steel', tint='#3a4048', bevel=.006, **q) for x in (-.56, .56)]; k.box((0, .02, 2.16), (1.21, .12, .10), 'steel', tint='#3a4048', bevel=.006, **q); k.box((0, -.002, 1.72), (.34, .012, .42), 'plain', tint='#1c2a2c', **q); [k.box((x, -.035, 1.02), (.05, .07, .10), 'steel', tint=INK, **q) for x in (-.40, .40)]; k.tube([(-.42, -.075, 1.02), (.42, -.075, 1.02)], .026, 'plain', 12, tint=RED, **q); k.box((0, -.05, 2.42), (.62, .10, .24), 'plain', tint='#0e3a24', bevel=.01, **q); k.box((0, -.104, 2.42), (.56, .006, .19), 'plain', tint='#46ff9a', emit=1.4, **q)

# ---- the mark: letters cut from cardboard with a kitchen knife ------------------------------------------------------
LET = dict(L=[[(0, 0), (.62, .02), (.60, .26), (0, .24)], [(0, .24), (.27, .24), (.25, 1.0), (.02, .98)]], A=[[(0, 0), (.27, .02), (.46, .98), (.28, 1.0)], [(.46, .98), (.28, 1.0), (.50, 0), (.78, .01)], [(.20, .22), (.58, .22), (.54, .43), (.24, .43)]], R=[[(0, 0), (.26, 0), (.26, 1.0), (.02, .98)], [(.26, .78), (.50, .80), (.56, 1.0), (.26, 1.0)], [(.44, .46), (.70, .52), (.70, .90), (.50, .80)], [(.26, .40), (.62, .40), (.62, .58), (.26, .60)], [(.26, .42), (.46, .42), (.76, 0), (.46, .0)], [(.50, .80), (.70, .90), (.56, 1.0)]], P=[[(0, 0), (.26, .01), (.26, .99), (.02, 1.0)], [(.26, .78), (.50, .79), (.58, .98), (.26, 1.0)], [(.44, .44), (.72, .50), (.72, .88), (.50, .79)], [(.26, .36), (.62, .37), (.62, .56), (.26, .56)], [(.50, .79), (.72, .88), (.58, .98)]], I=[[(0, .01), (.28, 0), (.27, 1.0), (.01, .99)]])
def ccw(z): z = np.array(z, float); a = sum(z[i][0] * z[(i + 1) % len(z)][1] - z[(i + 1) % len(z)][0] * z[i][1] for i in range(len(z))); return z if a > 0 else z[::-1]
@prop('logo')
def _(p):
    x = 0; word = 'LARPILLA'; W = {c: max(q[0] for z in LET[c] for q in z) for c in LET}; tot = sum(W[c] for c in word) + .09 * 7; sc = 2.05 / tot; cols = ['#fff1dc', HAZ, '#fff1dc', TEAL, '#fff1dc', RED, '#fff1dc', HAZ]
    for i, c in enumerate(word):
        w = W[c]; cx = (x + w / 2 - tot / 2) * sc; dz = [.00, .03, -.02, .02, -.01, .03, -.02, .01][i]; R = rot(ry=[-4, 3, -2, 4, -3, 2, -4, 3][i]); k = root(p, f'{i}{c}', (cx, 0, -.20 + dz)); x += w + .09
        for j, z in enumerate(LET[c]):
            q = ccw([((a - w / 2) * sc, (b - .5) * sc) for a, b in z]); F = [R @ np.array([a, -.028 - .0035 * j, b]) for a, b in q]; k.poly(F, 'cardboard', thick=.050, collide=False, tint=cols[i]); o = [R @ np.array([a + .012, .030 + .0025 * j, b - .014]) for a, b in q]; k.poly(o, 'cardboard', thick=.030, collide=False, tint='#5a4028')
        (i in (1, 4, 6)) and tape(k, R @ np.array([-w * .3 * sc, -.045, .10]), R @ np.array([w * .2 * sc, -.045, .16]), .055, (0, -1, 0))
    # the crowned ape above it
    k = root(p, '8ape', (0, 0, .33)); a = np.linspace(0, 2 * np.pi, 29)[:-1]; el = lambda cx, cz, rx, rz, y, col, m='cardboard', th=.02: card(k, [(cx + np.cos(t) * rx, y, cz + np.sin(t) * rz) for t in a], th, m, tint=col)
    [el(s * .245, .01, .075, .095, .010, '#0f7a70') for s in (-1, 1)]; [el(s * .245, .01, .045, .060, -.008, BONE, 'paper', .01) for s in (-1, 1)]; el(0, 0, .235, .215, 0, TEAL); [el(s * .085, .035, .100, .105, -.018, BONE, 'paper', .012) for s in (-1, 1)]; el(0, -.085, .125, .085, -.030, BONE, 'paper', .012)
    for s in (-1, 1): el(s * .085, .040, .048, .054, -.034, INK, 'plain', .010); el(s * .085 + .015, .060, .015, .017, -.042, '#ffffff', 'plain', .006); el(s * .018, -.055, .009, .008, -.040, INK, 'plain', .006)
    k.tube([(np.sin(t) * .085, -.044, -.075 - np.cos(t) * .045) for t in np.linspace(-1.1, 1.1, 11)], .0065, 'plain', 6, collide=False, tint=INK)
    c = root(p, '9crown', (0, -.012, .54)); pts = [-.20, -.12, -.04, .04, .12, .20]; card(c, [(-.200, -.02, -.055), (.200, -.02, -.055), (.206, -.02, .02), (-.206, -.02, .02)], .024, 'cardboard', tint='#ffd24a'); [card(c, [(m - .072, -.02, .02), (m + .072, -.02, .02), (m * 1.14, -.02, .165 if m else .20)], .024, 'cardboard', tint='#ffd24a') for m in (-.138, 0, .138)]; [disc(c, (m * 1.14, -.034, (.165 if m else .20) - .004), (0, -1, 0), .020, .018, 'plain', 14, tint=t) for m, t in ((-.138, RED), (0, TEAL), (.138, RED))]; [disc(c, (m, -.036, -.018), (0, -1, 0), .017, .012, 'plain', 6, tint=t) for m, t in ((-.11, TEAL), (0, RED), (.11, TEAL))]

if __name__ == '__main__':
    import os, json; C_.C.clear(); C_.C.update(G); C_.OUT = OUT; C_.WORK = paths.CACHE + '/props'; cmd = sys.argv[1]; ks = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else list(G)
    if cmd == 'export': C_.export(ks)
    if cmd == 'preview':
        import bpy, cv2; from . import bl; ims = []; cols, size = int(sys.argv[4]) if len(sys.argv) > 4 else 6, 300
        for key in ks:
            bl.reset(); bl.world('#59636e', .9); d = np.load(f'{C_.WORK}/{key}.npz'); m = bpy.data.materials.new('p'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(C_.TEX + '/T_Props.png'); vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; L = nt.links.new; L(t.outputs[0], mx.inputs[6]); L(vc.outputs[0], mx.inputs[7]); L(mx.outputs[2], b.inputs['Base Color']); L(mx.outputs[2], b.inputs['Emission Color']); iv = nt.nodes.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1; L(vc.outputs[1], iv.inputs[1]); L(iv.outputs[0], b.inputs['Emission Strength']); al = []
            for n in {k.split('|')[0] for k in d.files}: P, Nn, UV, Cc = (d[f'{n}|{x}'] for x in 'PNUC'); o = bl.mesh_obj(n, P.reshape(-1, 3), np.arange(P.size // 3).reshape(-1, 3), uvs={'UVMap': UV.reshape(-1, 2)}, mat=m); o.data.normals_split_custom_set(Nn.reshape(-1, 3).astype(np.float32).tolist()); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); q = Cc.reshape(-1, 4).copy(); q[:, :3] = q[:, :3] ** 2 * 2; a.data.foreach_set('color', q.astype(np.float32).ravel()); al.append(P.reshape(-1, 3))
            al = np.concatenate(al); c = (al.min(0) + al.max(0)) / 2; r = np.linalg.norm(al.max(0) - al.min(0)) * .55; view = unit(np.array([.45, -1, .35])); bl.area(tuple(c + np.array([1.2, -1.6, 1.6]) * r * 1.6), tuple(c), r * 1.5, 90 * r * r); bl.area(tuple(c + np.array([-1.6, .8, 1.0]) * r * 1.6), tuple(c), r * 1.5, 50 * r * r, '#ffd9b0'); bl.camera(tuple(c + view * r * 3.1), tuple(c), 50); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 10; s.cycles.use_denoising = False; s.render.resolution_x = s.render.resolution_y = size; s.render.threads_mode = 'FIXED'; s.render.threads = 2; s.view_settings.view_transform = 'AgX'; s.render.filepath = f'{C_.WORK}/_p{os.getpid()}.png'; bpy.ops.render.render(write_still=True); im = cv2.imread(s.render.filepath)[..., :3]; cv2.putText(im, key, (6, 14), 0, .42, (255, 255, 255), 1); ims.append(im)
        while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
        cv2.imwrite(sys.argv[3], np.vstack([np.hstack(ims[i:i + cols]) for i in range(0, len(ims), cols)]))
