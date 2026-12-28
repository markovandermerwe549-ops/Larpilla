"""The LARPCADE, across from the training yard: a dark hall full of machines that are real games, and a stage on its roof.

Every machine stands in its own frame: the player is on the -y side of it, x to their right, the floor at z = 0. The game puts the
parts that move at the same places (Arcade/*.cs), so change both together. Kinds are numbered like MachineId in Arcade/Rules/Machines.cs.
"""
import numpy as np
from ..kit import rot, unit
from .. import nature as N, props as P
from .lake import frame, facing, bunting, puff, LEAF
from .yard import ball, lathe, TEAL, RED, SUN, CREAM, NAVY, DARK, POST, NC
X0, X1, Y0, Y1 = -30., -10., -32., -16.           # cut out of the meadow, like the yard
BX0, BX1, BY0, BY1 = -26.4, -13.0, -29.4, -18.0   # the outside of its walls
F, FZ, H, RZ, TH = .03, .12, 3.95, 4.32, .24      # ground, floor inside, ceiling, roof, thickness of the walls
PLUM, INK, PINK, GLOW, VIOLET, NIGHT = '#3b3f94', '#20213f', '#ff5aa8', '#35e0d0', '#8a5ae0', '#10131f'
IX0, IX1, IY0, IY1 = BX0 + TH, BX1 - TH, BY0 + TH, BY1 - TH
HOOPS, BONK, ARMS, BRICKS, EEL, BEAT, CLAW = range(7)
MACHINES = [  # kind, number, where its front edge stands, turn (0 looks south, 90 east, 180 north)
    (HOOPS, 0, (-15.8, IY1 - 2.52), 0), (HOOPS, 1, (-17.5, IY1 - 2.52), 0), (ARMS, 0, (-25.0, IY1 - .94), 0),
    (BEAT, 0, (IX0 + 1.46, -22.0), 90), (BEAT, 1, (IX0 + 1.46, -24.65), 90), (CLAW, 0, (IX0 + .96, -26.65), 90),
    (BONK, 0, (-23.7, IY0 + .95), 180), (BONK, 1, (-22.3, IY0 + .95), 180),
    (BRICKS, 0, (-20.6, IY0 + .66), 180), (BRICKS, 1, (-19.7, IY0 + .66), 180), (EEL, 0, (-18.4, IY0 + .66), 180), (EEL, 1, (-17.5, IY0 + .66), 180)]
STAGE = (-18.9, BX1 - .4, -23.2, BY1 - .4)        # on the roof, in the corner towards the square
BAND = [('DRUMS', 0, (-14.95, -19.35), -90), ('XYLOPHONE', 1, (-14.95, -20.85), -90), ('PIANO', 2, (-14.95, -22.35), -90), ('GONG', 3, (-17.9, -19.3), 0)]

def outside(x, y): x, y = np.asarray(x, float), np.asarray(y, float); return np.hypot(np.maximum(0, np.maximum(X0 - x, x - X1)), np.maximum(0, np.maximum(Y0 - y, y - Y1)))
def within(x, y, m=0.): return (np.asarray(x) > X0 - m) & (np.asarray(x) < X1 + m) & (np.asarray(y) > Y0 - m) & (np.asarray(y) < Y1 + m)
def mark(k, p, yaw, text, h, i=0): k.mark('label', p, facing(yaw), item=text, h=h, index=i)

def build(k, T):
    ground(k); walls(k); front(k); roof(k); stairs(k); room(k); alley(k)
    for kind, no, (x, y), yaw in MACHINES: R, f = frame((x, y, FZ), yaw); (hoops, bonk, arms, bricks, eel, beat, claw)[kind](k, R, f, yaw, no); k.mark('machine', f(0, 0, 0), facing(yaw), index=kind * 8 + no, item=('HOOPS', 'BONK', 'ARMS', 'BRICKS', 'EEL', 'BEAT', 'CLAW')[kind])
    for name, i, (x, y), yaw in BAND: R, f = frame((x, y, RZ + .20), yaw); (drums, xylophone, piano, gong)[i](k, R, f, yaw); k.mark('instrument', f(0, 0, 0), facing(yaw), index=i, item=name)
    dress(k)

# ---- the house -------------------------------------------------------------------------------------------------------
def ground(k):
    k.floor(BX1, X1, Y0 + .6, Y1, F, 'paving', tint='#fff2dc', lm=.7); k.floor(X1, -3.4, -23.7, Y1, F, 'paving', tint='#fff2dc', lm=.7); k.floor(X0 + .6, BX1, BY1, Y1, F, 'paving', tint='#e8e0d8', lm=.6); k.floor(X0 + .6, BX0, Y0 + .6, BY1, F, 'paving', tint='#cfc8c4', lm=.5); k.floor(BX0, BX1, Y0 + .6, BY0, F, 'paving', tint='#cfc8c4', lm=.5)
    for c, s in ((((X0 + X1) / 2, Y0 + .3, 1.4), (X1 - X0, .6, 3.4)), ((X0 + .3, (Y0 + Y1) / 2 + .3, 1.4), (.6, Y1 - Y0 - .6, 3.4))): k.box(c, s, 'brick', lm=.6)
    k.box(((X0 + X1) / 2, Y0 + .3, 3.16), (X1 - X0 + .3, .82, .16), 'masonry', tint=CREAM, lm=.3, bevel=.03); k.box((X0 + .3, (Y0 + Y1) / 2 + .5, 3.16), (.82, Y1 - Y0 - .1, .16), 'masonry', tint=CREAM, lm=.3, bevel=.03)
    P_ = [np.array([-10.2, y, 0]) for y in np.linspace(Y0 + .7, -24.7, 5)]; [k.box(p + [0, 0, .46], (.13, .13, .92), 'boards', tint=CREAM, lm=.25, bevel=.02) for p in P_]; [k.plank(P_[0] + [0, 0, z], P_[-1] + [0, 0, z], .045, .13, 'boards', tint=CREAM, lm=.3) for z in (.34, .70)]
