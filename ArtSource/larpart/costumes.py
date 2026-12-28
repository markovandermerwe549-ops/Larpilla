"""The big wardrobe. Every entry is a model of its own, with its name, slot, rarity and price beside it; the game's catalogue is written from here."""
from . import paths
import sys, json, numpy as np
from . import cosmetics as C_, ape_shape as A, nature as N
from .cosmetics import shell, Piece, lathe, sheet, blob, card, disc, ball, ring, tape, skull, strap, lens, face_shell, garment, fuse, neck, sleeve, arm, fore, X_, GRIP, ACROSS, EYE, TEAL, BONE, HAZ, RED, INK, STEEL, CARD
from .kit import rot, unit, lin
from .sdf import Sculpt
W = {}; INFO = {}; NC = dict(collide=False); PI = np.pi; TAU = 2 * np.pi
HEAD, EYES, MASK, EARS, NECK, TORSO, BACK, SHOULDER, HANDS, WRIST, HELD, AURA = 'Head', 'Eyes', 'Mask', 'Ears', 'Neck', 'Torso', 'Back', 'Shoulder', 'Hands', 'Wrist', 'Held', 'Aura'
COMMON, UNCOMMON, RARE, EPIC, LEGEND, MYTH, SECRET = range(7); PRICE = (180, 520, 1400, 3800, 9500, 24000, 0)
BLUE, WHITE, GOLD, PINK, GREEN, BROWN, PURPLE, ORANGE, SKY = '#2f6fd8', '#f7f4ec', '#ffcf3a', '#ff8ab8', '#3fa64a', '#7a4a2c', '#7a4ad0', '#ff8a2a', '#6ac8ff'
def item(id, key, name, slot, rarity, group='', covers=(), need='', price=None, **kw):
    """need: how it is earned instead of bought, as counter:number. Things that are earned cost nothing."""
    def d(f): assert key not in C_.C and key not in W and all(v['id'] != id for v in INFO.values()), key; W[key] = (f, kw); INFO[key] = dict(id=id, key=key, name=name, slot=slot, rarity=rarity, set=group, covers=list(covers), need=need, price=0 if need else price if price is not None else int(round(PRICE[rarity] * (.85 + .3 * ((id * 37) % 11) / 10) / 10) * 10)); return f
    return d
def circ(c, r, n=(0, 0, 1), m=25, a0=0., a1=TAU, sq=1.): n = unit(np.array(n, float)); u = unit(np.cross(n, [0, 0, 1] if abs(n[2]) < .9 else [1, 0, 0])); w = np.cross(n, u); return [np.array(c, float) + (u * np.cos(a) + w * np.sin(a) * sq) * r for a in np.linspace(a0, a1, m)]
def star(c, n, r, k_=5, inner=.45, up=(0, 0, 1)): n = unit(np.array(n, float)); w = unit(np.array(up, float) - n * (np.array(up, float) @ n)); u = np.cross(w, n); return [np.array(c, float) + (u * np.sin(a) + w * np.cos(a)) * r * (1 if i % 2 == 0 else inner) for i, a in enumerate(np.linspace(0, TAU, k_ * 2 + 1)[:-1])]
def curve(P, n=13, soft=2):
    P = np.array(P, float); t = np.linspace(0, len(P) - 1, n); Q = np.stack([np.interp(t, range(len(P)), P[:, i]) for i in range(3)], 1)
    for _ in range(soft): Q[1:-1] = Q[1:-1] * .5 + (Q[:-2] + Q[2:]) * .25
    return Q
