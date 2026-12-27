"""Fifth shelf of the wardrobe: things to hold, and what glitters around somebody."""
from .costumes import *
from .costumes_back import posed, guitar, skateboard
SIDE = np.array([-1, 1, 1.])
def frame(): z = ACROSS * SIDE; x = unit(A.HX * SIDE - z * (A.HX * SIDE @ z)); return np.stack([x, np.cross(z, x), z], 1)
def hold(p, fn, part='body', s=1., at=(0, 0, 0)):
    """The right hand closes around the origin; up is out of the fist on the thumb's side, +X is where the knuckles point."""
    R = frame(); o = GRIP * SIDE + R @ np.array(at, float)
    if part == 'body': return posed(p.on('Hand_R'), o, R, fn, s)
    k = p.on('Hand_R', part, o); posed(k, (0, 0, 0), R, fn, s); return k
def swing(p, part, axis, speed, deg): p.sway(part, tuple(frame() @ np.array(axis, float)), speed, deg)
def spin(p, part, axis, speed): p.spin(part, tuple(frame() @ np.array(axis, float)), speed)
def grip(k, z0=-.060, z1=.060, r=.0150, mat='rope', tint=BROWN): k.tube([(0, 0, z0), (0, 0, z1)], r, mat, 9, tint=tint, **NC)
@item(570, 'held_umbrella', 'UMBRELLA', HELD, UNCOMMON, 'LAKE')
def _(p):
    def u(k):
        k.tube([(0, 0, -.13), (0, 0, .66)], .0070, 'steel', 7, tint=STEEL, **NC); k.tube(curve([(0, 0, -.05), (0, 0, -.13), (.018, 0, -.175), (.050, 0, -.170), (.058, 0, -.140)], 13), .0120, 'planks', 8, tint=BROWN, **NC); k.tube([(0, 0, .655), (0, 0, .715)], [.0080, .0010], 'steel', 7, tint=STEEL, **NC); n = 8
        for i in range(n): a0, a1 = i * TAU / n, (i + 1) * TAU / n; f = lambda u, v: (lambda a, r: np.array([np.cos(a) * r, np.sin(a) * r, .665 - .150 * v ** 1.9 - .012 * np.sin(PI * u) * v]))(a0 + (a1 - a0) * u, .375 * v * (1 - .055 * np.sin(PI * u))); sheet(k, f, 3, 6, 'fabric', tint=(RED, WHITE)[i % 2], th=.003); k.tube([(np.cos(a0) * .372 * t, np.sin(a0) * .372 * t, .655 - .150 * t ** 1.9) for t in np.linspace(.02, 1, 6)], .0024, 'steel', 4, tint=STEEL, **NC)
    hold(p, u)
@item(571, 'held_flashlight', 'FLASHLIGHT', HELD, COMMON, 'BUNKER')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.085), (0, 0, -.080), (0, 0, .070), (0, 0, .100), (0, 0, .135)], [.014, .0185, .0185, .032, .034], 'plain', 16, tint=INK, **NC), [ring(k, circ((0, 0, z), .0190, (0, 0, 1), 15), .0026, 'rubber', 5, tint='#3a3f47') for z in np.linspace(-.06, .05, 7)], ring(k, circ((0, 0, .134), .032, (0, 0, 1), 21), .0050, 'steel', 6, tint=STEEL), disc(k, (0, 0, .132), (0, 0, 1), .030, .004, 'plain', 18, tint='#fff6d0', emit=4.), k.box((.018, 0, .045), (.010, .012, .020), 'plain', tint=RED, bevel=.002, **NC)))
@item(572, 'held_guitar', 'ELECTRIC GUITAR', HELD, EPIC, 'DISCO')
def _(p): hold(p, lambda k: posed(k, (0, 0, .345), rot(rx=180), lambda q: guitar(q, '#e0202e', WHITE, True), 1.45))
@item(573, 'held_ukulele', 'UKULELE', HELD, UNCOMMON, 'LAKE')
def _(p): hold(p, lambda k: posed(k, (0, 0, .210), rot(rx=180), lambda q: guitar(q, '#c9853a', '#5a3018')))
@item(574, 'held_trumpet', 'TRUMPET', HELD, RARE, 'GALA')
def _(p):
    def t(k):
        g = GOLD; k.tube([(0, 0, -.20), (0, 0, .24)], .0085, 'gold', 9, tint=g, **NC); lathe(k, [(.0085, .23), (.012, .29), (.022, .335), (.048, .370), (.066, .378)], 'gold', 24, tint=g); lathe(k, [(.0070, -.20), (.0110, -.225), (.0135, -.235), (.0100, -.233)], 'gold', 14, tint=g); k.tube(curve([(0, 0, .19), (.045, 0, .20), (.062, 0, .165), (.045, 0, .130), (.020, 0, .120)], 15, 1), .0075, 'gold', 8, tint=g, **NC); k.tube(curve([(.020, 0, -.115), (.045, 0, -.125), (.062, 0, -.095), (.055, 0, -.02), (.045, 0, .130)], 15, 1), .0075, 'gold', 8, tint=g, **NC)
        [(k.tube([(.010, 0, z), (.058, 0, z)], .0125, 'gold', 12, tint=g, **NC), k.tube([(.058, 0, z), (.074, 0, z)], .0040, 'steel', 6, tint=STEEL, **NC), disc(k, (.076, 0, z), (1, 0, 0), .0090, .005, 'plain', 12, tint=WHITE)) for z in (-.050, -.018, .014)]
    hold(p, t, at=(0, 0, .02))