def walls(k):
    from .plaza import run
    f, R = (lambda x, y, z=0.: np.array([x, y, z], float)), np.eye(3); q = dict(z0=F - .05, z1=RZ + .02, out='stucco', inn='stucco', t_out=PLUM, t_in='#5a52a8', trim=PINK)
    run(k, f, R, (BX1, BY0), (BX0, BY0), **q); run(k, f, R, (BX0, BY0), (BX0, BY1), **q); run(k, f, R, (BX0, BY1), (BX1, BY1), holes=[], **q); run(k, f, R, (BX1, BY1), (BX1, BY0), holes=[(1.7, 6.3, 0., 3.0), (7.6, 10.4, .95, 2.75)], **q)
    for x0, x1, y0, y1 in ((BX0 - .03, BX1 + .03, BY0 - .03, BY0), (BX0 - .03, BX0, BY0, BY1), (BX0 - .03, BX1 + .03, BY1, BY1 + .03), (BX1, BX1 + .03, BY1 - 1.7 + .1, BY1), (BX1, BX1 + .03, BY0, BY1 - 6.4)): k.box(((x0 + x1) / 2, (y0 + y1) / 2, .36), (x1 - x0, y1 - y0, .72), 'brick', lm=.4)
    [k.box((x, y, RZ / 2 + .05), (.36, .36, RZ + .1), 'stucco', tint='#2b2f78', lm=.4, bevel=.02) for x in (BX0, BX1) for y in (BY0, BY1)]
    k.floor(IX0, IX1, IY0, IY1, FZ, 'canvas', tint='#3a3778', lm=.8, surf='Carpet'); k.box((BX1 - TH / 2, BY1 - 4.0, FZ - .04), (TH + .5, 4.5, .08), 'sheetmetal', tint='#8890a0', lm=.3); V = np.array([(IX0, IY0, H), (IX1, IY0, H), (IX1, IY1, H), (IX0, IY1, H)]); k.raw(V[[0, 3, 2, 1]], [[0, 1, 2], [0, 2, 3]], 'stucco', tint='#231f48', lm=.6)
    # a carpet nobody would have at home
    rng = np.random.default_rng(9); a = lambda n, t=0.: np.linspace(0, 2 * np.pi, n + 1)[:-1] + t
    for i in range(95):
        c = np.array([rng.uniform(IX0 + .3, IX1 - .3), rng.uniform(IY0 + .3, IY1 - .3), FZ + .004]); s = rng.uniform(.10, .24); t = rng.uniform(0, 6.28); col = (PINK, GLOW, SUN, VIOLET, '#ff8a3a')[i % 5]; kind = i % 4
        if kind == 0: q = c + np.c_[s * np.cos(a(3, t)), s * np.sin(a(3, t)), np.zeros(3)]; k.raw(q, [[0, 1, 2]], 'canvas', tint=col, lm=.2, emit=.15, group=1, **NC)
        elif kind == 1: b = a(12); q = np.vstack([c + np.c_[s * .8 * np.cos(b), s * .8 * np.sin(b), 0 * b], c + np.c_[s * .55 * np.cos(b), s * .55 * np.sin(b), 0 * b]]); k.raw(q, [t_ for j in range(12) for t_ in ([12 + j, j, (j + 1) % 12], [12 + j, (j + 1) % 12, 12 + (j + 1) % 12])], 'canvas', tint=col, lm=.2, emit=.15, group=1, **NC)
        elif kind == 2:
            d, e = np.array([np.cos(t), np.sin(t), 0]), np.array([-np.sin(t), np.cos(t), 0]); z = [c + d * (j - 2) * s * .55 + e * s * .28 * (-1) ** j for j in range(5)]
            for p, r in zip(z[:-1], z[1:]): n = unit(np.cross([0, 0, 1.], r - p)) * .022; k.raw(np.array([p - n, r - n, r + n, p + n]), [[0, 1, 2], [0, 2, 3]], 'canvas', tint=col, lm=.1, emit=.15, group=1, **NC)
        else: q = c + np.c_[s * .30 * np.cos(a(7)), s * .30 * np.sin(a(7)), np.zeros(7)]; k.raw(q, [[0, j, j + 1] for j in range(1, 6)], 'canvas', tint=col, lm=.1, emit=.15, group=1, **NC)
def neon(k, pts, tint, r=.022, emit=5.): k.tube([np.array(p, float) for p in pts], r, 'neon_panel', 6, tint=tint, emit=emit, group=1, lm=.08, **NC)
def bulbs(k, a, b, sag, n, power=0., tint='#ffe2a8'):
    p = N.curve(a, b, sag, 13); k.tube(p, .010, 'rope', 4, tint=DARK, collide=False, lm=.03, caps=False)
    for i in range(n): t = (i + .5) / n * 12; j = int(t); c = p[j] + (p[min(j + 1, 12)] - p[j]) * (t - j); ball(k, c - [0, 0, .075], .055, 'neon_panel', (6, 4), tint=('#ffe2a8', '#ffb0d0', '#a8f0e8')[i % 3] if tint == 'mix' else tint, emit=5., group=1, lm=.03, **NC)
    if power: k.light('POINT', p[6] - [0, 0, .25], power, '#ffd9a0', group=1, radius=.3)

def front(k):
    """The side everybody sees from the gate."""
    x, y = BX1, BY1 - 4.0; B = lambda dy, z, s, m='stucco', dx=0., **q: k.box((x + dx, y + dy, z), (s[1], s[0], s[2]), m, **q)
    zs = 3.82; B(0, zs, (7.0, .26, 1.16), dx=.20, tint=INK, lm=.7, bevel=.05); [neon(k, [(x + .36, y - 3.35, zs + s * .49), (x + .36, y + 3.35, zs + s * .49)], c, .035, 6.) for s, c in ((-1, PINK), (1, GLOW))]; mark(k, (x + .345, y, zs), 90, 'LARPCADE', .76, 1)
    for i in range(17): t = -3.35 + 6.7 * i / 16; [ball(k, (x + .37, y + t, zs + s * .56), .045, 'neon_panel', (6, 4), tint='#ffe2a8', emit=6., group=1, lm=.03, **NC) for s in (-1, 1)]
    [k.light('POINT', (x + 1.5, y + dy, 3.8), 70, c, group=1, radius=.3) for dy, c in ((-2.4, '#ff9ac8'), (2.4, '#8af0e8'))]; neon(k, [(x + .16, y - 2.42, .1), (x + .16, y - 2.42, 3.12), (x + .16, y + 2.42, 3.12), (x + .16, y + 2.42, .1)], GLOW, .03); neon(k, [(x + .16, BY1 - 7.48, .80), (x + .16, BY1 - 7.48, 2.90), (x + .16, BY1 - 10.52, 2.90), (x + .16, BY1 - 10.52, .80), (x + .16, BY1 - 7.48, .80)], PINK, .025)
    mark(k, (x + .02, BY1 - 9.0, 3.42), 90, 'NO COINS NEEDED', .27, 1); k.box((x + .05, BY1 - 9.0, .90), (.10, 3.1, .10), 'masonry', tint=CREAM, lm=.2, bevel=.015)
    # a mat, two palms in pots, and the way up for those who bounce
    k.floor(BX1 + .3, BX1 + 2.2, y - 2.0, y + 2.0, F + .006, 'matting', tint=INK, lm=.4, surf='Carpet', collide=False)
    c = (-11.4, -28.6); a_ = np.linspace(0, 2 * np.pi, 25); k.mark('trampoline', (*c, .45), r=.85, h=8.4); k.tube([np.array([c[0] + .95 * np.cos(t), c[1] + .95 * np.sin(t), .42]) for t in a_], .10, 'matting', 8, tint=PINK, caps=False, lm=.3, csides=6); k.cyl((*c, .35), .92, .05, 'canvas', 24, tint='#343a44', surf='Rubber', lm=.4); [k.cyl((c[0] + .9 * np.cos(t), c[1] + .9 * np.sin(t), .0), .05, .4, 'sheetmetal', 7, tint=DARK, lm=.1) for t in a_[:-1:6]]
    for q in ((-11.0, -17.2), (-11.2, -25.9)): from .plaza import lamp; lamp(k, (*q, F), 3.5, 260)

