"""Everything in the arcade that moves: hoop and ball, crabs, joystick, claw, a dozen toys, drum skins.

python -m larpart.arcadegear export | preview <picture>
"""
import sys, numpy as np
from . import gameprops as GP
from .gameprops import root, ball, ring, lathe, disc, RED, INK
from .fishgear import circle
from .kit import rot, unit
G = {}; NC = dict(collide=False); PINK, GLOW, SUN, VIOLET, CREAM, STEEL = '#ff5aa8', '#35e0d0', '#f2b632', '#8a5ae0', '#fff3dc', '#c8d0d8'; TAU = 2 * np.pi
def prop(key):
    def d(f): G[key] = (f, {}); return f
    return d
def eyes(k, p, r, gap, look=(0, -1, 0), white=CREAM):
    """Two round eyes that look at the player."""
    p, n = np.array(p, float), unit(np.array(look, float)); s = unit(np.cross(n, [0, 0, 1.])); [(ball(k, p + s * g * gap / 2, r, 'plain', (8, 6), tint=white), disc(k, p + s * g * gap / 2 + n * r * .86, n, r * .55, r * .22, 'plain', 8, tint='#14161c')) for g in (-1, 1)]

@prop('hoop')
def _(p):
    """The pivot is the middle of the ring."""
    k = root(p); r = .185; k.box((0, .275, .205), (.64, .030, .44), 'plain', tint='#f4f6fa', bevel=.010, **NC); q = [(-.13, .06), (.13, .06), (.13, .25), (-.13, .25)]; [k.tube([(a[0], .257, a[1]), (b[0], .257, b[1])], .0075, 'plain', 5, tint=RED, **NC) for a, b in zip(q, q[1:] + q[:1])]
    e = [(-.31, -.005), (.31, -.005), (.31, .415), (-.31, .415)]; [k.tube([(a[0], .258, a[1]), (b[0], .258, b[1])], .0085, 'plain', 5, tint=RED, **NC) for a, b in zip(e, e[1:] + e[:1])]; ring(k, circle((0, 0, 0), r, (0, 0, 1), 25), .0125, 'steel', 7, tint='#ff5a28'); k.box((0, .232, -.012), (.11, .10, .022), 'steel', tint='#ff5a28', **NC)
    n = 10; a = np.linspace(0, TAU, n + 1)[:-1]; R = [(r - .004, -.012), (r * .84, -.075), (r * .70, -.135), (r * .64, -.20)]
    for j in range(3):
        for i in range(n): b0, b1 = a[i] + j * np.pi / n, a[i] + (j + 1) * np.pi / n; [k.tube([(R[j][0] * np.cos(b0), R[j][0] * np.sin(b0), R[j][1]), (R[j + 1][0] * np.cos(b), R[j + 1][0] * np.sin(b), R[j + 1][1])], .0032, 'rope', 3, tint='#ffffff', caps=False, **NC) for b in (b1, b1 - TAU / n)]
@prop('hoop_ball')
def _(p): k = root(p); r = .085; ball(k, (0, 0, 0), r, 'rubber', (14, 10), tint='#ee7428'); [ring(k, P, .0022, 'plain', 3, tint=INK) for P in (circle((0, 0, 0), r, (0, 0, 1), 17), circle((0, 0, 0), r, (1, 0, 0), 17))]

def crab_(k, c, dark):
    ball(k, (0, .005, .042), .050, 'plain', (12, 8), sq=(1.08, .86, .74), tint=c); [k.tube([(s * .030, -.014, .070), (s * .034, -.020, .098)], .0062, 'plain', 5, tint=c, **NC) for s in (-1, 1)]; eyes(k, (0, -.022, .106), .0165, .068)
    for s in (-1, 1): k.tube([(s * .046, -.010, .036), (s * .066, -.030, .052), (s * .062, -.040, .074)], [.0085, .0085, .0075], 'plain', 6, tint=c, **NC); ball(k, (s * .060, -.042, .086), .0185, 'plain', (8, 6), sq=(.8, .8, 1.15), tint=c); k.box((s * .060, -.050, .098), (.006, .016, .022), 'plain', tint=dark, **NC)
    [ball(k, (s * .040, -.030, .040), .0075, 'plain', (6, 4), tint='#ffb0a0') for s in (-1, 1)]; k.tube([(-.016, -.0405, .038), (0, -.0425, .032), (.016, -.0405, .038)], .0030, 'plain', 4, tint=dark, **NC)