@item(575, 'held_maraca', 'MARACA', HELD, COMMON, 'PARTY')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.075), (0, 0, .085)], [.0120, .0100], 'planks', 9, tint='#e0b27a', **NC), ball(k, (0, 0, .135), .052, 'planks', (16, 11), sq=(1, 1, 1.2), tint=RED), [k.tube([(np.cos(a) * r, np.sin(a) * r, z) for a in np.linspace(0, TAU, 25)], .0040, 'plain', 5, caps=False, tint=c, **NC) for z, r, c in ((.115, .0505, HAZ), (.135, .0525, WHITE), (.155, .0490, HAZ))]))
@item(576, 'held_mic', 'SHOW MICROPHONE', HELD, UNCOMMON, 'DISCO')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.090), (0, 0, -.080), (0, 0, .055)], [.010, .0125, .0190], 'plain', 14, tint=INK, **NC), ball(k, (0, 0, .085), .036, 'steel', (16, 11), tint='#c8ced4'), ring(k, circ((0, 0, .072), .0345, (0, 0, 1), 21), .0045, 'gold', 6, tint=GOLD), k.box((.0165, 0, .020), (.006, .009, .018), 'plain', tint=GREEN, emit=1.6, **NC)))
@item(577, 'held_balloon', 'LONELY BALLOON', HELD, COMMON, 'PARTY')
def _(p): h = p.on('Hand_R', 'balloon', GRIP * SIDE); h.tube(curve([(0, 0, -.05), (.01, 0, .15), (-.012, 0, .32), (0, 0, .47)], 11), .0015, 'rope', 4, tint=WHITE, **NC); h.tube([(0, 0, .56 + dz * 1.25) for dz in (-.088, -.074, -.045, .0, .040, .068, .080)], [.011, .013, .052, .080, .070, .038, .002], 'crystal', 18, tint=RED, emit=.12, **NC); h.tube([(0, 0, .442), (0, 0, .460)], [.014, .004], 'plain', 8, tint=RED, **NC); disc(h, (-.030, -.062, .595), (-.5, -1, .5), .012, .003, 'plain', 10, tint=WHITE); p.sway('balloon', (1, 0, .3), 1.0, 8)
@item(578, 'held_wand', 'STAR WAND', HELD, EPIC, 'MAGIC')
def _(p):
    hold(p, lambda k: (k.tube([(0, 0, -.09), (0, 0, .26)], [.0105, .0070], 'planks', 9, tint=PURPLE, **NC), [ring(k, circ((0, 0, z), .0115, (0, 0, 1), 13), .0036, 'gold', 5, tint=GOLD) for z in (-.085, -.045, .050)], k.tube([(np.cos(t * 5) * (.0095 - t * .0006), np.sin(t * 5) * (.0095 - t * .0006), .06 + .048 * t) for t in np.linspace(0, 4, 40)], .0022, 'gold', 4, tint=GOLD, **NC)))
    s = lambda k: [card(k, star((0, y, 0), (0, sg, 0), .062, 5, .46), .010, 'plain', tint='#ffe24a', emit=3.) for y, sg in ((-.004, -1), (.004, 1))]; hold(p, s, 'star', at=(0, 0, .315)); spin(p, 'star', (0, 0, 1), 60)
