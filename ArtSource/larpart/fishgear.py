"""Tackle: rods, reels, bobbers, bait, boxes, the market's scale and the LarpBuck. A rod points along -Y with the paw at the origin."""
from . import paths
import sys, numpy as np
from . import gameprops as GP, cosmetics as C_, nature as N
from .gameprops import root, disc, ball, ring, lathe, sheet, blob, tape, card, bolt, TEAL, BONE, HAZ, RED, INK, STEEL
from .kit import rot, unit
from .sdf import Sculpt
G = {}; NC = dict(collide=False)
def prop(key):
    def d(f): G[key] = (f, {}); return f
    return d
CORK, GOLD = '#c99a62', '#ffcf3a'
def shift(k, by):
    """Moving parts are drawn where they belong and then moved so that they turn about their pivot."""
    for q in k.p: q['P'] = q['P'] - np.array(by, float)
def circle(c, r, n, m=17, a0=0.): n = unit(n); u = unit(np.cross(n, [0, 0, 1] if abs(n[2]) < .9 else [1, 0, 0])); w = np.cross(n, u); return [np.array(c, float) + (u * np.cos(a) + w * np.sin(a)) * r for a in np.linspace(a0, a0 + 2 * np.pi, m)]
def blank(p, L, r0, r1, tint, wrap, mat='plain', guides=6, metal=STEEL, sides=8, emit=0., wob=0., start=-.085, seed=0, gsize=.017):
    """The part that bends: a long taper with rings for the line underneath."""
    k = root(p, 'blank'); n = 17; y = np.linspace(start, -L, n); g = np.random.default_rng(seed); off = g.normal(0, wob, (n, 2)) * np.linspace(0, 1, n)[:, None] if wob else np.zeros((n, 2)); off[-1] = 0; r = r0 + (r1 - r0) * np.linspace(0, 1, n) ** .8; P = np.c_[off[:, 0], y, off[:, 1]]; k.tube(P, r, mat, sides, tint=tint, emit=emit, **NC)
    for i in range(guides):
        t = (i + .55) / guides if i < guides - 1 else 1.; q = P[0] + (P[-1] - P[0]) * t; q = np.array([np.interp(t, np.linspace(0, 1, n), P[:, j]) for j in range(3)]); s = gsize * (1 - .62 * t) + .0035; rr = np.interp(t, np.linspace(0, 1, n), r); c = q - [0, 0, rr + s * .95]; ring(k, circle(c, s, (0, 1, 0), 13), .0014 + .0010 * (1 - t), 'steel', 5, tint=metal)
        for d in (-1, 1): k.tube([q + [0, d * .016 * (1 - t * .5), -rr * .6], c + [0, 0, s * .8]], .0013, 'steel', 4, tint=metal, **NC)
        for d in (-.012, .012): k.tube([q + [0, d - .005, 0], q + [0, d + .005, 0]], rr * 1.22, 'plain', sides, tint=wrap, **NC)
    p.anchors = [('tip', (0, -L, 0), (0, -1, 0), (0, 0, 1)), ('seat', (0, .005, -.0145), (0, -1, 0), (0, 0, 1))]; return k
def handle(p, grip=CORK, rings=None, seat='#2f3a44', butt=INK, metal=STEEL, r=.0145, mat='plain', back=.27, fore=-.085):
    k = root(p, 'handle'); y = [back, back - .012, back - .03, back - .10, .055]; k.tube([(0, t, 0) for t in y], [r * 1.05, r * 1.18, r * 1.0, r * .88, r * .98], mat, 12, tint=grip, **NC); lathe_y(k, [(0, back + .012), (r * .9, back + .012), (r * 1.18, back + .004), (r * 1.18, back - .012), (r * 1.0, back - .016)], 'rubber', butt)
    k.tube([(0, .055, 0), (0, .045, 0), (0, -.035, 0), (0, -.045, 0)], [r * .98, r * .92, r * .92, r * .98], 'plain', 12, tint=seat, **NC); [k.tube([(0, t - .005, 0), (0, t + .005, 0)], r * 1.10, 'steel', 12, tint=metal, **NC) for t in (.050, -.040)]; k.tube([(0, -.046, 0), (0, -.060, 0), (0, fore, 0)], [r * .98, r * 1.02, r * .55], mat, 12, tint=grip, **NC)
    if rings: [k.tube([(0, t - .003, 0), (0, t + .003, 0)], r * 1.04, 'plain', 12, tint=rings, **NC) for t in np.linspace(back - .035, .075, 6)]
    return k
