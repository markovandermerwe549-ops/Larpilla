"""Second shelf of the wardrobe: glasses, masks, beards, ears."""
from .costumes import *
JAW = lambda c: (c[:, 2] > .690) | ((c[:, 1] < -.045 - .9 * (.690 - c[:, 2])) & (np.abs(c[:, 0]) < .165))   # keeps masks off the shoulders
def frame_(k, s, n_=.22, y=-.071, dz=-.002): return EYE * [s, 1, 1] + [s * .004, y, dz], unit([s * n_, -1, -.05])
def temples(k, r, mat, tint, z=.800, x=.060): [k.tube([EYE * [s, 1, 1] + [s * x, -.060, .012], (s * .160, -.070, z), (s * .196, .010, z + .004), (s * .200, .055, z - .014)], r, mat, 6, tint=tint, **NC) for s in (-1, 1)]
def bridge(k, r, mat, tint, z=.790): k.tube([(-.017, -.204, z), (0, -.210, z + .005), (.017, -.204, z)], r, mat, 6, tint=tint, **NC)
def shape(k, c, n, pts, tint, r, mat='plain', frame=INK, emit=0., th=.005, inner=None):
    """A lens of any outline with a frame round it. pts in the lens's own plane."""
    n = unit(n); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); P = [c + u * a + w * b for a, b in pts]; card(k, P, th, 'plain', tint=tint, emit=emit); ring(k, P + P[:1], r, mat, 7, tint=frame); return P

# ==== eyes ================================================================================================================
@item(300, 'glasses_round', 'LITTLE PROFESSOR', EYES, COMMON, 'SCHOOL', hide=True)
def _(p): k = p.on('Head'); [(lambda c, n: ring(k, circ(c, .057, n, 29), .0040, 'gold', 7, tint=GOLD))(*frame_(k, s)) for s in (-1, 1)]; bridge(k, .0036, 'gold', GOLD); temples(k, .0032, 'gold', GOLD)
@item(301, 'glasses_nerd', 'TAPED TOGETHER', EYES, COMMON, 'SCHOOL', hide=True)
def _(p):
    k = p.on('Head')
    for s in (-1, 1): c, n = frame_(k, s); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); q = [c + u * a + w * b for a, b in ((-.056, -.040), (-.045, -.048), (.045, -.048), (.056, -.040), (.058, .036), (.050, .044), (-.050, .044), (-.058, .036))]; ring(k, q + q[:1], .0078, 'plain', 7, tint=INK)
    k.box((0, -.206, .790), (.030, .014, .014), 'plain', tint=INK, bevel=.003, **NC); ring(k, circ((0, -.206, .790), .0115, (1, 0, 0), 11), .0040, 'tape', 5, tint=WHITE); temples(k, .0062, 'plain', INK)
@item(302, 'glasses_heart', 'HEART EYES', EYES, UNCOMMON, 'PARTY', hide=True)
def _(p): k = p.on('Head'); H = [(.060 * np.sin(t) ** 3 * 1.05, (.052 * np.cos(t) - .020 * np.cos(2 * t) - .008 * np.cos(3 * t) - .004 * np.cos(4 * t)) * .98) for t in np.linspace(0, TAU, 25)[:-1]]; [shape(k, *frame_(k, s), H, '#ff4a78', .0052, 'plain', '#d8204a', emit=.25) for s in (-1, 1)]; bridge(k, .0045, 'plain', '#d8204a', .800); temples(k, .0045, 'plain', '#d8204a')
@item(303, 'glasses_star', 'ROCK STAR', EYES, UNCOMMON, 'DISCO', hide=True)
def _(p): k = p.on('Head'); H = [(np.sin(a) * r, np.cos(a) * r - .004) for i, a in enumerate(np.linspace(0, TAU, 11)[:-1]) for r in [.068 if i % 2 == 0 else .036]]; [shape(k, *frame_(k, s), H, '#7a3ad8', .0050, 'gold', GOLD, emit=.2) for s in (-1, 1)]; bridge(k, .0042, 'gold', GOLD); temples(k, .0040, 'gold', GOLD)
@item(304, 'glasses_pixel', 'DEAL WITH IT', EYES, RARE, 'ARCADE', hide=True)
def _(p):
    k = p.on('Head'); rows = ['11111111111111111111', '01111111100111111110', '01221111100122111110', '00122111000012211100', '00011110000001111000']; s = .0138; w = lambda x: -.206 + 1.1 * x * x
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            if c != '0': x = (i - 9.5) * s; k.box((x, w(x), .815 - j * s), (s, .012, s), 'plain', tint=INK if c == '1' else WHITE, **NC)
    [k.box((s_ * (.152 + .010 * i), -.150 + .040 * i, .815), (.016, .044, s), 'plain', R=rot(rz=-s_ * 14), tint=INK, **NC) for s_ in (-1, 1) for i in range(4)]