@prop('crab')
def _(p): crab_(root(p), '#e8442c', '#8a1c10')
@prop('crab_gold')
def _(p): k = root(p); crab_(k, '#ffc52e', '#a8741c'); [ball(k, (x, y, z), .006, 'plain', (6, 4), tint='#ffffff', emit=2.) for x, y, z in ((.028, -.030, .066), (-.034, -.018, .064), (.004, .018, .078))]
@prop('crab_helmet')
def _(p): k = root(p); crab_(k, '#3f8ad8', '#1c3f6a'); h = root(p, 'helmet', (0, .004, .076)); lathe(h, [(.056, 0), (.057, .006), (.050, .030), (.032, .050), (0, .056)], 'steel', 14, tint='#aab4c0'); ring(h, circle((0, 0, .004), .0565, (0, 0, 1), 15), .0045, 'steel', 4, tint='#6a7480'); h.tube([(0, 0, .054), (0, 0, .078)], [.007, .002], 'steel', 6, tint='#6a7480', **NC)
@prop('chick')
def _(p):
    k = root(p); c = '#ffe04a'; ball(k, (0, .004, .040), .044, 'plain', (12, 8), sq=(1, .95, .92), tint=c); ball(k, (0, -.008, .090), .031, 'plain', (10, 7), tint=c); eyes(k, (0, -.034, .096), .0070, .026, white='#14161c'); k.tube([(0, -.036, .088), (0, -.056, .085)], [.0085, .001], 'plain', 6, tint='#ff8a2a', **NC); [ball(k, (s * .042, .004, .044), .017, 'plain', (7, 5), sq=(.45, 1, 1.1), tint='#f4c82e') for s in (-1, 1)]; [k.tube([(0, 0, .118), (s * .006, .002, .134)], .0028, 'plain', 4, tint=c, **NC) for s in (-1, 0, 1)]

@prop('arcade_stick')
def _(p): k = root(p, 'stick'); k.tube([(0, 0, -.01), (0, 0, .092)], [.0085, .0075], 'steel', 8, tint=STEEL, **NC); ball(k, (0, 0, .110), .030, 'rubber', (14, 9), tint=RED); b = root(p, 'boot'); lathe(b, [(.052, 0), (.050, .006), (.030, .012), (.018, .024), (.010, .028)], 'rubber', 16, two=False, tint='#14161c')
@prop('arcade_slider')
def _(p): k = root(p); k.box((0, 0, .010), (.062, .044, .020), 'steel', tint=STEEL, bevel=.005, **NC); k.tube([(0, 0, .018), (0, 0, .044)], .010, 'steel', 8, tint=STEEL, **NC); ball(k, (0, 0, .062), .031, 'rubber', (14, 9), sq=(1.1, 1, .82), tint=SUN)
@prop('arms_pad')
def _(p): k = root(p); lathe(k, [(.205, 0), (.212, .012), (.205, .050), (.170, .066), (0, .070)], 'rubber', 24, tint=SUN); disc(k, (0, 0, .070), (0, 0, 1), .105, .003, 'plain', 20, tint=RED); ring(k, circle((0, 0, .058), .188, (0, 0, 1), 25), .006, 'plain', 4, tint=INK)
@prop('arms_puck')
def _(p): k = root(p); k.box((0, 0, 0), (.150, .045, .085), 'plain', tint=RED, bevel=.014, **NC); k.box((0, -.024, 0), (.110, .006, .022), 'plain', tint='#ffffff', emit=2.5, **NC)
@prop('claw')
def _(p):
    """Three fingers about a hub. The pivot of each finger is its hinge."""
    k = root(p, 'hub'); lathe(k, [(.012, .060), (.034, .052), (.040, .030), (.040, .008), (.028, -.006), (0, -.008)][::-1], 'steel', 16, tint=STEEL); ring(k, circle((0, 0, .030), .0405, (0, 0, 1), 17), .004, 'plain', 4, tint=PINK)
    for i in range(3): a = i * TAU / 3 + np.pi / 6; d = np.array([np.cos(a), np.sin(a), 0]); f = root(p, f'finger{i}', d * .030); f.tube([np.zeros(3), d * .030 + [0, 0, -.022], d * .034 + [0, 0, -.060], d * .006 + [0, 0, -.092]], [.0075, .0075, .0070, .0035], 'steel', 7, tint=STEEL, **NC); ball(f, (0, 0, 0), .0105, 'steel', (7, 5), tint='#6a7480')

