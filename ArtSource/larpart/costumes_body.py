"""Third shelf of the wardrobe: around the neck, clothes, gloves and watches."""
from .costumes import *
T_ = lambda t: (np.sin(t), -np.cos(t))
NZ = lambda t: .612 - .028 * np.cos(t) + .0 * t     # the collar line: lower in front than behind
def collar(t, r=.150, dz=0., sq=(1.06, .98)): return np.array([np.sin(t) * r * sq[0], .010 - np.cos(t) * r * sq[1], NZ(t) + dz])
def loop(k, r, rad, mat, tint, dz=0., a=(0, TAU), m=37, sides=8, **q): ring(k, [collar(t, r, dz) for t in np.linspace(*a, m)], rad, mat, sides, tint=tint, **q)
def beads(k, r, n, R, mat, cols, dz=0., drop=0., a=(0, TAU), **q): [ball(k, collar(t, r, dz) - [0, 0, drop * max(0, np.cos(t)) ** 3], R, mat, (8, 5), tint=cols[i % len(cols)], **q) for i, t in enumerate(np.linspace(*a, n + 1)[:-1])]
CHEST = np.array([0, -.172, .520])        # where a pendant rests
def wrist_ring(k, s, l, r, rad, mat, tint, sides=8, m=23, **q): m_ = np.array([s, 1, 1]); c = (A.W + A.FORE * l) * m_; ring(k, circ(c, r, A.FORE * m_, m), rad, mat, sides, tint=tint, **q); return c, A.FORE * m_, A.HN * m_, A.HY
def cuff(k, s, l0, l1, r0, r1, mat, tint, sides=18, **q): m_ = np.array([s, 1, 1]); k.tube([(A.W + A.FORE * l0) * m_, (A.W + A.FORE * l1) * m_], [r0, r1], mat, sides, tint=tint, **NC, **q)