def roof(k):
    k.raw(np.array([(BX0, BY0, RZ), (BX1, BY0, RZ), (BX1, BY1, RZ), (BX0, BY1, RZ)]), [[0, 1, 2], [0, 2, 3]], 'decking', tint='#d8c8b0', lm=.8); t, h = .26, .50
    for x0, x1, y0, y1 in ((BX0, BX1, BY0, BY0 + t), (BX0, -23.7, BY1 - t, BY1), (-22.1, BX1, BY1 - t, BY1), (BX0, BX0 + t, BY0 + t, BY1 - t), (BX1 - t, BX1, BY0 + t, BY1 - t)): c = ((x0 + x1) / 2, (y0 + y1) / 2); s = (x1 - x0, y1 - y0); k.box((*c, RZ + h / 2), (*s, h), 'stucco', tint=PLUM, lm=.4, skip='z'); k.box((*c, RZ + h + .04), (s[0] + .10, s[1] + .10, .09), 'masonry', tint=CREAM, lm=.3, bevel=.015)
    # the stage: boards, four posts, a tent
    x0, x1, y0, y1 = STAGE; n = 12; [k.box((x0 + (x1 - x0) * (i + .5) / n, (y0 + y1) / 2, RZ + .10), ((x1 - x0) / n - .02, y1 - y0, .20), 'boards', tint=('#c98f56', '#d9a566')[i % 2], lm=.5, bevel=.01) for i in range(n)]; neon(k, [(x0 - .02, y0, RZ + .10), (x0 - .02, y1, RZ + .10)], PINK, .02); neon(k, [(x0, y0 - .02, RZ + .10), (x1, y0 - .02, RZ + .10)], GLOW, .02)
    Q = [np.array([x, y, RZ]) for x, y in ((x0 + .15, y0 + .15), (x1 - .15, y0 + .15), (x1 - .15, y1 - .15), (x0 + .15, y1 - .15))]; [k.tube([p, p + [0, 0, 2.75]], [.09, .075], 'trunk', 9, tint=POST, lm=.3, csides=6) for p in Q]; e = .35; C = [np.array([x, y, RZ + 2.70]) for x, y in ((x0 - e, y0 - e), (x1 + e, y0 - e), (x1 + e, y1 + e), (x0 - e, y1 + e))]; apex = np.array([(x0 + x1) / 2, (y0 + y1) / 2, RZ + 4.0])
    for a in range(4):
        p, q = C[a], C[(a + 1) % 4]; m = 6
        for j in range(m): u, v = p + (q - p) * j / m, p + (q - p) * (j + 1) / m; tint = PINK if (j + a) % 2 else '#fff6e6'; k.raw(np.array([u, v, apex]), [[0, 1, 2]], 'canvas', tint=tint, lm=.5, collide=False); k.raw(np.array([u, v, apex]) - [0, 0, .03], [[0, 2, 1]], 'canvas', tint=tint, lm=.3, collide=False); w = (u + v) / 2 - [0, 0, .26]; o = unit(np.cross([0, 0, 1.], q - p)) * -.004; [k.raw(np.array([u, v, w]) + o * g, F_, 'canvas', tint=tint, lm=.1, **NC) for g, F_ in ((1, [[0, 2, 1]]), (-1, [[0, 1, 2]]))]
    V = np.array([*C, apex]); k.collider(np.vstack([V, V - [0, 0, .08]]), [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [5, 9, 6], [6, 9, 7], [7, 9, 8], [8, 9, 5]], 'Fabric'); [k.light('POINT', (x, y, RZ + 2.35), 55, c, group=1, radius=.25) for x, y, c in ((-15.2, -19.6, '#ffd0a0'), (-15.2, -22.0, '#ffb8d8'), (-17.6, -21.0, '#b8f0e8'))]
    # the terrace: strings of lights, benches, plants, and the biggest joystick in town
    pole = [np.array([x, y, RZ]) for x, y in ((-25.7, -28.7), (-25.7, -23.6), (-25.7, -18.7), (-19.6, -28.7), (-19.3, -24.4))]; [k.tube([p, p + [0, 0, 2.9]], .045, 'sheetmetal', 7, tint=DARK, lm=.1, csides=5) for p in pole]; t_ = lambda p: p + [0, 0, 2.85]
    for a, b, n_ in ((pole[0], pole[3], 10), (pole[3], pole[4], 8), (pole[4], pole[1], 11), (pole[1], pole[0], 9), (pole[1], pole[2], 8), (pole[2], pole[4], 13), (pole[4], Q[0] - [0, 0, .2], 5)): bulbs(k, t_(a), t_(b), .45, n_, 26, 'mix')
    from .plaza import bench; [bench(k, (x, y, RZ), w) for x, y, w in ((-24.7, -21.2, 90), (-24.7, -25.6, 90), (-22.6, -28.1, 180), (-21.6, -21.8, -90))]
    for x, y in ((-25.6, -19.6), (-25.6, -27.9), (-18.6, -28.6), (-24.6, -18.8)): pot(k, (x, y, RZ))
    c = np.array([-15.8, -27.0, RZ]); k.box(c + [0, 0, .40], (2.6, 2.6, .80), 'sheetmetal', tint=INK, lm=.5, bevel=.12); lathe(k, c + [0, 0, .80], [(.72, 0), (.66, .10), (.42, .22), (.20, .28), (0, .28)], 'matting', 20, tint=DARK, lm=.3); d = np.array([.34, .22, 1.95]); k.tube([c + [0, 0, .9], c + [0, 0, .9] + d], [.15, .13], 'sheetmetal', 10, tint='#dfe6ea', lm=.3); top = c + [0, 0, .9] + d; ball(k, top + unit(d) * .42, .58, 'matting', (18, 12), tint=RED, lm=.5); [lathe(k, c + [x, y, .80], [(.27, 0), (.27, .10), (.22, .16), (0, .17)], 'matting', 16, tint=t, lm=.2) for x, y, t in ((-.92, .90, GLOW), (-.92, .22, SUN), (-.92, -.46, PINK))]; k.mark('secret', top + unit(d) * .42 + [0, 0, .72], item='plaza_joystick')
def pot(k, c):
    lathe(k, c, [(.26, 0), (.34, .05), (.40, .42), (.44, .46), (.44, .52), (.36, .52), (.34, .44), (0, .44)], 'masonry', 16, tint='#f2e8d8', lm=.2); rng = np.random.default_rng(int(abs(c[0] * 10 + c[1]) * 7)); c = np.array(c, float)
    for i in range(3): a = i * 2.1 + rng.uniform(0, 1); puff(k.fol, c + [.16 * np.cos(a), .16 * np.sin(a), .72 + .10 * i], .38, rng, LEAF[i % 3], 16, .20, .9)