TOYS = {}
def toy(name):
    def d(f): TOYS[name] = f; return f
    return d
O = lambda k, x, y, z, r, c, sq=(1, 1, 1), n=(10, 7): ball(k, (x, y, z), r, 'fabric', n, sq=sq, tint=c)
@toy('BEAR')
def _(k): c = '#a86a3a'; O(k, 0, 0, .034, .036, c); O(k, 0, -.004, .080, .031, c); [O(k, s * .023, 0, .106, .011, c, n=(7, 5)) for s in (-1, 1)]; [O(k, s * .033, -.012, .040, .013, c, (.8, 1, 1.2), (7, 5)) for s in (-1, 1)]; [O(k, s * .020, -.026, .012, .014, c, n=(7, 5)) for s in (-1, 1)]; O(k, 0, -.030, .074, .013, '#e8c49a', n=(7, 5)); eyes(k, (0, -.032, .087), .0045, .024, white='#14161c')
@toy('BUNNY')
def _(k): c = '#f4eef0'; O(k, 0, 0, .032, .034, c); O(k, 0, -.004, .074, .027, c); [O(k, s * .012, .002, .114, .026, c, (.42, .34, 1), (7, 6)) for s in (-1, 1)]; [O(k, s * .012, -.006, .112, .018, '#ffb0c8', (.36, .30, 1), (6, 5)) for s in (-1, 1)]; [O(k, s * .020, -.022, .010, .013, c, (1, 1.4, .8), (7, 5)) for s in (-1, 1)]; eyes(k, (0, -.028, .080), .0042, .022, white='#14161c'); O(k, 0, -.030, .070, .0045, '#ff7aa8', n=(6, 4))
@toy('DUCK')
def _(k): c = '#ffd23a'; O(k, 0, .006, .032, .040, c, (.9, 1.15, .8)); O(k, 0, -.018, .080, .027, c); k.tube([(0, -.040, .076), (0, -.056, .073), (0, -.066, .072)], [.013, .010, .002], 'plain', 7, tint='#ff8a2a', **NC); [O(k, s * .034, .010, .038, .020, '#f0b82a', (.35, 1.1, .8), (7, 5)) for s in (-1, 1)]; eyes(k, (0, -.040, .088), .0045, .026, white='#14161c')
@toy('FROG')
def _(k): c = '#5ac05a'; O(k, 0, 0, .034, .042, c, (1.05, .9, .82)); O(k, 0, -.012, .068, .034, c, (1.1, .9, .72)); [O(k, s * .020, -.014, .092, .0125, c, n=(7, 5)) for s in (-1, 1)]; eyes(k, (0, -.024, .094), .0085, .040); [O(k, s * .034, -.016, .012, .016, c, (.8, 1.3, .7), (7, 5)) for s in (-1, 1)]; k.tube([(-.020, -.0415, .062), (0, -.0435, .056), (.020, -.0415, .062)], .0026, 'plain', 4, tint='#1c5a24', **NC)
@toy('WHALE')
def _(k): c = '#4a94e0'; O(k, 0, -.006, .040, .046, c, (.88, 1.15, .80), (12, 8)); O(k, 0, -.012, .028, .040, '#eaf4ff', (.86, 1.1, .66)); k.tube([(0, .036, .046), (0, .062, .070)], [.018, .008], 'fabric', 7, tint=c, **NC); [O(k, s * .016, .068, .080, .016, c, (1.1, .6, .35), (7, 5)) for s in (-1, 1)]; eyes(k, (0, -.050, .048), .0045, .044, white='#14161c'); k.tube([(0, -.010, .074), (0, -.010, .094)], .003, 'plain', 5, tint='#a8d8ff', **NC); O(k, 0, -.010, .098, .009, '#a8d8ff', (1, 1, .7), (7, 5))
@toy('OCTOPUS')
def _(k): c = '#e05a9a'; O(k, 0, 0, .070, .038, c, (1, .95, 1)); [k.tube([(np.cos(a) * .022, np.sin(a) * .022, .046), (np.cos(a) * .040, np.sin(a) * .040, .018), (np.cos(a) * .056, np.sin(a) * .056, .012), (np.cos(a) * .058, np.sin(a) * .058, .024)], [.012, .010, .008, .004], 'fabric', 6, tint=c, **NC) for a in np.arange(7) * TAU / 7 + .2]; eyes(k, (0, -.031, .076), .0095, .032)
@toy('MUSHROOM')
def _(k): lathe(k, [(.022, 0), (.026, .008), (.020, .030), (.018, .052), (0, .054)], 'fabric', 12, tint='#fff0d8'); lathe(k, [(.016, .050), (.050, .046), (.058, .056), (.052, .078), (.032, .098), (0, .106)], 'fabric', 16, tint='#e0342a'); [O(k, .046 * np.cos(a) * q, .046 * np.sin(a) * q, z, .0085, '#ffffff', n=(6, 4)) for a, q, z in ((.4, 1, .076), (1.7, 1, .074), (3.0, 1, .078), (4.4, 1, .075), (5.4, 1.04, .072), (2.2, .45, .099), (5.0, .5, .098))]; eyes(k, (0, -.022, .034), .0040, .018, white='#14161c')
@toy('BANANA')
def _(k): a = np.radians(np.linspace(-78, 78, 11)); t = np.linspace(-1, 1, 11); R = .058; P_ = np.c_[.022 - R * np.cos(a) + .012, 0 * a, .062 + R * np.sin(a)]; k.tube(P_, .021 * np.sqrt(np.clip(1.02 - t ** 2, .03, 1)) + .003, 'fabric', 10, tint='#ffd83a', **NC); k.tube([P_[-1], P_[-1] + [.010, 0, .010]], [.006, .005], 'plain', 6, tint='#6a4a1c', **NC); O(k, *P_[0], .0062, '#6a4a1c', n=(6, 4)); eyes(k, (-.026, -.019, .076), .0060, .022); k.tube([(-.034, -.0205, .056), (-.026, -.0225, .051), (-.018, -.0205, .056)], .0022, 'plain', 4, tint='#8a6a1c', **NC)
@toy('DONUT')
def _(k): ring(k, circle((0, 0, .058), .034, (0, 1, .15), 21), .020, 'fabric', 10, tint='#d99a52'); ring(k, circle((0, -.0065, .058), .034, (0, 1, .15), 21), .0175, 'fabric', 9, tint='#ff8ac0'); rng = np.random.default_rng(3); [k.box((np.cos(a) * .034, -.0235, .058 + np.sin(a) * .034), (.012, .004, .004), 'plain', R=rot(ry=rng.uniform(0, 180)), tint=c, **NC) for a, c in zip(np.arange(11) * TAU / 11, (SUN, '#ffffff', GLOW, VIOLET) * 3)]
@toy('GHOST')
def _(k): lathe(k, [(.044, .006), (.046, .012), (.040, .050), (.036, .078), (.022, .100), (0, .108)], 'fabric', 14, tint='#f4f8ff'); [O(k, .034 * np.cos(a), .034 * np.sin(a), .008, .012, '#f4f8ff', n=(6, 4)) for a in np.arange(7) * TAU / 7]; [O(k, s * .044, -.008, .056, .012, '#f4f8ff', (1.2, 1, .9), (7, 5)) for s in (-1, 1)]; [O(k, s * .013, -.034, .076, .0068, '#1c2230', (.8, .5, 1.3), (6, 5)) for s in (-1, 1)]; O(k, 0, -.038, .058, .0065, '#1c2230', (1, .5, .8), (6, 4))
@toy('CACTUS')
def _(k): lathe(k, [(.026, 0), (.034, .030), (.037, .032), (.037, .038), (0, .038)], 'fabric', 12, tint='#d8743a'); O(k, 0, 0, .072, .024, '#4aa860', (1, 1, 1.75), (10, 8)); [k.tube([(s * .020, 0, .060 + .008 * s), (s * .042, 0, .064 + .008 * s), (s * .044, 0, .086 + .008 * s)], [.0095, .0095, .0080], 'fabric', 7, tint='#4aa860', **NC) for s in (-1, 1)]; O(k, 0, -.004, .114, .010, '#ff7ac0', (1.2, 1.2, .7), (7, 5)); eyes(k, (0, -.0235, .078), .0042, .018, white='#14161c')
@toy('MONKEY')
def _(k): c = '#7a4a2c'; f = '#f0c8a0'; O(k, 0, 0, .032, .034, c); O(k, 0, -.004, .080, .032, c); [O(k, s * .034, 0, .080, .012, f, (.6, 1, 1), (7, 5)) for s in (-1, 1)]; O(k, 0, -.018, .076, .024, f, (1.05, .72, .92)); k.tube([(0, .030, .020), (.010, .050, .030), (.004, .056, .056), (-.010, .050, .062)], .0050, 'fabric', 6, tint=c, **NC); [k.tube([(s * .028, -.006, .046), (s * .048, -.018, .030), (s * .046, -.030, .014)], .0085, 'fabric', 6, tint=c, **NC) for s in (-1, 1)]; eyes(k, (0, -.032, .086), .0046, .022, white='#14161c')
for i_, (n_, f_) in enumerate(TOYS.items()): G[f'toy{i_}'] = ((lambda p, f_=f_: f_(root(p))), {})