def dome(k, mat, tint, h0=.10, g=0., n=8, top=.132, th=.004, seams=None):
    """A cap that fits the skull. tint may be a list of panel colours."""
    f = lambda t, h, q=0.: np.array([np.sin(t) * (.190 + g + q) * np.cos(h), .002 - np.cos(t) * (.186 + g + q) * np.cos(h), .832 + (top + g + q) * np.sin(h)]); cols = tint if isinstance(tint, (list, tuple)) else [tint]
    for i in range(n): t0 = i * TAU / n; sheet(k, lambda u, v, t0=t0: f(t0 + u * TAU / n, h0 + v * (PI / 2 - h0)), max(2, 32 // n), 7, mat, tint=cols[i % len(cols)], th=th); seams and ring(k, [f(t0, h0 + v * (PI / 2 - h0), .001) for v in np.linspace(0, 1, 8)], .0020, 'rope', 5, tint=seams)
    return f
def peak(k, mat, tint, w=.22, d=.085, y=-.180, z=.838, s=1, th=.006, dip=.018): sheet(k, lambda u, v: np.array([(u - .5) * w * (1 - .15 * v) * s, (y - d * v * (1 - (2 * u - 1) ** 2 * .55)) * s, z - .012 * v - dip * (2 * u - 1) ** 2]), 9, 3, mat, tint=tint, th=th)
def band(k, z, h, g, mat, tint, th=.004, flare=0.): sheet(k, lambda u, v: skull(z + h * v, g + flare * v, [u * TAU])[0], 40, 1, mat, tint=tint, th=th)
def hoop(k, r, z, rad, mat, tint, c=(0, .004), sq=(1, 1), sides=7, m=33, **q): ring(k, [(c[0] + np.sin(t) * r * sq[0], c[1] - np.cos(t) * r * sq[1], z) for t in np.linspace(0, TAU, m)], rad, mat, sides, tint=tint, **q)
def pompom(k, c, r, tint, mat='wool', seed=1): blob(k, f'pom{seed}{r}', Sculpt().ell(tuple(c), (r, r, r), .001), np.array(c) - r * 1.35, np.array(c) + r * 1.35, r * .26, 260, mat, relief=lambda V, Nn: V + Nn * (r * .22 * np.abs(N.fbm(V, 2.2 / r * .03 * 10, 2, seed)))[:, None], tint=tint)
def skin():
    """The bald ape as a distance field, for things that have to lie on it."""
    if 'skin' not in C_.BODY: C_.BODY['skin'] = A.Mirrored(A.sculpt(fur=False, carve_mouth=False))
    return C_.BODY['skin']
def hug(pts, lift=.012, n=44, deep=False):
    """A strap through these points that lies on the fur instead of vanishing into it."""
    P = np.array(pts, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; t = np.linspace(0, d[-1], n); Q = np.stack([np.interp(t, d, P[:, i]) for i in range(3)], 1); s = skin()
    for _ in range(7): Q -= s.grad(Q) * np.clip(s(Q) - lift, -.03, .03)[:, None]
    for _ in range(3): Q[1:-1] = Q[1:-1] * .5 + (Q[:-2] + Q[2:]) * .25
    f = s(Q) - lift; Q -= s.grad(Q) * np.minimum(f, 0)[:, None]; return Q
def eyeball(k, c, n, r, iris=INK, white=WHITE): n = unit(np.array(n, float)); c = np.array(c, float); ball(k, c, r, 'plain', (12, 8), tint=white); disc(k, c + n * r * .82, n, r * .62, r * .30, 'plain', 12, tint=iris); disc(k, c + n * r * .99 + [r * .15, 0, r * .18], n, r * .18, r * .10, 'plain', 8, tint=WHITE)
APE = lambda k, c, n, s, tint=WHITE, face=INK: (lambda u, w, c, n: ([disc(k, c + u * x * s * .95, n, s * .34, .003, 'plain', 12, tint=tint) for x in (-1, 1)], disc(k, c, n, s * .85, .004, 'plain', 18, tint=tint), [disc(k, c + u * x * s * .32 + w * s * .12 + n * .003, n, s * .17, .002, 'plain', 10, tint=face) for x in (-1, 1)], k.tube([c + n * .004 + u * np.sin(t) * s * .36 - w * (s * .12 + np.cos(t) * s * .26) for t in np.linspace(-1., 1., 7)], s * .055, 'plain', 5, tint=face, **NC)))(unit(np.cross([0, 0, 1], n)), np.cross(unit(np.array(n, float)), unit(np.cross([0, 0, 1], n))), np.array(c, float), unit(np.array(n, float)))

# ==== heads ===============================================================================================================
@item(200, 'hat_cap', 'ACE CAP', HEAD, COMMON, 'STREET', hat=True)
def _(p): k = p.on('Head'); f = dome(k, 'fabric', [BLUE, BLUE, BLUE, BLUE, BLUE, WHITE, WHITE, BLUE], seams=WHITE); peak(k, 'fabric', WHITE); hoop(k, .1905, .846, .0070, 'fabric', INK); ball(k, f(0, PI / 2) + [0, 0, .004], .012, 'fabric', (10, 6), sq=(1, 1, .6), tint=WHITE); c = f(0, .62, .003); APE(k, c, [0, -1, .75], .034, BLUE, WHITE)
@item(201, 'hat_cap_back', 'BACKWARDS CAP', HEAD, COMMON, 'STREET', hat=True)
def _(p): k = p.on('Head'); f = dome(k, 'fabric', RED, seams='#a81d14'); peak(k, 'fabric', INK, s=-1, y=-.176); hoop(k, .1905, .846, .0070, 'fabric', INK); ball(k, f(0, PI / 2) + [0, 0, .004], .012, 'fabric', (10, 6), sq=(1, 1, .6), tint=INK); [k.plank(f(t, .20, .002), f(t + .16, .20, .002), .012, .004, 'plain', up=(0, -1, .3), tint=WHITE, **NC) for t in (-.42, -.21, 0, .21)]
@item(202, 'hat_beanie', 'FISHER BEANIE', HEAD, COMMON, 'STREET', hat=True)
def _(p): k = p.on('Head'); dome(k, 'wool', '#e2542f', g=.004, n=6, top=.140, th=.006); lathe(k, [(.198, .836), (.206, .842), (.208, .870), (.202, .888), (.190, .886)], 'wool', 34, c=(0, .002), sq=(1, .98), tint='#c9431f'); k.box((0, -.206, .862), (.056, .004, .034), 'leather', tint='#e8c48a', bevel=.003, **NC); [k.tube([(x, -.2095, .852), (x, -.2095, .872)], .0022, 'plain', 4, tint=BROWN, **NC) for x in (-.014, 0, .014)]
@item(203, 'hat_bobble', 'BOBBLE HAT', HEAD, UNCOMMON, 'WINTER', hat=True)
def _(p):
    k = p.on('Head'); f = lambda t, h: np.array([np.sin(t) * .196 * np.cos(h), .002 - np.cos(t) * .192 * np.cos(h), .834 + .150 * np.sin(h)])
    for j, c in enumerate((WHITE, '#3f9ad8', WHITE, RED, WHITE, '#3f9ad8')): sheet(k, lambda u, v, j=j: f(u * TAU, .02 + (j + v) * (PI / 2 - .02) / 6), 32, 2, 'wool', tint=c, th=.006)
    for s in (-1, 1): sheet(k, lambda u, v: np.array([s * (.196 - .004 * v), .002 + (u - .5) * .15 * (1 - .75 * v * v), .848 - .125 * v]), 5, 5, 'wool', tint='#3f9ad8', th=.006); q = curve([(s * .192, .002, .728), (s * .186, -.010, .66), (s * .178, -.030, .60)], 7); k.tube(q, .0055, 'wool', 6, tint=WHITE, **NC); pompom(k, q[-1], .017, RED, seed=3)
    pompom(k, (0, .002, 1.012), .045, WHITE)
@item(204, 'hat_top', 'TOP HAT', HEAD, UNCOMMON, 'GALA', hat=True)
def _(p): k = p.on('Head'); lathe(k, [(.255, .866), (.262, .872), (.262, .878), (.200, .864), (.168, .862), (.150, .875), (.146, .94), (.150, 1.02), (.160, 1.085), (.158, 1.092), (0, 1.094)], 'fabric', 32, c=(0, .004), tint='#23262e'); lathe(k, [(.1525, .872), (.1520, .912)], 'fabric', 32, c=(0, .004), two=False, tint=RED); card(k, star((.0, -.150, .895), (0, -1, 0), .020), .004, 'gold', tint=GOLD)
@item(205, 'hat_bowler', 'BOWLER', HEAD, COMMON, 'GALA', hat=True)
def _(p): k = p.on('Head'); lathe(k, [(.236, .876), (.246, .872), (.248, .864), (.236, .856), (.190, .848), (.166, .852), (.164, .90), (.150, .955), (.110, .992), (.05, 1.006), (0, 1.008)], 'wool', 32, c=(0, .004), tint='#3a2f2a'); lathe(k, [(.1665, .856), (.1660, .884)], 'fabric', 32, c=(0, .004), two=False, tint='#1d1a18'); k.box((.166, .004, .870), (.012, .040, .024), 'fabric', tint='#1d1a18', bevel=.004, **NC)
@item(206, 'hat_fedora', 'DETECTIVE FEDORA', HEAD, UNCOMMON, 'GALA', hat=True)
def _(p):
    k = p.on('Head'); pinch = lambda R: R + np.stack([-np.sign(R[..., 0]) * .022 * np.clip((R[..., 2] - .93) / .06, 0, 1) * np.exp(-((R[..., 1] + .10) / .05) ** 2), 0 * R[..., 0], -.020 * np.exp(-(R[..., 0] / .035) ** 2) * np.clip((R[..., 2] - .96) / .02, 0, 1) - .022 * np.clip((-R[..., 1] - .16) / .08, 0, 1) * (np.hypot(R[..., 0], R[..., 1]) > .19)], -1)
    lathe(k, [(.262, .868), (.266, .862), (.215, .852), (.168, .852), (.160, .88), (.152, .945), (.140, .985), (.08, .992), (0, .990)], 'fabric', 36, c=(0, .004), wob=pinch, tint='#8a7458'); lathe(k, [(.1655, .858), (.1610, .892)], 'fabric', 36, c=(0, .004), two=False, tint='#2b2622'); sheet(k, lambda u, v: np.array([.166 + .006 * v, .03 + (u - .5) * .030 * np.sin(PI * (v * .9 + .08)) + .07 * v, .87 + .115 * v]), 2, 6, 'feather', tint=TEAL)
@item(207, 'hat_cowboy', 'SHERIFF HAT', HEAD, RARE, 'WEST', hat=True)
def _(p):
    k = p.on('Head'); curl = lambda R: R + np.stack([-.18 * R[..., 0] * np.clip((np.abs(R[..., 0]) - .19) / .12, 0, 1), 0 * R[..., 0], .30 * np.clip(np.abs(R[..., 0]) - .175, 0, 1) ** 1.0 * 1.35 * (np.hypot(R[..., 0], R[..., 1]) > .18) - .020 * np.exp(-(R[..., 0] / .04) ** 2) * (R[..., 2] > .97)], -1)
    lathe(k, [(.300, .866), (.304, .860), (.23, .852), (.168, .850), (.160, .88), (.150, .95), (.142, .99), (.09, 1.008), (0, 1.006)], 'leather', 36, c=(0, .004), sq=(1, 1.06), wob=curl, tint='#b07a48'); lathe(k, [(.1665, .856), (.1625, .884)], 'leather', 36, c=(0, .004), sq=(1, 1.06), two=False, tint='#5a3520'); c = np.array([0, -.176, .874]); card(k, star(c, (0, -1, .1), .030, 5, .48), .006, 'gold', tint=GOLD); [ball(k, q, .0045, 'gold', (6, 4), tint=GOLD) for q in star(c + [0, -.002, 0], (0, -1, .1), .032, 5, 1.)[::2]]
@item(208, 'hat_sombrero', 'FIESTA SOMBRERO', HEAD, RARE, 'PARTY', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.345, .905), (.352, .896), (.330, .866), (.24, .848), (.168, .850), (.158, .90), (.125, .985), (.070, 1.06), (.03, 1.085), (0, 1.088)], 'rope', 38, c=(0, .004), tint='#f0c25a')
    for r, z, c in ((.335, .884, RED), (.290, .864, GREEN), (.240, .853, RED)): hoop(k, r, z, .0065, 'wool', c, m=41)
    [ball(k, (np.sin(a) * .356, .004 - np.cos(a) * .356, .892), .017, 'wool', (8, 6), tint=(RED, GREEN, WHITE)[i % 3]) for i, a in enumerate(np.linspace(0, TAU, 19)[:-1])]; [k.plank((np.sin(a) * .155, .004 - np.cos(a) * .155, .905), (np.sin(a + .17) * .146, .004 - np.cos(a + .17) * .146, .935), .010, .004, 'plain', up=(np.sin(a), -np.cos(a), .3), tint=RED if i % 2 else GREEN, **NC) for i, a in enumerate(np.linspace(0, TAU, 25)[:-1])]
@item(209, 'hat_straw', 'FARMER HAT', HEAD, COMMON, 'LAKE', hat=True)
def _(p):
    k = p.on('Head'); g = np.random.default_rng(3); lathe(k, [(.285, .846), (.288, .841), (.22, .848), (.170, .852), (.162, .88), (.150, .94), (.115, .975), (.05, .985), (0, .986)], 'rope', 34, c=(0, .004), tint='#e8cf8a'); hoop(k, .168, .872, .012, 'fabric', RED)
    for a in np.linspace(0, TAU, 40)[:-1]: d = np.array([np.sin(a), -np.cos(a), 0]); q = d * .284 + [0, .004, .843]; k.tube([q, q + d * g.uniform(.012, .030) + [0, 0, g.uniform(-.012, .008)]], [.0024, .0006], 'rope', 4, tint='#f3dfa0', **NC)
@item(210, 'hat_lures', 'LURE COLLECTOR', HEAD, RARE, 'LAKE', need='SpeciesFound:25', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.248, .822), (.252, .826), (.196, .868), (.182, .872), (.172, .935), (.160, .955), (.10, .962), (0, .964)], 'fabric', 32, c=(0, .004), tint='#6f7f52'); [hoop(k, r, z, .0022, 'rope', '#c9d0a0', m=33) for r, z in ((.238, .836), (.222, .848), (.206, .860), (.181, .884))]
    for i, (a, c) in enumerate(((-.5, RED), (.35, HAZ), (1.4, TEAL), (2.6, ORANGE), (3.8, PINK), (5.0, WHITE))): d = np.array([np.sin(a), -np.cos(a), 0]); q = d * .184 + [0, .004, .905]; sd = np.array([np.cos(a), np.sin(a), 0]); k.tube([q - sd * .020, q - sd * .008, q + sd * .012, q + sd * .020], [.003, .010, .008, .002], 'plain', 8, tint=c, **NC); disc(k, q - sd * .010 + d * .008, d, .0035, .003, 'plain', 8, tint=WHITE); k.tube([q + sd * .020, q + sd * .030 - [0, 0, .006], q + sd * .028 - [0, 0, .016], q + sd * .020 - [0, 0, .012]], .0012, 'steel', 4, tint=STEEL, **NC)