@item(579, 'held_glowsword', 'GLOW SWORD', HELD, LEGEND, 'SPACE')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.115), (0, 0, -.105), (0, 0, .085), (0, 0, .095)], [.014, .0195, .0195, .016], 'steel', 16, tint='#aeb8c2', **NC), [ring(k, circ((0, 0, z), .0200, (0, 0, 1), 17), .0034, 'rubber', 5, tint=INK) for z in np.linspace(-.085, .020, 7)], k.box((.0195, 0, .055), (.010, .012, .022), 'plain', tint=RED, bevel=.002, emit=1.2, **NC), k.tube([(0, 0, .095), (0, 0, .110)], [.0225, .0205], 'gold', 16, tint=GOLD, **NC), k.tube([(0, 0, .108), (0, 0, .74), (0, 0, .765)], [.0130, .0130, .0030], 'plain', 12, tint='#6affc0', emit=4.5, **NC), k.tube([(0, 0, .106), (0, 0, .745)], .0060, 'plain', 8, tint=WHITE, emit=5., **NC)))
@item(580, 'held_axe', 'FOAM BATTLE AXE', HELD, RARE, 'KNIGHTS')
def _(p):
    def a(k):
        k.tube([(0, 0, -.16), (0, 0, .50)], .0140, 'planks', 9, tint='#8a5a34', **NC); [ring(k, circ((0, 0, z), .0150, (.25, 0, 1), 13), .0042, 'leather', 5, tint='#3a2618') for z in np.linspace(-.07, .07, 9)]; ball(k, (0, 0, -.165), .020, 'steel', (10, 7), tint=STEEL); k.box((0, 0, .415), (.052, .036, .080), 'steel', tint='#5a6672', bevel=.006, **NC)
        for s in (-1, 1): O_ = curve([(s * .024, 0, .450), (s * .080, 0, .480), (s * .150, 0, .535), (s * .178, 0, .415), (s * .150, 0, .295), (s * .080, 0, .350), (s * .024, 0, .380)], 17, 1); k.poly(list(O_)[::s], 'fabric', thick=.026, tint='#c3ccd4', **NC); k.tube(O_[4:13], .0135, 'fabric', 7, tint=WHITE, **NC)
        k.tube([(0, 0, .455), (0, 0, .565)], [.016, .001], 'steel', 8, tint=STEEL, **NC)
    hold(p, a)
@item(581, 'held_hammer', 'SQUEAKY HAMMER', HELD, UNCOMMON, 'PARTY')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.10), (0, 0, .27)], .0135, 'plain', 10, tint=HAZ, **NC), grip(k, -.09, .05, .0165, 'rubber', INK), k.tube([(-.052, 0, .30), (.052, 0, .30)], .046, 'plain', 18, tint=HAZ, **NC), [(k.tube([(s * (.052 + j * .011), 0, .30), (s * (.0575 + j * .011), 0, .30), (s * (.063 + j * .011), 0, .30)], [.044, .056, .044], 'plain', 18, caps=False, tint=RED, **NC)) for s in (-1, 1) for j in range(4)], [k.tube([(s * .096, 0, .30), (s * .108, 0, .30), (s * .116, 0, .30)], [.058, .060, .050], 'plain', 18, tint=RED, **NC) for s in (-1, 1)], [disc(k, (s * .1165, 0, .30), (s, 0, 0), .020, .003, 'plain', 5, tint=WHITE) for s in (-1, 1)]))
@item(582, 'held_fish', 'FISH TO THE FACE', HELD, COMMON, 'LAKE')
def _(p):
    def f(k): T = np.linspace(0, 1, 11); Q = [(.02 * np.sin(t * 3), 0, -.02 + .40 * t) for t in T]; R = np.interp(T, [0, .12, .5, .8, 1], [.014, .020, .056, .050, .012]); k.tube(Q, R, 'plain', 14, tint='#7fa8b8', **NC); k.tube([(q[0] - .012, q[1], q[2]) for q in Q[1:-1]], R[1:-1] * .90, 'plain', 12, tint='#e8f0f0', **NC); [k.poly([(0, 0, .0), (s * .066, 0, -.105), (0, 0, -.070)][::s], 'plain', thick=.008, tint='#4f7888', **NC) for s in (-1, 1)]; k.poly([(.055, 0, .13), (.110, 0, .16), (.075, 0, .28)], 'plain', thick=.008, tint='#4f7888', **NC); [eyeball(k, (.018, s * .036, .325), (.1, s, .1), .0125) for s in (-1, 1)]; k.tube([(-.022, s_ * .022, .362) if s_ else (.0, .0, .382) for s_ in (-1, 0, 1)], .0030, 'plain', 5, tint='#3a4a52', **NC)
    hold(p, f, at=(0, 0, .02))