@item(305, 'glasses_monocle', 'MONOCLE', EYES, UNCOMMON, 'GALA', hide=True)
def _(p): k = p.on('Head'); c, n = frame_(k, 1); ring(k, circ(c, .056, n, 29), .0052, 'gold', 8, tint=GOLD); P = curve([c + [.052, .008, -.018], (.150, -.150, .69), (.155, -.150, .61), (.100, -.175, .560)], 19); k.tube(P, .0022, 'gold', 5, tint='#e0ad3a', **NC); [ball(k, q, .0042, 'gold', (6, 4), tint=GOLD) for q in P[::2]]
@item(306, 'patch_eye', 'EYE PATCH', EYES, UNCOMMON, 'PIRATE', hide=True)
def _(p):
    k = p.on('Head'); c, n = frame_(k, -1, y=-.066); H = [(.054 * np.cos(t), .050 * np.sin(t) - .010 * np.sin(t) ** 2 * (np.sin(t) < 0)) for t in np.linspace(0, TAU, 21)[:-1]]; shape(k, c, n, H, '#23262e', .0040, 'leather', '#3a3f47', th=.012); strap(k, .820, .006, .0045, 'leather', '#23262e', (.35, 5.70), tilt=.16); [k.poly([c + np.array(n) * .010 + [x * .014, 0, z] for x, z in ((-1, -.012), (1, -.012), (1, .012), (-1, .012))], 'paper', thick=.002, tint=WHITE, **NC) for _z in (0,)]; [disc(k, c + np.array(n) * .0125 + [x, 0, .001], n, .0032, .002, 'plain', 7, tint=INK) for x in (-.005, .005)]
@item(307, 'goggles_ski', 'SLOPE GOGGLES', EYES, RARE, 'WINTER', hide=True)
def _(p):
    k = p.on('Head'); f = lambda u, v, g=0., q=0.: np.array([np.sin((u - .5) * 2.05) * (.186 + g), .012 - np.cos((u - .5) * 2.05) * (.205 + g), .775 + (v - .5) * (.128 + q) - .018 * np.exp(-((u - .5) / .10) ** 2) * (1 - v)]); sheet(k, lambda u, v: f(u, v, .016), 18, 5, 'plain', tint='#ff8a2a', th=.006); [sheet(k, lambda u, v, c=c, a=a, b=b: f(a + (b - a) * u, .56 + .30 * v, .0185), 5, 1, 'plain', tint=c, th=.001) for a, b, c in ((.12, .30, '#ffd07a'), (.34, .40, '#ffe2a8'))]
    e = [f(u, 0, .010, .012) for u in np.linspace(0, 1, 21)] + [f(u, 1, .010, .012) for u in np.linspace(1, 0, 21)]; ring(k, e + e[:1], .0105, 'rubber', 7, tint=WHITE); strap(k, .785, .012, .013, 'fabric', '#2f6fd8', (1.0, 5.28))
@item(308, 'goggles_swim', 'SWIM GOGGLES', EYES, COMMON, 'LAKE', hide=True)
def _(p): k = p.on('Head'); [(lambda c, n: (k.tube([c + n * -.012, c + n * .016], [.060, .054], 'rubber', 20, caps=False, tint='#1f8fd8', **NC), disc(k, c + n * .013, n, .052, .004, 'plain', 20, tint='#7fe0ff', emit=.15)))(*frame_(k, s, y=-.056)) for s in (-1, 1)]; bridge(k, .0055, 'rubber', '#1f8fd8', .782); [strap(k, z, .005, .0050, 'rubber', '#1f8fd8', (.80, 5.48), tilt=t) for z, t in ((.800, .10), (.782, -.05))]
@item(309, 'visor_cyber', 'CYBER VISOR', EYES, LEGEND, 'ROBOT', hide=True)
def _(p):
    k = p.on('Head'); f = lambda u, v, g=0., h=.075: np.array([np.sin((u - .5) * 2.7) * (.186 + g), .012 - np.cos((u - .5) * 2.7) * (.208 + g), .775 + (v - .5) * h * (1 - .45 * abs(2 * u - 1) ** 2)]); sheet(k, lambda u, v: f(u, v, .012), 22, 3, 'plain', tint='#14181d', th=.008); sheet(k, lambda u, v: f(.06 + u * .88, .36 + v * .28, .0145), 22, 1, 'plain', tint='#4df2ff', emit=3.6, th=.001); e = [f(u, 0, .012) for u in np.linspace(0, 1, 21)] + [f(u, 1, .012) for u in np.linspace(1, 0, 21)]; ring(k, e + e[:1], .0036, 'steel', 6, tint=STEEL)
    [disc(k, (s * .200, -.012, .775), (s, 0, 0), .034, .020, 'plain', 16, tint='#2f3a44') for s in (-1, 1)]; [disc(k, (s * .211, -.012, .775), (s, 0, 0), .018, .004, 'plain', 14, tint='#4df2ff', emit=3.) for s in (-1, 1)]