@item(211, 'hat_captain', 'LUCKY BANANA CAPTAIN', HEAD, RARE, 'LAKE', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.186, .846), (.190, .852), (.190, .884), (.186, .888)], 'fabric', 32, c=(0, .002), sq=(1, .98), tint='#1f2c4a'); lathe(k, [(.189, .886), (.232, .918), (.236, .932), (.215, .944), (.10, .956), (0, .958)], 'fabric', 32, c=(0, .010), tint=WHITE); peak(k, 'leather', INK, w=.24, d=.060, y=-.182, z=.850, dip=.022); hoop(k, .1925, .872, .0045, 'gold', GOLD)
    c = np.array([0, -.196, .888]); k.tube([c + [0, 0, .022], c - [0, 0, .016]], .0035, 'gold', 6, tint=GOLD, **NC); ring(k, circ(c + [0, 0, .027], .006, (0, 1, 0), 13), .0022, 'gold', 5, tint=GOLD); k.tube([c + [x * .018, 0, -.004 - .013 * (1 - x * x)] for x in np.linspace(-1, 1, 9)], .0035, 'gold', 6, tint=GOLD, **NC); k.tube([c + [-.011, 0, .012], c + [.011, 0, .012]], .0028, 'gold', 5, tint=GOLD, **NC)
@item(212, 'hat_pirate', 'PIRATE TRICORN', HEAD, EPIC, 'PIRATE', hat=True)
def _(p):
    k = p.on('Head'); up = lambda R: R + np.stack([0 * R[..., 0], 0 * R[..., 0], .115 * np.clip((np.hypot(R[..., 0], R[..., 1]) - .175) / .10, 0, 1) * (.5 + .5 * np.cos(3 * np.arctan2(R[..., 0], R[..., 1]) + 0.)) ** .8], -1); lathe(k, [(.290, .862), (.292, .856), (.23, .850), (.172, .850), (.162, .885), (.140, .940), (.09, .962), (0, .966)], 'leather', 42, c=(0, .004), wob=up, tint='#2b2420')
    rim = up(np.array([[np.cos(t) * .292, .004 + np.sin(t) * .292, .860] for t in np.linspace(0, TAU, 43)])); ring(k, rim, .0062, 'gold', 6, tint=GOLD); c = np.array([0, -.245, .915]); n = unit([0, -1, -.55]); ball(k, c, .026, 'plain', (12, 8), sq=(1, .5, .95), tint=WHITE); k.box(c + [0, -.004, -.024], (.026, .014, .014), 'plain', tint=WHITE, bevel=.004, **NC); [ball(k, c + [x * .010, -.011, .002], .0062, 'plain', (8, 5), sq=(1, .5, 1.1), tint=INK) for x in (-1, 1)]; [k.tube([c + [x * .046, .004, .024], c + [-x * .046, .004, -.034]], .0045, 'plain', 6, tint=WHITE, **NC) for x in (-1, 1)]
    sheet(k, lambda u, v: np.array([.150 + .09 * v, .06 + (u - .5) * .055 * np.sin(PI * (v * .9 + .08)) + .10 * v, .93 + .16 * v - .10 * v * v]), 3, 8, 'feather', tint=RED)
@item(213, 'helm_viking', 'VIKING HELM', HEAD, EPIC, 'KNIGHTS', hat=True)
def _(p):
    k = p.on('Head'); dome(k, 'steel', '#b9c2ca', g=.006, n=4, top=.150, th=.006); hoop(k, .200, .850, .0110, 'gold', '#d8a53a', c=(0, .002), sq=(1, .98)); [k.tube([(x * np.cos(t) * .199, .002 - np.sin(t) * .196 * y, .838 + 0) if False else (np.cos(t) * .200 * a, .002 + np.cos(t) * .197 * b, .836 + np.sin(t) * .160) for t in np.linspace(.08, PI - .08, 15)], .0075, 'gold', 7, tint='#d8a53a', **NC) for a, b in ((1, 0), (0, 1)) for x, y in ((1, 1),)]
    k.plank((0, -.198, .852), (0, -.214, .748), .030, .010, 'gold', up=(0, -1, 0), tint='#d8a53a', **NC)
    for s in (-1, 1): Q = curve([(s * .188, .002, .884), (s * .250, .000, .895), (s * .300, -.010, .945), (s * .312, -.030, 1.015), (s * .285, -.050, 1.075)], 15); k.tube(Q, np.interp(np.linspace(0, 1, 15), [0, .3, 1], [.036, .030, .002]), 'plain', 12, tint='#f0e2c4', **NC); [ring(k, circ(Q[i], np.interp(i / 14, [0, .3, 1], [.036, .030, .002]) * 1.03, Q[i + 1] - Q[i], 15), .0045, 'gold', 5, tint='#d8a53a') for i in (0, 2)]
@item(214, 'helm_knight', 'TOURNAMENT HELM', HEAD, EPIC, 'KNIGHTS', covers=('Eyes', 'Mask', 'Ears'), hat=True)
def _(p):
    k = p.on('Head'); q = dict(c=(0, -.010), sq=(1, 1.06)); lathe(k, [(.196, .655), (.206, .662), (.212, .72), (.214, .80), (.206, .88), (.176, .945), (.12, .985), (.05, 1.0), (0, 1.002)], 'steel', 34, tint='#c3ccd4', **q); n = 13
    for z, h, g in ((.800, .020, .003),): sheet(k, lambda u, v: np.array([np.sin((u - .5) * 2.1) * (.214 + g), -.010 - np.cos((u - .5) * 2.1) * (.227 + g), z - h / 2 + h * v]), 16, 1, 'plain', tint='#0d1013', th=.002)
    k.tube(curve([(0, -.228, .665), (0, -.241, .74), (0, -.241, .81), (0, -.226, .885), (0, -.180, .950)], 11), .011, 'gold', 6, tint='#e0ad3a', **NC); sheet(k, lambda u, v: np.array([np.sin((u - .5) * 2.3) * .221, -.010 - np.cos((u - .5) * 2.3) * .234, .826 + .014 * v]), 16, 1, 'gold', tint='#e0ad3a', th=.004)
    [disc(k, (np.sin(a) * .2165, -.010 - np.cos(a) * .2295, z), (np.sin(a), -np.cos(a), 0), .0062, .003, 'plain', 8, tint='#0d1013') for a in (-.55, -.42, -.29, .29, .42, .55) for z in (.70, .725, .75)]
    for i in range(9): t = i / 8; sheet(k, lambda u, v, t=t: np.array([(u - .5) * .030, -.06 + .24 * t + .05 * v, 1.0 - .055 * t * t + .10 * v * (1 - .5 * t) + .010 * np.sin(t * 9)]), 2, 5, 'feather', tint=RED if i % 2 else '#ff6a4a')
@item(215, 'helm_samurai', 'MOON KABUTO', HEAD, LEGEND, 'SAMURAI', hat=True)
def _(p):
    k = p.on('Head'); dome(k, 'plain', '#22252d', g=.008, n=12, top=.146, seams=GOLD); hoop(k, .200, .848, .008, 'gold', GOLD, c=(0, .002), sq=(1, .98)); peak(k, 'plain', '#8f1d2a', w=.25, d=.060, y=-.188, z=.852)
    for j in range(4): sheet(k, lambda u, v, j=j: np.array([np.sin(.95 + u * (TAU - 1.9)) * (.206 + .016 * j + .018 * v), .002 - np.cos(.95 + u * (TAU - 1.9)) * (.202 + .016 * j + .018 * v), .846 - .040 * j - .038 * v]), 22, 1, 'plain', tint='#8f1d2a' if j % 2 == 0 else '#a82838', th=.005); ring(k, [np.array([np.sin(.95 + u * (TAU - 1.9)) * (.224 + .016 * j), .002 - np.cos(.95 + u * (TAU - 1.9)) * (.220 + .016 * j), .808 - .040 * j]) for u in np.linspace(0, 1, 23)], .0028, 'gold', 5, tint=GOLD)
    k.tube([(np.sin(t) * .135, -.212 - .012 * abs(np.sin(t)), .985 - np.cos(t) * .105) for t in np.linspace(-2.45, 2.45, 27)], [.004 + .011 * np.cos(t / 2.45 * PI / 2) for t in np.linspace(-1, 1, 27) * 2.45], 'gold', 8, tint=GOLD, **NC); disc(k, (0, -.214, .884), (0, -1, .1), .022, .008, 'gold', 16, tint='#ffe07a')
@item(216, 'helm_space', 'MOON HELMET', HEAD, LEGEND, 'SPACE', covers=('Ears',), hat=True)
def _(p):
    k = p.on('Head'); s = Sculpt().ell((0, .012, .800), (.262, .258, .250), .001); s.ell((0, -.20, .795), (.178, .20, .130), .012, carve=True); s.ell((0, .010, .790), (.232, .230, .222), .010, carve=True); s.box((0, .0, .56), (.3, .3, .07), .01, .01, None, carve=True); blob(k, 'spacehelm', s, (-.29, -.27, .60), (.29, .30, 1.07), .0125, 1500, 'plain', tint='#f2f4f7'); ring(k, [(np.sin(t) * .182, -.198 - .036 * np.cos(np.sin(t) * 1.1) + .050 * abs(np.sin(t)), .795 + np.cos(t) * .136) for t in np.linspace(0, TAU, 33)], .010, 'gold', 7, tint='#e0ad3a'); lathe(k, [(.200, .636), (.222, .640), (.222, .664), (.200, .668)], 'steel', 32, c=(0, .012), tint=STEEL)
    for x in (-1, 1): disc(k, (x * .262, .012, .800), (x, 0, 0), .050, .024, 'plain', 18, tint=RED); disc(k, (x * .276, .012, .800), (x, 0, 0), .030, .010, 'plain', 14, tint='#2f3a44')
    k.tube([(.262, .02, .85), (.285, .02, .95), (.285, .02, 1.02)], .004, 'steel', 6, tint=STEEL, **NC); ball(k, (.285, .02, 1.03), .012, 'plain', (9, 6), tint=RED, emit=2.); k.box((0, -.10, 1.040), (.07, .05, .026), 'plain', R=rot(rx=-24), tint='#2f3a44', bevel=.006, **NC); disc(k, (0, -.130, 1.030), (0, -1, .1), .016, .008, 'plain', 12, tint='#fff6d0', emit=3.)