@item(583, 'held_net', 'LANDING NET', HELD, UNCOMMON, 'LAKE')
def _(p):
    def n(k):
        k.tube([(0, 0, -.13), (0, 0, .28)], .0125, 'planks', 9, tint='#c98a4a', **NC); grip(k, -.12, .06, .0155, 'rubber', INK); L = lambda t, r=.125, d=0.: np.array([-d, np.sin(t) * r, .42 - np.cos(t) * (r * 1.12)]); ring(k, [L(t) for t in np.linspace(0, TAU, 33)], .0085, 'planks', 7, tint='#c98a4a'); g = '#e8f0e0'
        [ring(k, [L(t, .125 * np.sqrt(1 - v * v), .165 * v) for t in np.linspace(0, TAU, 25)], .0014, 'rope', 3, tint=g) for v in (.25, .5, .72, .9)]; [k.tube([L(t, .125 * np.sqrt(max(0, 1 - v * v)), .165 * v) for v in np.linspace(0, 1, 7)], .0014, 'rope', 3, tint=g, **NC) for t in np.linspace(0, TAU, 17)[:-1]]
    hold(p, n)
@item(584, 'held_torch', 'CASTLE TORCH', HELD, UNCOMMON, 'KNIGHTS')
def _(p):
    hold(p, lambda k: (k.tube([(0, 0, -.13), (0, 0, .19)], [.0110, .0165], 'planks', 9, tint='#7a5230', **NC), k.tube([(0, 0, .185), (0, 0, .200), (0, 0, .265)], [.020, .030, .034], 'rope', 12, tint='#c9a878', **NC), [ring(k, circ((0, 0, z), .0325, (0, 0, 1), 15), .0040, 'steel', 5, tint='#5a6672') for z in (.205, .250)]))
    f = lambda k: [k.tube([(x, y, .0), (x * 1.5, y * 1.5, .045), (x * .8, y * .8, .11), (x * .2, y * .2, h)], [.022, .034, .020, .001], 'plain', 8, tint=c, emit=4.5, **NC) for x, y, h, c in ((.006, .0, .21, '#ff8a1e'), (-.012, .010, .165, '#ffb03a'), (.004, -.014, .15, '#ffd86a'), (0, 0, .115, '#fff6c0'))]; hold(p, f, 'flame', at=(0, 0, .255)); swing(p, 'flame', (1, 0, 0), 9., 7)