@item(310, 'headset_vr', 'A HEADSET IN A HEADSET', EYES, EPIC, 'ARCADE', hide=True)
def _(p):
    k = p.on('Head'); k.box((0, -.205, .778), (.280, .085, .130), 'plain', tint=WHITE, bevel=.030, **NC); k.box((0, -.250, .778), (.262, .006, .112), 'plain', tint='#e6e9ee', bevel=.003, **NC); [disc(k, (x, -.254, z), (0, -1, 0), .012, .006, 'plain', 12, tint=INK) for x, z in ((-.100, .812), (.100, .812), (-.075, .745), (.075, .745))]; k.box((0, -.255, .800), (.030, .004, .010), 'plain', tint='#2f3a44', **NC); strap(k, .785, .012, .015, 'fabric', '#5a6672', (1.0, 5.28)); k.tube(curve([(0, -.165, .850), (0, -.12, .945), (0, .0, .985), (0, .12, .945), (0, .175, .83)], 13), .012, 'fabric', 7, tint='#5a6672', **NC)
@item(311, 'glasses_cateye', 'DIVA', EYES, UNCOMMON, 'GALA', hide=True)
def _(p): k = p.on('Head'); H = lambda s: [(s * a, b) for a, b in ((-.054, .010), (-.046, -.030), (-.010, -.046), (.034, -.036), (.054, .004), (.080, .058), (.040, .046), (-.030, .040))]; [shape(k, *frame_(k, s), H(s) if s > 0 else H(s)[::-1], '#2b2030', .0055, 'plain', '#ff5ab0') for s in (-1, 1)]; bridge(k, .0050, 'plain', '#ff5ab0', .800); temples(k, .0050, 'plain', '#ff5ab0', .812); [ball(k, EYE * [s, 1, 1] + [s * x, -.080, z], .0050, 'crystal', (6, 4), tint=WHITE, emit=1.) for s in (-1, 1) for x, z in ((.076, .044), (.066, .050), (.055, .047))]
@item(312, 'eyes_googly', 'POP EYES', EYES, RARE, 'PARTY', hide=True)
def _(p):
    k = p.on('Head')
    for s in (-1, 1): c, n = frame_(k, s); ring(k, circ(c, .056, n, 23), .0060, 'plain', 7, tint=RED); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); t = np.linspace(0, 1, 60); d = unit(n + [0, 0, -.10 * s]); k.tube(c + d * (.02 + .16 * t[:, None]) + (u * np.cos(t * 26)[:, None] + w * np.sin(t * 26)[:, None]) * .024, .0036, 'steel', 5, tint=STEEL, **NC); eyeball(k, c + d * .225, d + [s * .2, 0, -.3], .046)
    bridge(k, .0055, 'plain', RED); temples(k, .0055, 'plain', RED)
@item(313, 'mask_sleep', 'FIVE MORE MINUTES', EYES, COMMON, 'WINTER', hide=True)
def _(p):
    k = p.on('Head'); f = lambda u, v, g=0.: np.array([np.sin((u - .5) * 2.0) * (.178 + g), .010 - np.cos((u - .5) * 2.0) * (.180 + g), .872 + (v - .5) * .095 * (1 - .20 * abs(2 * u - 1) ** 3) + .016 * np.exp(-((u - .5) / .09) ** 2) * (1 - v)]); sheet(k, lambda u, v: f(u, v, .012), 18, 5, 'fabric', tint='#5a4ad8', th=.012); strap(k, .872, .006, .0060, 'fabric', INK, (1.0, 5.28))
    for s in (-1, 1): c = f(.5 + s * .19, .46, .014); k.tube([f(.5 + s * .19 + a, .52 - 9 * a * a, .0145) for a in np.linspace(-.085, .085, 9)], .0036, 'plain', 5, tint=WHITE, **NC); [k.tube([f(.5 + s * .19 + a, .50 - 9 * a * a, .0145), f(.5 + s * .19 + a * 1.25, .38 - 9 * a * a, .0145)], .0028, 'plain', 4, tint=WHITE, **NC) for a in (-.05, 0, .05)]