def stairs(k):
    """Up to the band. Fourteen steps along the north side."""
    n = 14; dz = (RZ - F) / n; dx = .585; x0 = -13.9; y = BY1 + .75
    for i in range(n): z = F + dz * (i + 1); k.box((x0 - dx * (i + .5), y, z - .05), (dx + .04, 1.42, .10), 'decking', tint=('#e8c48a', '#d9b06f')[i % 2], lm=.4, bevel=.012, surf='Wood')
    a, b = np.array([x0 + .1, y, F]), np.array([x0 - dx * n, y, RZ]); [k.plank(a + [0, s * .74, -.02], b + [0, s * .74, -.10], .07, .34, 'boards', tint='#a56a3a', lm=.3) for s in (-1, 1)]
    k.box((x0 - dx * n - .75, y, RZ - .05), (1.54, 1.42, .10), 'decking', tint='#e8c48a', lm=.4, bevel=.012); xe = x0 - dx * n - 1.5; [k.tube([(x, y + s * .62, F - .05), (x, y + s * .62, RZ - .1)], .07, 'trunk', 8, tint=POST, lm=.2, csides=6) for x in (x0 - dx * n - .1, xe) for s in (-1, 1)]
    for i in (0, 4, 8, 12): p = a + (b - a) * (i + .5) / n; k.tube([p + [0, .72, 0], p + [0, .72, .86]], .035, 'boards', 6, tint='#a56a3a', lm=.1)
    q = [a + (b - a) * t + [0, .72, .86] for t in (.036, .893)]; k.tube([q[0], q[1], (xe, y + .72, RZ + .86)], .045, 'boards', 7, tint='#a56a3a', lm=.2, csides=5); k.tube([(xe, y + .72, RZ + .86), (xe, y - .68, RZ + .86)], .045, 'boards', 7, tint='#a56a3a', lm=.1, csides=5); [k.tube([(xe, y + s, RZ), (xe, y + s, RZ + .86)], .035, 'boards', 6, tint='#a56a3a', lm=.1) for s in (.72, -.68)]
    mark(k, (x0 + .25, y + .775, .95), 180, 'TO THE BAND', .20, 1); mark(k, (x0 + .25, y + .705, .95), 0, 'TO THE BAND', .20, 1); k.box((x0 + .25, y + .74, .95), (1.5, .05, .34), 'boards', tint=DARK, lm=.2, bevel=.01); k.tube([(x0 + .85, y + .78, -.05), (x0 + .85, y + .78, 1.0)], .04, 'trunk', 7, tint=POST, lm=.1, csides=5)
    [bulbs(k, (x0 - dx * i, y + .72, F + dz * i + 1.0), (x0 - dx * (i + 7), y + .72, F + dz * (i + 7) + 1.0), .12, 6, 14) for i in (0, 7)]
def alley(k):
    """Behind the house: a ladder of pegs, a bin, and something for the curious."""
    for j in range(8): k.box((BX0 + 2.4 + .34 * (-1) ** j, BY0 - .14, .62 + j * .50), (.34, .26, .20), 'boards', tint=(PINK, GLOW, SUN)[j % 3], lm=.15, bevel=.04); k.box((BX0 - .14, BY0 + 3.4 + .34 * (-1) ** j, .62 + j * .50), (.26, .34, .20), 'boards', tint=(SUN, GLOW, PINK)[j % 3], lm=.15, bevel=.04)
    k.box((-16.4, -31.0, .55), (1.7, .8, 1.04), 'sheetmetal', tint='#3f8a5a', lm=.4, bevel=.05); k.box((-16.4, -31.0, 1.10), (1.78, .88, .08), 'sheetmetal', tint='#2f6a45', lm=.3, bevel=.02); P.crate(k, (-18.4, -31.0, F), (.8, .7, .75), 6); P.crate(k, (-19.3, -30.9, F), (.7, .7, .6), -14)
    mark(k, (-20.6, BY0 - .02, 2.2), 0, 'APES WERE HERE', .34, 2); k.mark('secret', (-29.0, -31.0, .55), item='plaza_alley'); k.light('POINT', (-21.0, -30.6, 2.9), 40, '#ffcf8a', group=1, radius=.15); k.light('POINT', (-28.2, -24.0, 2.9), 36, '#ffcf8a', group=1, radius=.15)

def arc(cx, cy, rx, ry=None, a0=0., a1=360., n=18): t = np.radians(np.linspace(a0, a1, n)); return [(cx + rx * np.cos(q), cy + (ry or rx) * np.sin(q)) for q in t]
# neon pictures: lines in a square from -1 to 1, each with its colour
ART = {
    'ape': [(PINK, arc(0, 0, .62, .60, n=25)), (PINK, arc(-.74, .04, .20, .24, 62, 298, 12)), (PINK, arc(.74, .04, .20, .24, -118, 118, 12)), (SUN, arc(-.22, .10, .25, .25, 20, 200, 10) + arc(0, -.16, .46, .32, 180, 360, 14) + arc(.22, .10, .25, .25, -20, 160, 10)), ('#ffffff', arc(-.21, .10, .075, .11, n=9)), ('#ffffff', arc(.21, .10, .075, .11, n=9)), ('#ffffff', arc(0, -.12, .28, .19, 200, 340, 9)),
            (SUN, [(-.40, .72), (-.46, 1.12), (-.20, .90), (0, 1.22), (.20, .90), (.46, 1.12), (.40, .72), (-.40, .72)])],
    'crab': [(PINK, arc(0, -.05, .58, .36, n=23)), (PINK, arc(-.80, .46, .24, .24, -60, 215, 13) + [(-.80, .46), (-.68, .25)]), (PINK, arc(.80, .46, .24, .24, 240, -35, 13) + [(.80, .46), (.68, .25)]), (PINK, [(-.54, .08), (-.80, .22)]), (PINK, [(.54, .08), (.80, .22)])] + [(PINK, [(s * .50, -.20 - .07 * j), (s * (.80 - .06 * j), -.24 - .14 * j), (s * (.84 - .10 * j), -.44 - .14 * j)]) for s in (-1, 1) for j in range(3)] + [('#ffffff', arc(s * .20, .44, .10, n=10)) for s in (-1, 1)] + [('#ffffff', [(s * .20, .34), (s * .16, .28)]) for s in (-1, 1)] + [('#ffffff', arc(0, .02, .20, .14, 205, 335, 7))],
    'banana': [(SUN, arc(-.10, .55, .95, .95, 200, 325, 16) + arc(.02, .72, .74, .84, 318, 212, 14) + [(-1.0, .23)]), (SUN, [(.68, .02), (.82, .20), (.72, .28), (.58, .16)]), ('#ffffff', arc(-.05, .62, .86, .92, 235, 285, 7)), (GLOW, [(-.42, .52), (-.22, .72)]), (GLOW, [(-.10, .40), (.06, .66)]), (GLOW, [(.20, .36), (.30, .64)])],
    'eel': [(GLOW, [(-1.0, -.10), (-.86, .20), (-.62, .26), (-.42, .04), (-.24, -.18), (0, -.22), (.18, -.02), (.34, .22), (.60, .30), (.86, .22), (.98, .04), (.84, -.10), (.60, -.06), (.44, -.14), (.24, -.42), (0, -.56), (-.32, -.48), (-.54, -.24), (-.70, -.10), (-1.0, -.10)]), ('#ffffff', arc(.74, .13, .055, n=8)), ('#ff8a3a', arc(1.28, .10, .12, .12, 40, 300, 9)), ('#ff8a3a', [(1.36, .18), (1.48, .26)]), (SUN, arc(.98, .52, .06, n=8)), (SUN, arc(1.10, .70, .04, n=7))]}
