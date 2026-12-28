"""Pets that walk behind you. Fourteen kinds, each in four coats, made of parts that the game moves: head, ears, legs, wings, tail, lids.

Everything is drawn in the pet's own space: feet on z = 0, nose towards -y, metres.
python -m larpart.pets export [names] | preview <picture> [names]
"""
import sys, numpy as np
from . import gameprops as GP
from .gameprops import ball, ring, lathe, disc
from .costumes import curve, circ, INK, WHITE
from .costumes_back import membrane, dots
from .cosmetics import blob, sheet
from .sdf import Sculpt
from .kit import rot, unit
G = {}; K = {}; NC = dict(collide=False); TAU = 2 * np.pi; PINK, ORANGE, GOLD, RED, STEEL = '#ff8fb8', '#ff9a2a', '#ffcf3a', '#e8402a', '#aeb8c2'
def pet(name, *coats):
    """coats: four dictionaries of colours. The third argument of the drawing function gives a colour by its name."""
    def d(f):
        K[name] = f
        for i, c in enumerate(coats): G[f'pet_{name}_{i}'] = ((lambda p, f=f, c=c: f(p, type('Coat', (), {**coats[0], **c}))), {})
        return f
    return d
ZOOM = [None]
class bigger:
    """with bigger(neck, 1.15): everything drawn inside grows away from the neck. Big heads are cute heads."""
    def __init__(s, o, by): s.z = (np.array(o, float), by)
    def __enter__(s): ZOOM[0] = s.z
    def __exit__(s, *a): ZOOM[0] = None
def part(p, name, pivot, fn):
    """Drawn where it is on the pet, turned about its pivot in the game."""
    o = np.array(pivot, float); z = ZOOM[0]; o = z[0] + (o - z[0]) * z[1] if z else o; k = p.on('root', name, tuple(o)); n = len(k.p); fn(k)
    for q in k.p[n:]: q['P'] = (z[0] + (q['P'] - z[0]) * z[1] if z else q['P']) - o
def both(p, name, pivot, fn):
    for s, t in ((1, 'l'), (-1, 'r')): part(p, f'{name}_{t}', (pivot[0] * s, pivot[1], pivot[2]), lambda k: fn(k, s))
def eyeball(k, c, n, r, iris):
    """White, a ring of colour, a big pupil and a spark. Big pupils look friendly."""
    n = unit(np.array(n, float)); c = np.array(c, float); ball(k, c, r, 'plain', (11, 7), tint=WHITE); big = iris == INK
    if not big: disc(k, c + n * r * .80, n, r * .70, r * .26, 'plain', 13, tint=iris)
    disc(k, c + n * r * (.86 if big else .90), n, r * (.62 if big else .54), r * .22, 'plain', 11, tint=INK); u = unit(np.cross(n, [0, 0, 1.])); disc(k, c + n * r * 1.02 - u * r * .20 + [0, 0, r * .24], n, r * .17, r * .06, 'plain', 7, tint=WHITE)
def lids(p, x, y, z, r, tint, mat='plain'): part(p, 'lids', (0, y, z), lambda k: [ball(k, (s * x, y, z), r * 1.15, mat, (9, 6), tint=tint) for s in (-1, 1)])
def smile(k, y, z, w, h, t=.0032, tint=INK, a=1.25, out=.004): k.tube([(np.sin(q) * w, y - out * np.cos(q), z - np.cos(q) * h) for q in np.linspace(-a, a, 11)], t, 'plain', 5, tint=tint, **NC)
def cheeks(k, x, y, z, r=.013, tint=PINK, n=(.5, -1, 0)): [ball(k, (s * x, y, z), r, 'plain', (10, 5), sq=(.85, .5, .8), tint=tint) for s in (-1, 1)]
def paws(k, s, x, y, tint, n=3, r=.0085, w=.013, z=.008): [ball(k, (s * x + (j - (n - 1) / 2) * w, y, z), r, 'plain', (7, 5), tint=tint) for j in range(n)]

@pet('frog', dict(m='#5ec84a', b='#e8f5b8', s='#3a9a34', i='#ff6a3a', t='#ffb03a', mat='plain'), dict(m='#ff9a4a', b='#fff0c8', s='#e8602a', i='#3a6ae8', t='#ffd84a'), dict(m='#3a4a8a', b='#a8c0f0', s='#24306a', i='#ffe04a', t='#6a8af0'), dict(m='#ffc62e', b='#fff0b0', s='#e09a10', i='#2a2a2a', t='#fff0a0', mat='gold'))
def _(p, c):
    def body(k):
        s = Sculpt().ell((0, .020, .088), (.086, .106, .064), .03); s.ell((0, .078, .070), (.060, .058, .048), .03); blob(k, 'pf1', s, (-.13, -.14, 0), (.13, .17, .19), .0125, 620, c.mat, tint=c.m); ball(k, (0, -.024, .070), .078, 'plain', (14, 9), sq=(.96, 1.10, .72), tint=c.b)
        for x, y, z, r in ((.030, .030, .150, .016), (-.034, .058, .143, .019), (.012, .092, .128, .013), (-.012, -.004, .152, .011), (.052, .066, .127, .010)): ball(k, (x, y, z), r, 'plain', (9, 6), sq=(1, 1, .32), tint=c.s)
    part(p, 'body', (0, .02, .045), body)
    def head(k):
        s = Sculpt().ell((0, -.085, .150), (.092, .080, .054), .02); [s.ell((x * .055, -.076, .196), (.037, .035, .034), .016) for x in (-1, 1)]; blob(k, 'pf2', s, (-.12, -.19, .08), (.12, .02, .25), .0110, 620, c.mat, tint=c.m); [eyeball(k, (x * .058, -.096, .203), (x * .45, -1, .12), .0300, c.i) for x in (-1, 1)]
        k.tube([(np.sin(t) * .0915, -.085 - np.cos(t) * .0800, .143 - .012 * np.cos(t * 2.2)) for t in np.linspace(-1.25, 1.25, 15)], .0036, 'plain', 5, tint='#1f3a1e', **NC); [ball(k, (x * .012, -.1625, .166), .0030, 'plain', (6, 4), tint=INK) for x in (-1, 1)]; cheeks(k, .066, -.146, .150, .012)
    part(p, 'head', (0, -.045, .125), head); lids(p, .058, -.096, .203, .0300, c.m, c.mat); part(p, 'jaw', (0, -.100, .118), lambda k: ball(k, (0, -.108, .112), .050, 'plain', (12, 8), sq=(1.15, .95, .55), tint=c.b))
    def back(k, s): R = rot(rz=22 * s); z = Sculpt().ell((s * .088, .070, .054), (.034, .062, .046), .02, R); z.chain([(s * .100, .035, .030), (s * .122, -.012, .012)], (.020, .015), .02); blob(k, f'pf3{s}', z, (min(s * .03, s * .16), -.05, -.01), (max(s * .03, s * .16), .16, .12), .0105, 260, c.mat, tint=c.m); paws(k, s, .124, -.030, c.t, w=.017, r=.0100)
    both(p, 'back', (.075, .080, .060), back)
    def front(k, s): k.tube(curve([(s * .062, -.055, .085), (s * .100, -.078, .050), (s * .092, -.105, .014)], 8), np.linspace(.0210, .0150, 8), c.mat, 9, tint=c.m, **NC); paws(k, s, .092, -.120, c.t, w=.015)
    both(p, 'front', (.062, -.055, .085), front)