# ==== around the neck =====================================================================================================
@item(400, 'neck_stripes', 'STRIPED SCARF', NECK, COMMON, 'WINTER')
def _(p):
    k = p.on('Chest'); n = 24
    for i in range(n): a, b = i * TAU / n, (i + 1) * TAU / n; k.tube([collar(a, .148, .012), collar(b, .148, .012)], .030, 'wool', 9, caps=False, tint=(RED, WHITE)[i // 2 % 2], **NC)
    h = p.on('Chest', 'end', (.060, -.165, .590))
    for i in range(7): sheet(h, lambda u, v, i=i: np.array([(u - .5) * .066 + .010 * (i + v) / 7, -.030 - .014 * np.sin(PI * (i + v) / 7), -.026 * (i + v)]), 3, 1, 'wool', tint=(RED, WHITE)[i % 2], th=.012)
    [h.tube([(x, -.030, -.180), (x + .003, -.030, -.208)], .0035, 'wool', 4, tint=WHITE, **NC) for x in np.linspace(-.020, .040, 6)]; p.sway('end', (1, 0, 0), 1.7, 5)
@item(401, 'neck_tie', 'BUSINESS', NECK, COMMON, 'GALA')
def _(p):
    k = p.on('Chest'); loop(k, .140, .010, 'fabric', WHITE, dz=.010); ball(k, (0, -.166, .592), .020, 'fabric', (10, 7), sq=(1.1, .7, .9), tint='#c22a3a'); h = p.on('Chest', 'tie', (0, -.174, .580)); w = lambda v: .022 + .026 * v if v < .86 else (.0444) * (1 - v) / .14
    sheet(h, lambda u, v: np.array([(u - .5) * 2 * w(v), -.012 * np.sin(PI * v) - .010, -.255 * v]), 3, 14, 'fabric', tint='#c22a3a', th=.007); [h.plank((-w(v) * .92, -.0195 - .012 * np.sin(PI * v), -.255 * v), (w(v) * .92, -.0195 - .012 * np.sin(PI * v), -.255 * v + w(v) * .9), .010, .002, 'fabric', up=(0, -1, 0), tint=GOLD, **NC) for v in (.24, .46, .68)]; p.sway('tie', (1, 0, 0), 1.6, 4)
@item(402, 'neck_chain', 'BIG CHAIN', NECK, RARE, 'STREET')
def _(p):
    k = p.on('Chest')
    for i in range(28): t = i * TAU / 28; c = collar(t, .152, .0) - [0, .012 * max(0, np.cos(t)) ** 2, .075 * max(0, np.cos(t)) ** 3]; d = unit(collar(t + .1, .152) - collar(t - .1, .152) - [0, 0, .075 * (max(0, np.cos(t + .1)) ** 3 - max(0, np.cos(t - .1)) ** 3)]); o = unit([np.sin(t), -np.cos(t), .3]); v = np.cross(d, o); q = o if i % 2 else v; ring(k, [c + d * np.cos(a) * .0205 + q * np.sin(a) * .0125 for a in np.linspace(0, TAU, 9)], .0048, 'gold', 5, tint=GOLD)
    c = np.array([0, -.196, .478]); disc(k, c, (0, -1, .12), .040, .012, 'gold', 24, tint=GOLD); ring(k, circ(c - [0, .008, 0], .037, (0, -1, .12), 25), .0040, 'gold', 6, tint='#fff0b0'); APE(k, c - [0, .008, -.001], (0, -1, .12), .021, '#e0a020', '#6a4408')
@item(403, 'neck_lei', 'ISLAND LEI', NECK, UNCOMMON, 'LAKE')
def _(p):
    k = p.on('Chest'); g = np.random.default_rng(6)
    for i in range(26):
        t = i * TAU / 26; c = collar(t, .156, .004) - [0, 0, .040 * max(0, np.cos(t)) ** 2]; o = unit([np.sin(t), -np.cos(t), .45]); u = unit(np.cross([0, 0, 1], o)); w = np.cross(o, u); a0 = g.uniform(0, 6)
        for j in range(5): b = a0 + j * TAU / 5; e = u * np.cos(b) + w * np.sin(b); f = np.cross(o, e); card(k, [c, c + e * .017 + f * .012 + o * .010, c + e * .029 + o * .012, c + e * .017 - f * .012 + o * .010], .002, 'plain', tint=(PINK, HAZ, WHITE, ORANGE)[i % 4])
        ball(k, c + o * .008, .006, 'plain', (6, 4), tint=GOLD)
@item(404, 'neck_medal', 'FISHING MEDAL', NECK, RARE, 'LAKE', need='FishCaught:250')
def _(p):
    k = p.on('Chest'); [sheet(k, lambda u, v: np.array([s * (.115 - .105 * v ** 1.2) + (u - .5) * .026, -.095 - .092 * v ** .75, .612 - .130 * v]), 2, 9, 'fabric', tint=(BLUE, '#4a8af0')[s > 0], th=.004) for s in (-1, 1)]; loop(k, .142, .008, 'fabric', BLUE, a=(1.0, 5.28)); c = np.array([0, -.200, .448]); disc(k, c, (0, -1, .1), .043, .012, 'gold', 28, tint=GOLD); ring(k, circ(c - [0, .006, 0], .041, (0, -1, .1), 29), .0042, 'gold', 6, tint='#fff0b0')
    ball(k, c - [.004, .010, 0], .016, 'gold', (10, 7), sq=(1.25, .35, .75), tint='#d89a1a'); k.poly([c + [.014, -.011, 0], c + [.028, -.011, .012], c + [.028, -.011, -.012]], 'gold', thick=.004, tint='#d89a1a', **NC); disc(k, c + [-.014, -.016, .003], (0, -1, 0), .0022, .002, 'plain', 6, tint=INK)
@item(405, 'neck_bell', 'COWBELL', NECK, COMMON, 'WEST')
def _(p): k = p.on('Chest'); loop(k, .148, .013, 'leather', RED); h = p.on('Chest', 'bell', (0, -.172, .578)); lathe(h, [(.046, -.090), (.044, -.086), (.034, -.030), (.022, -.012), (0, -.010)], 'gold', 20, sq=(1, .75), tint='#e0ad3a'); ring(h, circ((0, 0, -.006), .012, (0, 1, 0), 13), .0042, 'steel', 6, tint=STEEL); ball(h, (0, 0, -.092), .013, 'gold', (9, 6), tint='#b07a20'); p.sway('bell', (0, 1, 0), 2.6, 9)
@item(406, 'neck_ruff', 'CLOWN COLLAR', NECK, UNCOMMON, 'PARTY')
def _(p): k = p.on('Chest'); [sheet(k, lambda u, v, j=j, r=r, z=z: np.array([np.sin(u * TAU) * (.130 + (r - .130) * v) * 1.04, .010 - np.cos(u * TAU) * (.130 + (r - .130) * v), NZ(u * TAU) + z - .035 * v * v + .016 * v * np.sin(u * TAU * 14 + j)]), 84, 3, 'fabric', tint=c, th=.003) for j, (r, z, c) in enumerate(((.235, .004, WHITE), (.205, .022, RED)))]
@item(407, 'neck_whistle', "COACH'S WHISTLE", NECK, COMMON, 'SPORT')
def _(p): k = p.on('Chest'); [k.tube(curve([(s * .125, -.05, .625), (s * .095, -.150, .575), (s * .035, -.186, .500), (0, -.190, .462)], 11), .0050, 'fabric', 6, tint=INK, **NC) for s in (-1, 1)]; loop(k, .140, .005, 'fabric', INK, dz=.006, a=(1.2, 5.08)); disc(k, (0, -.196, .430), (1, 0, 0), .024, .026, 'plain', 20, tint=RED); k.box((0, -.216, .449), (.024, .040, .014), 'plain', tint=RED, bevel=.003, **NC); ring(k, circ((0, -.193, .459), .007, (1, 0, 0), 11), .0022, 'steel', 5, tint=STEEL)
@item(408, 'neck_camera', 'TOURIST CAMERA', NECK, RARE, 'LAKE')
def _(p):
    k = p.on('Chest'); [k.tube(curve([(s * .125, -.04, .628), (s * .105, -.145, .570), (s * .078, -.190, .490), (s * .068, -.196, .455)], 11), .0070, 'leather', 6, tint=BROWN, **NC) for s in (-1, 1)]; loop(k, .140, .007, 'leather', BROWN, dz=.006, a=(1.2, 5.08)); q = NC
    k.box((0, -.206, .422), (.140, .052, .070), 'plain', tint=INK, bevel=.007, **q); k.box((0, -.206, .462), (.136, .048, .014), 'steel', tint=STEEL, bevel=.004, **q); k.tube([(0, -.230, .420), (0, -.252, .420), (0, -.254, .420), (0, -.272, .420)], [.030, .030, .026, .026], 'steel', 20, tint='#5a6672', **q); disc(k, (0, -.272, .420), (0, -1, 0), .021, .004, 'plain', 18, tint='#2a4a8a', emit=.4); k.box((.040, -.234, .450), (.026, .006, .014), 'plain', tint='#fff6d0', emit=.8, **q); disc(k, (-.048, -.206, .474), (0, 0, 1), .009, .010, 'plain', 12, tint=RED)
@item(409, 'neck_spikes', 'SPIKED COLLAR', NECK, UNCOMMON, 'STREET')
def _(p): k = p.on('Chest'); sheet(k, lambda u, v: collar(u * TAU, .149, .000 + .036 * (v - .5)), 40, 1, 'leather', tint=INK, th=.007); [k.tube([collar(t, .152), collar(t, .152) + np.array([np.sin(t), -np.cos(t), .06]) * .030], [.011, .0006], 'steel', 8, tint=STEEL, **NC) for t in np.linspace(0, TAU, 19)[:-1]]; k.box((.0, .0, .0), (.001, .001, .001), 'leather', **NC) if False else None
@item(410, 'neck_pearls', 'PEARLS', NECK, UNCOMMON, 'GALA')
def _(p): k = p.on('Chest'); beads(k, .152, 30, .0128, 'plain', ('#fff8ee', '#f3e6da'), dz=0., drop=.036); beads(k, .160, 26, .0110, 'plain', ('#fff8ee',), dz=-.020, drop=.070)
@item(411, 'neck_fishbone', 'CAT DINNER', NECK, COMMON, 'LAKE')
def _(p):
    k = p.on('Chest'); [k.tube(curve([(s * .125, -.05, .625), (s * .098, -.150, .575), (s * .056, -.186, .505)], 9), .0040, 'rope', 5, tint=BROWN, **NC) for s in (-1, 1)]; loop(k, .140, .004, 'rope', BROWN, dz=.006, a=(1.2, 5.08)); y = -.194; w = '#f6efe0'; k.tube([(-.060, y, .500), (.062, y, .500)], .0048, 'plain', 6, tint=w, **NC); [k.tube([(x, y, .500 + z * h), (x + .010, y, .500 + z * h * .5), (x + .014, y, .500)], .0030, 'plain', 5, tint=w, **NC) for x, h in ((-.030, .024), (-.012, .026), (.006, .024), (.024, .019), (.040, .013)) for z in (-1, 1)]; k.poly([(-.088, y, .504), (-.052, y, .520), (-.046, y, .500), (-.052, y, .480), (-.088, y, .494)], 'plain', thick=.010, tint=w, **NC); disc(k, (-.062, y - .006, .505), (0, -1, 0), .0045, .002, 'plain', 8, tint=INK); [k.poly([(.060, y, .500), (.084, y, .500 + z * .018), (.074, y, .500)][::z], 'plain', thick=.006, tint=w, **NC) for z in (-1, 1)]

# ==== clothes =============================================================================================================
VEST = lambda c: (c[:, 2] > .292) & (c[:, 2] < .652) & ~sleeve(c, .040) & ~neck(c)
SHIRT = lambda c, l=.185: (c[:, 2] > .286) & (c[:, 2] < .656) & ~neck(c) & ((c[:, 0] < .19) | (arm(c) < l)) & (c[:, 0] < .42)
LONG = lambda c, l=.150: (c[:, 2] > .284) & (c[:, 2] < .660) & (np.where(c[:, 0] > .40, fore(c) < l, True)) & ~neck(c)
OPEN = lambda c, w=.045: ~((c[:, 1] < -.02) & (c[:, 0] < w))
HOOP = lambda V: (V[:, 2] * 1.).copy()
def front(V, x=.05): return (V[:, 1] < 0) & (np.abs(V[:, 0]) < x)
Z = lambda *z: [(lambda V, q=q: V[:, 2] - q) for q in z]                       # where a colour changes with height
AL = lambda V: (np.c_[X_(V), V[:, 1:]] - A.S) @ A.ARM; FA = lambda V: (np.c_[X_(V), V[:, 1:]] - A.E) @ A.FORE
ARMS = lambda *l: [(lambda V, q=q: np.where(X_(V) > .15, AL(V) - q, -1)) for q in l]; CUFF = lambda *l: [(lambda V, q=q: np.where(X_(V) > .32, FA(V) - q, -1)) for q in l]
def buttons(k, zs, tint, x=0., mat='plain', r=.0085, g=.036): [disc(k, (x, YF(z, g), z), (0, -1, -.10), r, .006, mat, 11, tint=tint) for z in zs]
YF = lambda z, g=.036: np.interp(z, [.28, .33, .40, .47, .53, .58, .63], [-.172, -.197, -.205, -.192, -.166, -.140, -.118]) - (g - .034)   # the front of the clothes over the belly
def on_chest(k, f, z=.50, x=0.): return f(k, np.array([x, YF(z), z]))
@item(420, 'shirt_tee', 'LARPILLA TEE', TORSO, COMMON, 'STREET')
def _(p): garment(p, 'tee', .024, lambda c: SHIRT(c, .125), 2000, fuse((None, WHITE), (lambda V: V[:, 2] > .600, BLUE), (lambda V: (X_(V) > .19) & (AL(V) > .100), BLUE)), cuts=Z(.600) + ARMS(.100)); k = p.on('Chest'); APE(k, (0, YF(.455, .026) - .002, .455), (0, -1, .06), .052, BLUE, WHITE)
@item(421, 'shirt_hawaii', 'ISLAND SHIRT', TORSO, UNCOMMON, 'LAKE')
def _(p):
    garment(p, 'hawaii', .030, lambda c: SHIRT(c, .165) & OPEN(c, .022), 2300, fuse((None, '#1fa8a0'),)); k = p.on('Chest'); g = np.random.default_rng(12)
    for i, (x, z) in enumerate(((-.085, .56), (.090, .50), (-.095, .43), (.082, .375), (-.06, .335), (.050, .575))): c = np.array([x, YF(z, .034) + 1.35 * x * x - .002, z]); n = unit([x * 4.2, -1, .05]); [card(k, [c, c + e * .022 + f * .013, c + e * .036, c + e * .022 - f * .013], .0015, 'plain', tint=(HAZ, PINK, WHITE)[i % 3]) for a in np.linspace(0, TAU, 6)[:-1] for u in [unit(np.cross([0, 0, 1], n))] for w in [np.cross(n, u)] for e in [u * np.cos(a + i) + w * np.sin(a + i)] for f in [np.cross(n, e)]]; disc(k, c + n * .002, n, .0065, .002, 'plain', 8, tint=ORANGE)
@item(422, 'shirt_sailor', 'SAILOR TOP', TORSO, UNCOMMON, 'LAKE')
def _(p): garment(p, 'sailor', .027, lambda c: LONG(c, .10), 2700, fuse((None, WHITE), *[((lambda V, z=z: (np.abs(V[:, 2] - z) < .011) & (X_(V) < .24)), '#24417a') for z in (.310, .354, .398, .442, .486)], *[((lambda V, q=q: (X_(V) > .24) & (np.abs(((np.c_[X_(V), V[:, 1:]] - A.S) @ A.ARM) - q) < .012)), '#24417a') for q in (.12, .17, .22, .27)]), cuts=Z(*[z + d for z in (.310, .354, .398, .442, .486) for d in (-.011, .011)]) + ARMS(*[q + d for q in (.12, .17, .22, .27) for d in (-.012, .012)]) + [lambda V: X_(V) - .24]); k = p.on('Chest'); sheet(k, lambda u, v: collar((u - .5) * TAU * .92 + PI, .138 + .075 * v, .010 - .030 * v), 26, 2, 'fabric', tint='#24417a', th=.005); [sheet(k, lambda u, v: np.array([s * (.115 - .100 * v), -.075 - .100 * v ** .8, .605 - .085 * v]) + np.array([(u - .5) * .050 * (1 - .4 * v), 0, 0]), 2, 6, 'fabric', tint='#24417a', th=.005) for s in (-1, 1)]; k.box((0, -.186, .515), (.030, .020, .024), 'fabric', tint=RED, bevel=.006, **NC); [k.poly([(s * .006, -.190, .515), (s * .058, -.186, .468), (s * .026, -.190, .458)][::s], 'fabric', thick=.006, tint=RED, **NC) for s in (-1, 1)]
@item(423, 'vest_fishing', 'ANGLER VEST', TORSO, RARE, 'LAKE')
def _(p):
    garment(p, 'fvest', .034, lambda c: VEST(c) & OPEN(c, .034), 2000, fuse((None, '#8a8a5a'), (lambda V: V[:, 2] < .312, '#5f6240'), (lambda V: V[:, 2] > .604, '#5f6240')), cuts=Z(.312, .604)); k = p.on('Chest'); q = NC
    for s in (-1, 1):
        for z, w, h in ((.375, .080, .070), (.480, .062, .052)): x = s * (.092 if z < .4 else .082); y = YF(z) + 1.45 * x * x; k.box((x, y - .006, z), (w, .026, h), 'fabric', R=rot(rz=s * 18), tint='#9a9a68', bevel=.006, **q); k.box((x, y - .016, z + h * .36), (w * 1.04, .014, h * .30), 'fabric', R=rot(rz=s * 18), tint='#74774c', bevel=.004, **q); disc(k, (x + s * .002, y - .026, z + h * .26), (s * .3, -1, 0), .005, .004, 'steel', 8, tint=STEEL)
    c = np.array([-.082, YF(.54) + .001, .545]); [ball(k, c + [dx, -.004, dz], .010, 'feather', (7, 5), tint=t) for dx, dz, t in ((-.010, .004, RED), (.012, .0, HAZ), (.0, .016, TEAL))]; k.tube([(.10, YF(.55) + .010, .565), (.098, YF(.5) - .004, .50)], .0035, 'steel', 6, tint=STEEL, **q)
@item(424, 'vest_life', 'LIFE VEST', TORSO, COMMON, 'LAKE')
def _(p):
    garment(p, 'life', .044, lambda c: VEST(c) & OPEN(c, .018), 1900, fuse((None, ORANGE), (lambda V: V[:, 2] < .315, '#d8620f'), (lambda V: V[:, 2] > .612, '#d8620f')), cuts=Z(.315, .612)); k = p.on('Chest')
    for z in (.360, .455): a = np.linspace(0, TAU, 37); k.tube([(np.sin(t) * (.238 if z < .4 else .226), .010 - np.cos(t) * (.226 if z < .4 else .214), z) for t in a], .0100, 'fabric', 6, tint=INK, **NC); k.box((0, YF(z, .058), z), (.048, .016, .032), 'plain', tint=INK, bevel=.005, **NC); k.box((0, YF(z, .066), z), (.026, .006, .014), 'plain', tint=STEEL, **NC)
    [k.box((s * .092, YF(.535, .050) + .010, .535), (.060, .004, .020), 'plain', R=rot(rz=s * 22), tint='#e8eef2', emit=.3, **NC) for s in (-1, 1)]
@item(425, 'coat_rain', 'YELLOW RAINCOAT', TORSO, RARE, 'LAKE')
def _(p):
    garment(p, 'rain', .040, lambda c: LONG(c, .165) | ((c[:, 2] <= .284) & (c[:, 2] > .215) & (c[:, 0] < .24)), 3000, fuse((None, '#ffc81f'), (lambda V: V[:, 2] < .236, '#e0a50f')), cuts=Z(.236), shape=lambda V: V * np.stack([1 + .55 * np.clip(.34 - V[:, 2], 0, 1), 1 + .55 * np.clip(.34 - V[:, 2], 0, 1), np.ones(len(V))], 1)); k = p.on('Chest'); buttons(k, (.555, .490, .425, .360, .300), INK, r=.0105, g=.045)
    s = Sculpt().ell((0, .165, .600), (.150, .070, .070), .02); s.ell((0, .120, .650), (.120, .075, .075), .01, carve=True); blob(k, 'hood', s, (-.2, .04, .50), (.2, .28, .72), .013, 420, 'fabric', tint='#ffc81f'); [k.tube(curve([(s_ * .040, -.150, .600), (s_ * .050, -.180, .560), (s_ * .046, -.188, .500)], 6), .0038, 'rope', 5, tint=WHITE, **NC) for s_ in (-1, 1)]
@item(426, 'suit_tux', 'BLACK TIE', TORSO, RARE, 'GALA')
def _(p):
    garment(p, 'shirtfront', .024, lambda c: VEST(c) & (c[:, 1] < .0) & (c[:, 0] < .13), 500, WHITE); garment(p, 'tux', .036, lambda c: LONG(c, .170) & ~((c[:, 1] < -.02) & (c[:, 0] < .012 + .26 * np.clip(c[:, 2] - .385, 0, 1))), 2700, fuse((None, '#1b1e26'),)); k = p.on('Chest'); [sheet(k, lambda u, v: np.array([s * (.014 + .070 * v + .034 * (u - .5) * np.sin(PI * np.clip(v * .8 + .12, 0, 1)) * 2), YF(.40 + .20 * v) - .006 + .045 * v * v, .400 + .205 * v]), 3, 8, 'fabric', tint='#33384a', th=.005) for s in (-1, 1)]
    buttons(k, (.375, .335), GOLD, mat='gold', r=.0080, g=.040); ball(k, (0, -.166, .585), .014, 'fabric', (9, 6), tint=INK); [k.poly([(s * .008, -.168, .592), (s * .060, -.158, .612), (s * .060, -.158, .560), (s * .008, -.168, .578)][::s], 'fabric', thick=.012, tint=INK, **NC) for s in (-1, 1)]; [card(k, [(.108 + dx, YF(.51) + .004 - dx * .4, .505 + dz) for dx, dz in ((-.018, 0), (.018, 0), (.012, .024), (0, .010), (-.012, .024))], .004, 'fabric', tint=WHITE) for _i in (0,)]
@item(427, 'jersey', 'TEAM BANANA JERSEY', TORSO, UNCOMMON, 'SPORT')
def _(p): garment(p, 'jersey', .032, lambda c: SHIRT(c, .185), 2100, fuse((None, '#e02a3a'), (lambda V: V[:, 2] < .305, WHITE), (lambda V: V[:, 2] > .612, WHITE), (lambda V: (X_(V) > .19) & (np.abs(AL(V) - .145) < .014), WHITE)), cuts=Z(.305, .612) + ARMS(.131, .159)); k = p.on('Chest'); q = NC; y = YF(.44) - .002; [k.box((x, y, z), (w, .004, h), 'plain', tint=WHITE, **q) for x, z, w, h in ((-.050, .440, .018, .100), (-.064, .478, .014, .018), (.040, .481, .064, .018), (.063, .440, .018, .100))] ; [k.box((x, .222, z), (w, .004, h), 'plain', tint=WHITE, **q) for x, z, w, h in ((.050, .440, .020, .110), (-.045, .485, .070, .020), (-.070, .440, .020, .110))]
@item(428, 'armor_knight', 'BREASTPLATE', TORSO, EPIC, 'KNIGHTS')
def _(p):
    garment(p, 'plate', .036, lambda c: VEST(c) & (c[:, 2] > .318), 1900, fuse((None, '#c3ccd4'), (lambda V: V[:, 2] < .340, '#e0ad3a'), (lambda V: V[:, 2] > .612, '#e0ad3a')), mat='metal', cuts=Z(.340, .612)); garment(p, 'skirtplate', .040, lambda c: (c[:, 2] > .240) & (c[:, 2] < .322) & (c[:, 0] < .24), 700, '#8f9aa5', shape=lambda V: V * np.stack([1 + .9 * np.clip(.32 - V[:, 2], 0, 1)] * 2 + [np.ones(len(V))], 1), mat='metal'); k = p.on('Chest')
    k.tube(curve([(0, YF(.585) - .004, .585), (0, YF(.50) - .008, .50), (0, YF(.42) - .008, .42), (0, YF(.345) - .004, .345)], 9), .0062, 'gold', 6, tint='#e0ad3a', **NC); APE(k, (0, YF(.47) - .014, .47), (0, -1, .1), .034, GOLD, '#7a5210')
    for s, b in ((1, 'UpperArm_L'), (-1, 'UpperArm_R')): h = p.on(b); m_ = np.array([s, 1, 1]); c = (A.S + A.ARM * .035) * m_; S_ = Sculpt().ell(c + [0, 0, .012], (.088, .096, .066), .01); S_.ell(c - np.array([-s * .02, 0, .045]), (.090, .090, .070), .01, carve=True); blob(h, 'paul' + b, S_, c - .13, c + .13, .0125, 300, 'steel', tint='#c3ccd4'); [disc(h, c + np.array([s * .030, y, .072]), (s * .3, 0, 1), .0075, .006, 'gold', 8, tint=GOLD) for y in (-.045, 0, .045)]
@item(429, 'overalls', 'FARM OVERALLS', TORSO, UNCOMMON, 'WEST')
def _(p):
    garment(p, 'tee2', .020, lambda c: SHIRT(c, .125), 1500, fuse((None, '#e8463a'),)); garment(p, 'denim', .032, lambda c: (c[:, 2] > .205) & (c[:, 0] < .24) & ((c[:, 2] < .390) | ((c[:, 1] < 0) & (c[:, 0] < .098) & (c[:, 2] < .520))), 1700, fuse((None, '#3a68b8'), (lambda V: np.abs(V[:, 2] - .365) < .005, '#8fb0e0')), cuts=Z(.360, .370)); k = p.on('Chest'); [k.tube(curve([(s * .080, YF(.51) - .002, .512), (s * .098, -.110, .600), (s * .100, .010, .642), (s * .075, .130, .585), (s * .050, .212, .470), (s * .040, .220, .390)], 15), .0125, 'fabric', 6, tint='#3a68b8', **NC) for s in (-1, 1)]; [disc(k, (s * .080, YF(.505) - .010, .505), (0, -1, 0), .013, .006, 'gold', 12, tint=GOLD) for s in (-1, 1)]; k.box((0, YF(.445) - .002, .445), (.090, .012, .060), 'fabric', tint='#345fa8', bevel=.005, **NC)
@item(430, 'puffer', 'PUFFER JACKET', TORSO, RARE, 'WINTER')
def _(p): puff = lambda V: V * np.stack([1 + .055 * np.abs(np.sin((V[:, 2] - .28) * PI / .062)) * (V[:, 0] < .20)] * 2 + [np.ones(len(V))], 1); garment(p, 'puffer', .046, lambda c: LONG(c, .165), 3000, fuse((None, '#7a4ad0'), (lambda V: V[:, 2] < .305, '#5a32a8'), (lambda V: V[:, 2] > .600, '#5a32a8')), shape=puff, smooth=6, cuts=Z(.305, .600)); k = p.on('Chest'); k.tube([(0, YF(z, .058), z) for z in (.300, .36, .42, .48, .54, .595)], .0052, 'steel', 6, tint=STEEL, **NC); loop(k, .158, .030, 'fabric', '#7a4ad0', dz=.014, a=(.30, 5.98))
@item(431, 'labcoat', 'LAB COAT', TORSO, UNCOMMON, 'SCHOOL')
def _(p):
    garment(p, 'lab', .038, lambda c: (LONG(c, .165) | ((c[:, 2] <= .284) & (c[:, 2] > .190) & (c[:, 0] < .24))) & OPEN(c, .030), 2900, fuse((None, '#f5f7f8'),), shape=lambda V: V * np.stack([1 + .5 * np.clip(.34 - V[:, 2], 0, 1)] * 2 + [np.ones(len(V))], 1)); k = p.on('Chest'); k.box((.095, YF(.49) + .008, .490), (.056, .010, .056), 'fabric', R=rot(rz=20), tint='#e6eaec', bevel=.003, **NC); [k.tube([(x, YF(.49) - .001 + .3 * (x - .08), .492), (x, YF(.49) - .001 + .3 * (x - .08), .535)], .0045, 'plain', 6, tint=t, **NC) for x, t in ((.080, BLUE), (.094, RED), (.108, GREEN))]
@item(432, 'kimono', 'KIMONO', TORSO, EPIC, 'SAMURAI')
def _(p):
    garment(p, 'kimono', .036, lambda c: LONG(c, .120) | ((c[:, 2] <= .284) & (c[:, 2] > .190) & (c[:, 0] < .24)), 2800, fuse((None, '#24386e'), (lambda V: (V[:, 2] < .214) & (X_(V) < .24), '#c8d4f0'), (lambda V: (X_(V) > .40) & (FA(V) > .098), '#c8d4f0')), cuts=Z(.214) + CUFF(.098), shape=lambda V: np.stack([V[:, 0], V[:, 1], V[:, 2] - .30 * np.clip(V[:, 0] - .36, 0, 1) * (V[:, 2] < A.E[2] + .02)], 1)); garment(p, 'obi', .046, lambda c: (c[:, 2] > .325) & (c[:, 2] < .425) & ~sleeve(c, .02), 700, fuse((None, RED), (lambda V: np.abs(V[:, 2] - .375) < .010, GOLD)), cuts=Z(.365, .385)); k = p.on('Chest'); k.box((0, .262, .385), (.130, .050, .095), 'fabric', tint=RED, bevel=.014, **NC)
    for s, d in ((1, .0), (-1, .006)): sheet(k, lambda u, v: np.array([s * (.108 - .150 * v) + (u - .5) * .034, -.070 - .118 * v ** .7 - d, .612 - .180 * v]), 2, 9, 'fabric', tint=WHITE, th=.006)
@item(433, 'suit_space', 'SPACE SUIT', TORSO, LEGEND, 'SPACE')
def _(p):
    garment(p, 'space', .040, lambda c: (c[:, 2] < .660) & np.where(c[:, 0] > .40, fore(c) < .200, True) & ~neck(c), 3000, fuse((None, '#eef2f5'), (lambda V: (X_(V) > .40) & (FA(V) > .165), RED), (lambda V: (X_(V) > .2) & (np.abs(AL(V) - .13) < .016), BLUE), (lambda V: (np.abs(V[:, 2] - .325) < .014) & (X_(V) < .24), '#8a95a0')), cuts=Z(.311, .339) + ARMS(.114, .146) + CUFF(.165)); k = p.on('Chest'); q = NC; lathe(k, [(.158, .592), (.172, .596), (.172, .620), (.158, .624)], 'steel', 30, c=(0, .010), tint=STEEL)
    k.box((0, YF(.455) - .012, .455), (.130, .044, .085), 'plain', tint='#3a4550', bevel=.010, **q); [disc(k, (x, YF(.455) - .036, .475), (0, -1, 0), .010, .006, 'plain', 12, tint=t, emit=2.) for x, t in ((-.040, RED), (-.012, HAZ), (.016, GREEN))]; k.box((.0, YF(.455) - .035, .440), (.100, .004, .022), 'plain', tint='#4df2ff', emit=1.6, **q); [k.tube(curve([(s * .055, YF(.44) - .02, .43), (s * .13, -.19, .39), (s * .20, -.06, .40), (s * .17, .12, .44)], 13), .011, 'rubber', 7, tint=(BLUE, RED)[s > 0], **q) for s in (-1, 1)]
@item(434, 'cape_shirt_hero', 'HERO SUIT', TORSO, EPIC, 'MANGA')
def _(p): garment(p, 'hero', .018, lambda c: (c[:, 2] < .656) & np.where(c[:, 0] > .40, fore(c) < .190, True) & ~neck(c), 3000, fuse((None, '#1f4fd0'), (lambda V: (V[:, 2] < .270) & (X_(V) < .24), RED), (lambda V: (np.abs(V[:, 2] - .285) < .015) & (X_(V) < .24), GOLD), (lambda V: (X_(V) > .40) & (FA(V) > .105), RED)), mat='shiny', cuts=Z(.270, .300) + CUFF(.105)); k = p.on('Chest'); y = YF(.47, .022); k.poly([(x, y - .003 + abs(x) * .22, z) for x, z in ((0, .400), (.074, .478), (.050, .532), (-.050, .532), (-.074, .478))], 'plain', thick=.006, tint=GOLD, **NC); k.poly([(x, y - .008 + abs(x) * .22, z) for x, z in ((0, .412), (.062, .478), (.043, .523), (-.043, .523), (-.062, .478))], 'plain', thick=.006, tint=RED, **NC); APE(k, (0, y - .013, .478), (0, -1, .05), .032, GOLD, RED)
@item(435, 'skeleton', 'SKELETON SUIT', TORSO, RARE, 'SPOOKY')
def _(p):
    garment(p, 'bones', .018, lambda c: (c[:, 2] < .656) & np.where(c[:, 0] > .40, fore(c) < .200, True) & ~neck(c), 2800, '#15181d'); k = p.on('Chest'); w = '#f4ffe8'; e = .55
    [k.box((0, YF(z, .020) - .004, z), (.024, .010, .022), 'plain', tint=w, emit=e, bevel=.004, **NC) for z in np.linspace(.315, .575, 9)]
    for z, L in ((.555, .100), (.515, .125), (.475, .130), (.435, .115)): [k.tube([(s * (.018 + L * v), YF(z, .020) - .004 + 1.9 * (L * v) ** 2, z + .020 * np.sin(PI * v * .8) - .030 * v * v) for v in np.linspace(0, 1, 7)], np.interp(np.linspace(0, 1, 7), [0, 1], [.0088, .0050]), 'plain', 6, tint=w, emit=e, **NC) for s in (-1, 1)]
    for s, a, b in ((1, 'UpperArm_L', 'Forearm_L'), (-1, 'UpperArm_R', 'Forearm_R')):
        m_ = np.array([s, 1, 1]); up = np.array([0, -.35, .0]) ; o = unit(np.cross(A.ARM, [0, 1, 0]) + [0, -1.2, 0]); h = p.on(a); h.tube([(A.S + A.ARM * l + o * .078) * m_ for l in (.075, .095, .20, .22)], [.015, .009, .009, .014], 'plain', 7, tint=w, emit=e, **NC); g = p.on(b); [g.tube([(A.E + A.FORE * l + o * .066 + A.HY * d) * m_ for l in (.04, .055, .17, .185)], [.011, .007, .007, .010], 'plain', 7, tint=w, emit=e, **NC) for d in (-.012, .014)]
@item(436, 'sweater_ugly', "GRANDMA'S SWEATER", TORSO, UNCOMMON, 'WINTER')
def _(p):
    garment(p, 'sweater', .034, lambda c: LONG(c, .155), 2800, fuse((None, '#2f7d43'), (lambda V: V[:, 2] < .305, RED), (lambda V: V[:, 2] > .612, RED), (lambda V: (np.abs(V[:, 2] - .345) < .013) & (X_(V) < .22), WHITE), (lambda V: (np.abs(V[:, 2] - .565) < .010) & (X_(V) < .22), WHITE), (lambda V: (X_(V) > .40) & (FA(V) > .125), RED)), mat='knit', cuts=Z(.305, .612, .332, .358, .555, .575) + CUFF(.125) + [lambda V: X_(V) - .22]); k = p.on('Chest'); y = YF(.45)
    [k.box((x * .0125, y - .002 + .02 * abs(x) * .1, .415 + j * .0125), (.0125, .006, .0125), 'wool', tint=BROWN if c == '1' else (RED if c == '2' else WHITE), **NC) for j, r in enumerate(('01000010', '01000010', '01111110', '11111111', '00001121', '00001111', '00010101')) for i, c in enumerate(r) if c != '0' for x in [i - 3.5]]
@item(437, 'poncho', 'DESERT PONCHO', TORSO, RARE, 'WEST')
def _(p):
    k = p.on('Chest'); cols = ('#b8452a', '#e8c48a', '#2f6a6a', '#e8c48a', '#b8452a', '#3a2a24')
    def f(u, v): t = u * TAU; r = .125 + .205 * v ** .8 * (1 + .16 * np.cos(2 * t + PI) * .6 + .10 * np.cos(4 * t)); return np.array([np.sin(t) * r * 1.10, .010 - np.cos(t) * r, .640 - .035 * np.cos(t) * (1 - v) - .225 * v ** 1.45 + .008 * np.sin(t * 9) * v])
    [sheet(k, lambda u, v, i=i: f(u, (i + v) / 6), 44, 2, 'wool', tint=c, th=.007) for i, c in enumerate(cols)]; [k.tube([f(u, 1.), f(u, 1.) - [0, 0, .028]], .0032, 'wool', 4, tint='#e8c48a', **NC) for u in np.linspace(0, 1, 49)[:-1]]

# ==== hands ===============================================================================================================
def gloves(p, name, tint, grow=.006, l0=-.030, tris=2000, mat='cloth', l1=9., cuts=()): garment(p, name, grow, lambda c: ((c - A.W) @ A.FORE > l0) & ((c - A.W) @ A.FORE < l1), tris, tint, mat=mat, smooth=0, hand=True, cuts=cuts)
FL = lambda V: (np.c_[X_(V), V[:, 1:]] - A.W) @ A.FORE
@item(450, 'gloves_white', 'CARTOON GLOVES', HANDS, UNCOMMON, 'PARTY')
def _(p):
    gloves(p, 'cartoon', WHITE, .0095)
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')): k = p.on(b); wrist_ring(k, s, -.022, .061, .0135, 'fabric', WHITE); m_ = np.array([s, 1, 1]); [k.tube([(A.hand(l, w, .0) + A.HN * .034) * m_ for l in (.030, .062)], .0030, 'plain', 5, tint=INK, **NC) for w in (-.020, 0, .020)]
@item(451, 'gloves_boxing', 'KNOCKOUT', HANDS, RARE, 'SPORT')
def _(p):
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')):
        k = p.on(b); m_ = np.array([s, 1, 1]); at = lambda l, w, n: (A.W + A.HX * l + A.HY * w + A.HN * n) * m_; R = np.stack([A.HX * m_, A.HY * m_, A.HN * m_], 1); c = at(.128, .004, .0); S_ = Sculpt().ell(c, (.118, .088, .072), .01, R); S_.ell(at(.040, .0, 0), (.070, .066, .062), .03, R); S_.ell(at(.100, -.088, -.012), (.066, .044, .044), .018, R); blob(k, 'box' + b, S_, c - .24, c + .24, .0140, 760, 'plain', tint=RED)
        cuff(k, s, -.075, .015, .062, .064, 'plain', RED); cuff(k, s, -.070, -.026, .0640, .0655, 'fabric', WHITE)
@item(452, 'gloves_robot', 'ROBOT HANDS', HANDS, EPIC, 'ROBOT')
def _(p):
    gloves(p, 'robo', fuse((None, '#aab6c2'), (lambda V: FL(V) > .092, '#5a6672')), .0060, mat='metal', cuts=[lambda V: np.where(X_(V) > .4, FL(V) - .092, -1)])
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')): k = p.on(b); m_ = np.array([s, 1, 1]); wrist_ring(k, s, -.016, .058, .0110, 'steel', '#5a6672'); disc(k, (A.hand(.036, 0, 0) + A.HN * .037) * m_, A.HN * m_, .021, .008, 'plain', 16, tint='#4df2ff', emit=3.); ring(k, circ((A.hand(.036, 0, 0) + A.HN * .040) * m_, .023, A.HN * m_, 17), .0040, 'steel', 6, tint=STEEL)
@item(453, 'gloves_biker', 'BIKER GLOVES', HANDS, COMMON, 'STREET')
def _(p):
    gloves(p, 'biker', '#23262e', .0060, -.028, 1300, l1=.112)
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')): k = p.on(b); m_ = np.array([s, 1, 1]); [k.tube([(A.hand(.052, w, 0) + A.HN * .030) * m_, (A.hand(.052, w, 0) + A.HN * .046) * m_], [.0075, .0010], 'steel', 7, tint=STEEL, **NC) for w in (-.026, 0, .026)]
@item(454, 'gloves_claws', 'CLAWS', HANDS, EPIC, 'SPOOKY')
def _(p):
    gloves(p, 'clawg', '#3a2a24', .0060, -.028, 1300, l1=.130)
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')): k = p.on(b); m_ = np.array([s, 1, 1]); [k.tube(curve([(A.hand(.030, w, 0) + A.HN * .040) * m_, (A.hand(.085, w, 0) + A.HN * .078) * m_, (A.hand(.150, w * 1.1, 0) + A.HN * .074) * m_, (A.hand(.205, w * 1.15, 0) + A.HN * .036) * m_], 9), np.interp(np.linspace(0, 1, 9), [0, .3, 1], [.0085, .0095, .0006]), 'steel', 7, tint='#d8dfe5', **NC) for w in (-.030, 0, .030)]
@item(455, 'gloves_oven', 'OVEN MITTS', HANDS, COMMON, 'KITCHEN')
def _(p):
    for s, b in ((1, 'Hand_L'), (-1, 'Hand_R')):
        k = p.on(b); m_ = np.array([s, 1, 1]); at = lambda l, w, n: (A.W + A.HX * l + A.HY * w + A.HN * n) * m_; R = np.stack([A.HX * m_, A.HY * m_, A.HN * m_], 1); c = at(.125, .002, -.004); S_ = Sculpt().ell(c, (.122, .080, .050), .01, R); S_.ell(at(.030, .0, 0), (.070, .062, .054), .03, R); S_.ell(at(.092, -.088, -.012), (.070, .036, .036), .016, R); blob(k, 'oven' + b, S_, c - .24, c + .24, .0140, 700, 'fabric', tint=('#3f9ad8', '#e8463a')[s > 0])
        cuff(k, s, -.066, .010, .066, .060, 'fabric', WHITE); [disc(k, at(l, w, .052 - 4.2 * w * w - .9 * (l - .10) ** 2 * 3), A.HN * m_, .012, .006, 'plain', 10, tint=WHITE) for l, w in ((.05, -.02), (.10, .028), (.115, -.030), (.17, .0))]

# ==== wrists ==============================================================================================================
@item(460, 'watch_gold', 'GOLD WATCH', WRIST, RARE, 'GALA')
def _(p):
    k = p.on('Forearm_L'); c, f, n, y = wrist_ring(k, 1, -.030, .0480, .0090, 'gold', GOLD); wrist_ring(k, 1, -.040, .0480, .0060, 'gold', '#e0ad3a'); wrist_ring(k, 1, -.020, .0480, .0060, 'gold', '#e0ad3a'); q = c + n * .052; disc(k, q, n, .030, .014, 'gold', 24, tint=GOLD); disc(k, q + n * .0075, n, .024, .002, 'plain', 22, tint=WHITE); u, w = f, np.cross(n, f); [k.tube([q + n * .010, q + n * .010 + (u * np.cos(a) + w * np.sin(a)) * l], .0018, 'plain', 4, tint=INK, **NC) for a, l in ((.6, .018), (2.4, .013))]; [ball(k, q + n * .0090 + (u * np.cos(a) + w * np.sin(a)) * .0205, .0018, 'plain', (5, 4), tint=INK) for a in np.linspace(0, TAU, 13)[:-1]]; ball(k, q + w * .033, .006, 'gold', (7, 5), tint=GOLD)
@item(461, 'watch_digital', 'RETRO DIGITAL', WRIST, COMMON, 'ARCADE')
def _(p):
    k = p.on('Forearm_L'); c, f, n, y = wrist_ring(k, 1, -.030, .0480, .0085, 'rubber', INK); R = np.stack([y, f, n], 1); q = c + n * .052; k.box(q, (.052, .044, .016), 'plain', R=R, tint=INK, bevel=.005, **NC); k.box(q + n * .0085, (.038, .022, .002), 'plain', R=R, tint='#a8c89a', emit=.6, **NC); u = y
    for i, d in enumerate((-.0125, -.0050, .0050, .0125)): [k.box(q + n * .0100 + u * (d + a) + f * b, (w_, h_, .001), 'plain', R=R, tint=INK, **NC) for a, b, w_, h_ in ((0, .0065, .0045, .0014), (0, 0, .0045, .0014), (0, -.0065, .0045, .0014), (.0022, .0032, .0012, .0055), (-.0022, -.0032, .0012, .0055))[: 5 - i % 2]]
@item(462, 'bracelet_beads', 'FRIENDSHIP BEADS', WRIST, COMMON, 'GARDEN')
def _(p):
    k = p.on('Forearm_R'); m_ = np.array([-1, 1, 1])
    for j, l in enumerate((-.026, -.044)): c = (A.W + A.FORE * l) * m_; [ball(k, q, .0082, 'plain', (8, 5), tint=(RED, ORANGE, HAZ, GREEN, SKY, PURPLE, PINK)[(i + j * 3) % 7]) for i, q in enumerate(circ(c, .0500, A.FORE * m_, 22)[:-1])]
@item(463, 'bracelet_spikes', 'SPIKE CUFFS', WRIST, UNCOMMON, 'STREET')
def _(p):
    for s, b in ((1, 'Forearm_L'), (-1, 'Forearm_R')): k = p.on(b); m_ = np.array([s, 1, 1]); cuff(k, s, -.060, -.016, .0545, .0520, 'leather', INK); [k.tube([(A.W + A.FORE * l) * m_ + d * .052, (A.W + A.FORE * l) * m_ + d * .078], [.0085, .0008], 'steel', 7, tint=STEEL, **NC) for j, l in enumerate((-.048, -.028)) for q in circ((0, 0, 0), 1., A.FORE * m_, 9)[:-1] for d in [q]]
@item(464, 'bracers_ranger', 'RANGER BRACERS', WRIST, UNCOMMON, 'FOREST')
def _(p):
    for s, b in ((1, 'Forearm_L'), (-1, 'Forearm_R')): k = p.on(b); m_ = np.array([s, 1, 1]); cuff(k, s, -.125, -.014, .0640, .0540, 'leather', '#6a4a2c'); [wrist_ring(k, s, l, r, .0048, 'leather', '#3a2618') for l, r in ((-.122, .0645), (-.018, .0545))]; o = unit(-A.HY * m_ + A.HN * m_ * .4); [k.tube([(A.W + A.FORE * (l + d)) * m_ + o * r + np.cross(o, A.FORE * m_) * x for x, d in ((-.013, 0), (.013, .014))], .0026, 'rope', 5, tint='#e8c48a', **NC) for l, r in ((-.105, .0650), (-.085, .0630), (-.065, .0610), (-.045, .0590))]
@item(465, 'computer_wrist', 'WRIST COMPUTER', WRIST, EPIC, 'SPACE')
def _(p):
    k = p.on('Forearm_L'); cuff(k, 1, -.128, -.016, .0650, .0550, 'plain', '#2f3a44'); c, f, n, y = wrist_ring(k, 1, -.016, .0550, .0065, 'steel', STEEL); wrist_ring(k, 1, -.128, .0650, .0065, 'steel', STEEL); R = np.stack([y, f, n], 1); q = A.W + A.FORE * -.070 + n * .062; k.box(q, (.070, .092, .020), 'plain', R=R, tint='#1a1f25', bevel=.006, **NC); k.box(q + n * .0105 + f * .012, (.056, .052, .002), 'plain', R=R, tint='#58ffb0', emit=1.8, **NC); [k.box(q + n * .0105 - f * .030 + y * x, (.014, .010, .004), 'plain', R=R, tint=t, emit=1., **NC) for x, t in ((-.020, RED), (0, HAZ), (.020, SKY))]; [k.box(q + n * .0120 + f * (.022 - i * .010) + y * (-.006 + i * .003), (.034 - i * .007, .0024, .001), 'plain', R=R, tint='#0a3a28', **NC) for i in range(3)]
@item(466, 'band_medic', 'WRIST BANDS', WRIST, COMMON, 'SPORT')
def _(p): [(lambda k: [cuff(k, s, -.066 + i * .015, -.0508 + i * .015, .0590 - i * .0012, .0580 - i * .0012, 'wool', t) for i, t in enumerate((WHITE, RED, WHITE))])(p.on(b)) for s, b in ((1, 'Forearm_L'), (-1, 'Forearm_R'))]