@item(314, 'glasses_sun', 'TOO COOL', EYES, COMMON, 'STREET', hide=True)
def _(p): k = p.on('Head'); H = lambda s: [(s * a, b) for a, b in ((-.050, .030), (-.050, -.018), (-.030, -.040), (.024, -.042), (.050, -.020), (.062, .036), (.030, .042), (-.030, .040))]; [shape(k, *frame_(k, s), H(s) if s > 0 else H(s)[::-1], '#15181d', .0065, 'plain', INK) for s in (-1, 1)]; [card(k, [EYE * [s, 1, 1] + [a - .012, -.0765 + .22 * abs(a) * .3, b] for a, b in ((-.022, -.022), (-.012, -.022), (.018, .026), (.006, .026))], .001, 'plain', tint='#5a6672') for s in (-1, 1)]; k.box((0, -.205, .797), (.030, .012, .010), 'plain', tint=INK, bevel=.003, **NC); temples(k, .0065, 'plain', INK)
@item(315, 'goggles_steam', 'INVENTOR GOGGLES', EYES, EPIC, 'ROBOT', hide=True)
def _(p):
    k = p.on('Head'); strap(k, .795, .008, .012, 'leather', '#5a3520')
    for s in (-1, 1):
        c, n = frame_(k, s, y=-.045); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); k.tube([c - n * .01, c + n * .030, c + n * .034, c + n * .060], [.064, .062, .054, .050], 'gold', 20, caps=False, tint='#c98a3a', **NC); disc(k, c + n * .050, n, .047, .004, 'plain', 20, tint='#58d8a8' if s > 0 else '#ffb04a', emit=.7); [disc(k, c + n * .033 + (u * np.cos(a) + w * np.sin(a)) * .060, n, .0052, .006, 'steel', 7, tint=STEEL) for a in np.linspace(0, TAU, 9)[:-1]]
        g = c + n * .040 + (u * s + w * .8) * .058; k.poly([g + (u * np.cos(a) + w * np.sin(a)) * (.026 if i % 4 < 2 else .020) for i, a in enumerate(np.linspace(0, TAU, 33)[:-1])], 'gold', thick=.006, tint='#e0ad3a', **NC); disc(k, g + n * .006, n, .008, .004, 'steel', 9, tint=STEEL)
    bridge(k, .0080, 'gold', '#c98a3a', .785)

# ==== mouths and masks ====================================================================================================
def stache(k, tint, L=.10, up=.03, fat=.018, z=.700, mat='wool'):
    for s in (-1, 1): Q = curve([(s * .004, -.232, z), (s * .040, -.236, z - .008), (s * L * .78, -.205, z - .004), (s * L * 1.12, -.170, z + up)], 11); k.tube(Q, np.interp(np.linspace(0, 1, 11), [0, .3, .7, 1], [fat * .8, fat, fat * .6, .002]), mat, 9, tint=tint, **NC)
@item(320, 'stache_curl', 'FANCY MOUSTACHE', MASK, COMMON, 'GALA', hide=True)
def _(p):
    k = p.on('Head'); [k.tube(curve([(s * .004, -.232, .700), (s * .045, -.236, .692), (s * .090, -.208, .690), (s * .128, -.172, .708), (s * .128, -.165, .738), (s * .104, -.180, .742), (s * .100, -.186, .725)], 17), np.interp(np.linspace(0, 1, 17), [0, .25, .6, 1], [.013, .016, .008, .0015]), 'wool', 9, tint='#3a2a1e', **NC) for s in (-1, 1)]
@item(321, 'stache_walrus', 'WALRUS', MASK, UNCOMMON, 'WEST', hide=True)
def _(p): k = p.on('Head'); [k.tube(curve([(x * .055, -.236 + .06 * x * x, .708), (x * .080, -.250 + .07 * x * x, .675), (x * .105, -.236 + .08 * x * x, .625 + .010 * abs(x))], 6), [.012, .018, .018, .015, .009, .002], 'wool', 7, tint=('#c98a4a', '#b8783a')[i % 2], **NC) for i, x in enumerate(np.linspace(-1, 1, 11))]
@item(322, 'beard_wizard', 'LONG WHITE BEARD', MASK, RARE, 'MAGIC', hide=True)
def _(p):
    k = p.on('Head'); [k.tube(curve([(s * .150, -.075, .745), (s * .135, -.130, .660), (s * .075, -.190, .600), (0, -.205, .585)], 9), .030, 'wool', 8, tint='#f3f1ea', **NC) for s in (-1, 1)]; stache(k, WHITE, .10, -.045, .019); h = p.on('Head', 'beard', (0, -.185, .600))
    for i, x in enumerate(np.linspace(-1, 1, 9)): h.tube(curve([(x * .100, .035 * abs(x), .02), (x * .085, -.030 + .02 * abs(x), -.10), (x * .050 + .012 * np.sin(i * 2), -.034, -.22), (x * .016, -.020, -.34 + .07 * abs(x))], 9), np.interp(np.linspace(0, 1, 9), [0, .3, .8, 1], [.022, .026, .018, .002]), 'wool', 7, tint=('#f7f5ef', '#e3e0d8')[i % 2], **NC)
    p.sway('beard', (1, 0, 0), 1.5, 4)