FUR = dict(mat='wool')
@pet('cat', dict(m='#f59a40', d='#b8601e', b='#fff0dc', i='#5ec84a', col='#2f8fe8', **FUR), dict(m='#7a828e', d='#4a505a', b='#dfe4ea', i='#ffd23a', col='#e8402a'), dict(m='#fbf8f2', d='#e4ddd0', b='#ffffff', i='#5ab8ff', col='#ff8fb8'), dict(m='#3a2a7a', d='#7a5af0', b='#c8b0ff', i='#4af0e0', col='#ffd23a'))
def _(p, c):
    def body(k):
        s = Sculpt().ell((0, .032, .140), (.058, .104, .058), .02); s.ell((0, -.062, .152), (.052, .050, .060), .03); blob(k, 'pc1', s, (-.09, -.14, .05), (.09, .16, .24), .0110, 640, c.mat, tint=c.m); ball(k, (0, -.082, .148), .047, 'wool', (12, 8), sq=(.86, .74, 1.08), tint=c.b)
        [ring(k, [(np.sin(t) * .0600 * f, y, .140 + np.cos(t) * .0595 * f) for t in np.linspace(-1.25, 1.25, 11)], .0062, 'wool', 5, tint=c.d) for y, f in ((.000, 1.0), (.040, 1.0), (.080, .89))]; ring(k, circ((0, -.098, .200), .049, (0, -.50, 1.), 23), .0072, 'plain', 7, tint=c.col); ball(k, (0, -.150, .178), .0125, 'gold', (10, 7), tint=GOLD)
    part(p, 'body', (0, .0, .130), body)
    def head(k):
        s = Sculpt().ell((0, -.130, .242), (.076, .066, .063), .02); [s.ell((x * .024, -.184, .220), (.028, .020, .021), .014) for x in (-1, 1)]; blob(k, 'pc2', s, (-.10, -.23, .15), (.10, -.04, .33), .0100, 620, c.mat, tint=c.m); [ball(k, (x * .0185, -.190, .218), .0205, 'wool', (9, 6), sq=(1.05, .8, .85), tint=c.b) for x in (-1, 1)]
        [eyeball(k, (x * .034, -.1715, .252), (x * .30, -1, .05), .0275, c.i) for x in (-1, 1)]; ball(k, (0, -.2075, .2285), .0080, 'plain', (8, 5), sq=(1.3, .8, .8), tint=PINK); [k.tube([(x * (.001 + .016 * t), -.2085 + .006 * t, .2180 - .010 * np.sin(t * np.pi)) for t in np.linspace(0, 1, 6)], .0022, 'plain', 4, tint=INK, **NC) for x in (-1, 1)]
        [k.tube([(x * .030, -.200, .217 + j * .006), (x * .082, -.190, .220 + j * .017)], [.0014, .0007], 'plain', 3, tint=WHITE, **NC) for x in (-1, 1) for j in (-1, 0, 1)]; [ring(k, [(x * .014 * j, -.130 - .066 * np.cos(t), .242 + .063 * np.sin(t)) for t in np.linspace(.95, 1.5, 5)], .0050, 'wool', 4, tint=c.d) for x in (-1, 1) for j in ((0, 1) if x > 0 else (1,))]
    with bigger((0, -.085, .200), 1.16): part(p, 'head', (0, -.085, .200), head); lids(p, .034, -.1715, .252, .0275, c.m, c.mat); both(p, 'ear', (.044, -.120, .285), lambda k, s: (k.tube([(s * .040, -.118, .278), (s * .052, -.116, .318), (s * .060, -.114, .346)], [.030, .017, .002], c.mat, 9, tint=c.m, **NC), k.tube([(s * .041, -.132, .286), (s * .052, -.127, .314), (s * .058, -.121, .334)], [.018, .010, .001], 'plain', 7, tint=PINK, **NC)))
    for nm, y in (('front', -.068), ('back', .092)): both(p, nm, (.036, y, .115), lambda k, s, y=y: (k.tube([(s * .034, y, .128), (s * .037, y + .002, .070), (s * .038, y - .004, .020)], [.028, .019, .0185], c.mat, 10, tint=c.m, **NC), ball(k, (s * .038, y - .012, .015), .0215, 'wool', (10, 6), sq=(1, 1.25, .70), tint=c.b)))
    part(p, 'tail', (0, .128, .165), lambda k: k.tube(curve([(0, .118, .160), (0, .172, .178), (.004, .200, .232)], 9), .0165, c.mat, 9, tint=c.m, **NC)); part(p, 'tail2', (.004, .200, .232), lambda k: (k.tube(curve([(.004, .199, .226), (.010, .206, .276), (.0, .194, .306)], 8), .0162, c.mat, 9, tint=c.m, **NC), k.tube([(.0, .195, .302), (-.006, .186, .322), (-.012, .178, .336)], [.0166, .0140, .002], c.mat, 9, tint=c.d, **NC)))