@item(585, 'held_banana', 'BIG BANANA', HELD, COMMON, 'KITCHEN')
def _(p): hold(p, lambda k: (k.tube(curve([(.05, 0, -.13), (.0, 0, -.06), (-.012, 0, .04), (.004, 0, .14), (.055, 0, .225), (.080, 0, .255)], 19), np.interp(np.linspace(0, 1, 19), [0, .10, .3, .7, .92, 1], [.008, .022, .034, .034, .015, .011]), 'plain', 6, tint='#ffd42a', **NC), k.tube([(.078, 0, .252), (.094, 0, .272)], [.0115, .0095], 'plain', 6, tint='#8a6a1e', **NC), ball(k, (.052, 0, -.133), .009, 'plain', (7, 5), tint='#3a2a14')))
@item(586, 'held_icecream', 'THREE SCOOPS', HELD, COMMON, 'KITCHEN')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.095), (0, 0, .055)], [.003, .034], 'planks', 14, tint='#e8b878', **NC), [k.tube([(np.cos(a) * .0035, np.sin(a) * .0035, -.09), (np.cos(a + s * 1.4) * .034, np.sin(a + s * 1.4) * .034, .05)], .0020, 'planks', 4, tint='#b87a3a', **NC) for a in np.linspace(0, TAU, 9)[:-1] for s in (-1, 1)], [blob(k, f'scoop{i}', (lambda s: ([s.ell((np.cos(a) * .032, np.sin(a) * .032, z - .022), (.012, .012, .010), .008) for a in np.linspace(0, TAU, 8)[:-1]], s)[-1])(Sculpt().ell((x, 0, z), (.040, .040, .037), .005)), (-.07, -.07, z - .05), (.07, .07, z + .05), .0085, 260, 'plain', tint=c) for i, (x, z, c) in enumerate(((0, .078, '#ff9ac0'), (.006, .130, '#fff4dc'), (-.004, .180, '#7a4a2c')))], ball(k, (-.004, 0, .222), .0130, 'plain', (10, 7), tint=RED), k.tube([(-.004, 0, .233), (.008, 0, .256)], .0016, 'plain', 4, tint=GREEN, **NC)))
@item(587, 'held_pizza', 'PIZZA SLICE', HELD, COMMON, 'KITCHEN')
def _(p):
    def s(k): k.poly([(-.022, -.010, -.05), (.022, -.010, -.05), (.095, 0, .215), (-.095, 0, .215)], 'plain', thick=.013, tint='#e8b060', **NC) if False else k.poly([(0, 0, -.100), (.088, 0, .150), (-.088, 0, .150)], 'plain', thick=.012, tint='#e8b060', **NC); [k.poly([(0, y, -.092), (.080, y, .142), (-.080, y, .142)][:: int(np.sign(y))], 'plain', thick=.004, tint='#ffca4a', **NC) for y in (-.0075,)]; k.tube(curve([(-.096, 0, .150), (0, 0, .172), (.096, 0, .150)], 9), .0175, 'plain', 9, tint='#d08a3a', **NC); [disc(k, (x, -.011, z), (0, -1, 0), r, .005, 'plain', 14, tint='#c8321e') for x, z, r in ((.0, .035, .022), (.040, .108, .023), (-.036, .100, .024))]; [disc(k, (x, -.0105, z), (0, -1, 0), .007, .004, 'plain', 7, tint='#3f7a2e') for x, z in ((.012, .080), (-.014, .066), (.008, -.022), (-.052, .130))]
    hold(p, s, at=(.02, 0, .10))
@item(588, 'held_book', 'SPELL BOOK', HELD, LEGEND, 'MAGIC')
def _(p):
    def b(k):
        [k.box((0, s * .078, .0), (.012, .150, .200), 'leather', R=rot(rz=s * 14), tint='#5a2a7a', bevel=.003, **NC) for s in (-1, 1)]; [sheet(k, lambda u, v: np.array([.012 + .026 * np.sin(PI * u) ** .8 * (1 - .5 * u) - .030 * u, s * (.004 + .138 * u), -.090 + .180 * v]), 7, 2, 'paper', tint='#fff6e0', th=.012) for s in (-1, 1)]; [k.tube([(.036 - .02 * abs(y - .05) * 4, s * y, z), (.036 - .02 * abs(y + .04) * 4, s * (y + .075), z)], .0016, 'plain', 3, tint='#8a5af0', emit=1.6, **NC) for s in (-1, 1) for y in (.030,) for z in np.linspace(-.062, .062, 7)]; [ball(k, (0, s * .150, z), .009, 'gold', (7, 5), tint=GOLD) for s in (-1, 1) for z in (-.098, .098)]
    hold(p, lambda k: posed(k, (0, 0, 0), rot(rz=180), b), 'book', at=(.085, 0, .10)); swing(p, 'book', (0, 1, 0), 1.4, 6); r = lambda k: [ball(k, (np.cos(a) * .105, np.sin(a) * .105, .02 * np.sin(a * 3)), .008, 'crystal', (7, 5), tint=c, emit=4.) for a, c in zip(np.linspace(0, TAU, 6)[:-1], (SKY, PINK, '#8affc0', HAZ, '#c89aff'))]; hold(p, r, 'runes', at=(.085, 0, .10)); spin(p, 'runes', (0, 0, 1), 80)