@item(217, 'helm_diver', 'BRASS DIVER', HEAD, LEGEND, 'LAKE', covers=('Ears',), need='FromDeep:100', hat=True)
def _(p):
    k = p.on('Head'); s = Sculpt().ell((0, .010, .800), (.256, .252, .246), .001); s.ell((0, -.22, .790), (.130, .20, .118), .010, carve=True); s.ell((0, .010, .790), (.228, .226, .220), .010, carve=True); s.box((0, 0, .56), (.3, .3, .07), .01, .01, None, carve=True); blob(k, 'diver', s, (-.29, -.28, .60), (.29, .30, 1.07), .0125, 1500, 'gold', tint='#c98a3a'); lathe(k, [(.195, .628), (.232, .634), (.236, .660), (.200, .672)], 'gold', 32, c=(0, .010), tint='#a86a28')
    c = np.array([0, -.226, .790]); ring(k, circ(c, .132, (0, 1, 0), 29), .0140, 'gold', 8, tint='#e0a24a'); [ball(k, q, .010, 'gold', (7, 5), tint='#ffd88a') for q in circ(c - [0, .008, 0], .132, (0, 1, 0), 13)[:-1]]; [k.tube([c + [x, -.004 - .014 * (1 - (x / .12) ** 2), -np.sqrt(max(0, .125 ** 2 - x * x))], c + [x, -.030, 0], c + [x, -.004 - .014 * (1 - (x / .12) ** 2), np.sqrt(max(0, .125 ** 2 - x * x))]], .0048, 'gold', 6, tint='#c98a3a', **NC) for x in (-.045, .045)]
    for x in (-1, 1): disc(k, (x * .252, -.02, .820), (x, -.1, .1), .058, .020, 'gold', 18, tint='#a86a28'); disc(k, (x * .264, -.02, .821), (x, -.1, .1), .042, .006, 'plain', 16, tint='#1d3a44')
    k.tube([(0, .16, 1.00), (0, .22, 1.03), (.02, .28, 1.0), (.05, .32, .92)], .018, 'rubber', 9, tint=INK, **NC); disc(k, (0, .02, 1.050), (0, 0, 1), .030, .030, 'gold', 12, tint='#a86a28')
@item(218, 'hat_chef', "CHEF'S HAT", HEAD, UNCOMMON, 'KITCHEN', hat=True)
def _(p): k = p.on('Head'); lathe(k, [(.184, .846), (.186, .850), (.186, .915), (.182, .920)], 'fabric', 32, c=(0, .002), sq=(1, .98), tint=WHITE); s = Sculpt().ell((0, .004, 1.00), (.215, .210, .090), .02); [s.ell((np.sin(a) * .13, .004 - np.cos(a) * .13, 1.02), (.095, .095, .075), .035) for a in np.linspace(0, TAU, 7)[:-1]]; blob(k, 'chef', s, (-.27, -.27, .88), (.27, .28, 1.12), .014, 900, 'fabric', relief=lambda V, Nn: V + Nn * (.006 * np.sin(np.arctan2(V[:, 0], V[:, 1]) * 18) * np.clip((1.02 - V[:, 2]) / .08, 0, 1))[:, None], tint=WHITE)
@item(219, 'hat_party', 'PARTY CONE', HEAD, COMMON, 'PARTY', hat=True)
def _(p):
    k = p.on('Head'); c = np.array([.0, .004, .925]); lathe(k, [(.092, .925), (.090, .930), (.004, 1.150), (0, 1.152)], 'paper', 24, c=(0, .004), tint='#ff5ab0'); g = np.random.default_rng(5)
    for i in range(16): t, h = i * 2.4, .06 + .70 * i / 16; r = .092 * (1 - h) + .001; n = unit([np.sin(t), -np.cos(t), .38]); disc(k, [np.sin(t) * r, .004 - np.cos(t) * r, .925 + .225 * h], n, .010 * (1 - h * .4), .003, 'plain', 9, tint=(HAZ, SKY, WHITE, GREEN)[i % 4])
    pompom(k, (0, .004, 1.158), .022, HAZ); [k.tube(skull(z, .004, np.linspace(1.2, 1.35, 3)) if False else [(s * .090, -.02, .930), (s * .165, -.03, .86), (s * .172, -.05, .76), (s * .120, -.08, .665), (0, -.10, .640)], .0022, 'rubber', 4, tint=WHITE, **NC) for s in (-1, 1) for z in (0,)]
@item(220, 'hat_nightcap', 'NIGHTCAP', HEAD, UNCOMMON, 'WINTER', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.195, .836), (.212, .846), (.212, .876), (.196, .884)], 'wool', 32, c=(0, .002), sq=(1, .98), tint=WHITE); Q = curve([(0, .002, .87), (.01, .01, .97), (.05, .04, 1.05), (.13, .07, 1.06), (.215, .07, .97), (.255, .05, .85)], 17); R = np.interp(np.linspace(0, 1, 17), [0, .15, .45, .8, 1], [.186, .165, .095, .035, .012])
    for i in range(16): k.tube(Q[i:i + 2], R[i:i + 2], 'fabric', 18, caps=False, tint='#3f58c8' if i // 2 % 2 == 0 else SKY, **NC)
    pompom(k, Q[-1], .030, WHITE)
@item(221, 'hat_witch', "WITCH'S HAT", HEAD, RARE, 'SPOOKY', hat=True)
def _(p):
    k = p.on('Head'); bend = lambda R: R + np.stack([-.10 * np.clip((R[..., 2] - 1.0) / .28, 0, 1) ** 1.8, .06 * np.clip((R[..., 2] - .98) / .30, 0, 1) ** 1.4, -.07 * np.clip((R[..., 2] - 1.14) / .14, 0, 1) ** 2 + .014 * np.sin(np.arctan2(R[..., 1], R[..., 0]) * 2 + .6) * np.clip((np.hypot(R[..., 0], R[..., 1]) - .18) / .1, 0, 1)], -1)
    lathe(k, [(.300, .852), (.300, .846), (.22, .852), (.168, .856), (.155, .885), (.135, .95), (.108, 1.02), (.098, 1.035), (.080, 1.10), (.045, 1.19), (.012, 1.275), (0, 1.285)], 'fabric', 34, c=(0, .004), wob=bend, tint='#2c2338'); lathe(k, [(.166, .862), (.152, .902)], 'leather', 34, c=(0, .004), two=False, tint=PURPLE); c = np.array([0, -.160, .882]); ring(k, [c + [x, 0, z] for x, z in ((-.024, -.020), (.024, -.020), (.024, .020), (-.024, .020), (-.024, -.020))], .0052, 'gold', 6, tint=GOLD)
    k.tube([(.12, -.12, .87), (.14, -.15, .85)], .001, 'rope', 4, tint=WHITE, **NC); s = np.array([.205, -.150, .864]); ball(k, s, .013, 'plain', (9, 6), tint=INK); [k.tube([s, s + [np.cos(a) * .018, np.sin(a) * .018, .012], s + [np.cos(a) * .030, np.sin(a) * .030, -.008]], .0016, 'plain', 4, tint=INK, **NC) for a in np.arange(8) * PI / 4 + .2]; [ball(k, s + [x * .005, -.011, .004], .0025, 'plain', (6, 4), tint=RED, emit=1.5) for x in (-1, 1)]
@item(222, 'hat_jester', 'JESTER', HEAD, EPIC, 'PARTY', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.194, .838), (.200, .846), (.200, .872), (.192, .878)], 'fabric', 32, c=(0, .002), sq=(1, .98), tint=GOLD)
    for i, (a, c) in enumerate(((.55, RED), (-.55, PURPLE), (PI, GREEN))):
        h = p.on('Head', f'horn{i}', (np.sin(a) * .04, .002 - np.cos(a) * .04, .88)); d = np.array([np.sin(a), -np.cos(a), 0]); Q = curve([(0, 0, -.01), d * .03 + [0, 0, .07], d * .11 + [0, 0, .125], d * .20 + [0, 0, .095], d * .245 + [0, 0, .010]], 13); R = np.interp(np.linspace(0, 1, 13), [0, .3, .8, 1], [.150, .100, .036, .012]); h.tube(Q, R, 'fabric', 14, tint=c, **NC); ball(h, Q[-1] - [0, 0, .014], .020, 'gold', (10, 7), tint=GOLD); p.sway(f'horn{i}', (1, 0, 0) if i < 2 else (0, 1, 0), 2.1 + i * .3, 5)
@item(223, 'crown_ice', 'CROWN OF FROST', HEAD, EPIC, 'WINTER', need='FromIce:50')
def _(p):
    k = p.on('Head'); hoop(k, .172, .852, .012, 'crystal', '#a8e4ff', emit=.4); g = np.random.default_rng(9)
    for i in range(16): a = i * TAU / 16; d = np.array([np.sin(a), -np.cos(a), 0]); h = (.150, .075, .105, .070)[i % 4]; q = d * .170 + [0, .004, .850]; k.tube([q, q + d * .012 + [0, 0, h * .55], q + d * .030 + [0, 0, h]], [.015, .013, .0006], 'crystal', 5, tint=('#d8f4ff', '#8fd8ff')[i % 2], emit=.9, **NC)