@item(323, 'nose_clown', 'HONK', MASK, COMMON, 'PARTY', hide=True)
def _(p): k = p.on('Head'); ball(k, (0, -.238, .722), .034, 'plain', (16, 11), tint='#f0241c'); ball(k, (.011, -.268, .735), .006, 'plain', (7, 5), tint=WHITE); [k.tube([(s * .028, -.225, .722), (s * .15, -.10, .735), (s * .19, .0, .745)], .0018, 'rubber', 4, tint=WHITE, **NC) for s in (-1, 1)]
@item(324, 'mask_gas', 'GAS MASK', MASK, EPIC, 'BUNKER', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); V, F, s = face_shell(.016, .600, .860, -.02, .010, 1000, cut=lambda c: JAW(c) & (np.hypot((np.abs(c[:, 0]) - .066) / .058, (c[:, 2] - .772) / .054) > 1.0)); shell(k, V, F, 'rubber', .006, tint='#3f4a42')
    for x in (-1, 1): c, n = frame_(k, x, y=-.060); ring(k, circ(c, .060, n, 25), .0100, 'steel', 8, tint=STEEL); q = np.array([x * .092, -.190, .640]); d = unit([x * .8, -1, -.35]); k.tube([q, q + d * .055], .040, 'steel', 18, tint='#6f7a70', **NC); disc(k, q + d * .057, d, .034, .004, 'plain', 16, tint='#2b332d'); [disc(k, q + d * .060 + w_ * .018, d, .005, .002, 'plain', 6, tint=INK) for w_ in circ((0, 0, 0), 1., d, 7)[:-1]]
    k.tube([(0, -.220, .672), (0, -.262, .660)], [.034, .030], 'steel', 16, tint=STEEL, **NC); disc(k, (0, -.264, .660), (0, -1, -.3), .022, .006, 'plain', 12, tint=INK); [strap(k, z, .010, .008, 'rubber', INK, (1.0, 5.28)) for z in (.82, .72)]
@item(325, 'mask_hockey', 'GOALIE', MASK, RARE, 'SPORT', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); V, F, s = face_shell(.016, .612, .880, -.045, .010, 1000, cut=lambda c: JAW(c) & (np.hypot((np.abs(c[:, 0]) - .066) / .056, (c[:, 2] - .772) / .050) > 1.0)); shell(k, V, F, 'plain', .006, tint='#f3efe2')
    for x, z in [(-.03, .845), (.03, .845), (0, .820), (-.05, .690), (.05, .690), (-.025, .665), (.025, .665), (0, .690), (-.10, .70), (.10, .70), (-.035, .635), (.035, .635)]: i = np.argmin((V[:, 0] - x) ** 2 + (V[:, 2] - z) ** 2 + (V[:, 1] > -.05) * 1.); n = unit(s.grad(V[i:i + 1])[0]); disc(k, V[i] + n * .001, n, .0072, .003, 'plain', 9, tint=INK)
    [k.poly([(a, -.192, z0), (b, -.192, z0), (0, -.196, z1)], 'plain', thick=.004, tint=RED, **NC) for a, b, z0, z1 in ((-.018, .018, .868, .835),)]; [strap(k, z, .008, .006, 'leather', BROWN, (1.0, 5.28)) for z in (.83, .70)]
@item(326, 'mask_ninja', 'SHADOW MASK', MASK, UNCOMMON, 'SAMURAI', hide=True)
def _(p): k = p.on('Head'); V, F, s = face_shell(.012, .596, .728, .075, .010, 900, cut=lambda c: JAW(c) & (c[:, 2] < .728 - .9 * np.clip(c[:, 1] + .02, 0, 1))); shell(k, V, F, 'fabric', .005, tint='#23262e'); strap(k, .712, .011, .012, 'fabric', '#23262e', (1.2, 5.08)); [k.tube(curve([(-.13, -.12, z), (0, -.236, z + .008), (.13, -.12, z)], 9), .0026, 'fabric', 4, tint='#3f4550', **NC) for z in (.66, .69)]
@item(327, 'mask_skull', 'BONEHEAD', MASK, RARE, 'SPOOKY', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); V, F, s = face_shell(.017, .655, .890, -.030, .0095, 1200, cut=lambda c: (np.hypot((np.abs(c[:, 0]) - .066) / .058, (c[:, 2] - .772) / .055) > 1.0) & (np.hypot(c[:, 0] / .016, (c[:, 2] - .716) / .020) > 1.0)); shell(k, V, F, 'plain', .006, tint='#f3ead8'); [k.box((x, -.222 + 2.6 * x * x, .650), (.019, .012, .030), 'plain', tint='#fffaf0', bevel=.004, **NC) for x in np.linspace(-.066, .066, 7)]; [k.tube([(x + .011, -.229 + 2.6 * (x + .011) ** 2, .640), (x + .011, -.229 + 2.6 * (x + .011) ** 2, .662)], .0016, 'plain', 4, tint='#8a7a60', **NC) for x in np.linspace(-.066, .044, 6)]; strap(k, .80, .008, .006, 'leather', INK, (1.0, 5.28))
@item(328, 'mask_fox', 'FESTIVAL FOX', MASK, EPIC, 'SAMURAI', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); V, F, s = face_shell(.018, .650, .880, -.020, .0095, 1200, cut=lambda c: np.hypot((np.abs(c[:, 0]) - .066) / .052, (c[:, 2] - .772 - .22 * (np.abs(c[:, 0]) - .066)) / .038) > 1.0); V[:, 1] -= .050 * np.exp(-((V[:, 0] / .040) ** 2 + ((V[:, 2] - .705) / .040) ** 2)); shell(k, V, F, 'plain', .006, tint='#fbf7ef')
    for x in (-1, 1): f = lambda u, v, w=1., d=0.: np.array([x * (.105 + .030 * v) + (u - .5) * .080 * w * (1 - v) ** .8, -.085 - .012 * (1 - (2 * u - 1) ** 2) * (1 - v) + d, .868 + .105 * v]); sheet(k, f, 5, 6, 'plain', tint='#fbf7ef', th=.008); sheet(k, lambda u, v: f(u, .08 + .76 * v, .60, -.006), 4, 5, 'plain', tint=RED, th=.002); [k.tube(curve([(x * .085, -.222, .700 - i * .016), (x * .115, -.200, .706 - i * .020), (x * .135, -.165, .716 - i * .024)], 7), [.003, .005, .005, .005, .004, .003, .001], 'plain', 5, tint=RED, **NC) for i in range(3)]
    k.tube([(0, -.200, .868), (0, -.216, .825)], [.012, .002], 'plain', 7, tint=RED, **NC); ball(k, (0, -.288, .716), .012, 'plain', (9, 6), tint=INK); strap(k, .80, .010, .006, 'rope', RED, (1.0, 5.28))