@item(589, 'held_stormlamp', 'STORM LANTERN', HELD, RARE, 'LAKE')
def _(p):
    h = p.on('Hand_R', 'lamp', GRIP * SIDE); q = NC; h.tube([(np.sin(t) * .052, 0, -.085 + np.cos(t) * .085) for t in np.linspace(-1.7, 1.7, 15)], .0035, 'steel', 6, tint=STEEL, **q); lathe(h, [(.0, -.055), (.018, -.058), (.026, -.070), (.050, -.088), (.050, -.094), (.036, -.096)], 'plain', 18, two=False, tint=RED); lathe(h, [(.030, -.096), (.043, -.125), (.043, -.160), (.030, -.190)], 'crystal', 18, two=False, tint='#fff0c0', emit=1.2); h.tube([(0, 0, -.178), (0, 0, -.155), (0, 0, -.118)], [.010, .015, .001], 'plain', 8, tint='#ffb03a', emit=5., **q); lathe(h, [(.034, -.190), (.052, -.194), (.056, -.225), (.048, -.236), (0, -.236)], 'plain', 18, two=False, tint=RED); [h.tube([(s * .050, 0, -.092), (s * .060, 0, -.145), (s * .053, 0, -.196)], .0042, 'steel', 6, tint=STEEL, **q) for s in (-1, 1)]; [ring(h, circ((0, 0, z), .0445, (0, 0, 1), 19), .0022, 'steel', 4, tint=STEEL) for z in (-.128, -.158)]; p.sway('lamp', (1, 0, 0), 1.5, 8)
@item(590, 'held_trident', 'TRIDENT OF THE LAKE', HELD, MYTH, 'LAKE', need='Legendary:10')
def _(p):
    def t(k):
        k.tube([(0, 0, -.42), (0, 0, .50)], .0125, 'gold', 10, tint='#e0ad3a', **NC); ball(k, (0, 0, -.43), .022, 'crystal', (10, 7), tint='#4ae0f0', emit=1.8); k.tube([(np.cos(t * 6) * .0145, np.sin(t * 6) * .0145, -.38 + .16 * t) for t in np.linspace(0, 5, 60)], .0030, 'plain', 4, tint='#4ae0f0', emit=1.4, **NC); ball(k, (0, 0, .505), .030, 'gold', (12, 8), tint=GOLD); [disc(k, (0, s * .027, .505), (0, s, 0), .018, .010, 'crystal', 12, tint='#4ae0f0', emit=3.) for s in (-1, 1)]
        k.tube([(0, 0, .52), (0, 0, .70), (0, 0, .76)], [.012, .013, .0008], 'gold', 8, tint=GOLD, **NC); [k.tube(curve([(0, 0, .510), (s * .075, 0, .515), (s * .100, 0, .565), (s * .086, 0, .650), (s * .098, 0, .715)], 17, 1), np.interp(np.linspace(0, 1, 17), [0, .6, 1], [.013, .013, .0008]), 'gold', 8, tint=GOLD, **NC) for s in (-1, 1)]; [k.poly([(s * .086 - .0, 0, .655), (s * .118, 0, .625), (s * .094, 0, .690)][::s], 'gold', thick=.007, tint=GOLD, **NC) for s in (-1, 1)]; [k.poly([(0, 0, .70), (s * .032, 0, .665), (0, 0, .735)][::s], 'gold', thick=.007, tint=GOLD, **NC) for s in (-1, 1)]
    hold(p, t)