@item(224, 'crown_flowers', 'FLOWER CROWN', HEAD, UNCOMMON, 'GARDEN')
def _(p):
    k = p.on('Head'); hoop(k, .176, .866, .008, 'rope', '#5a8a3a'); g = np.random.default_rng(4)
    for i in range(13):
        a = i * TAU / 13; d = np.array([np.sin(a), -np.cos(a), .35]); d = unit(d); c = d * [.186, .186, 0] + [0, .004, .872]; col = (PINK, WHITE, HAZ, '#c88af0', RED)[i % 5]; u = unit(np.cross([0, 0, 1], d)); w = np.cross(d, u); r = .021 if i % 2 == 0 else .016
        for j in range(5): b = j * TAU / 5 + i; e = u * np.cos(b) + w * np.sin(b); f = np.cross(d, e); card(k, [c + d * .004, c + e * r * .6 + f * r * .45 + d * .008, c + e * r * 1.25 + d * .004, c + e * r * .6 - f * r * .45 + d * .008], .002, 'plain', tint=col)
        ball(k, c + d * .008, r * .36, 'plain', (8, 5), tint=GOLD if col != HAZ else ORANGE); [card(k, [c - d * .004, c + s_ * u * .020 - w * .004, c + s_ * u * .034 - w * .012, c + s_ * u * .018 - w * .016], .0015, 'plain', tint=GREEN) for s_ in (-1, 1)]
@item(225, 'halo', 'HALO', HEAD, LEGEND, 'SKY')
def _(p): k = p.on('Head', 'halo', (0, .006, 1.055)); ring(k, circ((0, 0, 0), .135, (0, .06, 1), 37), .0110, 'gold', 9, tint='#ffe89a', emit=2.6); ring(k, circ((0, 0, 0), .118, (0, .06, 1), 37), .0028, 'gold', 5, tint=WHITE, emit=3.); p.sway('halo', (1, 0, 0), 1.6, 4)
@item(226, 'horns_devil', 'LITTLE HORNS', HEAD, UNCOMMON, 'SPOOKY')
def _(p): k = p.on('Head'); [k.tube(curve([(s * .078, -.062, .912), (s * .100, -.076, .965), (s * .098, -.084, 1.015), (s * .076, -.082, 1.050)], 11), np.interp(np.linspace(0, 1, 11), [0, .3, 1], [.026, .021, .001]), 'plain', 11, tint='#d8241c', emit=.25, **NC) for s in (-1, 1)]; [ring(k, circ((s * .083, -.065, .925), .0265, (s * .4, -.2, 1), 13), .004, 'leather', 5, tint=INK) for s in (-1, 1)]
@item(227, 'horn_unicorn', 'UNICORN', HEAD, EPIC, 'SKY')
def _(p):
    k = p.on('Head'); a, b = np.array([0, -.125, .925]), np.array([0, -.205, 1.115]); t = np.linspace(0, 1, 40); ax = unit(b - a); u = np.array([1., 0, 0]); w = np.cross(ax, u); k.tube([a, b], [.026, .001], 'plain', 14, tint='#fff0c8', emit=.35, **NC); k.tube(a + (b - a) * t[:, None] + (u * np.cos(t * 30)[:, None] + w * np.sin(t * 30)[:, None]) * (.0255 * (1 - t))[:, None], .0050 * (1 - t * .7), 'gold', 5, tint=GOLD, **NC)
    for s in (-1, 1): sheet(k, lambda u_, v: np.array([s * (.095 + .03 * v + .030 * (u_ - .5) * np.sin(PI * (v * .85 + .12))), -.055 + .02 * v + .012 * (2 * u_ - 1) ** 2, .935 + .105 * v]), 4, 6, 'wool', tint=WHITE, th=.007); sheet(k, lambda u_, v: np.array([s * (.097 + .03 * v + .018 * (u_ - .5) * np.sin(PI * (v * .85 + .12))), -.058 + .02 * v + .008 * (2 * u_ - 1) ** 2, .945 + .080 * v]), 3, 5, 'wool', tint=PINK, th=.002)
    for i, c in enumerate((PINK, HAZ, SKY, '#c88af0', '#8fe07a')): k.tube(curve([(.012 * (i - 2), -.06 + .02 * i, .965), (.020 * (i - 2), .02 + .03 * i, .990), (.026 * (i - 2), .11 + .02 * i, .95), (.030 * (i - 2), .165 + .01 * i, .87 - .02 * i)], 9), [.016] * 6 + [.012, .007, .002], 'feather', 8, tint=c, **NC)
@item(228, 'antlers', 'ANTLERS', HEAD, RARE, 'FOREST')
def _(p):
    k = p.on('Head'); ring(k, skull(.872, .004), .0055, 'leather', 6, tint=BROWN)
    for s in (-1, 1):
        M = curve([(s * .064, -.01, .925), (s * .120, .00, 1.010), (s * .185, .01, 1.070), (s * .205, -.01, 1.160), (s * .180, -.03, 1.235)], 13); k.tube(M, np.interp(np.linspace(0, 1, 13), [0, 1], [.018, .005]), 'planks', 9, tint='#c9a070', **NC)
        for i, d in ((3, (.02, -.085, .055)), (6, (.085, -.02, .050)), (9, (.075, -.03, .055))): k.tube(curve([M[i], M[i] + np.array(d) * [s, 1, 1] * .6, M[i] + np.array(d) * [s, 1, 1] + [0, 0, .035]], 6), [.011, .010, .009, .007, .005, .002], 'planks', 7, tint='#c9a070', **NC)
@item(229, 'ears_bunny', 'BUNNY EARS', HEAD, UNCOMMON, 'ANIMALS')
def _(p):
    k = p.on('Head'); ring(k, [(np.sin(t) * .165, -.004, .826 + np.cos(t) * .1425) for t in np.linspace(-1.35, 1.35, 21)], .0070, 'plain', 7, tint=PINK)
    for s, nm in ((1, 'ear_l'), (-1, 'ear_r')): h = p.on('Head', nm, (s * .062, -.010, .960)); f = lambda u, v, w=1., d=0.: np.array([s * .030 * v + (u - .5) * .085 * w * np.sin(PI * np.clip(v * .86 + .13, 0, 1)) ** .8, -.010 * (1 - (2 * u - 1) ** 2) + .05 * v * v + d, .245 * v]); sheet(h, f, 5, 9, 'wool', tint=WHITE, th=.010); sheet(h, lambda u, v: f(u, .08 + v * .82, .58, -.007), 3, 8, 'wool', tint=PINK, th=.002); p.sway(nm, (1, 0, 0), 1.9 + .3 * s, 7)
@item(230, 'ears_cat', 'CAT EARS', HEAD, COMMON, 'ANIMALS')
def _(p):
    k = p.on('Head'); ring(k, [(np.sin(t) * .165, -.004, .826 + np.cos(t) * .1425) for t in np.linspace(-1.35, 1.35, 21)], .0060, 'plain', 7, tint=INK)
    for s in (-1, 1): f = lambda u, v, w=1., d=0.: np.array([s * (.098 + .012 * v) + (u - .5) * .100 * w * (1 - v) ** .85, -.012 - .022 * (1 - (2 * u - 1) ** 2) * (1 - v) + d + .012 * v, .938 - .020 * abs(u - .5) * (1 - v) + .088 * v]); sheet(k, f, 6, 6, 'wool', tint=INK, th=.008); sheet(k, lambda u, v: f(u, .06 + v * .74, .62, -.007), 4, 5, 'wool', tint=PINK, th=.002)
@item(231, 'hat_frog', 'FROG HAT', HEAD, RARE, 'ANIMALS', hat=True)
def _(p):
    k = p.on('Head'); dome(k, 'wool', '#6abf4a', g=.010, n=6, top=.138, th=.007, h0=-.05); [(ball(k, (s * .090, -.070, .968), .050, 'wool', (14, 10), tint='#6abf4a'), eyeball(k, (s * .092, -.100, .980), (s * .15, -1, .25), .033)) for s in (-1, 1)]; k.tube([(np.sin(t) * .15, .002 - np.cos(t) * .197, .866 + .022 * np.sin(t) ** 2) for t in np.linspace(-.75, .75, 15)], .0050, 'plain', 6, tint='#2f6a24', **NC); [disc(k, (s * .115, -.158, .872), (s * .6, -1, .1), .017, .004, 'plain', 12, tint=PINK) for s in (-1, 1)]
@item(232, 'hat_shark', 'SHARK ATTACK', HEAD, EPIC, 'LAKE', need='FromSea:25', hat=True)
def _(p):
    k = p.on('Head'); s = Sculpt().ell((0, .055, .935), (.200, .285, .120), .02); s.ell((0, -.14, .945), (.135, .130, .075), .05); s.ell((0, .004, .815), (.196, .205, .150), .015, carve=True); s.box((0, -.10, .80), (.3, .26, .072), .02, .02, None, carve=True); blob(k, 'sharkhat', s, (-.24, -.30, .78), (.24, .40, 1.08), .0135, 1400, 'plain', relief=None, tint='#7d93a6')
    k.poly([(.004, .02, 1.035), (.004, .16, 1.030), (.004, .175, 1.150)], 'plain', thick=.014, tint='#7d93a6', **NC); [k.poly([(0, .30, .945 + s_ * .02), (0, .36, .945 + s_ * .02), (0, .43, .945 + s_ * .115)][::s_], 'plain', thick=.014, tint='#7d93a6', **NC) for s_ in (-1, 1)]; [eyeball(k, (x * .150, -.110, .962), (x, -.5, .2), .019) for x in (-1, 1)]
    for t in np.linspace(-1.15, 1.15, 13): q = np.array([np.sin(t) * .148, -.075 - np.cos(t) * .150, .874]); d = unit([np.sin(t), -np.cos(t), 0]); sd = np.array([-d[1], d[0], 0]); k.poly([q + sd * .013, q - sd * .013, q - d * .006 - [0, 0, .030]], 'plain', thick=.006, tint=WHITE, **NC)