def picture(k, c, yaw, what, s):
    """One neon picture on a wall, its middle at c, s metres from the middle to the edge."""
    R, f = frame(c, yaw); [k.tube([f(x * s, -.05, y * s) for x, y in line], .024, 'neon_panel', 6, tint=c_, emit=5., group=1, lm=.05, **NC) for c_, line in ART[what]]
def room(k):
    """What is not a machine: neon along the ceiling, a round bench about a pillar, boards."""
    z = H - .14
    for a, b, c in (((IX0 + .1, IY0 + .1), (IX1 - .1, IY0 + .1), PINK), ((IX1 - .1, IY1 - .1), (IX0 + .1, IY1 - .1), GLOW), ((IX0 + .1, IY1 - .1), (IX0 + .1, IY0 + .1), VIOLET), ((IX1 - .1, IY0 + .1), (IX1 - .1, IY1 - .1), VIOLET)): neon(k, [(*a, z), (*b, z)], c, .030, 6.)
    for x0, x1, y0, y1 in ((IX0, IX1, IY0, IY0 + .02), (IX0, IX1, IY1 - .02, IY1), (IX0, IX0 + .02, IY0, IY1), (IX1 - .02, IX1, IY0, IY1 - 6.5)): k.box(((x0 + x1) / 2, (y0 + y1) / 2, FZ + .40), (max(.03, x1 - x0), max(.03, y1 - y0), .80), 'stucco', tint=INK, lm=.4, **NC); k.box(((x0 + x1) / 2, (y0 + y1) / 2, FZ + .83), (max(.05, x1 - x0), max(.05, y1 - y0), .05), 'boards', tint=PINK, lm=.2, **NC)
    for i, (x, y, p, c) in enumerate(((-16.4, -21.8, 230, '#ffe4c8'), (-16.2, -26.4, 210, '#c8f0ea'), (-20.4, -21.0, 210, '#ffd0e0'), (-20.4, -27.0, 230, '#ffe4c8'), (-23.6, -21.6, 210, '#c8f0ea'), (-23.6, -26.4, 210, '#ffd0e0'))): k.tube([(x, y, H), (x, y, H - .38)], .014, 'sheetmetal', 5, tint=DARK, lm=.05, **NC); lathe(k, (x, y, H - .66), [(.30, 0), (.28, .03), (.11, .24), (.04, .30)], 'sheetmetal', 16, tint=(PINK, GLOW, SUN)[i % 3], lm=.2, **NC); ball(k, (x, y, H - .66), .11, 'neon_panel', (10, 7), tint='#fff0dc', emit=6., group=1, lm=.05, **NC); k.light('POINT', (x, y, H - .84), p, c, group=1, radius=.25)
    c = np.array([-19.6, -24.0, FZ]); k.cyl(c, .30, H - FZ, 'stucco', 18, tint=PLUM, lm=.4); lathe(k, c, [(1.30, 0), (1.30, .30), (1.24, .38), (.66, .40), (.60, .92), (.52, 1.0), (.30, 1.0)], 'canvas', 28, tint=RED, lm=.6, surf='Fabric'); lathe(k, c, [(1.33, .02), (1.33, .10)], 'sheetmetal', 28, tint='#c8d0d8', lm=.1, collide=False); a = np.linspace(0, 2 * np.pi, 25); [neon(k, [c + [.325 * np.cos(t), .325 * np.sin(t), z_] for t in a], q, .022, 5.) for z_, q in ((1.5, GLOW), (1.7, PINK), (2.9, GLOW), (3.1, PINK))]
    picture(k, (-21.1, IY1, 3.16), 0, 'ape', .46); picture(k, (-17.95, IY0, 2.80), 180, 'eel', .74); picture(k, (-20.15, IY0, 2.72), 180, 'banana', .72); picture(k, (-23.0, IY0, 3.22), 180, 'crab', .62)
    # the best scores, on the wall between the hoops and the hammer
    x, z = -21.1, 1.72; k.box((x, IY1 - .035, z), (4.0, .07, 2.02), 'boards', tint='#c98f56', lm=.4, bevel=.02); k.mark('arcadeboard', (x, IY1 - .074, z), facing(0), w=3.76, h=1.78); neon(k, [(x - 2.06, IY1 - .06, z - 1.07), (x + 2.06, IY1 - .06, z - 1.07), (x + 2.06, IY1 - .06, z + 1.07), (x - 2.06, IY1 - .06, z + 1.07), (x - 2.06, IY1 - .06, z - 1.07)], SUN, .022)
    # a shelf for what the claw gave you
    R, f = frame((IX0, -28.22, FZ), 90); w, h_, d = 1.50, 1.26, .30; [k.box(f(0, -d / 2, .70 + h_ * j / 3), (w, d, .035), 'boards', R=R, tint='#d9a566', lm=.3) for j in range(4)]; [k.box(f(-w / 2 + w * i / 4, -d / 2, .70 + h_ / 2), (.035, d, h_), 'boards', R=R, tint='#d9a566', lm=.3) for i in range(5)]; k.mark('toyshelf', f(0, -d + .15, .70), facing(90), w=w, h=h_); mark(k, f(0, -.03, 2.22), 90, 'YOUR TOYS', .20, 1)
    mark(k, (IX1 - .02, BY1 - 9.0, 3.22), -90, 'JUST ONE MORE', .28, 1); mark(k, (-15.2, IY0 + .025, 2.5), 180, 'PLAY. AGAIN.', .36, 2); k.box((-15.2, IY0 + .012, 2.5), (2.7, .024, .66), 'stucco', tint=INK, lm=.3, **NC)

# ---- the machines ----------------------------------------------------------------------------------------------------
STEP = .40
def step(k, R, f, w, d=.80, h=STEP, tint='#5d52b4', c=GLOW):
    """Apes have no legs: their eyes are half a metre above whatever they lie on. So there is something to lie on in front of everything."""
    y = -.05 - d / 2; k.box(f(0, y, h / 2 - .02), (w, d, h - .04), 'stucco', R=R, tint=INK, lm=.4, bevel=.02); n = max(3, round(w / .22)); [k.box(f(-w / 2 + w * (i + .5) / n, y, h - .02), (w / n - .008, d + .03, .04), 'boards', R=R, tint=(tint, '#6b60c6')[i % 2], lm=.4, bevel=.008) for i in range(n)]; neon(k, [f(-w / 2, y - d / 2 - .018, h - .05), f(w / 2, y - d / 2 - .018, h - .05)], c, .012, 3.5)