@item(329, 'mask_robot', 'UNIT 07', MASK, EPIC, 'ROBOT', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); q = NC; k.box((0, -.160, .760), (.300, .110, .235), 'steel', tint='#aab6c2', bevel=.022, **q); k.box((0, -.218, .775), (.262, .010, .092), 'plain', tint='#14181d', bevel=.004, **q); [disc(k, (s * .066, -.226, .775), (0, -1, 0), .034, .008, 'plain', 20, tint='#ff5a3a', emit=3.2) for s in (-1, 1)]; [disc(k, (s * .066, -.232, .775), (0, -1, 0), .013, .004, 'plain', 14, tint='#fff0c8', emit=4.) for s in (-1, 1)]; k.box((0, -.218, .685), (.150, .010, .040), 'plain', tint='#2f3a44', bevel=.003, **q); [k.box((x, -.224, .685), (.008, .006, .032), 'steel', tint=STEEL, **q) for x in np.linspace(-.06, .06, 7)]
    [disc(k, (x, -.217, z), (0, -1, 0), .008, .006, 'steel', 8, tint='#7a8794') for x in (-.132, .132) for z in (.655, .862)]; [k.tube([(s * .150, -.13, .80), (s * .19, -.05, .81), (s * .20, .03, .79)], .009, 'steel', 7, tint=STEEL, **q) for s in (-1, 1)]; k.box((-.09, -.219, .845), (.060, .005, .014), 'plain', tint=HAZ, **q)
@item(330, 'mask_snorkel', 'SNORKEL SET', MASK, RARE, 'LAKE', covers=('Eyes',), hide=True)
def _(p):
    k = p.on('Head'); f = lambda u, v, g=0., q=0.: np.array([np.sin((u - .5) * 1.75) * (.180 + g), .008 - np.cos((u - .5) * 1.75) * (.205 + g), .772 + (v - .5) * (.120 + q)]); e = [f(u, 0, .010) for u in np.linspace(0, 1, 17)] + [f(u, 1, .010) for u in np.linspace(1, 0, 17)]; ring(k, e + e[:1], .0140, 'rubber', 8, tint=TEAL); k.tube([f(.5, .0, .012), f(.5, 1., .012)], .009, 'rubber', 7, tint=TEAL, **NC); strap(k, .780, .010, .010, 'rubber', INK, (.95, 5.33))
    k.tube(curve([(0, -.240, .655), (.060, -.245, .640), (.150, -.180, .650), (.222, -.060, .74), (.235, -.02, .90), (.228, .0, 1.06)], 19), .0145, 'plain', 10, tint=HAZ, **NC); k.tube([(.2285, -.002, 1.03), (.228, .0, 1.075)], .0165, 'plain', 10, tint=RED, **NC); ball(k, (0, -.238, .655), .022, 'rubber', (10, 7), sq=(1.3, .7, .8), tint=INK)