@item(233, 'hat_duck', 'EMERGENCY DUCK', HEAD, RARE, 'ANIMALS')
def _(p): k = p.on('Head'); s = Sculpt().ell((0, .02, 1.000), (.075, .098, .058), .01); s.ell((0, .100, 1.030), (.028, .036, .022), .03, rot(rx=35)); s.ell((0, -.052, 1.082), (.048, .048, .046), .018); blob(k, 'duckhat', s, (-.1, -.13, .92), (.1, .16, 1.15), .0085, 760, 'plain', tint=GOLD); s = Sculpt().ell((0, -.106, 1.074), (.024, .026, .009), .006); blob(k, 'duckbill', s, (-.05, -.15, 1.05), (.05, -.07, 1.10), .005, 120, 'plain', tint=ORANGE); [ball(k, (x * .028, -.088, 1.094), .0085, 'plain', (9, 6), tint=INK) for x in (-1, 1)]; [sheet(k, lambda u, v: np.array([x * (.074 + .010 * np.sin(PI * v)), -.03 + .10 * v, 1.010 + (u - .5) * .045 * np.sin(PI * np.clip(.2 + v * .7, 0, 1)) + .02 * v]), 3, 6, 'feather', tint='#f0b51e', th=.005) for x in (-1, 1)]
@item(234, 'hat_octopus', 'HUG FROM BELOW', HEAD, EPIC, 'LAKE', hat=True)
def _(p):
    k = p.on('Head'); s = Sculpt().ell((0, .030, .985), (.150, .155, .115), .02); s.ell((0, -.01, .905), (.185, .180, .050), .04); blob(k, 'octohat', s, (-.22, -.22, .84), (.22, .24, 1.13), .013, 900, 'plain', relief=lambda V, Nn: V + Nn * (.004 * N.fbm(V, 6., 2, 5))[:, None], tint='#e8576a'); [eyeball(k, (x * .066, -.110, .985), (x * .3, -1, .1), .032, '#2a1f4a', '#fff0d8') for x in (-1, 1)]
    for i in range(8): a = .40 + i * (TAU - .8) / 7; d = np.array([np.sin(a), -np.cos(a), 0]); e = np.array([-d[1], d[0], 0]) * (1 if i % 2 else -1); Q = curve([d * .165 + [0, .002, .895], d * .208 + [0, .002, .850], d * .212 + e * .010 + [0, .002, .770], d * .205 + e * .045 + [0, .002, .715], d * .225 + e * .070 + [0, .002, .735]], 13); k.tube(Q, np.interp(np.linspace(0, 1, 13), [0, 1], [.027, .006]), 'plain', 8, tint='#e8576a', **NC); [disc(k, Q[j] + d * np.interp(j / 12, [0, 1], [.026, .006]), d, .007 * (1 - j / 16), .003, 'plain', 8, tint='#ffd0c8') for j in (3, 5, 7, 9)]
@item(235, 'hat_mushroom', 'TOADSTOOL', HEAD, UNCOMMON, 'FOREST', hat=True)
def _(p): k = p.on('Head'); lathe(k, [(.150, .858), (.230, .850), (.258, .868), (.250, .915), (.205, .975), (.135, 1.015), (.06, 1.030), (0, 1.032)], 'plain', 34, c=(0, .004), tint='#e23a26'); lathe(k, [(.232, .8505), (.150, .8585), (.10, .870)], 'plain', 34, c=(0, .004), two=False, tint='#fff0d8'); [disc(k, (np.sin(a) * r, .004 - np.cos(a) * r, z), (np.sin(a) * n_, -np.cos(a) * n_, 1 - n_ * .6), s, .007, 'plain', 14, tint=WHITE) for a, r, z, n_, s in ((.2, .222, .957, .8, .034), (1.4, .212, .966, .8, .026), (2.5, .226, .951, .8, .036), (3.7, .210, .969, .8, .028), (4.9, .226, .952, .8, .032), (.9, .110, 1.022, .35, .030), (3.1, .100, 1.025, .3, .026), (5.5, .118, 1.019, .35, .024))]
@item(236, 'head_pumpkin', 'JACK', HEAD, EPIC, 'SPOOKY', covers=('Eyes', 'Mask', 'Ears'), hat=True)
def _(p):
    k = p.on('Head'); s = Sculpt().ell((0, .002, .805), (.262, .255, .222), .001); s.ell((0, .010, .790), (.232, .226, .205), .010, carve=True); [s.box((x * .088, -.24, .850), (.040, .10, .030), .012, .008, rot(ry=x * 24), carve=True) for x in (-1, 1)]; s.box((0, -.24, .735), (.115, .10, .026), .012, .008, None, carve=True); s.box((0, -.24, .797), (.018, .10, .016), .006, .006, None, carve=True); s.box((0, 0, .575), (.3, .3, .06), .01, .01, None, carve=True)
    blob(k, 'jack', s, (-.29, -.29, .60), (.29, .29, 1.05), .0115, 2200, 'plain', relief=lambda V, Nn: V * np.stack([1 + .045 * (np.abs(np.sin(np.arctan2(V[:, 0], V[:, 1]) * 6)) - .6)] * 2 + [np.ones(len(V))], 1), tint='#ef7d1e'); k.tube(curve([(0, .0, 1.012), (.006, .004, 1.050), (.035, .010, 1.085)], 7), [.034, .026, .021, .019, .018, .020, .024], 'planks', 9, tint='#6a8a3a', **NC); [k.poly([(x - .012, -.246 + .02, .762), (x + .012, -.246 + .02, .762), (x + .012, -.246 + .02, .742), (x - .012, -.246 + .02, .742)], 'plain', thick=.012, tint='#ef7d1e', **NC) for x in (-.05, .05)]
@item(237, 'head_tv', 'TV HEAD', HEAD, LEGEND, 'ROBOT', covers=('Eyes', 'Mask', 'Ears'), hat=True)
def _(p):
    k = p.on('Head'); q = dict(collide=False); [k.box((x * .232, .010, .800), (.030, .40, .40), 'plain', tint='#3f8a80', bevel=.010, **q) for x in (-1, 1)]; k.box((0, .010, 1.000), (.49, .40, .034), 'plain', tint='#3f8a80', bevel=.012, **q); k.box((0, .200, .800), (.47, .030, .40), 'plain', tint='#2f6a62', bevel=.008, **q); k.box((0, .10, .604), (.47, .22, .024), 'plain', tint='#2f6a62', bevel=.006, **q)
    for (x, z, w, h) in ((0, .965, .47, .05), (0, .630, .47, .05), (-.205, .80, .06, .34), (.180, .80, .11, .34)): k.box((x, -.196, z), (w, .026, h), 'plain', tint='#e9ddc6', bevel=.008, **q)
    [disc(k, (.182, -.215, z), (0, -1, 0), .022, .014, 'plain', 16, tint=INK) for z in (.90, .84)]; [k.box((.182, -.212, .765 - i * .014), (.050, .004, .006), 'plain', tint=INK, **q) for i in range(7)]; disc(k, (.182, -.213, .660), (0, -1, 0), .007, .006, 'plain', 9, tint=RED, emit=2.5)
    [k.tube([(0, .02, 1.015), (s * .13, .02, 1.17)], .0040, 'steel', 6, tint=STEEL, **q) for s in (-1, 1)]; [ball(k, (s * .13, .02, 1.17), .010, 'steel', (8, 6), tint=STEEL) for s in (-1, 1)]; ball(k, (0, .02, 1.015), .030, 'plain', (12, 8), sq=(1, 1, .6), tint=INK)
@item(238, 'hat_cone', 'TRAFFIC CONE', HEAD, COMMON, 'STREET')
def _(p): k = p.on('Head'); q = dict(c=(0, .004)); k.box((0, .004, .930), (.27, .27, .022), 'rubber', R=rot(rz=12), tint=ORANGE, bevel=.008, **NC); lathe(k, [(.108, .940), (.104, .946), (.080, 1.02)], 'rubber', 26, two=False, tint=ORANGE, **q); lathe(k, [(.080, 1.02), (.058, 1.088)], 'plain', 26, two=False, tint=WHITE, **q); lathe(k, [(.058, 1.088), (.024, 1.195), (.018, 1.200), (.016, 1.19)], 'rubber', 26, two=False, tint=ORANGE, **q)
@item(239, 'hat_plunger', 'PLUMBING ACCIDENT', HEAD, COMMON, 'STREET')
def _(p): k = p.on('Head'); lathe(k, [(.108, .948), (.112, .944), (.104, .975), (.078, 1.005), (.040, 1.020), (.026, 1.035), (0, 1.038)], 'rubber', 24, c=(0, .004), tint='#c23a2a'); k.tube([(0, .004, 1.03), (.012, .010, 1.28)], [.012, .013], 'planks', 9, tint='#e0b27a', **NC); ball(k, (.012, .010, 1.285), .0145, 'planks', (9, 6), tint='#e0b27a')
@item(240, 'hat_cake', 'BIRTHDAY CAKE', HEAD, RARE, 'PARTY')
def _(p):
    k = p.on('Head'); q = dict(c=(0, .004)); lathe(k, [(.165, .938), (.168, .942), (.168, .952), (0, .952)], 'paper', 28, tint=WHITE, **q); lathe(k, [(.140, .952), (.142, .956), (.142, 1.020), (.134, 1.028), (0, 1.028)], 'plain', 28, two=False, tint='#f7b0cc', **q); lathe(k, [(.095, 1.028), (.096, 1.080), (.088, 1.088), (0, 1.088)], 'plain', 26, two=False, tint=WHITE, **q)
    [k.tube([(np.sin(a) * .143, .004 - np.cos(a) * .143, 1.026), (np.sin(a) * .146, .004 - np.cos(a) * .146, 1.020 - (.018, .034, .024)[i % 3])], [.012, .010], 'plain', 7, tint=WHITE, **NC) for i, a in enumerate(np.linspace(0, TAU, 19)[:-1])]; [ball(k, (np.sin(a) * .118, .004 - np.cos(a) * .118, 1.034), .013, 'plain', (9, 6), tint=RED) for a in np.linspace(0, TAU, 9)[:-1]]
    for i, a in enumerate(np.linspace(0, TAU, 6)[:-1]): c = np.array([np.sin(a) * .058, .004 - np.cos(a) * .058, 1.088]); k.tube([c, c + [0, 0, .055]], .0052, 'plain', 7, tint=(SKY, HAZ, GREEN, PINK, ORANGE)[i], **NC); k.tube([c + [0, 0, .058], c + [0, 0, .070], c + [0, 0, .090]], [.004, .0085, .001], 'plain', 7, tint='#ffc040', emit=4., **NC)