@pet('dog', dict(m='#d9a05a', d='#8a5a2a', b='#fff2dc', i='#5a3418', col='#e8402a', patch=0, **FUR), dict(m='#f6f2ea', d='#2a2a30', b='#ffffff', col='#2f8fe8', patch=1), dict(m='#6a4028', d='#3e2416', b='#d8b088', i='#3a7a3a', col='#ffd23a'), dict(m='#dfeaf6', d='#8ab0e0', b='#ffffff', i='#3a5ae8', col='#ff8fb8'))
def _(p, c):
    def body(k):
        s = Sculpt().ell((0, .026, .142), (.062, .098, .060), .02); s.ell((0, -.066, .152), (.058, .052, .062), .03); blob(k, 'pd1', s, (-.09, -.14, .05), (.09, .15, .24), .0110, 640, c.mat, tint=c.m); ball(k, (0, -.080, .140), .052, 'wool', (12, 8), sq=(.88, .76, 1.05), tint=c.b); ring(k, circ((0, -.100, .202), .053, (0, -.50, 1.), 23), .0085, 'plain', 7, tint=c.col); disc(k, (0, -.160, .172), (0, -1, .2), .0145, .005, 'gold', 14, tint=GOLD)
        if c.patch: [ball(k, (x, y, z), r, 'wool', (10, 6), sq=(1, 1.1, .5), tint=c.d) for x, y, z, r in ((.030, .050, .184, .030), (-.036, .000, .186, .022), (-.030, .090, .172, .020))]
    part(p, 'body', (0, .0, .130), body)
    def head(k):
        s = Sculpt().ell((0, -.128, .246), (.080, .070, .068), .02); s.ell((0, -.188, .226), (.042, .038, .030), .02); blob(k, 'pd2', s, (-.11, -.25, .15), (.11, -.03, .34), .0105, 620, c.mat, tint=c.m); ball(k, (0, -.200, .224), .036, 'wool', (12, 8), sq=(1.10, .92, .78), tint=c.b); ball(k, (0, -.2335, .240), .0140, 'plain', (10, 6), sq=(1.25, .75, .85), tint=INK); ball(k, (-.004, -.2425, .246), .0035, 'plain', (6, 4), tint=WHITE)
        if c.patch: ball(k, (.036, -.168, .270), .034, 'wool', (10, 7), sq=(1, .74, 1.1), tint=c.d)
        [eyeball(k, (x * .036, -.1765, .264), (x * .26, -1, .05), .0270, c.i) for x in (-1, 1)]; [k.tube([(x * .022, -.196, .294), (x * .046, -.186, .297)], .0042, 'wool', 5, tint=c.d, **NC) for x in (-1, 1)]; [k.tube([(x * .020 * t, -.2355 + .010 * t, .2205 - .008 * np.sin(t * np.pi)) for t in np.linspace(0, 1, 6)], .0024, 'plain', 4, tint=INK, **NC) for x in (-1, 1)]
    neck = bigger((0, -.085, .205), 1.14); neck.__enter__(); part(p, 'head', (0, -.085, .205), head); lids(p, .036, -.1765, .264, .0270, c.m, c.mat); part(p, 'jaw', (0, -.185, .210), lambda k: (ball(k, (0, -.200, .204), .026, 'wool', (10, 6), sq=(1.05, 1.05, .42), tint=c.b), ball(k, (0, -.224, .203), .0165, 'plain', (9, 6), sq=(.85, 1.3, .30), tint='#ff6a8a')))
    both(p, 'ear', (.064, -.118, .292), lambda k, s: ball(k, (s * .088, -.116, .244), .056, c.mat, (12, 9), sq=(.34, .62, 1.0), tint=c.d)); neck.__exit__()
    for nm, y in (('front', -.070), ('back', .084)): both(p, nm, (.038, y, .115), lambda k, s, y=y: (k.tube([(s * .036, y, .130), (s * .040, y + .002, .070), (s * .040, y - .004, .022)], [.031, .0225, .0215], c.mat, 10, tint=c.m, **NC), ball(k, (s * .040, y - .012, .017), .0245, 'wool', (10, 6), sq=(1, 1.25, .70), tint=c.b)))
    part(p, 'tail', (0, .115, .172), lambda k: k.tube(curve([(0, .108, .165), (0, .145, .195), (0, .158, .238), (0, .150, .256)], 9), np.linspace(.0195, .0080, 9), c.mat, 9, tint=c.m, **NC))

@pet('crab', dict(m='#ec4a2c', b='#ffc89a', d='#a82414', i=INK, emit=0.), dict(m='#3a86e8', b='#c8e4ff', d='#1e4a9a'), dict(m='#e8c88a', b='#fff4dc', d='#a8804a'), dict(m='#3a2224', b='#ff8a2a', d='#ff5a1a', emit=1.6))
def _(p, c):
    def body(k): ball(k, (0, .004, .078), .098, 'plain', (20, 12), sq=(1.16, .86, .54), tint=c.m); ball(k, (0, -.004, .066), .088, 'plain', (16, 8), sq=(1.12, .86, .50), tint=c.b, emit=c.emit * .4); [ball(k, (x, y, z), r, 'plain', (8, 5), sq=(1, 1, .4), tint=c.d, emit=c.emit) for x, y, z, r in ((.040, .030, .124, .014), (-.034, .040, .122, .017), (.004, .000, .131, .012), (.066, -.006, .114, .010), (-.068, .004, .114, .011))]; smile(k, -.0805, .082, .020, -.008, .0032)
    part(p, 'body', (0, .0, .060), body)
    def head(k): [k.tube([(x * .034, -.052, .108), (x * .038, -.062, .150)], [.0095, .0080], 'plain', 7, tint=c.m, **NC) for x in (-1, 1)]; [eyeball(k, (x * .039, -.066, .164), (x * .30, -1, .05), .0245, c.i) for x in (-1, 1)]; [k.tube([(x * .018, -.092, .183), (x * .060, -.084, .197)], .0052, 'plain', 5, tint=c.d, **NC) for x in (-1, 1)]
    part(p, 'head', (0, -.050, .108), head); lids(p, .039, -.066, .164, .0245, c.m)
    def claw(k, s): g = 1.14 if s > 0 else .94; o = np.array([s * .098, -.050, .080]); q = lambda *v: o + np.array(v) * [s, 1, 1] * g; k.tube([q(0, 0, 0), q(.030, -.020, .010), q(.042, -.048, .022)], [.0135, .0140, .0150], 'plain', 8, tint=c.m, **NC); ball(k, q(.046, -.072, .030), .037 * g, 'plain', (13, 9), sq=(.80, 1.1, .92), tint=c.m); [k.tube(curve([q(.046, -.092, .030 + z * .4), q(.044, -.128, .030 + z * 1.2), q(.036, -.152, .030 + z * .5)], 7), np.linspace(.0190, .0015, 7) * g, 'plain', 8, tint=c.m if z > 0 else c.d, **NC) for z in (.018, -.016)]
    both(p, 'claw', (.098, -.050, .080), claw)
    leg = lambda k, s, y, a: k.tube(curve([(s * .094, y, .066), (s * (.142 + a), y * 1.25, .088), (s * (.172 + a), y * 1.5, .004)], 7), np.linspace(.0135, .0040, 7), 'plain', 7, tint=c.m, **NC)
    both(p, 'front', (.094, .0, .066), lambda k, s: (leg(k, s, -.006, .008), leg(k, s, .062, -.012))); both(p, 'back', (.094, .03, .066), lambda k, s: leg(k, s, .030, .006))