def boxer(k, R, f): return lambda x, y, z, s, m='sheetmetal', **q: k.box(f(x, y, z), s, m, R=R, **q)
def glass(k, R, f, x, y, z, s): k.box(f(x, y, z), s, 'sheetmetal', R=R, visual=False, surf='Glass')
def marquee(k, R, f, yaw, y, z, w, h, text, th, c0=PINK, c1=GLOW, d=.20, i=1):
    k.box(f(0, y, z), (w, d, h), 'stucco', R=R, tint=INK, lm=.4, bevel=.03); [neon(k, [f(-w / 2 + .05, y - d / 2 - .012, z + s * (h / 2 - .05)), f(w / 2 - .05, y - d / 2 - .012, z + s * (h / 2 - .05))], c, .016) for s, c in ((-1, c0), (1, c1))]; mark(k, f(0, y - d / 2 - .012, z), yaw, text, th, i)

def hoops(k, R, f, yaw, no):
    B = boxer(k, R, f); D = 2.46; col = (RED, '#2f7fd8')[no]
    B(0, .06, .21, (1.50, .12, .42), tint=col, lm=.4, bevel=.02); B(0, .06, .455, (1.50, .13, .07), 'matting', tint=DARK, lm=.2, bevel=.02); [B(s * .72, D / 2, .45, (.06, D, .90), tint=col, lm=.4, bevel=.015) for s in (-1, 1)]
    V = np.array([f(-.69, .12, .36), f(.69, .12, .36), f(.69, D - .08, .64), f(-.69, D - .08, .64)]); k.raw(V, [[0, 1, 2], [0, 2, 3]], 'canvas', tint='#24305a', lm=.6); V2 = V + [0, 0, .003]; [k.raw(np.array([V2[0] + (V2[1] - V2[0]) * a + (V2[3] - V2[0]) * .02, V2[0] + (V2[1] - V2[0]) * b + (V2[3] - V2[0]) * .02, V2[0] + (V2[1] - V2[0]) * b + (V2[3] - V2[0]) * .98, V2[0] + (V2[1] - V2[0]) * a + (V2[3] - V2[0]) * .98]), [[0, 1, 2], [0, 2, 3]], 'canvas', tint=SUN, lm=.2, **NC) for a, b in ((.32, .345), (.655, .68))]
    B(0, D - .04, 1.53, (1.50, .08, 3.06), 'stucco', tint='#2b2f78', lm=.6); B(0, D - .10, 2.33, (1.20, .04, .34), tint=NIGHT, lm=.2, bevel=.01); neon(k, [f(-.66, D - .10, 1.15), f(-.66, D - .10, 2.05)], PINK, .018); neon(k, [f(.66, D - .10, 1.15), f(.66, D - .10, 2.05)], GLOW, .018)
    [k.tube([f(s * .72, y, .85), f(s * .72, y, 2.98)], .030, 'sheetmetal', 7, tint='#c8d0d8', lm=.1, **NC) for s in (-1, 1) for y in (.10, D - .10)]
    for s in (-1, 1): [k.tube([f(s * .72, .10, z), f(s * .72, D - .10, z)], .011, 'sheetmetal', 5, tint='#c8d0d8', lm=.05, **NC) for z in (1.20, 1.50, 1.80, 2.10, 2.40, 2.70)]; [k.tube([f(s * .72, y, .90), f(s * .72, y, 2.95)], .011, 'sheetmetal', 5, tint='#c8d0d8', lm=.05, **NC) for y in np.linspace(.44, D - .44, 5)]; glass(k, R, f, s * .72, D / 2, 1.93, (.04, D - .1, 2.10))
    B(0, D / 2 + .1, 3.00, (1.50, D - .2, .05), tint=INK, lm=.2); marquee(k, R, f, yaw, .10, 3.23, 1.56, .46, 'HOT HOOPS', .27, i=1); step(k, R, f, 1.44, .86, c=(PINK, GLOW)[no]); k.light('POINT', f(0, 1.1, 2.85), 80, '#fff0d8', group=1, radius=.12)