@item(241, 'hat_ufo', 'LOST TOURISTS', HEAD, LEGEND, 'SPACE')
def _(p):
    k = p.on('Head', 'ufo', (0, .004, 1.115)); lathe(k, [(.05, -.032), (.10, -.026), (.182, .0), (.186, .006), (.150, .020), (.085, .032), (0, .034)], 'steel', 32, two=False, tint='#aebcc8'); lathe(k, [(.080, .030), (.074, .062), (.050, .088), (.02, .098), (0, .099)], 'crystal', 22, two=False, tint='#a8f0e0', emit=.5); [ball(k, (np.sin(a) * .168, -np.cos(a) * .168, .004), .012, 'plain', (8, 5), tint=(RED, HAZ, GREEN, SKY)[i % 4], emit=3.) for i, a in enumerate(np.linspace(0, TAU, 13)[:-1])]; disc(k, (0, 0, -.034), (0, 0, -1), .045, .006, 'plain', 18, tint='#c8fff0', emit=3.); p.spin('ufo', (0, 0, 1), 55)
@item(242, 'hat_cloud', 'BAD MOOD', HEAD, EPIC, 'SKY')
def _(p):
    k = p.on('Head', 'cloud', (0, .004, 1.11)); s = Sculpt(); [s.ell(c, r, .035) for c, r in (((0, 0, 0), (.115, .085, .052)), ((.085, .01, -.004), (.070, .060, .042)), ((-.085, -.01, -.006), (.075, .062, .042)), ((.030, -.02, .038), (.066, .058, .046)), ((-.040, .02, .032), (.058, .054, .042)))]; blob(k, 'cloudhat', s, (-.19, -.12, -.08), (.19, .12, .12), .011, 700, 'wool', tint='#8a95a6')
    bolt = [(-.012, .0), (.016, .0), (.004, -.040), (.024, -.040), (-.014, -.105), (-.004, -.056), (-.022, -.056)]; card(k, [(x + .02, -.03, z - .040) for x, z in bolt], .010, 'plain', tint=HAZ, emit=3.); [k.tube([(x, y, -.055), (x, y, -.085)], [.0010, .0050], 'crystal', 6, tint=SKY, **NC) for x, y in ((-.08, .02), (-.04, -.04), (.09, .0), (.06, .04))]; p.sway('cloud', (0, 1, 0), 1.2, 4)
@item(243, 'hat_nest', 'FAMILY HOME', HEAD, RARE, 'FOREST')
def _(p):
    k = p.on('Head'); g = np.random.default_rng(8)
    for i in range(46): a = g.uniform(0, TAU); r = g.uniform(.095, .135); z = .945 + g.uniform(0, .045); b = a + g.uniform(.5, 1.1); q = lambda t, dz=0.: np.array([np.sin(t) * r, .004 - np.cos(t) * r, z + dz]); k.tube([q(a), q((a + b) / 2, .006) * [1.06, 1.06, 1], q(b, g.uniform(-.01, .015))], .0036, 'rope', 4, tint=('#a8743f', '#8a5f38', '#c49a5a')[i % 3], **NC)
    lathe(k, [(.10, .955), (.06, .946), (0, .944)], 'rope', 18, c=(0, .004), tint='#a8743f'); [ball(k, (x, y, .978), .026, 'plain', (12, 8), sq=(.82, .82, 1.1), tint='#9fe0e0') for x, y in ((-.030, .030), (.032, .020))]; s = Sculpt().ell((0, -.035, .995), (.034, .036, .038), .01); s.ell((0, -.045, 1.032), (.026, .026, .025), .012); blob(k, 'chick', s, (-.05, -.09, .94), (.05, .02, 1.07), .0062, 300, 'wool', tint=GOLD); k.tube([(0, -.070, 1.030), (0, -.088, 1.026)], [.007, .001], 'plain', 6, tint=ORANGE, **NC); [ball(k, (x * .013, -.066, 1.040), .0042, 'plain', (7, 5), tint=INK) for x in (-1, 1)]
@item(244, 'hair_mohawk', 'MOHAWK', HEAD, UNCOMMON, 'STREET')
def _(p):
    k = p.on('Head')
    for i in range(11): a = -1.05 + i * .235; c = np.array([0, .002 + np.sin(a) * .165, .830 + np.cos(a) * .135]); d = unit([0, np.sin(a) * .9, np.cos(a)]); h = .125 * (1 - .35 * abs(i - 4) / 6); k.tube([c - d * .02, c + d * h * .55, c + d * h + [0, .012, 0]], [.026, .018, .001], 'feather', 7, tint=('#ff3ab0', '#ff6ac8')[i % 2], **NC)
@item(245, 'hair_afro', 'AFRO', HEAD, UNCOMMON, 'DISCO', hat=True)
def _(p): k = p.on('Head'); s = Sculpt().ell((0, .045, .905), (.262, .235, .215), .01); s.ell((0, -.17, .800), (.170, .120, .115), .03, carve=True); s.ell((0, .010, .80), (.150, .140, .130), .02, carve=True); blob(k, 'afro', s, (-.32, -.24, .66), (.32, .33, 1.17), .0165, 1300, 'wool', relief=lambda V, Nn: V + Nn * (.016 * np.abs(N.fbm(V, 7., 3, 21)))[:, None], tint='#2b1d16'); k.box((.17, -.06, 1.05), (.012, .060, .030), 'plain', R=rot(rx=-20, ry=30), tint=RED, bevel=.003, **NC); [k.tube([(.165 - .02, -.085 + i * .010, 1.035), (.150 - .02, -.085 + i * .010, 1.000)], .0018, 'plain', 4, tint=RED, **NC) for i in range(6)]
@item(246, 'hair_ponytail', 'PONYTAIL', HEAD, UNCOMMON, 'STREET', hat=True)
def _(p):
    k = p.on('Head'); dome(k, 'feather', '#e8b44a', h0=.12, g=.004, n=10, top=.138, th=.006, seams='#c8902a'); [k.tube(curve([(s * .06, -.165, .925), (s * .14, -.140, .895), (s * .186, -.07, .83), (s * .190, -.05, .74)], 9), [.014, .016, .017, .017, .016, .014, .011, .007, .002], 'feather', 8, tint='#e8b44a', **NC) for s in (-1, 1)]; ring(k, circ((0, .155, .925), .034, (0, 1, .5), 17), .010, 'fabric', 7, tint=RED)
    h = p.on('Head', 'tail', (0, .165, .930)); [h.tube(curve([(0, 0, 0), (x * .3, .08, .035), (x, .15, -.03), (x * 1.1, .165, -.15), (x * .5, .145, -.26)], 13), np.interp(np.linspace(0, 1, 13), [0, .25, .7, 1], [.020, .032, .026, .002]), 'feather', 9, tint=c, **NC) for x, c in ((-.022, '#e8b44a'), (.022, '#f3c868'), (0, '#d89c34'))]; p.sway('tail', (1, 0, 0), 2.0, 7)
@item(247, 'hair_hero', 'HERO HAIR', HEAD, EPIC, 'MANGA', hat=True)
def _(p):
    k = p.on('Head'); dome(k, 'feather', '#ffd23a', h0=.10, g=.003, n=6, top=.135, th=.005); g = np.random.default_rng(2)
    for a, h, l in [(0, 1.1, .20), (.5, 1., .22), (-.5, 1., .22), (.25, .6, .15), (-.25, .6, .15), (1.1, .9, .22), (-1.1, .9, .22), (1.7, .7, .19), (-1.7, .7, .19), (2.4, .8, .20), (-2.4, .8, .20), (PI, .6, .19), (PI, 1.2, .24), (.9, .3, .12), (-.9, .3, .12)]: d = np.array([np.sin(a) * np.cos(h), -np.cos(a) * np.cos(h), np.sin(h)]); c = np.array([0, .002, .832]) + d * [.170, .166, .118]; e = unit(d + [0, .10, .55]); k.tube([c, c + e * l * .5, c + e * l], [.046, .032, .001], 'feather', 6, tint=('#ffd23a', '#ffe36a')[int(abs(a) * 10) % 2], emit=.15, **NC)