@pet('penguin', dict(m='#24303e', b='#fbfaf4', o=ORANGE, s1='#e8402a', s2='#fbfaf4'), dict(m='#a8aeb8', b='#f4f4f0', s1='#ffd23a', s2='#2f8fe8'), dict(m='#5a3a8a', b='#f0e4ff', s1='#4af0c0', s2='#fbfaf4'), dict(m='#7ac8f0', b='#f4fcff', s1='#3a5ae8', s2='#c8f0ff'))
def _(p, c):
    def body(k):
        s = Sculpt().ell((0, .006, .125), (.082, .074, .112), .02); s.cone((0, .060, .050), (0, .108, .030), .026, .008, .02); blob(k, 'pp1', s, (-.11, -.10, 0), (.11, .13, .26), .0125, 560, 'plain', tint=c.m); ball(k, (0, -.026, .118), .078, 'plain', (15, 11), sq=(.86, .76, 1.22), tint=c.b)
        n = 26; [k.tube([(np.sin(a) * .066, .000 - np.cos(a) * .064, .206 + .004 * np.sin(a * 3)), (np.sin(a + TAU / n * 1.1) * .066, .000 - np.cos(a + TAU / n * 1.1) * .064, .206)], .0150, 'wool', 7, tint=(c.s1, c.s2)[(i // 2) % 2], **NC) for i, a in enumerate(np.linspace(0, TAU, n + 1)[:-1])]; [k.tube([(.040, -.062 - j * .004, .200), (.050 + j * .010, -.082 - j * .003, .170), (.050 + j * .012, -.086, .140)], [.0130, .0125, .0110], 'wool', 7, tint=(c.s1, c.s2)[j], **NC) for j in (0, 1)]
    part(p, 'body', (0, .0, .040), body)
    def head(k): ball(k, (0, -.004, .264), .070, 'plain', (18, 12), sq=(1, .93, .86), tint=c.m); [ball(k, (x * .030, -.036, .264), .036, 'plain', (12, 8), sq=(1, .86, 1.04), tint=c.b) for x in (-1, 1)]; dots(k, -.0655, .270, .0320, .0122); k.tube([(0, -.060, .254), (0, -.086, .252), (0, -.106, .244)], [.0190, .0140, .002], 'plain', 9, tint=c.o, **NC); cheeks(k, .048, -.060, .250, .0095)
    part(p, 'head', (0, .0, .215), head); lids(p, .0320, -.0655, .270, .0135, c.b); part(p, 'jaw', (0, -.058, .246), lambda k: k.tube([(0, -.058, .246), (0, -.080, .242), (0, -.094, .238)], [.0140, .0100, .002], 'plain', 8, tint='#d9701a', **NC))
    both(p, 'wing', (.074, .004, .182), lambda k, s: ball(k, (s * .092, .006, .126), .062, 'plain', (12, 9), sq=(.22, .56, 1.0), tint=c.m)); both(p, 'front', (.034, -.004, .034), lambda k, s: (ball(k, (s * .036, -.024, .013), .035, 'plain', (12, 6), sq=(.86, 1.25, .36), tint=c.o), [ball(k, (s * .036 + j * .016, -.064, .010), .0105, 'plain', (7, 5), tint=c.o) for j in (-1, 0, 1)]))

@pet('robot', dict(m='#8fe0c8', d='#4a9a86', l='#4df2ff', a=ORANGE, mat='plain'), dict(m='#c8703a', d='#7a3e1e', l='#ffc23a', a='#5a6672', mat='steel'), dict(m='#2a3050', d='#161a30', l='#ff5ad8', a='#8a5af0'), dict(m='#e4ebf2', d='#8a96a4', l='#7affa0', a='#3a86e8', mat='steel'))
def _(p, c):
    def body(k): k.box((0, 0, .118), (.132, .106, .104), c.mat, tint=c.m, bevel=.024, **NC); k.box((0, -.050, .118), (.092, .014, .070), c.mat, tint=c.d, bevel=.008, **NC); disc(k, (-.024, -.060, .130), (0, -1, 0), .0130, .006, 'plain', 14, tint=c.l, emit=2.4); [k.box((.022, -.059, .134 - j * .016), (.034, .005, .007), 'plain', tint=(c.a, c.l, '#f4f7fa')[j], emit=(0, 1.2, 0)[j], **NC) for j in range(3)]; k.tube([(0, 0, .166), (0, 0, .186)], .030, 'rubber', 14, tint=INK, **NC); [disc(k, (x * .070, 0, .140), (x, 0, 0), .020, .012, 'steel', 14, tint=STEEL) for x in (-1, 1)]; k.box((0, .056, .120), (.074, .016, .070), c.mat, tint=c.d, bevel=.008, **NC)
    part(p, 'body', (0, .0, .060), body)
    def head(k): k.box((0, -.002, .236), (.172, .128, .108), c.mat, tint=c.m, bevel=.032, **NC); k.box((0, -.0610, .238), (.140, .014, .080), 'plain', tint='#10151c', bevel=.007, **NC); [k.tube([(x * .034 + d, -.0695, .234 + .016 * np.cos(d / .018 * 1.4)) for d in np.linspace(-.018, .018, 9)], .0058, 'plain', 6, tint=c.l, emit=4., **NC) for x in (-1, 1)]; k.tube([(np.sin(t) * .013, -.0695, .222 - np.cos(t) * .007) for t in np.linspace(-1.2, 1.2, 7)], .0034, 'plain', 5, tint=c.l, emit=4., **NC); [(disc(k, (x * .090, 0, .236), (x, 0, 0), .032, .016, 'plain', 18, tint=c.a), disc(k, (x * .099, 0, .236), (x, 0, 0), .018, .008, 'steel', 14, tint=STEEL)) for x in (-1, 1)]
    part(p, 'head', (0, .0, .184), head); part(p, 'lids', (0, -.070, .244), lambda k: [(k.box((x * .034, -.0705, .244), (.050, .006, .038), 'plain', tint='#10151c', bevel=.002, **NC), k.box((x * .034, -.0745, .244), (.036, .003, .006), 'plain', tint=c.l, emit=3., **NC)) for x in (-1, 1)])
    part(p, 'ear_l', (0, .010, .286), lambda k: (k.tube([(0, .010, .284), (0, .010, .322)], .0048, 'steel', 6, tint=STEEL, **NC), ball(k, (0, .010, .332), .0145, 'plain', (11, 7), tint=RED, emit=2.2)))
    both(p, 'wing', (.074, .0, .142), lambda k, s: (k.tube(curve([(s * .074, 0, .142), (s * .106, -.004, .118), (s * .104, -.020, .086)], 7), .0105, 'rubber', 8, tint=INK, **NC), ball(k, (s * .104, -.024, .078), .0190, c.mat, (10, 7), tint=c.a)))
    both(p, 'front', (.034, .0, .064), lambda k, s: (k.tube([(s * .034, 0, .070), (s * .034, 0, .030)], .0125, 'rubber', 8, tint=INK, **NC), k.box((s * .035, -.010, .016), (.050, .082, .032), c.mat, tint=c.d, bevel=.012, **NC)))

@pet('dragon', dict(m='#58b848', b='#f4e8a0', w='#a8e070', h='#fff0c8', i='#ffb02a'), dict(m='#e0482a', b='#ffd07a', w='#ff9a3a', i='#ffe84a'), dict(m='#5ab0ec', b='#eefaff', w='#bfe8ff', i='#5a4af0'), dict(m='#322a4a', b='#8a6ac8', w='#7a3ae0', h='#d8c8ff', i='#ff4ad0'))
def _(p, c):
    def body(k):
        s = Sculpt().ell((0, .030, .138), (.064, .090, .064), .02); s.ell((0, -.040, .150), (.054, .048, .058), .03); s.cone((0, -.050, .175), (0, -.084, .226), .043, .036, .02); blob(k, 'pg1', s, (-.09, -.14, .05), (.09, .14, .27), .0110, 700, 'plain', tint=c.m)
        for j in range(6): t = j / 5; ball(k, (0, -.090 + .034 * t - .030 * t * t, .208 - .108 * t), .036 + .008 * np.sin(t * np.pi), 'plain', (11, 6), sq=(1, .55, .50), tint=c.b)
        [k.tube([(0, y, z), (0, y + .012, z + h)], [.0130, .001], 'plain', 7, tint=c.w, **NC) for y, z, h in ((-.044, .222, .030), (-.018, .206, .032), (.014, .200, .034), (.048, .196, .032), (.082, .184, .028))]
    part(p, 'body', (0, .0, .125), body)
    def head(k):
        s = Sculpt().ell((0, -.104, .270), (.066, .060, .054), .02); s.ell((0, -.162, .252), (.043, .040, .030), .02); [s.ell((x * .018, -.192, .268), (.013, .013, .010), .010) for x in (-1, 1)]; blob(k, 'pg2', s, (-.09, -.22, .19), (.09, -.02, .35), .0098, 700, 'plain', tint=c.m); [eyeball(k, (x * .043, -.134, .288), (x * .55, -1, .10), .0240, c.i) for x in (-1, 1)]; [ball(k, (x * .017, -.2035, .270), .0038, 'plain', (6, 4), tint=INK) for x in (-1, 1)]
        [k.tube(curve([(x * .034, -.078, .312), (x * .046, -.050, .340), (x * .044, -.026, .372)], 7), np.linspace(.0130, .0015, 7), 'plain', 8, tint=c.h, **NC) for x in (-1, 1)]; [sheet(k, lambda u, v: np.array([x * (.060 + .040 * v), -.080 + .030 * v, .270 + (u - .5) * .050 * np.sin(np.pi * np.clip(.25 + .7 * v, 0, 1)) + .012 * v]), 2, 4, 'plain', tint=c.w, th=.005) for x in (-1, 1)]; k.tube([(0, -.100, .322), (0, -.092, .350)], [.0125, .001], 'plain', 7, tint=c.w, **NC)
    neck = bigger((0, -.080, .232), 1.12); neck.__enter__(); part(p, 'head', (0, -.080, .232), head); lids(p, .043, -.134, .288, .0240, c.m); part(p, 'jaw', (0, -.124, .236), lambda k: (ball(k, (0, -.158, .230), .038, 'plain', (12, 7), sq=(1.02, 1.05, .36), tint=c.b), [k.tube([(x * .026, -.188, .236), (x * .026, -.189, .248)], [.0042, .0006], 'plain', 5, tint=WHITE, **NC) for x in (-1, 1)])); neck.__exit__()
    for nm, y in (('front', -.052), ('back', .068)): both(p, nm, (.044, y, .115), lambda k, s, y=y: (k.tube([(s * .040, y, .130), (s * .052, y - .002, .074), (s * .050, y - .010, .024)], [.034, .0245, .0230], 'plain', 10, tint=c.m, **NC), ball(k, (s * .050, y - .018, .017), .0245, 'plain', (10, 6), sq=(1.05, 1.25, .66), tint=c.m), paws(k, s, .050, y - .044, c.h, r=.0062, w=.0145)))
    def wing(k, s): o = np.array([s * .040, .018, .186]); w = o + np.array([s * .062, .036, .080]); membrane(k, w, [o + np.array(t) * [s, 1, 1] for t in ((.246, .085, .118), (.236, .108, -.006), (.128, .086, -.050), (.004, .026, -.012))], c.w, 'plain', c.m, (.0110, .0030)); k.tube([o, w], [.0140, .0115], 'plain', 8, tint=c.m, **NC); ball(k, w, .0125, 'plain', (8, 6), tint=c.m)
    both(p, 'wing', (.040, .018, .186), wing)
    part(p, 'tail', (0, .100, .130), lambda k: k.tube(curve([(0, .090, .132), (0, .150, .108), (0, .196, .102)], 8), np.linspace(.0400, .0240, 8), 'plain', 11, tint=c.m, **NC)); part(p, 'tail2', (0, .196, .102), lambda k: (k.tube(curve([(0, .190, .102), (0, .246, .112), (0, .284, .150)], 8), np.linspace(.0245, .0090, 8), 'plain', 10, tint=c.m, **NC), k.poly([(0, .276, .140), (.030, .300, .166), (0, .322, .206), (-.030, .300, .166)], 'plain', thick=.010, tint=c.w, **NC)))

@pet('mini', dict(m='#ffffff', f='#f3e6d0', **FUR), dict(), dict(m='#e8f4ff', f='#ffffff'), dict(m='#ffcf3a', f='#fff0c0', mat='gold'))
def _(p, c):
    """The first two take the colour of whoever owns them, so they are white here."""
    def body(k): blob(k, 'pm1', Sculpt().ell((0, .014, .098), (.076, .070, .092), .02), (-.10, -.09, 0), (.10, .11, .21), .0120, 460, c.mat, tint=c.m); ball(k, (0, -.026, .094), .056, 'plain', (14, 10), sq=(.98, .70, 1.18), tint=c.f)
    part(p, 'body', (0, .01, .050), body)
    def head(k):
        s = Sculpt().ell((0, -.008, .244), (.098, .088, .086), .02); [s.ell((x * .104, .004, .246), (.024, .014, .030), .012) for x in (-1, 1)]; blob(k, 'pm2', s, (-.15, -.12, .13), (.15, .10, .35), .0125, 700, c.mat, tint=c.m); s = Sculpt().ell((0, -.062, .222), (.062, .042, .046), .02); [s.ell((x * .034, -.066, .262), (.038, .034, .038), .02) for x in (-1, 1)]; blob(k, 'pm3', s, (-.10, -.13, .15), (.10, .0, .33), .0110, 380, 'plain', tint=c.f); [ball(k, (x * .110, -.006, .246), .0175, 'plain', (9, 6), sq=(.62, .5, 1.15), tint=c.f) for x in (-1, 1)]
        [eyeball(k, (x * .036, -.090, .266), (x * .28, -1, .04), .0265, INK) for x in (-1, 1)]; [ball(k, (x * .0085, -.1065, .234), .0030, 'plain', (6, 4), tint=INK) for x in (-1, 1)]; smile(k, -.1010, .222, .026, .012, .0032)
    part(p, 'head', (0, .0, .178), head); lids(p, .036, -.090, .266, .0265, c.f)
    def arm(k, s): k.tube(curve([(s * .066, .004, .150), (s * .116, -.014, .092), (s * .112, -.052, .030)], 9), np.linspace(.0290, .0225, 9), c.mat, 11, tint=c.m, **NC); ball(k, (s * .112, -.060, .024), .0255, 'plain', (11, 7), sq=(1, 1.1, .85), tint=c.f); [k.tube([(s * .112 + j * .014, -.074, .020), (s * .112 + j * .017, -.096, .010)], [.0095, .0085], 'plain', 7, tint=c.f, **NC) for j in (-1, 0, 1)]
    both(p, 'front', (.066, .004, .150), arm)

@pet('slime', dict(m='#6af08a', l='#d8ffe0', e=.45), dict(m='#ff8ad0', l='#ffe0f4'), dict(m='#7a4020', l='#e8b080', e=.25), dict(m='#4a3ae8', l='#8af0ff', e=.7))
def _(p, c):
    def body(k): lathe(k, [(.104, .0), (.124, .018), (.116, .070), (.084, .126), (.036, .160), (0, .166)], 'crystal', 26, two=False, tint=c.m, emit=c.e); dots(k, -.104, .084, .038, .0165); smile(k, -.1130, .062, .015, .009, .0036); cheeks(k, .066, -.096, .060, .011); [ball(k, (x, y, z), r, 'plain', (9, 6), tint=c.l, emit=c.e) for x, y, z, r in ((-.050, -.062, .128, .0135), (-.030, -.052, .144, .0070), (.056, .060, .110, .010), (.086, .030, .050, .008), (-.074, .062, .060, .012))]
    part(p, 'body', (0, .0, .0), body); lids(p, .038, -.104, .084, .0180, c.m)

@pet('ghost', dict(m='#eef6ff', d='#a8c4e8', e=.75, stars=0), dict(m='#ffd0b8', d='#ff9a80'), dict(m='#c0ffe0', d='#70d8b0'), dict(m='#3a2a8a', d='#7a5af0', stars=1))
def _(p, c):
    def body(k):
        wob = lambda R: R - np.stack([0 * R[..., 0], 0 * R[..., 0], .030 * (np.sin(np.arctan2(R[..., 1], R[..., 0]) * 6) + .3) * np.clip((.075 - R[..., 2]) / .075, 0, 1)], -1); lathe(k, [(.112, .0), (.118, .046), (.114, .124), (.086, .190), (.040, .222), (0, .230)], 'plain', 30, two=True, wob=wob, tint=c.m, emit=c.e); dots(k, -.108, .142, .037, .0175); ball(k, (0, -.114, .104), .0130, 'plain', (10, 7), sq=(1, .5, 1.3), tint=INK); cheeks(k, .064, -.096, .118, .012)
        if c.stars: g = np.random.default_rng(3); [ball(k, (np.sin(a) * r_, -np.cos(a) * r_, z), .0050 + .003 * g.uniform(), 'plain', (6, 4), tint=('#ffe88a', '#8af0ff', '#ffffff')[i % 3], emit=3.) for i, a in enumerate(g.uniform(.7, 5.6, 22)) for z in (g.uniform(.05, .20),) for r_ in (np.interp(z, [0, .046, .124, .190, .222], [.114, .119, .115, .088, .044]),)]
    part(p, 'body', (0, .0, .110), body); lids(p, .037, -.108, .142, .0190, c.m)
    both(p, 'wing', (.106, -.020, .110), lambda k, s: (k.tube(curve([(s * .092, -.016, .110), (s * .134, -.044, .122), (s * .152, -.066, .138)], 7), np.linspace(.0270, .0170, 7), 'plain', 9, tint=c.m, emit=c.e, caps=False, **NC), ball(k, (s * .1525, -.067, .1385), .0172, 'plain', (9, 6), tint=c.m, emit=c.e)))

@pet('bubble', dict(m='#ff9a2a', d='#ffc84a', g='#d8f4ff', w='#f0d8a0'), dict(m='#fbf6ee', d='#f0502a'), dict(m='#ff3ad0', d='#3af0ff', w='#8a5af0'), dict(m='#2a4ac8', d='#6af0d0', w='#3a4a6a'))
def _(p, c):
    def bowl(k): o = np.array([0, 0, .130]); s_ = Sculpt().ell((0, 0, .046), (.086, .086, .030), .01); s_.ell((.030, .030, .070), (.034, .030, .020), .02); blob(k, 'pb1', s_, (-.11, -.11, .0), (.11, .11, .11), .0125, 300, 'plain', tint=c.w); [k.tube(curve([(x, y, .060), (x + .014, y, .110), (x - .008, y, .160), (x + .004, y, .190)], 8), np.linspace(.0100, .0025, 8), 'plain', 6, tint='#4ac85a', **NC) for x, y in ((-.052, .040), (-.036, .058), (.058, .040))]; k.tube(curve([(.030, .040, .080), (.036, .044, .110), (.056, .046, .128)], 6), np.linspace(.0130, .0070, 6), 'plain', 7, tint='#ff7a5a', **NC); k.tube(curve([(.030, .040, .092), (.016, .046, .116), (.010, .046, .134)], 6), np.linspace(.0100, .0060, 6), 'plain', 7, tint='#ff7a5a', **NC); [ball(k, (x, y, z), r_, 'plain', (7, 5), tint=t_) for x, y, z, r_, t_ in ((-.030, -.052, .070, .010, '#e8e4dc'), (.044, -.040, .070, .012, '#a8b4c0'), (.010, -.064, .066, .008, '#ffb8d0'))]
    part(p, 'body', (0, .0, .130), bowl)
    def fish(k): ball(k, (0, -.012, .142), .042, 'plain', (16, 11), sq=(.78, 1.22, 1.0), tint=c.m); ball(k, (0, .012, .150), .026, 'plain', (10, 7), sq=(1.10, 1.1, .9), tint=c.d); [eyeball(k, (x * .026, -.038, .150), (x * 1.0, -.8, .1), .0130, INK) for x in (-1, 1)]; k.poly([(0, -.010, .178), (0, .030, .178), (0, .034, .204), (0, .010, .200)], 'plain', thick=.006, tint=c.d, **NC); smile(k, -.0615, .134, .008, .004, .0022)
    part(p, 'head', (0, -.010, .142), fish); part(p, 'tail', (0, .032, .142), lambda k: [k.poly([(0, .028, .142), (0, .078, .142 + s * .036), (0, .062, .142)][::s], 'plain', thick=.006, tint=c.d, **NC) for s in (-1, 1)]); both(p, 'wing', (.028, -.012, .130), lambda k, s: k.poly([(s * .028, -.016, .134), (s * .062, .008, .112), (s * .030, .012, .124)][::s], 'plain', thick=.005, tint=c.d, **NC))

@pet('hedgehog', dict(m='#6a4a34', b='#f4dcb4', s1='#4a3022', s2='#9a6e48', n=INK), dict(m='#5a2a5a', b='#ffd8e8', s1='#8a2a6a', s2='#e05a9a'), dict(m='#c8d4e0', b='#ffffff', s1='#a0b4c8', s2='#f4faff', n='#ff8fb8'), dict(m='#3a1a14', b='#ffc890', s1='#e8402a', s2='#ffb02a'))
def _(p, c):
    def body(k):
        o = np.array([0, .022, .088]); ball(k, o, .092, 'wool', (16, 11), sq=(1, 1.14, .84), tint=c.m); n = 130
        for i in range(n):
            t = i * 2.399963; z = 1 - i / n * 1.10; r = np.sqrt(max(0, 1 - z * z)); d = np.array([r * np.cos(t), r * np.sin(t), z])
            if d[1] > -.60 or z > .72: q = o + d * [.090, .102, .076]; k.tube([q, q + unit(d + [0, .40, .12]) * .046], [.0092, .0006], 'plain', 4, tint=(c.s1, c.s2)[i % 2], **NC)
    part(p, 'body', (0, .022, .080), body)
    def head(k): s = Sculpt().ell((0, -.074, .078), (.056, .050, .050), .02); s.cone((0, -.100, .070), (0, -.150, .064), .030, .012, .02); blob(k, 'ph1', s, (-.08, -.18, .01), (.08, -.01, .15), .0095, 420, 'wool', tint=c.b); ball(k, (0, -.158, .067), .0135, 'plain', (10, 7), tint=c.n); dots(k, -.1105, .096, .0300, .0125); smile(k, -.1330, .056, .011, .005, .0024); cheeks(k, .040, -.106, .072, .0090); [ball(k, (x * .046, -.058, .124), .0175, 'wool', (9, 6), sq=(1, .5, 1.05), tint=c.b) for x in (-1, 1)]
    part(p, 'head', (0, -.050, .078), head); lids(p, .0300, -.1105, .096, .0138, c.b, 'wool')
    for nm, y in (('front', -.040), ('back', .076)): both(p, nm, (.042, y, .036), lambda k, s, y=y: ball(k, (s * .046, y - .006, .016), .0230, 'wool', (10, 6), sq=(.95, 1.25, .75), tint=c.b))

@pet('mushroom', dict(m='#e8382a', d='#fff4e4', b='#fbeedc', g='#f0d0b0', e=0.), dict(m='#1fb8a4', b='#eafff8', g='#a8e0d0'), dict(m='#8a4ae0', b='#f4e8ff', g='#c8a8f0', d='#ffd86a'), dict(m='#1c3a4a', b='#b8f0ff', g='#4af0ff', d='#6affe8', e=2.2))
def _(p, c):
    def body(k): lathe(k, [(.0, .008), (.050, .008), (.064, .028), (.064, .066), (.054, .106), (.046, .124)], 'plain', 20, two=False, tint=c.b); dots(k, -.0625, .078, .0260, .0118); smile(k, -.0660, .062, .010, .006, .0026); cheeks(k, .044, -.050, .062, .0085)
    part(p, 'body', (0, .0, .020), body); lids(p, .0260, -.0625, .078, .0132, c.b)
    def cap(k): lathe(k, [(.042, .118), (.128, .110), (.146, .122), (.142, .146), (.112, .188), (.064, .216), (0, .226)], 'plain', 28, two=False, tint=c.m); [k.tube([(np.cos(a) * .052, np.sin(a) * .052, .1145), (np.cos(a) * .122, np.sin(a) * .122, .1090)], .0045, 'plain', 4, tint=c.g, emit=c.e * .5, **NC) for a in np.linspace(0, TAU, 19)[:-1]]
    def caps(k):
        cap(k)
        for a, z, r in ((-1.57, .172, .026), (-.55, .150, .019), (-2.6, .152, .022), (.6, .176, .020), (1.7, .154, .024), (2.7, .188, .015), (-1.2, .212, .013)): h = np.interp(z, [.122, .146, .188, .216], [.146, .142, .112, .064]); n = unit([np.cos(a) * .7, np.sin(a) * .7, .75 if z > .16 else .35]); disc(k, np.array([np.cos(a) * h, np.sin(a) * h, z]) + n * .002, n, r, .008, 'plain', 14, tint=c.d, emit=c.e)
    part(p, 'head', (0, .0, .116), caps); both(p, 'wing', (.058, -.006, .070), lambda k, s: k.tube([(s * .056, -.006, .072), (s * .080, -.016, .056)], [.0115, .0135], 'plain', 8, tint=c.b, **NC)); both(p, 'front', (.026, .0, .018), lambda k, s: ball(k, (s * .028, -.010, .012), .0230, 'plain', (10, 6), sq=(.95, 1.2, .62), tint=c.g))

@pet('duck', dict(m='#ffd83a', o=ORANGE, d='#f0b81e', mat='wool'), dict(m='#a8784a', d='#7a5230', o='#e8a03a'), dict(m='#fbfaf4', d='#e0e4ea'), dict(m='#ffe02a', o='#ff6a1a', d='#ffd000', mat='rubber'))
def _(p, c):
    def body(k): s = Sculpt().ell((0, .020, .096), (.070, .090, .060), .02); s.cone((0, .088, .110), (0, .130, .148), .030, .008, .02); s.ell((0, -.044, .118), (.052, .044, .050), .03); blob(k, 'pq1', s, (-.10, -.11, .02), (.10, .16, .19), .0115, 560, c.mat, tint=c.m)
    part(p, 'body', (0, .01, .070), body)
    def head(k): ball(k, (0, -.058, .202), .058, c.mat, (17, 12), sq=(1, .96, .92), tint=c.m); [k.tube(curve([(x * .006, -.052, .250), (x * .010, -.040, .270), (x * .016 + .004, -.026, .272)], 5), np.linspace(.0062, .0015, 5), c.mat, 5, tint=c.m, **NC) for x in (-1, 0, 1)]; ball(k, (0, -.116, .194), .025, 'plain', (13, 7), sq=(1.12, 1.15, .42), tint=c.o); dots(k, -.1050, .214, .0290, .0125); cheeks(k, .040, -.098, .194, .0085)
    with bigger((0, -.048, .148), 1.12): part(p, 'head', (0, -.048, .148), head); lids(p, .0290, -.1050, .214, .0138, c.m, c.mat); part(p, 'jaw', (0, -.098, .184), lambda k: ball(k, (0, -.110, .181), .0205, 'plain', (11, 6), sq=(1.05, 1.15, .34), tint='#e07a1a'))
    both(p, 'wing', (.062, -.010, .120), lambda k, s: ball(k, (s * .072, .028, .102), .052, c.mat, (12, 8), sq=(.28, 1.05, .66), tint=c.d)); both(p, 'front', (.028, .012, .050), lambda k, s: (k.tube([(s * .028, .012, .056), (s * .030, .008, .012)], .0075, 'plain', 6, tint=c.o, **NC), k.poly([(s * .030, .016, .007), (s * .030 - .022, -.032, .007), (s * .030, -.040, .007), (s * .030 + .022, -.032, .007)], 'plain', thick=.009, tint=c.o, **NC)))

def studio(keys, out, cols=7, size=(1820, 860), spp=24, turn=-24, back=False):
    """All of them together on a bright floor, looking a little past the camera."""
    import bpy, json, os; from . import bl, cosmetics as C_; bl.reset(); bl.world('#cfe4ee', 1.0); W_ = cols * .46; rows = -(-len(keys) // cols); atlas = bpy.data.images.load(C_.TEX + '/T_Props.png')
    m = bpy.data.materials.new('props'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .6; t = nt.nodes.new('ShaderNodeTexImage'); t.image = atlas; v = nt.nodes.new('ShaderNodeVertexColor'); v.layer_name = 'Tint'; x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; nt.links.new(t.outputs[0], x.inputs[6]); nt.links.new(v.outputs[0], x.inputs[7]); nt.links.new(x.outputs[2], b.inputs['Base Color'])
    g = bpy.data.materials.new('floor'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.30, .55, .62, 1); bl.mesh_obj('floor', np.array([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], float), [[0, 1, 2], [0, 2, 3]], mat=g)
    for i, key in enumerate(keys):
        d = dict(np.load(f'{C_.WORK}/{key}.npz')); R = rot(rz=turn + (180 if back else 0)); o = np.array([(i % cols - (min(cols, len(keys)) - 1) / 2) * .46, -(i // cols) * .62, .10 if 'ghost' in key or 'bubble' in key else 0.])
        for n in {k.split('|')[0] for k in d}:
            if n == 'lids' or n.endswith('lids'): continue
            P, Nn, UV, Cc = (d[f'{n}|{q}'] for q in 'PNUC'); ob = bl.mesh_obj(key + n, P.reshape(-1, 3) @ R.T + o, np.arange(P.size // 3).reshape(-1, 3), uvs={'UVMap': UV.reshape(-1, 2)}, mat=m); ob.data.normals_split_custom_set((Nn.reshape(-1, 3) @ R.T).astype(np.float32).tolist()); a = ob.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); q = Cc.reshape(-1, 4).copy(); q[:, :3] = q[:, :3] ** 2 * 2; q[:, 3] = 1; a.data.foreach_set('color', q.astype(np.float32).ravel())
    c = np.array([0, -(rows - 1) * .31, .16]); bl.area((1.6, -2.6, 2.6), tuple(c), 1.4, 90); bl.area((-2.2, -1.6, 1.6), tuple(c), 1.2, 30, '#ffe0c0'); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = spp; s.cycles.use_denoising = False; s.render.resolution_x, s.render.resolution_y = size; s.view_settings.view_transform = 'AgX'; bl.camera((0, c[1] - W_ * 1.36, .55 + rows * .42), tuple(c), 48); s.render.filepath = out; bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    import json; from . import cosmetics as C_, paths; C_.C.clear(); C_.C.update(G); GP.G.clear(); GP.G.update(G); C_.OUT = __import__('os').environ.get('PET_OUT', GP.OUT); C_.WORK = paths.CACHE + '/pets'; cmd = sys.argv[1]; pick = lambda a: [k for n in a.split(',') for k in G if k == n or k.startswith(f'pet_{n}_')]
    if cmd == 'export': C_.export(pick(sys.argv[2]) if len(sys.argv) > 2 else list(G))
    if cmd == 'preview': C_.preview(pick(sys.argv[3]) if len(sys.argv) > 3 else list(G), sys.argv[2], 6, 300)
    if cmd == 'studio': studio(pick(sys.argv[3]) if len(sys.argv) > 3 else [f'pet_{n}_0' for n in K], sys.argv[2])