@item(591, 'held_skateboard', 'BOARD IN HAND', HELD, UNCOMMON, 'STREET')
def _(p): hold(p, lambda k: skateboard(k, '#2fb8ff', HAZ), at=(.045, 0, .10))
@item(592, 'held_spatula', 'GRILL MASTER', HELD, COMMON, 'KITCHEN')
def _(p): hold(p, lambda k: (grip(k, -.075, .055, .0145, 'planks', BROWN), k.tube([(0, 0, .05), (0, 0, .24)], .0045, 'steel', 6, tint=STEEL, **NC), [k.box((0, y, .295), (.004, w, .110), 'steel', tint='#c3ccd4', **NC) for y, w in ((-.040, .014), (-.016, .012), (.016, .012), (.040, .014))], [k.box((0, 0, z), (.0045, .094, .014), 'steel', tint='#c3ccd4', **NC) for z in (.244, .346)], ball(k, (.012, 0, .300), .042, 'plain', (14, 9), sq=(.34, 1, 1), tint='#6a3a20')))
@item(593, 'held_paddle', 'CANOE PADDLE', HELD, COMMON, 'LAKE')
def _(p): hold(p, lambda k: (k.tube([(0, 0, -.38), (0, 0, .33)], .0120, 'planks', 9, tint='#d8a868', **NC), k.tube([(0, -.040, -.385), (0, .040, -.385)], .0135, 'planks', 9, tint='#d8a868', **NC), sheet(k, lambda u, v: np.array([.006 * np.cos((u - .5) * PI), (u - .5) * .150 * np.sin(PI * np.clip(.10 + v * .84, 0, 1)) ** .6, .30 + .30 * v]), 6, 9, 'planks', tint='#d8a868', th=.012), sheet(k, lambda u, v: np.array([.0068 * np.cos((u - .5) * PI), (u - .5) * .150 * np.sin(PI * np.clip(.10 + (.5 + v * .28) * .84, 0, 1)) ** .6, .30 + .30 * (.5 + v * .28)]), 6, 3, 'plain', tint=RED, th=.0135)))