@item(248, 'band_ninja', 'NINJA BAND', HEAD, COMMON, 'SAMURAI')
def _(p):
    k = p.on('Head'); band(k, .848, .042, .008, 'fabric', '#2f3a5a', th=.005); k.box((0, -.172, .872), (.110, .010, .038), 'steel', tint='#c3ccd4', bevel=.004, **NC); APE(k, (0, -.178, .872), (0, -1, 0), .015, '#5a6672', '#c3ccd4'); ball(k, (0, .172, .868), .020, 'fabric', (10, 7), sq=(1.2, .7, .9), tint='#2f3a5a')
    for s, nm in ((1, 'tie_l'), (-1, 'tie_r')): h = p.on('Head', nm, (s * .008, .178, .866)); sheet(h, lambda u, v: np.array([s * (.02 + .07 * v) + (u - .5) * .034, .05 * v + .012 * np.sin(v * 7 + s), -.21 * v]), 2, 8, 'fabric', tint='#2f3a5a', th=.004); p.sway(nm, (1, 0, 0), 2.6 + .4 * s, 9)
@item(249, 'band_sweat', 'WARM-UP BAND', HEAD, COMMON, 'SPORT')
def _(p): k = p.on('Head'); [band(k, .846 + i * .016, .0165, .011, 'wool', c, th=.007) for i, c in enumerate((WHITE, RED, WHITE))]
@item(250, 'hat_pineapple', 'PINEAPPLE', HEAD, RARE, 'KITCHEN', hat=True)
def _(p):
    k = p.on('Head'); lathe(k, [(.170, .850), (.190, .880), (.196, .950), (.180, 1.03), (.140, 1.09), (.07, 1.115), (0, 1.12)], 'plain', 28, c=(0, .004), tint='#f0b52a')
    for j in range(6): z = .885 + j * .036; r = np.interp(z, [.85, .88, .95, 1.03, 1.09], [.170, .190, .196, .180, .140]); [k.tube([(np.sin(a) * r, .004 - np.cos(a) * r, z), (np.sin(a) * (r + .016), .004 - np.cos(a) * (r + .016), z + .004)], [.012, .001], 'plain', 5, tint='#b8781a', **NC) for a in np.linspace(0, TAU, 15)[:-1] + (j % 2) * TAU / 28]
    for j, (n, l, o) in enumerate(((9, .17, .95), (7, .20, .55), (5, .22, .2))): [sheet(k, lambda u, v, a=a: (lambda d, e: np.array([0, .004, 1.105]) + d * (.020 + .105 * o * v ** 1.3) + e * (u - .5) * .036 * np.sin(PI * np.clip(v * .8 + .2, 0, 1)) + np.array([0, 0, l * v * (1 - .25 * o * v)]))(np.array([np.sin(a), -np.cos(a), 0]), np.array([np.cos(a), np.sin(a), 0])), 2, 5, 'plain', tint=('#3f8a3a', '#57a84a', '#6fbf5a')[j], th=.003) for a in np.linspace(0, TAU, n + 1)[:-1] + j * .3]
@item(251, 'hat_burger', 'BURGER TIME', HEAD, RARE, 'KITCHEN', hat=True)
def _(p):
    k = p.on('Head'); q = dict(c=(0, .004)); lathe(k, [(.196, .848), (.214, .858), (.214, .884), (.200, .894), (0, .894)], 'plain', 32, two=False, tint='#d98f3e', **q); lathe(k, [(.20, .894), (.222, .900), (.222, .926), (.20, .932), (0, .932)], 'plain', 32, two=False, tint='#6a3a20', **q); card(k, [(x * .215, .004 + y * .215, .936) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], .006, 'plain', tint='#ffb52a'); lathe(k, [(.185, .960), (.212, .962), (.214, .975), (.190, 1.025), (.13, 1.062), (.06, 1.075), (0, 1.077)], 'plain', 32, two=False, tint='#e09a48', **q)
    ring(k, [(np.sin(t) * (.218 + .010 * np.sin(t * 9)), .004 - np.cos(t) * (.218 + .010 * np.sin(t * 9)), .948 + .008 * np.sin(t * 13)) for t in np.linspace(0, TAU, 61)], .011, 'plain', 6, tint='#7fc84a'); lathe(k, [(.195, .944), (.198, .958), (0, .960)], 'plain', 26, two=False, tint='#e2422f', **q); [ball(k, (np.sin(a) * r, .004 - np.cos(a) * r, 1.079 - r * r * 1.75), .0062, 'plain', (6, 4), sq=(1, .7, .7), tint='#fff0c8') for a, r in [(i * 2.4, .015 + .024 * np.sqrt(i)) for i in range(28)]]

# ---- earned in the training yard ------------------------------------------------------------------------------------
@item(252, 'cap_graduate', 'TOP OF THE CLASS', HEAD, RARE, 'YARD', need='BellsKnown:8', hat=True)
def _(p):
    """A mortar board. The tassel swings."""
    k = p.on('Head'); c = '#232936'; lathe(k, [(.190, .846), (.194, .852), (.188, .925), (.176, .948), (0, .952)], 'fabric', 32, tint=c); hoop(k, .1935, .856, .0050, 'gold', '#e0ad3a'); k.box((0, .004, .962), (.385, .385, .016), 'fabric', R=rot(rz=45), tint=c, bevel=.005, **NC); q = [np.array([.268 * np.cos(a), .004 + .268 * np.sin(a), .9705]) for a in np.arange(5) * PI / 2]; k.tube(q, .0036, 'gold', 5, tint='#e0ad3a', caps=False, **NC); disc(k, (0, .004, .973), (0, 0, 1), .017, .010, 'gold', 14, tint='#e0ad3a')
    t = p.on('Head', 'tassel', (.150, -.110, .974)); k.tube([(0, .004, .977), (.075, -.054, .977), (.150, -.110, .976)], .0042, 'rope', 6, tint=HAZ, **NC); t.tube([(0, 0, .002), (.006, -.005, -.034), (.006, -.005, -.089)], .0042, 'rope', 6, tint=HAZ, **NC); lathe(t, [(.007, -.088), (.013, -.092), (.011, -.106), (.009, -.114), (.019, -.174), (0, -.174)], 'rope', 12, c=(.006, -.005), tint=HAZ); p.sway('tassel', (1, .4, 0), 2.1, 14)
@item(253, 'crown_laurel', 'CHAMPION', HEAD, LEGEND, 'YARD', need='GoldMedals:4')
def _(p):
    """Golden laurels, two branches that meet at the back."""
    k = p.on('Head')
    for s in (-1, 1):
        B = lambda a: np.array([s * np.sin(a) * .190, -np.cos(a) * .192 + .004, .850 + .026 * np.sin(a * .5 + .2)]); k.tube([B(a) for a in np.linspace(.30, PI - .04, 15)], np.linspace(.0030, .0058, 15), 'gold', 6, tint='#d99f2a', **NC)
        for i in range(12):
            a = .36 + i * .225; c = B(a); d = unit(B(a - .1) - c); o = unit(c * [1, 1, 0] - [0, .004, 0]); L = .058 + .012 * np.sin(i * .5)
            for g in (-1, 1): t = unit(d + g * np.array([0, 0, .62]) + o * .42); w = unit(np.cross(t, o)); sheet(k, lambda u, v, c=c, t=t, w=w, o=o: c + t * L * u + w * (v - .5) * .030 * np.sin(PI * min(1, u * .94 + .06)) ** .8 + o * (.006 + .010 * np.sin(PI * u) + .006 * abs(2 * v - 1)), 5, 2, 'gold', tint='#ffce4a' if (i + g) % 3 else '#f0b233', th=.0024)
    for i, a in enumerate((-.10, .10, 0.)): ball(k, (np.sin(a) * .012 + (i - 1) * .016, .200, .878 + .008 * (i == 1)), .0085, 'plain', (8, 6), tint=RED)
@item(254, 'helm_winged', 'WINGED HELMET', HEAD, EPIC, 'YARD', need='Runs:25', hat=True)
def _(p):
    """A messenger's helmet. The wings beat a little."""
    k = p.on('Head'); lathe(k, [(.222, .842), (.228, .848), (.222, .856), (.200, .862), (.190, .905), (.160, .960), (.105, .995), (.04, 1.008), (0, 1.009)], 'gold', 34, tint='#f0b83a'); hoop(k, .2015, .866, .0062, 'gold', '#ffd873'); disc(k, (0, -.196, .905), (0, -1, .35), .022, .010, 'gold', 16, tint='#ffd873')
    for s in (-1, 1):
        w = p.on('Head', 'wing' + 'LR'[s > 0], (s * .188, .010, .900)); disc(w, (s * .006, 0, 0), (s, 0, .2), .026, .014, 'gold', 14, tint='#ffd873')
        for i in range(8): e = .10 + i * .185; L = .30 - .020 * i; b = np.array([s * (.008 + .003 * i), .030 - .006 * i, -.010 + .009 * i]); d = unit(np.array([s * (.42 + .05 * i), np.cos(e) * .90, np.sin(e) * 1.05])); u_ = unit(np.cross(d, [s, -.25, .0])); n = unit(np.cross(d, u_)); sheet(w, lambda u, v, d=d, n=n, u_=u_, L=L, i=i, b=b: b + d * L * u + u_ * (v - .5) * .078 * np.sin(PI * min(1, .10 + u * .88)) ** .62 + n * (.020 * np.sin(PI * u) + .004 * i), 7, 2, 'feather', tint=WHITE if i % 2 else '#e6efff', th=.0040)
        p.sway('wing' + 'LR'[s > 0], (0, 0, s), 2.6, 10)