def bonk(k, R, f, yaw, no):
    B = boxer(k, R, f); col = ('#e8604a', '#f0963a')[no]; B(0, .46, .25, (.96, .92, .50), tint=col, lm=.4, bevel=.02); B(0, .46, .52, (1.00, .96, .04), 'stucco', tint='#f2d49a', lm=.5, bevel=.012, surf='Sand'); a = np.linspace(0, 2 * np.pi, 17)
    for i in range(9): c = np.array([(i % 3 - 1) * .21, .24 + (i // 3) * .21, .5415]); k.raw(np.array([f(*c)] + [f(c[0] + .078 * np.cos(t), c[1] + .078 * np.sin(t), c[2]) for t in a[:-1]]), [[0, 1 + j, 1 + (j + 1) % 16] for j in range(16)], 'stucco', tint='#1a1512', lm=.1, **NC); k.tube([f(c[0] + .080 * np.cos(t), c[1] + .080 * np.sin(t), .543) for t in a], .012, 'matting', 5, tint='#c98f56', caps=False, lm=.05, **NC)
    B(0, .90, 1.06, (.96, .06, 1.04), tint='#3a7fc0', lm=.5); B(0, .862, 1.20, (.82, .02, .44), tint=NIGHT, lm=.2)
    for j in range(5): x = -.38 + j * .19; k.raw(np.array([f(x - .10, .866, .56), f(x + .10, .866, .56), f(x, .866, .72 + .04 * (j % 2))]), [[0, 1, 2]], 'canvas', tint=('#58b0ff', '#8ad0ff')[j % 2], lm=.1, **NC)
    marquee(k, R, f, yaw, .84, 1.74, 1.04, .32, 'BONK A CRAB', .165, SUN, PINK, .16, 1); step(k, R, f, .96, .74, c=SUN); [neon(k, [f(s * .47, .86, .58), f(s * .47, .86, 1.52)], c, .014) for s, c in ((-1, SUN), (1, PINK))]; k.light('POINT', f(0, .15, 1.75), 32, '#fff0d8', group=1, radius=.12)
def arms(k, R, f, yaw, no):
    B = boxer(k, R, f); B(0, .38, .12, (1.00, .76, .24), tint=RED, lm=.4, bevel=.03); lathe(k, f(0, .34, .24), [(.27, 0), (.27, .04), (.23, .07), (0, .07)], 'sheetmetal', 22, tint='#c8d0d8', lm=.3); B(0, .84, 1.76, (.50, .14, 3.52), 'stucco', tint=INK, lm=.6, bevel=.02); [neon(k, [f(s * .235, .76, .34), f(s * .235, .76, 3.36)], c, .018, 6.) for s, c in ((-1, PINK), (1, GLOW))]
    B(.74, .86, 1.36, (.92, .06, .62), 'boards', tint='#c98f56', lm=.3, bevel=.015); B(.74, .825, 1.36, (.84, .02, .54), tint=NIGHT, lm=.2); marquee(k, R, f, yaw, .84, 3.58, 1.90, .40, 'TEST YOUR ARMS', .20, RED, SUN, .16, 1); k.light('POINT', f(.2, -.3, 2.6), 46, '#fff0d8', group=1, radius=.12)
def cabinet(k, R, f, yaw, name, col, c0, c1):
    w = .345; Y = lambda q, x: np.array([f(x, y, z) for y, z in q]); low = [(0., 0.), (.62, 0.), (.62, .60), (.24, .60), (0., .50)]; mid = [(.24, .60), (.62, .60), (.62, 1.20), (.40, 1.14)]; top = [(.16, 1.22), (.40, 1.14), (.62, 1.20), (.62, 1.46), (.14, 1.46)]
    for s in (-1, 1):
        for q in (low, mid, top): P_ = Y(q, s * w); o = R @ np.array([s * .024, 0, 0]); [k.poly(p if g else p[::-1], 'stucco', tint=col, lm=.4, collide=False) for p, g in ((P_ + o, s < 0), (P_, s > 0))]
        k.tube(Y([(0, .01), (0, .50), (.24, .60), (.40, 1.14), (.16, 1.22), (.14, 1.46), (.62, 1.46)], s * (w + .012)), .013, 'neon_panel', 5, tint=c0, emit=3.5, group=1, lm=.05, **NC)
    face = lambda a, b, m, t, **q: k.raw(np.array([f(-w, *a), f(w, *a), f(w, *b), f(-w, *b)]), [[0, 1, 2], [0, 2, 3]], m, tint=t, collide=False, **{'lm': .3, **q})
    face((0, 0), (0, .50), 'stucco', col); face((0, .50), (.24, .60), 'matting', INK); face((.24, .60), (.40, 1.14), 'sheetmetal', NIGHT); face((.40, 1.14), (.16, 1.22), 'sheetmetal', INK); face((.16, 1.22), (.14, 1.46), 'neon_panel', c1, emit=1.6, group=1); face((.14, 1.46), (.62, 1.46), 'stucco', col); n = np.array([.0, -.24, -.02]); mark(k, f(0, .140, 1.34), yaw, name, .098, 4)
    step(k, R, f, .74, .72, c=c0); k.box(f(0, .31, .29), (.74, .62, .58), 'stucco', R=R, visual=False, surf='Wood'); k.box(f(0, .50, 1.02), (.74, .28, .90), 'stucco', R=R, visual=False, surf='Wood')
def bricks(k, R, f, yaw, no): cabinet(k, R, f, yaw, 'BRICK BONK', (('#d8432f', SUN, SUN), ('#b8352f', PINK, SUN))[no][0], SUN, '#ffd070')
def eel(k, R, f, yaw, no): cabinet(k, R, f, yaw, 'HUNGRY EEL', ('#1f8a80', '#1f6f9a')[no], GLOW, '#9af0e0')
LANES = [PINK, SUN, GLOW, VIOLET]; DRUM = [(-.525, .15), (-.175, .07), (.175, .07), (.525, .15)]
def beat(k, R, f, yaw, no):
    B = boxer(k, R, f); step(k, R, f, 1.50, .80, c=VIOLET); B(0, .26, .14, (1.44, .30, .28), 'stucco', tint=INK, lm=.4, bevel=.03); a = np.linspace(0, 2 * np.pi, 21)
    for (x, y), c in zip(DRUM, LANES): lathe(k, f(x, y, 0.), [(.10, 0), (.14, .06), (.155, .24), (.155, .44), (.150, .455), (0, .455)], 'sheetmetal', 18, tint=c, lm=.3, surf='Rubber'); lathe(k, f(x, y, .456), [(.138, 0), (0, .002)], 'canvas', 18, tint='#fff6e6', lm=.2, collide=False); k.tube([f(x + .150 * np.cos(t), y + .150 * np.sin(t), .458) for t in a], .010, 'neon_panel', 5, tint=c, emit=2.5, group=1, caps=False, lm=.05, **NC)
    p0, p1 = (.40, .50), (1.28, 1.98); V = np.array([f(-.72, *p0), f(.72, *p0), f(.72, *p1), f(-.72, *p1)]); k.raw(V, [[0, 1, 2], [0, 2, 3]], 'sheetmetal', tint=NIGHT, lm=.4); k.raw(V[[0, 3, 2, 1]] + R @ np.array([0, .05, -.03]), [[0, 1, 2], [0, 2, 3]], 'stucco', tint=INK, lm=.2, collide=False)
    [neon(k, [f(x, p0[0] - .004, p0[1] + .006), f(x, p1[0] - .004, p1[1] + .006)], c, r, 3.) for x, c, r in ((-.71, PINK, .016), (-.35, '#6a70a0', .005), (0., '#6a70a0', .005), (.35, '#6a70a0', .005), (.71, VIOLET, .016))]; [B(s * .66, 1.24, .95, (.08, .10, 1.9), tint=INK, lm=.1) for s in (-1, 1)]
    for s in (-1, 1): B(s * 1.02, 1.16, .80, (.46, .44, 1.60), 'stucco', tint='#2a2450', lm=.4, bevel=.02); [lathe_y(k, R, f, s * 1.02, .935, z, r) for z, r in ((.45, .17), (1.02, .17), (1.38, .08))]
    marquee(k, R, f, yaw, 1.34, 2.56, 2.44, .50, 'APE BEAT', .32, VIOLET, GLOW, .18, 2); B(0, 1.30, 2.14, (1.44, .04, .24), tint=NIGHT, lm=.2, bevel=.01); [B(s * 1.0, 1.34, 1.95, (.10, .10, .75), tint=INK, lm=.1, **NC) for s in (-1, 1)]; k.light('POINT', f(0, .1, 2.5), 46, '#f0d8ff', group=1, radius=.15)
def lathe_y(k, R, f, x, y, z, r):
    """The cone of a loudspeaker, looking at the player."""
    a = np.linspace(0, 2 * np.pi, 17); rings = [(r, 0.), (r * .92, -.012), (r * .84, .0), (r * .34, .055), (r * .30, .045), (0.0, .03)]; V = np.array([f(x + q * np.cos(t), y + dy, z + q * np.sin(t)) for q, dy in rings for t in a]); m = 17; F_ = [t for j in range(len(rings) - 1) for i in range(16) for t in ([j * m + i, (j + 1) * m + i + 1, j * m + i + 1], [j * m + i, (j + 1) * m + i, (j + 1) * m + i + 1])]; k.raw(V, np.array(F_)[:, ::-1], 'matting', tint='#4a4e66', lm=.1, **NC)
def claw(k, R, f, yaw, no):
    B = boxer(k, R, f); B(0, .475, .28, (1.10, .95, .56), tint=VIOLET, lm=.5, bevel=.02); B(0, -.07, .47, (1.10, .16, .14), tint=INK, lm=.3, bevel=.03); lathe(k, f(-.44, -.07, .54), [(.070, 0), (.070, .012), (.058, .016), (0, .016)], 'sheetmetal', 14, tint=SUN, lm=.1, collide=False); R_, f_ = R, (lambda x, y, z=0.: f(x, y - .12, z)); step(k, R_, f_, 1.10, .74, c=PINK)
    z0, z1 = .565, 1.64; k.raw(np.array([f(-.52, .03, z0), f(.52, .03, z0), f(.52, .92, z0), f(-.52, .92, z0)]), [[0, 1, 2], [0, 2, 3]], 'canvas', tint='#2fa8a0', lm=.5, collide=False); k.raw(np.array([f(-.425, .155, z0 + .003), f(-.235, .155, z0 + .003), f(-.235, .345, z0 + .003), f(-.425, .345, z0 + .003)]), [[0, 1, 2], [0, 2, 3]], 'stucco', tint='#06070c', lm=.05, **NC)
    [B(x, y, z0 + .05, s, tint='#c8d0d8', lm=.05, **NC) for x, y, s in ((-.33, .152, (.21, .012, .10)), (-.33, .348, (.21, .012, .10)), (-.428, .25, (.012, .20, .10)), (-.232, .25, (.012, .20, .10)))]
    [k.tube([f(x, y, .56), f(x, y, z1)], .024, 'sheetmetal', 7, tint='#dfe6ea', lm=.1, **NC) for x in (-.52, .52) for y in (.03, .92)]; B(0, .475, z1 + .03, (1.10, .95, .08), tint=VIOLET, lm=.3, bevel=.02); B(0, .925, 1.10, (1.04, .03, 1.06), 'stucco', tint='#ffb8d8', lm=.4); [k.raw(np.array([f(x + .05 * np.cos(t), .906, z + .05 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 9)[:-1]]), [[0, j + 1, j] for j in range(1, 7)][::1], 'canvas', tint='#ff7ab8', lm=.05, **NC) for x, z in ((-.36, 1.45), (-.05, 1.32), (.30, 1.48), (.40, 1.15), (.12, 1.05), (-.28, 1.12))]
    glass(k, R, f, 0, .02, 1.10, (1.06, .03, 1.08)); [glass(k, R, f, s * .53, .475, 1.10, (.03, .92, 1.08)) for s in (-1, 1)]; marquee(k, R, f, yaw, .12, 1.90, 1.14, .36, 'THE CLAW', .21, PINK, SUN, .22, 1); k.light('POINT', f(0, .45, 1.52), 27, '#ffffff', group=1, radius=.08)

# ---- the band --------------------------------------------------------------------------------------------------------
def drums(k, R, f, yaw):
    """The shells. Skins and cymbals move, so the game draws them."""
    for x, y, z, r, h, c in ((-.36, .22, .50, .17, .20, RED), (0., .34, .56, .15, .18, RED), (.34, .30, .58, .14, .17, RED)): lathe(k, f(x, y, z - h), [(r * .96, 0), (r, .02), (r, h - .01), (r * .96, h), (0, h)], 'sheetmetal', 18, tint=c, lm=.3, collide=False); k.tube([f(x, y, .0), f(x, y, z - h)], .022, 'sheetmetal', 6, tint='#c8d0d8', lm=.05, **NC)
    step(k, R, f, 1.00, .70, .34, c=PINK); lathe_drum(k, R, f, 0., .74, .30, .29, .34); [k.tube([f(x, y, 0), f(x, y, z)], .016, 'sheetmetal', 6, tint='#c8d0d8', lm=.05, **NC) for x, y, z in ((-.68, .30, .70), (.68, .36, .86))]
def lathe_drum(k, R, f, x, y, z, r, d):
    """The big drum lies on its side and looks at the audience."""
    a = np.linspace(0, 2 * np.pi, 25); V = np.array([f(x + r * np.cos(t), y + q, z + r * np.sin(t)) for q in (-d / 2, d / 2) for t in a]); m = 25; k.raw(V, [t for i in range(24) for t in ([i, i + 1, m + i + 1], [i, m + i + 1, m + i])], 'sheetmetal', tint=RED, lm=.3, collide=False)
    for q, s in ((-d / 2, 1), (d / 2, -1)): W = np.vstack([[f(x, y + q, z)], V[:24] + R @ np.array([0, q + d / 2, 0])]); k.raw(W, [[0, 1 + i, 1 + (i + 1) % 24][::s] for i in range(24)], 'canvas', tint='#fff6e6', lm=.3, collide=False)
def xylophone(k, R, f, yaw): B = boxer(k, R, f); step(k, R, f, 1.10, .70, .34, c=SUN); [k.plank(f(-.58, y0, .46), f(.58, y1, .46), .05, .06, 'boards', tint='#a56a3a', lm=.2) for y0, y1 in ((.10, .16), (.44, .36))]; [k.tube([f(x, y, 0), f(x, y, .44)], .022, 'boards', 7, tint='#a56a3a', lm=.1, **NC) for x in (-.55, .55) for y in (.12, .42)]; B(0, .27, .16, (1.10, .06, .05), 'boards', tint='#a56a3a', lm=.1, **NC)
def piano(k, R, f, yaw):
    B = boxer(k, R, f); step(k, R, f, 1.06, .70, .34, c=GLOW); B(0, .42, .40, (1.12, .34, .80), tint='#1c1c28', lm=.5, bevel=.03); B(0, .14, .42, (1.12, .26, .08), tint='#1c1c28', lm=.4, bevel=.02); [B(s * .52, .10, .20, (.06, .14, .40), tint='#1c1c28', lm=.1) for s in (-1, 1)]; [B(s * .54, .12, .49, (.05, .24, .07), tint='#1c1c28', lm=.1) for s in (-1, 1)]; B(0, .235, .56, (1.00, .02, .10), 'canvas', tint=RED, lm=.05, **NC); B(0, .42, .82, (1.18, .40, .04), tint='#2a2a3a', lm=.3, bevel=.01); mark(k, f(0, .249 - .02, .70), yaw, 'LARPWAY', .07, 1)
def gong(k, R, f, yaw): step(k, R, f, .90, .60, .34, c=VIOLET); [k.tube([f(s * .52, .30, 0), f(s * .46, .30, 1.42)], .04, 'boards', 8, tint=RED, lm=.2, csides=5) for s in (-1, 1)]; k.tube([f(-.66, .30, 1.40), f(0, .30, 1.47), f(.66, .30, 1.40)], .045, 'boards', 8, tint=RED, lm=.2, csides=5); [k.plank(f(s * .52, .05, .03), f(s * .52, .55, .03), .10, .06, 'boards', tint=RED, lm=.1) for s in (-1, 1)]; [k.tube([f(s * .22, .30, 1.44), f(s * .22, .30, 1.12)], .010, 'rope', 4, lm=.03, **NC) for s in (-1, 1)]

def dress(k):
    rng = np.random.default_rng(78)
    for x in np.arange(-29., -11., 2.6): [puff(k.fol, (x + .7 * np.cos(a), Y0 - .9 + .5 * np.sin(a), 3.0), .85, rng, LEAF[j % 3], 22, .27, .8) for j, a in enumerate((0, 2.1, 4.2))]
    for y in np.arange(-29.6, -17., 2.7): [puff(k.fol, (X0 - .9 + .5 * np.cos(a), y + .7 * np.sin(a), 3.0), .85, rng, LEAF[(j + 1) % 3], 22, .27, .8) for j, a in enumerate((0, 2.1, 4.2))]
    from .plaza import bench; bench(k, (-11.3, -30.6, F), 0)