@item(331, 'mouth_pacifier', 'BIG BABY', MASK, COMMON, 'PARTY', hide=True)
def _(p): k = p.on('Head'); c = np.array([0, -.236, .655]); s = Sculpt().ell(c, (.050, .010, .034), .008); blob(k, 'paci', s, c - [.07, .03, .05], c + [.07, .03, .05], .0065, 260, 'plain', tint=SKY); disc(k, c - [0, .012, 0], (0, -1, 0), .017, .014, 'plain', 14, tint=WHITE); ring(k, circ(c - [0, .022, .026], .024, (0, 1, .2), 19), .0052, 'plain', 7, tint=PINK)
@item(332, 'mouth_duckbill', 'QUACK', MASK, UNCOMMON, 'ANIMALS', hide=True)
def _(p): k = p.on('Head'); [blob(k, f'bill{i}', Sculpt().ell((0, -.262, .680 - i * .030), (.076 - .008 * i, .070 - .010 * i, .013), .01, rot(rx=(-8, 12)[i])), (-.10, -.36, .61), (.10, -.17, .73), .0075, 340, 'plain', tint=(ORANGE, '#f07a1a')[i]) for i in (0, 1)]; [disc(k, (s * .020, -.262, .696), (0, -.3, 1), .0050, .003, 'plain', 7, tint='#a84a08') for s in (-1, 1)]; strap(k, .69, .006, .004, 'rubber', INK, (1.2, 5.08))
@item(333, 'mouth_bubblepipe', 'BUBBLE PIPE', MASK, UNCOMMON, 'GALA', hide=True)
def _(p):
    k = p.on('Head'); k.tube(curve([(.040, -.212, .655), (.066, -.262, .640), (.082, -.310, .618), (.086, -.335, .640)], 11), np.interp(np.linspace(0, 1, 11), [0, .7, 1], [.0060, .0095, .020]), 'planks', 9, tint='#7a4a2c', **NC); lathe(k, [(.018, .628), (.026, .650), (.027, .684), (.021, .688), (.020, .676)], 'planks', 16, c=(.086, -.336), tint='#7a4a2c'); h = p.on('Head', 'bubbles', (.086, -.336, .69)); [ball(h, c, r, 'crystal', (10, 7), tint='#c8f4ff', emit=.5) for c, r in (((0, 0, .015), .014), ((.016, -.006, .046), .019), ((-.012, .008, .080), .012), ((.010, .004, .112), .008))]; p.sway('bubbles', (0, 1, 0), 1.8, 9)
@item(334, 'mouth_lollipop', 'SWEET TOOTH', MASK, COMMON, 'KITCHEN', hide=True)
def _(p): k = p.on('Head'); a, b = np.array([.030, -.205, .636]), np.array([.112, -.318, .600]); k.tube([a, b], .0042, 'plain', 7, tint=WHITE, **NC); c = b + unit(b - a) * .030; n = unit([-.5, -.6, .5]); disc(k, c, n, .036, .014, 'plain', 22, tint='#ff4a78'); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); [k.tube([c + n * s * .008 + (u * np.cos(t) + w * np.sin(t)) * t * .0027 for t in np.linspace(.5, 12.4, 46)], .0032, 'plain', 5, tint=WHITE, **NC) for s in (-1, 1)]
@item(335, 'mask_dust', 'SPRAY MASK', MASK, COMMON, 'STREET', hide=True)
def _(p): k = p.on('Head'); V, F, s = face_shell(.020, .606, .722, -.10, .010, 520); V[:, 1] -= .018 * np.exp(-((V[:, 0] / .06) ** 2 + ((V[:, 2] - .665) / .04) ** 2)); shell(k, V, F, 'paper', .006, tint='#eef2f4'); [strap(k, z, .008, .0032, 'rubber', HAZ, (1.05, 5.23)) for z in (.70, .64)]; disc(k, (0, -.262, .660), (0, -1, -.1), .021, .014, 'plain', 16, tint='#2f6fd8'); [k.box((x, -.270, .660), (.004, .004, .026), 'plain', tint=WHITE, **NC) for x in (-.008, 0, .008)]

# ==== ears ================================================================================================================
@item(340, 'ears_muffs', 'EARMUFFS', EARS, COMMON, 'WINTER')
def _(p): k = p.on('Head'); k.tube([(np.sin(t) * .213, .004, .775 + np.cos(t) * .190) for t in np.linspace(-1.45, 1.45, 21)], .0070, 'steel', 7, tint=STEEL, **NC); [pompom(k, (s * .222, .004, .775), .058, '#ff9ac0', seed=7) for s in (-1, 1)]
@item(341, 'ears_gaming', 'NIGHT SHIFT HEADSET', EARS, EPIC, 'ARCADE')
def _(p):
    k = p.on('Head'); k.tube([(np.sin(t) * .222, .004, .775 + np.cos(t) * .198) for t in np.linspace(-1.5, 1.5, 23)], .013, 'plain', 9, tint='#1a1d23', **NC); k.tube([(np.sin(t) * .206, .004, .775 + np.cos(t) * .182) for t in np.linspace(-.9, .9, 13)], .012, 'leather', 8, tint='#3a2f5a', **NC)
    for s in (-1, 1): c = np.array([s * .222, .004, .775]); k.tube([c - [s * .040, 0, 0], c - [s * .012, 0, 0]], [.052, .056], 'leather', 20, tint='#2b2f36', **NC); k.tube([c - [s * .012, 0, 0], c + [s * .018, 0, 0], c + [s * .024, 0, 0]], [.060, .058, .046], 'plain', 22, tint='#1a1d23', **NC); [ring(k, circ(c + [s * .021, 0, 0], r, (1, 0, 0), 25), .0036, 'plain', 6, tint=t, emit=3.4) for r, t in ((.049, '#ff3ab0'), (.030, '#4df2ff'))]; k.poly([c + [s * .024, y, z] for y, z in ((-.012, -.010), (.012, -.010), (0, .014))][::int(s)], 'plain', thick=.003, tint='#4df2ff', emit=3., **NC)
    k.tube(curve([(-.235, -.03, .740), (-.200, -.140, .665), (-.110, -.235, .650)], 11), .0052, 'plain', 7, tint='#1a1d23', **NC); ball(k, (-.105, -.238, .650), .014, 'rubber', (9, 6), sq=(1.4, 1, 1), tint=INK)