@prop('skins')
def _(p):
    """What moves when the band plays. Each part turns and sinks about its own middle."""
    for n, r in (('snare', .168), ('tom1', .148), ('tom2', .138)): k = root(p, n); lathe(k, [(r, -.012), (r + .004, -.004), (r, .004), (0, .005)], 'plain', 20, tint='#fff6e6'); ring(k, circle((0, 0, -.002), r + .003, (0, 0, 1), 21), .0075, 'steel', 5, tint=STEEL)
    for n, r in (('hat', .15), ('crash', .20)): k = root(p, n); lathe(k, [(r, -.018), (r * .3, .004), (r * .16, .020), (0, .024)], 'gold', 24, tint='#f0b83a'); [ring(k, circle((0, 0, -.018 + .022 * (1 - q) / .7 + .0015), r * q, (0, 0, 1), 23), .0018, 'gold', 3, tint='#c8902a') for q in (.55, .8)]
    k = root(p, 'gong'); lathe(k, [(.33, -.030), (.34, -.024), (.33, .012), (.24, .020), (.10, .020), (.085, .036), (0, .040)], 'gold', 32, tint='#e0a030'); [ring(k, circle((0, 0, z), r, (0, 0, 1), 33), .0035, 'gold', 4, tint='#a8741c') for r, z in ((.20, .022), (.28, .017))]

@prop('mallet')
def _(p): k = root(p); k.tube([(0, .10, 0), (0, -.27, 0)], [.0085, .0060], 'planks', 7, tint='#e8c48a', **NC); ball(k, (0, -.288, 0), .024, 'rubber', (10, 7), tint=PINK)
@prop('mallet_big')
def _(p): k = root(p); k.tube([(0, .10, 0), (0, -.28, 0)], [.012, .010], 'planks', 7, tint='#a56a3a', **NC); k.tube([(0, -.31, -.052), (0, -.31, .052)], [.046, .046], 'fabric', 14, tint=CREAM, **NC); [ring(k, circle((0, -.31, z), .0465, (0, 0, 1), 15), .004, 'fabric', 4, tint=RED) for z in (-.040, .040)]

if __name__ == '__main__':
    print('toys', list(TOYS)); GP.G.clear(); GP.G.update(G); src = open(GP.__file__).read(); i = src.index("if __name__ == '__main__':"); exec(compile(src[i:], GP.__file__, 'exec'), {**vars(GP), '__name__': '__main__', '__package__': 'larpart'})