def lathe_y(k, prof, mat, tint, n=14, c=(0, 0), **q):
    P = np.array(prof, float); a = np.linspace(0, 2 * np.pi, n + 1); V = np.array([[c[0] + r * np.cos(t), y, c[1] + r * np.sin(t)] for r, y in P for t in a]); m = n + 1; F = np.array([f for i in range(len(P) - 1) for j in range(n) for f in ([i * m + j, i * m + j + 1, (i + 1) * m + j + 1], [i * m + j, (i + 1) * m + j + 1, (i + 1) * m + j])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); mid = V[F].mean(1) - [c[0], P[:, 1].mean(), c[1]]; F = F if (fn * mid).sum() > 0 else F[:, ::-1]; k.raw(V, F, mat, smooth=True, tint=tint, collide=False, **q)

@prop('rod_stick')
def _(p):
    k = root(p, 'handle'); k.tube([(.004, .27, .003), (-.003, .16, -.002), (.003, .05, .001), (0, -.04, 0), (0, -.09, 0)], [.013, .015, .014, .013, .0115], 'planks', 8, tint='#8a5f38', **NC); [k.tube([(0, y - .008, 0), (0, y + .008, 0)], .0165, 'rope', 9, tint='#e8d2a0', **NC) for y in (.03, .012, -.006)]; k.tube([(.012, .19, .005), (.030, .175, .022), (.034, .150, .036)], [.006, .004, .0015], 'planks', 6, tint='#8a5f38', **NC)
    for a, t in ((.6, '#6fbb46'), (2.2, '#8fd052')): c = np.array([.034, .150, .036]); d = np.array([np.cos(a), -.4, np.sin(a)]) * .034; s = unit(np.cross(d, [0, 0, 1])) * .010; card(k, [c, c + d * .5 + s, c + d, c + d * .5 - s], .0012, 'plain', tint=t)
    blank(p, 1.42, .0105, .0036, '#9a6d42', '#e8d2a0', 'planks', 4, '#8d949c', 7, wob=.010, seed=3, gsize=.013)
@prop('rod_starter')
def _(p): handle(p, CORK, None, '#1d2127'); blank(p, 1.55, .0072, .0022, '#e3281d', '#ffffff')
@prop('rod_lake')
def _(p): handle(p, CORK, '#17605a', '#17a596', metal='#c9d0d6'); blank(p, 1.65, .0078, .0022, '#17605a', HAZ, metal='#d6dce2')
@prop('rod_river')
def _(p): handle(p, '#e0b27a', '#3f8a3a', '#2f5a2a', metal='#e8d2a0'); blank(p, 1.80, .0068, .0018, '#5aa63a', '#f3ead8', guides=7, metal='#e8d2a0')
@prop('rod_ice')
def _(p):
    k = handle(p, '#eaf6fc', '#8fd0f0', '#6fc0e0', butt='#bfe8f6', metal='#ffffff'); b = blank(p, 1.60, .0085, .0024, '#bfe8f6', '#ffffff', 'crystal', metal='#ffffff', sides=6)
    for i in range(9): t = .10 + i * .085; b.tube([(0, -t - .09, -.006), (.002 * (-1) ** i, -t - .09 + .004, -.020 - .016 * ((i * 7) % 3) / 2)], [.0040, .0004], 'crystal', 5, tint='#d8f4ff', emit=.35, **NC)
@prop('rod_night')
def _(p):
    handle(p, '#23264a', '#4df2c8', '#14162c', butt='#4df2c8', metal='#7a86c8'); b = blank(p, 1.70, .0080, .0022, '#23264a', '#4df2c8', metal='#9aa6e8'); [b.tube([(0, y, .0052), (0, y - .11, .0044)], .0022, 'plain', 5, tint='#4df2c8', emit=2.4, **NC) for y in np.arange(-.14, -1.4, -.18)]
    k = root(p, 'handle'); [ball(k, (x * .0085, .283, .0075), .0062, 'plain', (8, 6), tint='#ffe27a', emit=1.6) for x in (-1, 1)]; [k.tube([(x * .010, .280, .012), (x * .015, .286, .026)], [.0045, .0006], 'plain', 5, tint='#23264a', **NC) for x in (-1, 1)]
@prop('rod_cardboard')
def _(p):
    k = root(p, 'handle'); k.tube([(0, .28, 0), (0, .06, 0), (0, -.09, 0)], [.0180, .0165, .0150], 'cardboard', 6, **NC); [k.tube([(0, y - .014, 0), (0, y + .014, 0)], .0192, 'tape', 6, tint='#aeb4ba', **NC) for y in (.24, .06, -.05)]; k.poly([(-.012, .14, .0165), (.012, .14, .0165), (.012, .20, .0168), (-.012, .20, .0168)], 'paper', tint='#ffe27a', collide=False)
    b = blank(p, 1.60, .0125, .0050, '#ffffff', '#aeb4ba', 'cardboard', 5, '#8d949c', 6); [b.tube([(0, y, 0), (0, y - .05, 0)], .0118 * (1 + y * .33) + .0022, 'tape', 6, tint='#aeb4ba', **NC) for y in (-.34, -.80, -1.22)]
@prop('rod_wolf')
def _(p): handle(p, '#20262e', '#e3281d', '#3a4654', metal='#aab6c2', r=.0165); b = blank(p, 1.62, .0118, .0036, '#26384c', '#e3281d', guides=6, metal='#c9d6e2', gsize=.021); [b.tube([(0, y, 0), (0, y - .02, 0)], .0118 + y * .0045, 'steel', 8, tint='#8a98a8', **NC) for y in (-.12, -.16, -.20)]
@prop('rod_banana')
def _(p):
    k = root(p, 'handle'); k.tube([(0, .285, .006), (0, .275, .005), (0, .20, .001), (0, .08, 0), (0, -.02, 0), (0, -.09, 0)], [.006, .012, .0185, .0200, .0175, .0100], 'plain', 9, tint='#ffd83a', **NC); k.tube([(0, .300, .007), (0, .280, .006)], [.006, .008], 'plain', 7, tint='#6a4a1e', **NC); [k.tube([(x, y, z), (x * .98, y - .03, z)], .0016, 'plain', 4, tint='#8a6420', **NC) for x, y, z in ((.0195, .15, .004), (-.019, .11, .006), (.012, .19, .013))]
    b = blank(p, 1.66, .0095, .0028, '#ffd83a', '#6a4a1e', metal='#e9b51b', sides=6)
    for i, a in enumerate((.4, 1.7, 3.0, 4.4)): d = np.array([np.cos(a), 0, np.sin(a)]); s = np.cross(d, [0, 1, 0]); sheet(k, lambda u, v, d=d, s=s: d * (.010 + .040 * np.sin(v * 1.8)) + s * (u - .5) * .024 * (1 - v * .6) + np.array([0, -.085 + .055 * v, 0]), 2, 5, 'plain', two=True, th=.0014, tint='#ffe98a' if i % 2 else '#ffd83a')
@prop('rod_crystal')
def _(p):
    handle(p, '#3a3f5c', '#8af0ff', '#23263a', butt='#8af0ff', metal='#c8d8ff'); b = blank(p, 1.72, .0098, .0022, '#8af0ff', '#c8a8ff', 'crystal', sides=5, metal='#d8e4ff', emit=.55); k = root(p, 'handle'); [k.tube([(np.cos(a) * .012, -.055, np.sin(a) * .012), (np.cos(a) * .030, -.105 - .02 * (i % 2), np.sin(a) * .030)], [.0072, .0006], 'crystal', 5, tint=('#8af0ff', '#c8a8ff')[i % 2], emit=.8, **NC) for i, a in enumerate(np.arange(6) * 1.047)]
@prop('rod_kraken')
def _(p):
    k = handle(p, '#1f4a50', None, '#12282e', butt='#e8576a', metal='#7ad0c0', r=.0170); b = blank(p, 1.62, .0125, .0036, '#1f6a6a', '#7ad0c0', metal='#9ae8d8', gsize=.021)
    t = np.linspace(0, 1, 40); q = np.c_[np.cos(t * 26) * (.0175 - .009 * t), -.02 - t * .55, np.sin(t * 26) * (.0175 - .009 * t)]; b.tube(q, .0062 * (1 - t * .75) + .0008, 'plain', 7, tint='#e8576a', **NC); [disc(b, q[i] + unit([q[i][0], 0, q[i][2]]) * .0050 * (1 - t[i] * .7), [q[i][0], 0, q[i][2]], .0030 * (1 - t[i] * .6), .0016, 'plain', 7, tint='#ffd0c8') for i in range(1, 34, 2)]
    ball(k, (0, .292, 0), .021, 'plain', (14, 9), tint='#f3e6a0'); ball(k, (0, .306, .004), .010, 'plain', (10, 7), tint='#10161a')
@prop('rod_king')
def _(p):
    k = handle(p, '#8f1d2a', GOLD, '#b8860b', butt=GOLD, metal=GOLD, r=.0165); b = blank(p, 1.80, .0112, .0030, GOLD, '#8f1d2a', 'gold', metal=GOLD, gsize=.021); ball(k, (0, .300, 0), .019, 'gold', (14, 9), tint=GOLD)
    for i in range(6): a = i * np.pi / 3; o = np.array([np.cos(a), 0, np.sin(a)]); k.tube([o * .017 + [0, .305, 0], o * .021 + [0, .322, 0], o * .025 + [0, .345, 0]], [.0072, .0062, .0008], 'gold', 5, tint=GOLD, **NC); ball(k, o * .026 + [0, .347, 0], .0042, 'plain', (7, 5), tint=(RED, '#3f8af0', '#2fae6a')[i % 3], emit=.3)
    [ball(b, (0, y, .0122), .0052, 'plain', (8, 6), tint=c, emit=.3) for y, c in ((-.11, RED), (-.15, '#3f8af0'), (-.19, '#2fae6a'))]

# ---- reels: they hang under the seat, the crank on the wearer's left -------------------------------------------------------
def reel(p, case, trim, knob=INK, R=.030, arm=.070, spool=BONE, emit=0., twin=False, mat='plain'):
    k = root(p, 'body'); k.tube([(0, .040, -.004), (0, .010, -.006), (0, -.030, -.006), (0, -.050, -.004)], [.0035, .006, .006, .0035], 'steel', 7, tint=trim, **NC); k.tube([(0, .0, -.008), (0, .004, -.040), (0, .004, -.066)], [.0070, .0060, .0100], mat, 9, tint=case, **NC); c = np.array([0, .004, -.090])
    lathe_y(k, [(0, .040), (R * .62, .038), (R * .92, .026), (R, .010), (R, -.010), (R * .86, -.020), (0, -.020)], mat, case, 18, (0, c[2])); [disc(k, c + [s * R * .92, 0, 0], (s, 0, 0), R * .55, .008, 'steel', 14, tint=trim) for s in (-1, 1)]; ring(k, circle(c + [0, -.046, 0], R * 1.30, (0, 1, 0), 21), .0024, 'steel', 6, tint=trim); [k.tube([c + [s * R * .9, -.012, 0], c + [s * R * 1.28, -.046, 0]], .0034, mat, 6, tint=case, **NC) for s in (-1, 1)]
    if emit: ring(k, circle(c + [0, .012, 0], R * 1.02, (0, 1, 0), 21), .0020, 'plain', 6, tint=trim, emit=emit)
    s = root(p, 'spool', tuple(c + [0, -.040, 0])); lathe_y(s, [(0, -.062), (R * .80, -.062), (R * .92, -.058), (R * .92, -.054), (R * .60, -.052), (R * .60, -.034), (R * .88, -.032), (R * .88, -.026), (0, -.026)], mat, trim, 18, (0, c[2])); lathe_y(s, [(R * .60, -.0525), (R * .74, -.050), (R * .74, -.036), (R * .60, -.0335)], 'rope', spool, 16, (0, c[2])); disc(s, c + [0, -.064, 0], (0, -1, 0), R * .34, .006, 'steel', 12, tint=STEEL)
    q = c + [R * 1.05, 0, 0]; h = root(p, 'crank', tuple(q)); h.tube([q - [.012, 0, 0], q + [.016, 0, 0]], .0055, 'steel', 8, tint=STEEL, **NC)
    for d in ((1, -1) if twin else (1,)): e = q + [.014, 0, d * arm]; h.tube([q + [.014, 0, -.008 * d], q + [.015, 0, d * arm * .5], e], [.0062, .0050, .0048], 'steel', 7, tint=trim, **NC); h.tube([e - [.002, 0, 0], e + [.012, 0, 0]], .0035, 'steel', 7, tint=STEEL, **NC); h.tube([e + [.010, 0, 0], e + [.016, 0, 0], e + [.034, 0, 0], e + [.041, 0, 0]], [.009, .0150, .0150, .008], 'rubber' if not emit else 'plain', 11, tint=knob, **NC)
    shift(s, c + [0, -.040, 0]); shift(h, q); p.anchors = [('axis', q, (1, 0, 0), (0, 0, 1)), ('knob', q + [.040, 0, arm], (1, 0, 0), (0, 0, 1))]
@prop('reel_tin')
def _(p): reel(p, '#9aa3ab', '#7a5a3a', '#8a5a34', mat='steel')
@prop('reel_brass')
def _(p): reel(p, '#d8a53a', '#8a6420', INK, mat='gold')
@prop('reel_smooth')
def _(p): reel(p, '#1d2127', TEAL, TEAL, R=.031)
@prop('reel_twin')
def _(p): reel(p, '#2f5fa8', '#e8edf2', RED, R=.032, twin=True)
@prop('reel_turbo')
def _(p):
    reel(p, '#e0823a', '#ffe0a0', '#5aa63a', R=.033, arm=.076); k = root(p, 'body'); c = np.array([-.036, .004, -.090]); t = np.linspace(0, 1, 34); k.tube(np.c_[c[0] - .004 - .010 * t, c[1] + np.cos(t * 15) * .026 * (1 - t * .85), c[2] + np.sin(t * 15) * .026 * (1 - t * .85)], .0062 * (1 - t * .6), 'plain', 7, tint='#b8582a', **NC)
@prop('reel_storm')
def _(p): reel(p, '#23264a', '#7af0ff', '#7af0ff', R=.034, arm=.078, emit=2.2, twin=True)

# ---- bobbers: the waterline is at z = 0 --------------------------------------------------------------------------------------
def stick(k, h=.085, low=-.075, tint=INK): k.tube([(0, 0, low), (0, 0, h)], .0035, 'plain', 6, tint=tint, **NC); ring(k, circle((0, 0, low - .007), .007, (1, 0, 0), 11), .0016, 'steel', 4, tint=STEEL)
@prop('bob_classic')
def _(p): k = root(p); n = 9; a = np.linspace(-np.pi / 2, np.pi / 2, n); [lathe(k, [(np.cos(t) * .046, np.sin(t) * .046) for t in s], 'plain', 20, two=False, tint=c) for s, c in ((a[a <= .01], '#ffffff'), (a[a >= -.01], RED))]; ring(k, circle((0, 0, 0), .0465, (0, 0, 1), 25), .0022, 'plain', 5, tint=INK); stick(k)
@prop('bob_duck')
def _(p): k = root(p); s = Sculpt(); s.ell((0, .004, .012), (.044, .058, .036), .01); s.ell((0, .050, .034), (.018, .022, .014), .02, rot(rx=30)); s.ell((0, -.030, .062), (.028, .028, .027), .012); blob(k, 'bduck', s, (-.06, -.08, -.04), (.06, .09, .11), .0045, 520, 'plain', tint='#ffd23a'); s2 = Sculpt(); s2.ell((0, -.062, .058), (.013, .016, .005), .004); blob(k, 'bduckb', s2, (-.03, -.09, .04), (.03, -.03, .08), .0025, 90, 'plain', tint='#ff8a2a'); [ball(k, (x * .016, -.050, .072), .0048, 'plain', (8, 6), tint=INK) for x in (-1, 1)]; stick(k, -.02)
@prop('bob_banana')
def _(p): k = root(p); t = np.linspace(-1.15, 1.15, 11); k.tube([(0, np.sin(a) * .062, .052 - np.cos(a) * .052) for a in t], .021 * np.sqrt(np.clip(1 - (t / 1.35) ** 2, .05, 1)), 'plain', 8, tint='#ffd83a', **NC); [k.tube([(0, np.sin(a) * .062, .052 - np.cos(a) * .052), (0, np.sin(a * 1.10) * .064, .052 - np.cos(a * 1.10) * .054)], [.007, .005], 'plain', 7, tint='#6a4a1e', **NC) for a in (-1.15, 1.15)]; stick(k, -.0)
@prop('bob_mushroom')
def _(p): k = root(p); lathe(k, [(.001, -.040), (.018, -.036), (.022, -.010), (.016, .010)], 'plain', 14, two=False, tint='#fff0d8'); lathe(k, [(.010, .008), (.050, .004), (.058, .014), (.048, .040), (.026, .056), (.001, .062)], 'plain', 20, two=False, tint='#e8452a'); [disc(k, (np.cos(a) * r, np.sin(a) * r, z), (np.cos(a) * r * 1.2, np.sin(a) * r * 1.2, .04), s, .004, 'plain', 10, tint='#ffffff') for a, r, z, s in ((.3, .040, .044, .010), (1.7, .044, .038, .008), (2.9, .036, .049, .009), (4.1, .045, .036, .010), (5.3, .034, .050, .007), (0, .001, .0625, .010))]; stick(k, -.02)
@prop('bob_star')
def _(p): k = root(p); z = [(np.sin(i * np.pi / 5) * (.060 if i % 2 == 0 else .027), .028 + np.cos(i * np.pi / 5) * (.060 if i % 2 == 0 else .027)) for i in range(10)]; c = (0, .028); [k.raw(np.array([(c[0], s * .020, c[1]), (z[i][0], 0, z[i][1]), (z[(i + 1) % 10][0], 0, z[(i + 1) % 10][1])]), [[0, 1, 2]] if s > 0 else [[0, 2, 1]], 'gold', tint='#ffe27a', emit=.5, collide=False) for s in (-1, 1) for i in range(10)]; stick(k, .02)
@prop('bob_skull')
def _(p): k = root(p); s = Sculpt(); s.ell((0, 0, .030), (.040, .044, .038), .01); s.box((0, -.018, -.006), (.020, .018, .014), .007, .012); [s.ell((x * .016, -.040, .026), (.0115, .012, .0125), .004, carve=True) for x in (-1, 1)]; s.ell((0, -.044, .006), (.004, .010, .007), .002, carve=True); blob(k, 'bskull', s, (-.06, -.06, -.04), (.06, .06, .09), .0042, 620, 'plain', tint='#f3ead8'); [ball(k, (x * .016, -.030, .026), .0085, 'plain', (8, 6), tint='#1d2127') for x in (-1, 1)]; [k.box((x * .0072, -.036, -.012), (.0052, .005, .012), 'plain', tint='#ffffff', **NC) for x in (-1.5, -.5, .5, 1.5)]; stick(k, -.02)
@prop('bob_disco')
def _(p):
    k = root(p); g = np.random.default_rng(3); n, m = 10, 18; R = .046; col = ('#ffffff', '#c2d0dc', '#ff5ac8', '#4df2c8', '#ffd84a', '#6aa8ff')
    for i in range(n):
        for j in range(m): a0, a1 = -np.pi / 2 + np.pi * i / n + .02, -np.pi / 2 + np.pi * (i + 1) / n - .02; b0, b1 = 2 * np.pi * j / m + .02, 2 * np.pi * (j + 1) / m - .02; q = np.array([[np.cos(a) * np.cos(b), np.cos(a) * np.sin(b), np.sin(a)] for a, b in ((a0, b0), (a0, b1), (a1, b1), (a1, b0))]) * R + [0, 0, .012]; c = int(g.integers(6)); k.raw(q, [[0, 1, 2], [0, 2, 3]], 'plain', tint=col[c], emit=.0 if c < 2 else 1.1, collide=False)
    ball(k, (0, 0, .012), R * .985, 'plain', (18, 10), tint='#39424c'); stick(k, .075)
@prop('bob_planet')
def _(p): k = root(p); ball(k, (0, 0, .016), .042, 'plain', (20, 12), tint='#c88af0'); [ring(k, circle((0, 0, .016 + z), r, (0, 0, 1), 25), .0040, 'plain', 5, tint=c) for z, r, c in ((.014, .0400, '#f0a8d8'), (-.010, .0412, '#8a5aff'))]; Rr = rot(rx=22, ry=12); [ring(k, [np.array([0, 0, .016]) + Rr @ np.array([np.cos(a) * r, np.sin(a) * r, 0]) for a in np.linspace(0, 2 * np.pi, 33)], .0030, 'plain', 5, tint=c, emit=.25) for r, c in ((.062, '#ffe0a0'), (.070, '#ffc86a'))]; stick(k, -.03)
@prop('bob_crown')
def _(p):
    k = root(p); lathe(k, [(.046, -.004), (.048, .022), (.046, .024)], 'gold', 24, two=True, tint=GOLD); lathe(k, [(.001, -.030), (.040, -.022), (.046, -.004), (.040, .004), (.001, .010)], 'plain', 20, two=False, tint='#8f1d2a')
    for i in range(7): a = i * 2 * np.pi / 7; o = np.array([np.cos(a), np.sin(a), 0]); k.tube([o * .047 + [0, 0, .018], o * .049 + [0, 0, .034], o * .052 + [0, 0, .062]], [.0135, .0115, .0010], 'gold', 5, tint=GOLD, **NC); ball(k, o * .052 + [0, 0, .064], .0062, 'plain', (8, 6), tint=(RED, '#3f8af0', '#2fae6a')[i % 3], emit=.4)
    stick(k, -.02)

# ---- bait ------------------------------------------------------------------------------------------------------------------
@prop('bait_bread')
def _(p): k = root(p); o = [(-.045, 0), (.045, 0), (.047, .055), (.054, .072), (.046, .092), (.020, .100), (-.020, .100), (-.046, .092), (-.054, .072), (-.047, .055)]; k.poly([(x, -.012, z) for x, z in o], 'plain', thick=.024, tint='#b8763a', collide=False); [k.poly([(x * .86, y, .008 + z * .84) for x, z in (o if y < 0 else o[::-1])], 'plain', tint='#fbe6bc', collide=False) for y in (-.0125, .0125)]
@prop('bait_worm')
def _(p):
    k = root(p); lathe(k, [(.001, 0), (.040, 0), (.041, .070), (.0385, .070), (.038, .056), (.001, .056)], 'steel', 20, two=False, tint='#c9d0d6'); lathe(k, [(.0415, .012), (.0418, .056)], 'paper', 20, two=False, tint='#5aa63a')
    for i, (x, y, a) in enumerate(((-.012, -.008, .3), (.014, .006, 2.), (0, .016, 4.))): t = np.linspace(0, 1, 9); k.tube(np.c_[x + np.sin(t * 7 + a) * .010, y + np.cos(t * 6 + a) * .010, .050 + t * .046], .0052 * np.sqrt(np.clip(1 - (t - .5) ** 2 * 2.6, .1, 1)), 'plain', 7, tint='#e88a8a', **NC)
@prop('bait_shrimp')
def _(p): k = root(p); t = np.linspace(0, 1, 11); a = -1.2 + t * 3.9; P = np.c_[np.zeros(11), -np.cos(a) * .034, .045 + np.sin(a) * .034]; k.tube(P, .0150 * (1 - t * .62), 'plain', 9, tint='#ff9a7a', **NC); [ring(k, circle(P[i], .0156 * (1 - t[i] * .62), P[i + 1] - P[i], 13), .0014, 'plain', 4, tint='#e8623a') for i in range(1, 9)]; e = P[-1]; [k.poly([e, e + [s * .020, .006, -.020], e + [s * .006, .010, -.026]], 'plain', thick=.002, tint='#e8623a', collide=False) for s in (-1, 1)]; [ball(k, P[0] + [s * .011, -.006, .010], .0036, 'plain', (7, 5), tint=INK) for s in (-1, 1)]; [k.tube([P[0] + [s * .004, 0, .012], P[0] + [s * .022, -.03, .040], P[0] + [s * .040, -.028, .064]], [.0012, .0009, .0004], 'plain', 4, tint='#e8623a', **NC) for s in (-1, 1)]
@prop('bait_spinner')
def _(p): k = root(p); k.tube([(0, 0, .004), (0, 0, .110)], .0018, 'steel', 6, tint=STEEL, **NC); ring(k, circle((0, 0, .116), .006, (0, 1, 0), 13), .0014, 'steel', 5, tint=STEEL); sheet(k, lambda u, v: np.array([(u - .5) * .040 * np.sin(np.pi * np.clip(v * .94 + .03, 0, 1)) ** .7, -.012 - .012 * (1 - (2 * u - 1) ** 2), .050 + .058 * v]), 8, 9, 'gold', two=True, th=.0014, tint='#ffe27a'); [ball(k, (0, 0, z), r, 'plain', (10, 7), tint=c) for z, r, c in ((.044, .0075, RED), (.031, .0085, '#ffffff'), (.018, .0075, RED))]; [k.tube([(0, 0, .010), (np.cos(a) * .008, np.sin(a) * .008, -.006), (np.cos(a) * .017, np.sin(a) * .017, -.004), (np.cos(a) * .019, np.sin(a) * .019, .008)], [.0014, .0014, .0012, .0003], 'steel', 5, tint=STEEL, **NC) for a in (0, 2.09, 4.19)]
@prop('bait_glowgrub')
def _(p): k = root(p); lathe(k, [(.001, 0), (.034, 0), (.036, .010), (.036, .062), (.028, .074), (.028, .082)], 'crystal', 18, two=False, tint='#bfe8e0'); lathe(k, [(.030, .080), (.031, .096), (.001, .097)], 'planks', 16, two=False, tint='#a8743f'); t = np.linspace(0, 1, 7); [k.tube(np.c_[x + np.cos(t * 3 + a) * .012, y + np.sin(t * 3 + a) * .012, z + t * .022], .0075 * np.sqrt(np.clip(1 - (t - .5) ** 2 * 3, .1, 1)), 'plain', 7, tint='#a8ffd8', emit=2.2, **NC) for x, y, z, a in ((-.008, -.010, .014, 0), (.010, .008, .030, 2.), (-.006, .008, .044, 4.))]
@prop('bait_goldenbanana')
def _(p): k = root(p); t = np.linspace(-1.2, 1.2, 13); k.tube([(np.sin(a) * .062, 0, .068 - np.cos(a) * .054) for a in t], .020 * np.sqrt(np.clip(1 - (t / 1.4) ** 2, .05, 1)), 'gold', 8, tint='#ffd24a', emit=.35, **NC); [k.tube([(np.sin(a) * .062, 0, .068 - np.cos(a) * .054), (np.sin(a * 1.08) * .065, 0, .068 - np.cos(a * 1.08) * .056)], [.007, .005], 'gold', 7, tint='#a8761a', **NC) for a in (-1.2, 1.2)]

# ---- boxes -----------------------------------------------------------------------------------------------------------------
@prop('box_paper')
def _(p):
    k = root(p); W, D, H = .20, .13, .27; g = np.random.default_rng(2); n = 9
    for a, b in (((-W / 2, -D / 2), (W / 2, -D / 2)), ((W / 2, -D / 2), (W / 2, D / 2)), ((W / 2, D / 2), (-W / 2, D / 2)), ((-W / 2, D / 2), (-W / 2, -D / 2))): a, b = np.array([*a, 0.]), np.array([*b, 0.]); nn = unit(np.cross(b - a, [0, 0, 1.])); w = g.normal(0, .004, (n + 1, n + 1)); sheet(k, lambda u, v, a=a, b=b, nn=nn, w=w: a + (b - a) * u + np.array([0, 0, H * v + (.010 * (int(u * 18) % 2) if v > .98 else 0)]) + nn * w[int(u * n), int(v * n)] * np.sin(np.pi * u), n, n, 'paper', two=True, th=.003, tint='#c99a62')
    k.poly([(-W / 2, -D / 2, .001), (-W / 2, D / 2, .001), (W / 2, D / 2, .001), (W / 2, -D / 2, .001)], 'paper', tint='#b98a55', collide=False)
@prop('box_wood')
def _(p): k = root(p); W, D, H = .42, .28, .26; [k.box((0, s * D / 2, z), (W, .016, .074), 'planks', tint='#c98f56', bevel=.003, **NC) for s in (-1, 1) for z in (.040, .125, .210)]; [k.box((s * W / 2, 0, z), (.016, D, .074), 'planks', tint='#b87f48', bevel=.003, **NC) for s in (-1, 1) for z in (.040, .125, .210)]; [k.box((x * (W / 2 - .02), y * (D / 2 - .02), H / 2), (.030, .030, H), 'planks', tint='#8a5f38', **NC) for x in (-1, 1) for y in (-1, 1)]; k.box((0, 0, .012), (W, D, .016), 'planks', tint='#a8743f', **NC); [k.tube([(s * (W / 2 + .010), -.05, .20), (s * (W / 2 + .030), -.03, .19), (s * (W / 2 + .030), .03, .19), (s * (W / 2 + .010), .05, .20)], .008, 'rope', 7, tint='#e8d2a0', **NC) for s in (-1, 1)]
@prop('box_cooler')
def _(p): k = root(p); k.box((0, 0, .125), (.46, .29, .24), 'plain', tint='#2f86d8', bevel=.022, **NC); k.box((0, 0, .262), (.48, .31, .056), 'plain', tint='#ffffff', bevel=.018, **NC); k.box((0, -.147, .13), (.30, .008, .10), 'plain', tint='#5aa6e8', bevel=.003, **NC); [k.tube([(s * .23, -.07, .20), (s * .268, -.06, .215), (s * .268, .06, .215), (s * .23, .07, .20)], .010, 'plain', 8, tint='#ffffff', **NC) for s in (-1, 1)]; k.box((0, -.158, .245), (.07, .018, .05), 'plain', tint='#ffffff', bevel=.005, **NC)
@prop('box_deluxe')
def _(p):
    k = root(p); k.box((0, 0, .075), (.44, .24, .14), 'plain', tint='#17605a', bevel=.014, **NC); k.box((0, .10, .30), (.44, .035, .20), 'plain', tint='#17a596', bevel=.012, **NC); [k.box((0, -.05 - i * .055, .175 + i * .050), (.41, .15, .030), 'plain', tint='#e9ddc6', bevel=.004, **NC) for i in range(3)]; g = np.random.default_rng(5)
    for i in range(3):
        for j in range(7): c = np.array([-.17 + j * .057, -.06 - i * .055, .196 + i * .050]); col = (RED, HAZ, '#3f8af0', '#5aa63a', '#ff7aa8', '#ffffff')[int(g.integers(6))]; k.tube([c, c + [.018, 0, .004]], [.0062, .003], 'plain', 7, tint=col, **NC)
    k.tube([(-.10, .10, .40), (-.09, .10, .440), (.09, .10, .440), (.10, .10, .40)], .010, 'rubber', 8, tint=INK, **NC); [bolt(k, (x, -.121, .13), (0, -1, 0), .012, GOLD) for x in (-.12, .12)]
@prop('box_freezer')
def _(p): k = root(p); k.box((0, 0, .36), (.44, .36, .70), 'plain', tint='#e8f0f4', bevel=.022, **NC); k.box((0, -.182, .36), (.38, .020, .62), 'plain', tint='#ffffff', bevel=.012, **NC); k.tube([(.15, -.196, .22), (.15, -.222, .24), (.15, -.222, .48), (.15, -.196, .50)], .010, 'steel', 8, tint=STEEL, **NC); k.box((-.03, -.194, .60), (.15, .006, .05), 'plain', tint='#0d1f1c', **NC); [k.box((-.07 + i * .035, -.198, .60), (.022, .004, .026), 'plain', tint='#8af0ff', emit=2., **NC) for i in range(3)]; g = np.random.default_rng(7); [k.tube([(x, -.186, .055), (x, -.190, .055 - .05 * g.random())], [.010, .001], 'crystal', 6, tint='#d8f4ff', **NC) for x in np.linspace(-.17, .17, 11)]

# ---- the market ------------------------------------------------------------------------------------------------------------
@prop('fishscale')
def _(p):
    """A big old spring scale: a tray that sinks and a dial that swings."""
    k = root(p); k.box((0, .04, .05), (.92, .74, .10), 'planks', tint='#8a5f38', bevel=.015, **NC); k.tube([(0, .22, .08), (0, .22, 1.02)], [.060, .046], 'steel', 14, tint='#3f8ab0', **NC); lathe(k, [(.10, .10), (.085, .13), (.06, .17)], 'steel', 16, c=(0, .22), two=False, tint='#2f6a8a'); disc(k, (0, .16, 1.30), (0, -1, 0), .285, .09, 'steel', 36, tint='#e8452a'); disc(k, (0, .108, 1.30), (0, -1, 0), .255, .012, 'plain', 36, tint='#fff8ec'); ring(k, circle((0, .100, 1.30), .262, (0, 1, 0), 41), .012, 'gold', 8, tint=GOLD)
    for i in range(41): a = np.radians(-150 + i * 7.5); d = np.array([np.sin(a), 0, np.cos(a)]); big = i % 5 == 0; k.box(np.array([0, .100, 1.30]) + d * (.222 if big else .230), (.008 if big else .004, .004, .040 if big else .024), 'plain', R=rot(ry=np.degrees(a)), tint=INK if big else '#7a7f86', **NC)
    k.tube([(0, .22, 1.00), (0, .10, 1.00), (0, .0, .95)], [.030, .028, .022], 'steel', 10, tint='#3f8ab0', **NC) if False else None; b = root(p, 'needle', (0, .092, 1.30)); b.poly([(-.010, .092, 1.30 - .05), (.010, .092, 1.30 - .05), (.003, .092, 1.30 + .205), (-.003, .092, 1.30 + .205)], 'plain', thick=.004, tint=RED, collide=False); disc(b, (0, .090, 1.30), (0, -1, 0), .022, .014, 'gold', 16, tint=GOLD)
    t = root(p, 'tray', (0, -.02, .78)); lathe(t, [(.001, .770), (.30, .775), (.40, .800), (.415, .830), (.408, .832), (.395, .806), (.30, .783), (.001, .778)], 'steel', 32, c=(0, -.02), sq=(1, .82), two=False, tint='#c9d6de'); t.tube([(0, -.02, .775), (0, -.02, .62), (0, .10, .55), (0, .20, .55)], [.030, .026, .024, .024], 'steel', 10, tint='#8a98a8', **NC); shift(t, (0, -.02, .78)); shift(b, (0, .092, 1.30)); p.anchors = [('tray', (0, -.02, .79), (0, -1, 0), (0, 0, 1)), ('front', (0, -.335, .30), (0, -1, 0), (0, 0, 1)), ('dial', (0, .09, 1.12), (0, -1, 0), (0, 0, 1))]
@prop('larpbuck')
def _(p):
    """The coin: an ape on a gold disc."""
    k = root(p); r = .050; disc(k, (0, 0, 0), (0, 1, 0), r, .011, 'gold', 30, tint='#ffc83a'); [ring(k, circle((0, s * .0055, 0), r * .92, (0, 1, 0), 31), .0030, 'gold', 6, tint='#ffe07a') for s in (-1, 1)]; [k.box((np.cos(a) * r, 0, np.sin(a) * r), (.0030, .0112, .0034), 'gold', R=rot(ry=-np.degrees(a)), tint='#d89a1a', **NC) for a in np.linspace(0, 2 * np.pi, 37)[:-1]]
    for s in (-1, 1):
        y = s * .0066; n = (0, s, 0); c = '#ffe48a'; d = '#c8860f'; [disc(k, (x * .0235, y * .92, .004), n, .0080, .003, 'gold', 14, tint=c) for x in (-1, 1)]; disc(k, (0, y, .002), n, .0230, .004, 'gold', 24, tint=c); disc(k, (0, y * 1.25, -.0085), n, .0125, .003, 'gold', 18, tint='#fff0b0'); [disc(k, (x * .0085, y * 1.32, .0060), n, .0050, .002, 'plain', 12, tint=d) for x in (-1, 1)]; k.tube([(np.sin(t) * .0070, y * 1.55, -.0075 - np.cos(t) * .0040) for t in np.linspace(-1.1, 1.1, 7)], .0009, 'plain', 5, tint=d, **NC); [k.poly([(x - .0045, y * 1.05, .0245), (x + .0045, y * 1.05, .0245), (x * 1.15, y * 1.05, .0350 if x else .0385)][::1 if s > 0 else -1], 'gold', thick=.0015, tint='#ffd84a', collide=False) for x in (-.0095, 0, .0095)]

@prop('coin')
def _(p):
    """The same coin for when there are many of them, or far away."""
    k = root(p); r = .050; a = np.linspace(0, 2 * np.pi, 19)[:-1]; O = np.c_[np.cos(a) * r, 0 * a, np.sin(a) * r]
    for s in (-1, 1): y = s * .0055; n = len(a); rim, inner = O + [0, y, 0], O * .84 + [0, y * .72, 0]; F = [q for i in range(n) for q in ([i, (i + 1) % n, n + (i + 1) % n], [i, n + (i + 1) % n, n + i])]; F = np.array(F); k.raw(np.vstack([rim, inner]), F if s < 0 else F[:, ::-1], 'gold', tint='#ffe07a', collide=False); k.poly(list(inner if s < 0 else inner[::-1]), 'gold', tint='#ffc83a', collide=False); [disc(k, (x * .0225, y * .78, .004), (0, s, 0), .0085, .0012, 'gold', 7, tint='#ffe48a') for x in (-1, 1)]; disc(k, (0, y * .82, .001), (0, s, 0), .0235, .0014, 'gold', 11, tint='#fff0b0'); [disc(k, (x * .0088, y * 1.02, .0055), (0, s, 0), .0046, .001, 'plain', 6, tint='#a86a08') for x in (-1, 1)]
    k.raw(np.vstack([O - [0, .0055, 0], O + [0, .0055, 0]]), np.array([q for i in range(len(a)) for q in ([i, len(a) + i, len(a) + (i + 1) % len(a)], [i, len(a) + (i + 1) % len(a), (i + 1) % len(a)])]), 'gold', tint='#e0a020', collide=False)

if __name__ == '__main__': GP.G.clear(); GP.G.update(G); src = open(GP.__file__).read(); i = src.index("if __name__ == '__main__':"); exec(compile(src[i:], GP.__file__, 'exec'), {**vars(GP), '__name__': '__main__', '__package__': 'larpart'})