@item(342, 'ears_hoops', 'BIG HOOPS', EARS, COMMON, 'STREET')
def _(p): k = p.on('Head'); [ring(k, circ((s * .222, .000, .672), .046, (1, 0, .0), 27), .0052, 'gold', 7, tint=GOLD) for s in (-1, 1)]; [ball(k, (s * .220, .000, .721), .008, 'gold', (7, 5), tint=GOLD) for s in (-1, 1)]
@item(343, 'ears_fish', 'FISH EARRINGS', EARS, RARE, 'LAKE', need='FishCaught:100')
def _(p):
    for s, nm in ((1, 'fish_l'), (-1, 'fish_r')): h = p.on('Head', nm, (s * .222, .0, .716)); ring(h, circ((0, 0, -.006), .009, (1, 0, 0), 13), .0020, 'gold', 5, tint=GOLD); ball(h, (0, 0, -.052), .030, 'plain', (12, 8), sq=(.42, .72, 1.1), tint=(TEAL, ORANGE)[s < 0]); [h.poly([(0, -.004, -.080), (0, .004, -.080), (0, y * .026, -.112)], 'plain', thick=.005, tint=(TEAL, ORANGE)[s < 0], **NC) for y in (-1, 1)]; [ball(h, (x * .012, -.006, -.034), .0052, 'plain', (7, 5), tint=INK) for x in (-1, 1)]; [ring(h, circ((0, 0, -.052 - .012 * i), .0215 - .0035 * i, (0, 0, 1), 15, sq=1.), .0015, 'gold', 4, tint=GOLD) for i in (0, 1)]; p.sway(nm, (1, 0, 0), 2.4 + s * .2, 12)
@item(344, 'ears_antennas', 'ANTENNAS', EARS, UNCOMMON, 'SPACE')
def _(p):
    for s, nm in ((1, 'ant_l'), (-1, 'ant_r')): h = p.on('Head', nm, (s * .055, -.02, .935)); h.tube(curve([(0, 0, 0), (s * .010, .01, .09), (s * .060, -.01, .165), (s * .085, -.05, .200)], 11), [.0070] + [.0050] * 10, 'plain', 7, tint='#58c84a', **NC); ball(h, (s * .088, -.055, .206), .024, 'plain', (12, 8), tint='#a8ff5a', emit=1.6); p.sway(nm, (1, 0, 0), 2.6 + s * .3, 8)
@item(345, 'ears_flower', 'FLOWER', EARS, COMMON, 'GARDEN')
def _(p): k = p.on('Head'); c = np.array([.205, -.062, .838]); n = unit([.75, -.6, .35]); u = unit(np.cross([0, 0, 1], n)); w = np.cross(n, u); [card(k, [c + n * .006, c + e * .034 + f * .020 + n * .014, c + e * .062 + n * .006, c + e * .034 - f * .020 + n * .014], .003, 'plain', tint=WHITE) for b in np.linspace(0, TAU, 7)[:-1] for e in [u * np.cos(b) + w * np.sin(b)] for f in [np.cross(n, e)]]; ball(k, c + n * .010, .016, 'plain', (10, 7), tint=GOLD); [card(k, [c - n * .004, c + e * .05 + f * .015 - n * .006, c + e * .082 - n * .014, c + e * .05 - f * .015 - n * .006], .002, 'plain', tint=GREEN) for b in (.6, 3.4) for e in [u * np.cos(b) + w * np.sin(b)] for f in [np.cross(n, e)]]
@item(346, 'ears_pencil', 'BUILDER', EARS, COMMON, 'BUNKER')
def _(p): k = p.on('Head'); a, b = np.array([.203, -.135, .815]), np.array([.222, .085, .842]); d = unit(b - a); k.tube([a, b], .0085, 'plain', 6, tint=HAZ, **NC); k.tube([a - d * .024, a], [.0008, .0085], 'planks', 6, tint='#f0d0a0', **NC); k.tube([a - d * .025, a - d * .018], [.0004, .0030], 'plain', 6, tint=INK, **NC); k.tube([b, b + d * .012], .0090, 'steel', 8, tint=STEEL, **NC); k.tube([b + d * .012, b + d * .026], .0085, 'rubber', 8, tint=PINK, **NC)