# ==== auras ===============================================================================================================
def aura(id, key, name, rarity, group='', **kw): item(id, 'aura_' + key, name, AURA, rarity, group, preset=key, **kw)(lambda p: None)
aura(600, 'bubbles', 'BUBBLES', RARE, 'LAKE'); aura(601, 'hearts', 'IN LOVE', RARE, 'PARTY'); aura(602, 'stars', 'STARDUST', EPIC, 'SPACE'); aura(603, 'snow', 'OWN WINTER', EPIC, 'WINTER'); aura(604, 'leaves', 'AUTUMN WIND', RARE, 'FOREST')
aura(605, 'notes', 'EARWORM', RARE, 'DISCO'); aura(606, 'embers', 'EMBERS', LEGEND, 'KNIGHTS'); aura(607, 'petals', 'PETALS', RARE, 'GARDEN'); aura(608, 'money', 'RAINING LARPBUX', MYTH, 'GALA'); aura(609, 'fish', 'TINY SCHOOL', LEGEND, 'LAKE', need='KilosCaught:500')
def sprites(n=128):
    """T_Auras: four by four little pictures, white-hot in the middle so the tint can do the colouring."""
    import cv2; S = 8; N_ = n * S; T = {}; yy, xx = (np.mgrid[0:N_, 0:N_] + .5) / N_ * 2 - 1; r = np.hypot(xx, yy); cl = lambda v: np.clip(v, 0, 1); soft = lambda m, b=5: cv2.GaussianBlur(np.asarray(m, np.float32), (0, 0), b * S / 4)
    def fill(P): m = np.zeros((N_, N_), np.uint8); cv2.fillPoly(m, [np.round((np.array(P) * [1, -1] * .5 + .5) * N_).astype(np.int32)], 255); return m / 255.
    def pic(a, rgb): return np.dstack([np.broadcast_to(np.array(c, float), (N_, N_)) if np.ndim(c) == 0 else c for c in rgb] + [a])
    ringy = np.exp(-((r - .78) / .055) ** 2) * .9 + cl(1 - r / .8) * .10 + np.exp(-(((xx + .32) / .16) ** 2 + ((yy + .36) / .11) ** 2)); T['bubbles'] = pic(cl(ringy), (.75, .95, 1.)); t = np.linspace(0, TAU, 80); H = np.c_[np.sin(t) ** 3 * .86, (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 18.5 + .08]; h = fill(H); hi = cl(1 - np.hypot(xx + .34, yy + .34) / .30); T['hearts'] = pic(soft(h, 3), (1., .30 + .6 * hi, .48 + .5 * hi))
    a = np.linspace(0, TAU, 11)[:-1]; ST = np.c_[np.sin(a), np.cos(a)] * np.where(np.arange(10) % 2 == 0, .9, .40)[:, None]; st = fill(ST); T['stars'] = pic(cl(soft(st, 3) + soft(st, 20) * .5), (1., .88 + .1 * cl(1 - r), .35 + .6 * cl(1 - r * 2)))
    sn = np.zeros((N_, N_))
    for b in range(6):
        c, s = np.cos(b * PI / 3), np.sin(b * PI / 3); u, v = xx * c + yy * s, -xx * s + yy * c; sn = np.maximum(sn, (np.abs(v) < .045) * (u > 0) * (u < .88)); 
        for q in (.42, .66): sn = np.maximum(sn, (np.abs(np.abs(v) - (u - q) * .9) < .045) * (u > q) * (u < q + .22))
    T['snow'] = pic(soft(sn, 3), (.88, .96, 1.)); lf = ((np.abs(xx) < .46 * np.sin(PI * cl((yy + .85) / 1.6)) ** .8) & (yy > -.85) & (yy < .75)) | ((np.abs(xx) < .03) & (yy > .6) & (yy < .95)); vein = (np.abs(xx) < .03) | (np.abs((yy + np.abs(xx) * .9) % .28 - .14) < .02); T['leaves'] = pic(soft(lf, 2), (.98 - .25 * vein, .52 - .2 * vein + .25 * cl(-yy), .14 * np.ones_like(r)))
    nt = (np.hypot((xx + .38) / 1.25, yy - .58) < .22) | (np.hypot((xx - .42) / 1.25, yy - .44) < .22) | ((np.abs(xx + .15) < .045) & (yy > -.62) & (yy < .58)) | ((np.abs(xx - .65) < .045) & (yy > -.76) & (yy < .44)) | ((xx > -.19) & (xx < .69) & (np.abs(yy + .67 + .17 * (xx - .25)) < .11)); T['notes'] = pic(soft(nt, 3), (.62, 1., .92)); T['embers'] = pic(cl(1 - r) ** 1.5, (1., .55 + .4 * cl(1 - r * 1.6), .18 + .6 * cl(1 - r * 2.2)))
    pt = ((xx / .52) ** 2 + ((yy + .05) / .80) ** 2 < 1) & ~((np.abs(xx) < .10 * cl((-yy - .55) / .3)) & (yy < -.55)); T['petals'] = pic(soft(pt, 3), (1., .66 + .22 * cl(yy + .4), .80 + .1 * cl(yy + .4))); co = r < .86; rim = (r > .68) & co; face = ((np.hypot(xx, yy - .10) < .40) | (np.hypot(xx - .42, yy - .08) < .14) | (np.hypot(xx + .42, yy - .08) < .14)); T['money'] = pic(soft(co, 2), (1. - .12 * rim, .80 - .16 * rim - .20 * face, .22 + .10 * rim - .10 * face))
    fb = ((xx - .08) / .58) ** 2 + (yy / .32) ** 2 < 1; tl = (xx < -.38) & (xx > -.92) & (np.abs(yy) < (-xx - .32) * .75) & (np.abs(yy) > (-xx - .72) * 1.4); ey = np.hypot(xx - .42, yy + .06) < .06; T['fish'] = pic(soft(fb | tl, 2) , (1. - .9 * ey, .58 - .45 * ey + .3 * cl(-yy * 2), .18 + .1 * ey)); T['glow'] = pic(cl(1 - r) ** 2.2, (1., 1., 1.))
    O_ = ['bubbles', 'hearts', 'stars', 'snow', 'leaves', 'notes', 'embers', 'petals', 'money', 'fish', 'glow']; sheet_ = np.zeros((n * 4, n * 4, 4))
    for i, k in enumerate(O_): sheet_[i // 4 * n:(i // 4 + 1) * n, i % 4 * n:(i % 4 + 1) * n] = cv2.resize(T[k].astype(np.float32), (n, n), interpolation=cv2.INTER_AREA)
    out = np.zeros_like(sheet_); a = sheet_[..., 3:]; bl_ = cv2.GaussianBlur(sheet_[..., :3] * a, (0, 0), 3) / np.maximum(cv2.GaussianBlur(a, (0, 0), 3)[..., None] if cv2.GaussianBlur(a, (0, 0), 3).ndim == 2 else cv2.GaussianBlur(a, (0, 0), 3), 1e-4); out[..., :3] = np.where(a > .5, sheet_[..., :3], np.clip(bl_, 0, 1)); out[..., 3:] = a; cv2.imwrite(paths.ASSETS + '/Textures/T_Auras.png', (np.clip(out, 0, 1) * 255 + .5).astype(np.uint8)[..., [2, 1, 0, 3]]); return O_
