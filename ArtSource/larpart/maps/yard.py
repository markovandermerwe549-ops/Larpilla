"""The training yard in the corner of the plaza: eight moves, and a bell to ring at the end of each.

Walk, jump, hug a post, swing from bar to bar, climb a chimney, run along a wall, slide, bounce.
West of it, between the yard and the gate, are the pads where the timed runs start, and the board that keeps the times.
"""
import numpy as np
from ..kit import rot, unit
from .. import nature as N
from .lake import frame, facing, bunting, puff, LEAF
X0, X1, Y0, Y1 = 10., 32., -34., -16.        # cut out of the meadow, along the lines of its grid
F = .035                                      # the floor
TEAL, RED, SUN, CREAM, NAVY, DARK, POST, SKY = '#17a596', '#d8432f', '#f2b632', '#fff3dc', '#2f5f9a', '#2f3a44', '#e0bd90', '#4f9be0'
EAST, WEST, DECK = np.array([28.6, -23.4]), np.array([15.6, -23.4]), 3.0
NC = dict(collide=False)
BELLS = [   # name, where it hangs, which way its little arm points (degrees, counter-clockwise from +x), where its sign stands, which way the sign looks (clockwise from +y)
    ('WALK', (23.2, -18.6, 1.42), 90, (12.2, -17.05, 0.), 180), ('JUMP', (30.6, -18.6, 3.20), 0, (24.0, -17.05, 0.), 180), ('CLIMB', (28.6, -20.95, 5.02), None, (30.35, -21.0, 0.), 270), ('SWING', (16.98, -23.4, 4.72), None, (26.55, -22.0, 3.02), 0),
    ('CHIMNEY', (15.6, -26.35, 4.72), None, (13.75, -28.4, 0.), 90), ('WALL RUN', (16.9, -32.6, 2.75), -90, (26.35, -32.4, 0.), 270), ('SLIDE', (28.6, -32.95, 2.30), -90, (29.75, -24.75, 3.02), 0), ('BOUNCE', (22.0, -28.4, 5.35), None, (24.6, -30.2, 0.), 90)]
# The timed runs: rings in the order they have to be passed. Seconds for gold, silver and bronze.
COURSES = [
    dict(id='fountain', name='FOUNTAIN LAP', level='EASY', start=(4.7, -19.6), pay=40, rings=[(2.2, -12.8, 1.0), (8.9, -5.6, 1.0), (9.3, 3.2, 1.0), (4.2, 9.4, 1.0), (-4.2, 9.4, 1.0), (-9.3, 3.2, 1.0), (-8.9, -5.6, 1.0), (-3.6, -12.6, 1.0), (0., -17.6, 1.0)], medals=(17., 23., 34.)),
    dict(id='yard', name='YARD RUN', level='MEDIUM', start=(6.2, -19.6), pay=80, rings=[(10.4, -20.4, 1.1), (25.0, -18.6, 1.5), (29.0, -18.6, 2.6), (28.6, -23.0, 3.9), (22.1, -23.4, 3.7), (15.6, -23.2, 3.9), (15.6, -28.6, 1.1), (17.1, -32.2, 2.1), (24.7, -32.2, 2.1), (22.0, -28.4, 3.6), (10.4, -20.4, 1.1)], medals=(26., 36., 55.)),
    dict(id='roofs', name='ROOF RUN', level='HARD', start=(7.7, -19.6), pay=150, rings=[(14.6, -15.0, 1.0), (25.0, -8.2, 2.6), (21.4, -10.6, 4.7), (19.6, -.8, 4.9), (21.6, 9.0, 4.7), (14.3, 9.4, 3.6), (13.2, 1.9, 3.4), (3.6, -12.6, 1.0), (0., -17.6, 1.0)], medals=(28., 40., 62.)),
    dict(id='top', name='TOP OF THE TOWN', level='EXPERT', start=(9.2, -19.6), pay=300, rings=[(-16.2, -1.9, 1.7), (-17.3, .3, 2.7), (-14.3, 3.9, 3.6), (-17.0, 6.6, 6.2), (-15.2, 18.6, 4.6), (-11.8, 18.2, 9.0), (0., 30.0, 9.0), (11.8, 18.2, 9.0), (2.1, .9, 7.2), (0., -13.2, 1.0)], medals=(48., 66., 100.)),
]
def ball(k, *a, **q): from . import plaza; plaza.ball(k, *a, **q)
def lathe(k, *a, **q): from . import plaza; plaza.lathe(k, *a, **q)
def patch(k, x0, x1, y0, y1, tint, z=.004, mat='matting', cut=.35):
    """A painted area with cut corners."""
    q = [(x0 + cut, y0), (x1 - cut, y0), (x1, y0 + cut), (x1, y1 - cut), (x1 - cut, y1), (x0 + cut, y1), (x0, y1 - cut), (x0, y0 + cut)]; V = np.array([(*p, F + z) for p in q]); k.raw(V, [[0, i, i + 1] for i in range(1, 7)], mat, tint=tint, lm=.6, **NC)
def outside(x, y):
    """Metres from the yard, for everything that has to keep away from it."""
    x, y = np.asarray(x, float), np.asarray(y, float); return np.hypot(np.maximum(0, np.maximum(X0 - x, x - X1)), np.maximum(0, np.maximum(Y0 - y, y - Y1)))
def within(x, y, m=0.): return (np.asarray(x) > X0 - m) & (np.asarray(x) < X1 + m) & (np.asarray(y) > Y0 - m) & (np.asarray(y) < Y1 + m)

def build(k, T):
    ground(k); walls(k); entrance(k); [tower(k, c, t, i) for i, (c, t) in enumerate(((EAST, RED), (WEST, TEAL)))]; walk(k); jump(k); post(k); bars(k); chimney(k); wallrun(k); slide(k); bounce(k); starts(k); dress(k, T)
    for i, (name, p, arm, at, yaw) in enumerate(BELLS): hang(k, name, p, arm); board(k, at, yaw, name, i); k.mark('bell', p, 0, item=name, index=i)

def ground(k):
    k.floor(X0, X1 - .6, Y0 + .6, Y1, F, 'matting', tint='#54b3a7', lm=.7, surf='Carpet'); k.floor(3.4, X0, -23.7, Y1, .03, 'paving', tint='#fff2dc', lm=.7)
    patch(k, 11.6, 23.6, -20.0, -17.4, '#f4cf6a'); patch(k, 23.9, 31.2, -20.0, -17.4, '#f0907c'); patch(k, 17.4, 26.8, -25.1, -21.7, '#5a94d8'); patch(k, 13.4, 17.8, -29.6, -25.2, '#f4cf6a'); patch(k, 15.6, 26.2, -33.2, -30.9, '#5a94d8'); patch(k, 27.5, 29.7, -33.2, -25.2, '#cdebf4')
    a = np.linspace(0, 2 * np.pi, 33); [k.raw(np.vstack([[[22., -28.4, F + z]], np.c_[22. + r * np.cos(a), -28.4 + r * np.sin(a), np.full(33, F + z)]]), [[0, i, i + 1] for i in range(1, 33)], 'matting', tint=t, lm=.6, **NC) for r, z, t in ((2.0, .004, CREAM), (1.75, .008, '#f0907c'))]
def walls(k):
    for c, s in (((21.0, -33.7, 1.4), (22.0, .6, 3.4)), ((31.7, -24.7, 1.4), (.6, 17.4, 3.4))): k.box(c, s, 'brick', lm=.7)
    k.box((21.0, -33.7, 3.16), (22.3, .82, .16), 'masonry', tint=CREAM, lm=.3, bevel=.03); k.box((31.7, -24.5, 3.16), (.82, 17.9, .16), 'masonry', tint=CREAM, lm=.3, bevel=.03)
    def fence(a, b, n):
        a, b = np.array(a, float), np.array(b, float); P = [a + (b - a) * i / n for i in range(n + 1)]; [k.box((*p, .46), (.13, .13, .92), 'boards', tint=CREAM, lm=.25, bevel=.02) for p in P]; [k.plank((*a, z), (*b, z), .045, .13, 'boards', tint=CREAM, lm=.3) for z in (.34, .70)]
    fence((X0 + .3, Y1 - .15), (11.6, Y1 - .15), 1); fence((14.8, Y1 - .15), (31.3, Y1 - .15), 9); fence((X0 + .3, Y1 - .15), (X0 + .3, -18.35), 1); fence((X0 + .3, -22.45), (X0 + .3, -33.3), 6)
def entrance(k):
    R, f = frame((X0 + .3, -20.4, F), -90)
    for s in (-1, 1): k.tube([f(s * 1.95, 0, -.05), f(s * 1.95, 0, 3.05)], .13, 'trunk', 11, tint=POST, lm=.3, csides=7); ball(k, f(s * 1.95, 0, 3.12), .17, 'canvas', (12, 8), tint=RED, lm=.2); [k.tube([f(s * 1.95 + .145 * np.cos(t), .145 * np.sin(t), z) for t in np.linspace(0, 2 * np.pi, 11)], .020, 'rope', 5, caps=False, lm=.05, **NC) for z in (.55, .60, .65, 2.3, 2.35)]
    k.box(f(0, 0, 2.62), (3.95, .12, .74), 'stucco', R=R, tint=DARK, lm=.5, bevel=.04); [k.box(f(0, y, 2.62 + z), (3.99, .03, .06), 'neon_panel', R=R, tint=SUN, emit=4., group=1, lm=.1, **NC) for z in (-.33, .33) for y in (-.065, .065)]
    k.mark('label', f(0, -.064, 2.62), facing(-90), item='TRAINING YARD', h=.40, index=1); k.mark('label', f(0, .064, 2.62), facing(90), item='SEE YOU SOON', h=.36, index=2); k.light('POINT', f(0, -.8, 2.3), 40, '#ffe2a8', group=1, radius=.3)
def board(k, at, yaw, name, i):
    """A sign on a post. What it says is written by the game."""
    p = np.array(at, float); p[2] = max(p[2], F); R, f = frame(p, facing(yaw)); k.tube([f(0, .03, 0), f(0, .03, 1.40)], .045, 'trunk', 8, tint=POST, lm=.2, csides=5); k.box(f(0, 0, 1.12), (1.16, .05, .86), 'boards', R=R, tint='#c98f56', lm=.4, bevel=.015); k.mark('drill', f(0, -.034, 1.12), yaw, item=name, index=i, w=1.04, h=.74)
def hang(k, name, p, arm):
    """What each bell hangs from, where it does not hang from something that is already there."""
    p = np.array(p, float)
    if arm is None: return
    d = rot(rz=arm) @ np.array([1., 0, 0]); foot = p + d * {'WALK': .95, 'SLIDE': .30}.get(name, .82); top = p + [0, 0, .10]
    if name == 'WALK': k.tube([[foot[0], foot[1], F - .05], [*foot[:2], top[2] + .05]], .055, 'trunk', 9, tint=POST, lm=.2, csides=6)
    k.tube([top - d * .10, foot * [1, 1, 0] + [0, 0, top[2]]], .032, 'sheetmetal', 8, tint=DARK, lm=.1, csides=5); k.tube([foot * [1, 1, 0] + [0, 0, top[2] - .30], (top + foot * [1, 1, 0] + [0, 0, top[2]]) / 2 - [0, 0, .01]], .020, 'sheetmetal', 6, tint=DARK, lm=.1, **NC) if name != 'WALK' else None

def walk(k):
    """Paw prints: left, right, left."""
    a = np.linspace(0, 2 * np.pi, 11)[:-1]
    for i in range(11):
        s = (-1) ** i; c = np.array([12.9 + .88 * i, -18.6 + s * .36, F + .009]); k.raw(np.vstack([[c], c + np.c_[.15 * np.cos(a), .12 * np.sin(a), 0 * a]]), [[0, 1 + j, 1 + (j + 1) % 10] for j in range(10)], 'matting', tint=DARK, lm=.1, **NC)
        for y, x in ((-.10, .20), (0., .25), (.10, .20)): q = c + [x, y, 0]; b = a[::2]; k.raw(np.vstack([[q], q + np.c_[.085 * np.cos(b), .042 * np.sin(b), 0 * b]]), [[0, 1 + j, 1 + (j + 1) % 5] for j in range(5)], 'matting', tint=DARK, lm=.05, **NC)
def jump(k):
    for x, h, t in ((25.0, .55, SUN), (27.0, 1.10, TEAL), (29.0, 1.65, RED)): k.box((x, -18.6, F + h / 2 - .05), (1.72, 2.3, h + .1 - .10), 'canvas', tint=t, lm=.6, bevel=.05); k.box((x, -18.6, F + h - .05), (1.80, 2.38, .10), 'matting', tint=CREAM, lm=.4, bevel=.03, surf='Fabric')
def tower(k, c, tint, i):
    """Four posts, a deck, rails where nothing starts, and a tent on top."""
    c = np.array([*c, F]); f = lambda x, y, z: c + [x, y, z]; w = 1.5; D = DECK - F
    for sx in (-1, 1):
        for sy in (-1, 1): k.tube([f(sx * 1.40, sy * 1.40, -.05), f(sx * 1.40, sy * 1.40, 5.25)], [.15, .12], 'trunk', 10, tint=POST, lm=.3, csides=7)
    for j in range(8): k.box(f(0, -1.5 + .375 * (j + .5), D - .05), (3.0, .355, .10), 'boards', tint=('#e8c48a', '#d9b06f')[j % 2], lm=.6, bevel=.012)
    [k.plank(f(x, -1.45, D - .19), f(x, 1.45, D - .19), .12, .18, 'boards', tint='#a56a3a', lm=.2) for x in (-1.2, 1.2)]
    rail = lambda a, b: (k.tube([f(*a, D + .80), f(*b, D + .80)], .048, 'boards', 8, tint='#a56a3a', lm=.2), [k.tube([f(*a, D + z), f(*b, D + z)], .020, 'rope', 5, lm=.05) for z in (.28, .54)])
    if i == 0: rail((1.40, -1.40), (1.40, 1.40)); rail((-1.40, -1.40), (-.80, -1.40)); rail((.80, -1.40), (1.40, -1.40))        # open to the bars, the slide and the post
    else: rail((-1.40, -1.40), (-1.40, 1.40))                                                                                   # open to the bars, the chimney and the ladder
    zt = 5.20; apex = f(0, 0, 6.75); e = 1.85; C = [f(-e, -e, zt), f(e, -e, zt), f(e, e, zt), f(-e, e, zt)]
    for a in range(4):
        p, q = C[a], C[(a + 1) % 4]; n = 4
        for j in range(n): u, v = p + (q - p) * j / n, p + (q - p) * (j + 1) / n; t = tint if (j + a) % 2 else '#fff6e6'; k.raw(np.array([u, v, apex]), [[0, 1, 2]], 'canvas', tint=t, lm=.5, collide=False); k.raw(np.array([u, v, apex]) - [0, 0, .03], [[0, 2, 1]], 'canvas', tint=t, lm=.3, collide=False); m = (u + v) / 2 - [0, 0, .26]; o = unit(np.cross([0, 0, 1.], q - p)) * -.004; [k.raw(np.array([u, v, m]) + o * g, F_, 'canvas', tint=t, lm=.1, **NC) for g, F_ in ((1, [[0, 2, 1]]), (-1, [[0, 1, 2]]))]
    V = np.array([*C, apex]); k.collider(np.vstack([V, V - [0, 0, .08]]), [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [5, 9, 6], [6, 9, 7], [7, 9, 8], [8, 9, 5]], 'Fabric'); k.tube([apex - [0, 0, .1], apex + [0, 0, .95]], .025, 'sheetmetal', 6, tint=DARK, lm=.1, **NC); q = apex + [0, 0, .92]; [k.raw(np.array([q, q - [0, 0, .42], q + [.78, 0, -.21]]) + [0, .004 * g, 0], F_, 'canvas', tint=tint, lm=.1, **NC) for g, F_ in ((1, [[0, 1, 2]]), (-1, [[0, 2, 1]]))]
    if i == 1:   # the way up for everybody: pegs on a board
        k.box(f(.0, 1.56, D / 2 - .05), (1.9, .10, D - .10), 'boards', tint='#c98f56', lm=.6, bevel=.02); [k.box(f((-1) ** j * .36, 1.70, .52 + j * .47), (.30, .22, .15), 'boards', tint=(RED, SUN, TEAL)[j % 3], lm=.1, bevel=.03) for j in range(6)]
def post(k):
    p = np.array([28.6, -20.95, 0.]); k.tube([p + [0, 0, -.05], p + [0, 0, 4.55]], [.20, .18], 'trunk', 14, tint=POST, lm=.5, csides=10); [k.tube([p + [.20 * np.cos(t), .20 * np.sin(t), z] for t in np.linspace(0, 2 * np.pi, 13)], .022, 'rope', 5, caps=False, lm=.05, **NC) for z in (.45, .50, 2.2, 2.25, 4.3)]
    q = p + [0, 0, 4.55]; k.tube([q + [.0, .16, -.1], q + [0, .16, .52], q + [0, .08, .60], q + [0, -.02, .60]], .022, 'sheetmetal', 7, tint=DARK, lm=.1, **NC)
def bars(k):
    y, z = WEST[1], 4.05; a, b = WEST[0] + 1.42, EAST[0] - 1.42
    for s in (-1, 1): k.tube([(a, y + s * .66, z), (b, y + s * .66, z)], .046, 'sheetmetal', 9, tint=TEAL, lm=.2, csides=6); m = (a + b) / 2; k.tube([(m, y + s * .66, F - .05), (m, y + s * .66, z)], .062, 'sheetmetal', 9, tint=TEAL, lm=.2, csides=6)
    n = 12; [k.tube([(x, y - .66, z), (x, y + .66, z)], .038, 'sheetmetal', 8, tint=RED if i % 2 else SUN, lm=.1, csides=6, surf='Rope') for i, x in enumerate(np.linspace(a + .55, b - .55, n))]
    k.tube([(17.0, y - 1.4, 4.82), (17.0, y + 1.4, 4.82)], .040, 'trunk', 8, tint=POST, lm=.1, csides=5)
def chimney(k):
    """Two walls to jump between, with arrows from one to the other."""
    c = np.array([WEST[0], -26.3, F])
    for s, t in ((-1, '#f6c04a'), (1, '#ff8f6a')):
        k.box(c + [s * .99, 0, 2.55], (.28, 2.5, 5.2), 'stucco', tint=t, lm=.8, bevel=.03); k.box(c + [s * .99, 0, 5.18], (.36, 2.6, .10), 'masonry', tint=CREAM, lm=.2, bevel=.02)
        for j in range(3):
            z = .85 + j * 1.35 + (.675 if s > 0 else 0); x = s * (.99 - .142); q = np.array([c + [x, d * .34, z + e] for d, e in ((-1, -.22), (0, .10), (1, -.22), (1, .06), (0, .38), (-1, .06))]); Fq = [[0, 1, 4], [0, 4, 5], [1, 2, 3], [1, 3, 4]]; k.raw(q, Fq if s < 0 else [t_[::-1] for t_ in Fq], 'canvas', tint='#fffdf6', lm=.1, **NC)
    k.tube([c + [-.9, -.05, 4.80], c + [.9, -.05, 4.80]], .035, 'sheetmetal', 8, tint=DARK, lm=.1, csides=5)
def wallrun(k):
    for x, t in ((24.7, SUN), (17.1, TEAL)): k.box((x, -32.2, F + .56), (2.2, 2.0, 1.12), 'boards', tint=t, lm=.6, bevel=.04); k.box((x, -32.2, F + 1.15), (2.3, 2.1, .08), 'matting', tint=CREAM, lm=.4, bevel=.02, surf='Fabric'); [k.box((x + s * 1.06, -32.2, F + .56), (.12, 2.08, 1.10), 'boards', tint='#a56a3a', lm=.1, bevel=.02) for s in (-1, 1)]
    k.box((20.9, -33.36, 1.95), (5.4, .10, 1.9), 'matting', tint='#f4cf6a', lm=.6, bevel=.02); [k.raw(np.array([[23.0 - i * 1.0 - d, -33.304, 1.95 + e] for d, e in ((0, -.30), (.32, 0.), (0, .30), (.28, .30), (.60, 0.), (.28, -.30))]), [[0, 4, 1], [0, 5, 4], [1, 3, 2], [1, 4, 3]], 'canvas', tint='#ffffff', lm=.1, **NC) for i in range(4)]
def slide(k):
    """Ice from the deck to the ground, with a lip that lets you fly."""
    P = np.array([(-24.86, 3.0), (-25.4, 2.90), (-26.2, 2.42), (-27.2, 1.72), (-28.2, 1.05), (-29.1, .60), (-29.9, .42), (-30.6, .45), (-31.2, .66)]); w = .78; x = EAST[0]; n = len(P); V = np.array([[x + s * w, y, z + dz] for dz in (0., -.09) for y, z in P for s in (-1, 1)]); m = 2 * n; Q = []
    for i in range(n - 1): a = 2 * i; Q += [[a, a + 2, a + 3], [a, a + 3, a + 1], [m + a, m + a + 3, m + a + 2], [m + a, m + a + 1, m + a + 3], [a, m + a, m + a + 2], [a, m + a + 2, a + 2], [a + 1, a + 3, m + a + 3], [a + 1, m + a + 3, m + a + 1]]
    Q += [[m - 2, 2 * m - 2, 2 * m - 1], [m - 2, 2 * m - 1, m - 1], [0, 1, m + 1], [0, m + 1, m]]; Q = np.array(Q); fn = np.cross(V[Q[:, 1]] - V[Q[:, 0]], V[Q[:, 2]] - V[Q[:, 0]]); top = np.arange(len(Q)) % 8 < 2; Q[:8 * (n - 1)] = np.where((top[:8 * (n - 1)] & (fn[:8 * (n - 1), 2] < 0))[:, None], Q[:8 * (n - 1), ::-1], Q[:8 * (n - 1)])
    k.raw(V, Q, 'tiles', tint='#d2f0ff', lm=.7, surf='Ice', two=True)
    for s in (-1, 1): k.tube([(x + s * w, y, z + .10) for y, z in P], .075, 'sheetmetal', 8, tint=TEAL, lm=.2, csides=5, surf='Plastic'); [k.tube([(x + s * (w - .1), y, F - .05), (x + s * (w - .1), y, z - .08)], .055, 'trunk', 7, tint=POST, lm=.1, csides=5) for y, z in (P[2], P[4])]
    k.box((x, -33.30, 1.60), (2.5, .22, 2.5), 'canvas', tint=RED, lm=.5, bevel=.08); [k.box((x + d, -33.18, 1.60), (.05, .04, 2.3), 'canvas', tint=CREAM, lm=.1, **NC) for d in (-.62, 0, .62)]
def bounce(k):
    c = np.array([22.0, -28.4, F]); k.mark('trampoline', c + [0, 0, .44], r=1.0, h=8.7); a = np.linspace(0, 2 * np.pi, 29); k.tube([c + [1.10 * np.cos(t), 1.10 * np.sin(t), .41] for t in a], .11, 'matting', 8, tint=RED, caps=False, lm=.3, csides=6); k.cyl(c + [0, 0, .33], 1.06, .05, 'canvas', 28, tint='#343a44', surf='Rubber', lm=.4); [k.cyl(c + [1.05 * np.cos(t), 1.05 * np.sin(t), 0], .05, .4, 'sheetmetal', 7, tint=DARK, lm=.1) for t in a[:-1:5]]
    for s in (-1, 1): k.tube([c + [s * 1.75, 0, -.05], c + [s * 1.75, 0, 4.6], c + [s * 1.45, 0, 5.25], c + [s * .75, 0, 5.52], c + [0, 0, 5.56]], [.10, .09, .08, .07, .06], 'sheetmetal', 10, tint=TEAL, lm=.2, csides=6)
def starts(k):
    """Four pads and a big board. Step on a pad and its rings light up."""
    for i, t in enumerate(('#58c26a', '#f2b632', '#ef6a3a', '#a04ad8')): c = np.array([4.7 + 1.5 * i, -19.6, .03]); lathe(k, c, [(.66, 0), (.66, .05), (.60, .075), (.50, .075), (.50, .060), (0, .060)], 'matting', 30, tint=t, lm=.4, surf='Carpet'); a = np.linspace(0, 2 * np.pi, 25); k.raw(np.vstack([[c + [0, 0, .064]], c + np.c_[.46 * np.cos(a), .46 * np.sin(a), np.full(25, .064)]]), [[0, j, j + 1] for j in range(1, 25)], 'terrazzo', tint='#ffffff', lm=.4, **NC); k.mark('runpad', c + [0, 0, .08], 0, index=i)
    c = np.array([6.95, -22.75, .03]); R, f = frame(c, 180); [k.tube([f(s * 1.98, .10, -.05), f(s * 1.98, .10, 2.75)], .085, 'trunk', 9, tint=POST, lm=.3, csides=6) for s in (-1, 1)]; k.box(f(0, 0, 1.52), (3.86, .08, 2.12), 'boards', R=R, tint='#c98f56', lm=.5, bevel=.02); k.mark('runboard', f(0, -.055, 1.52), facing(180), w=3.6, h=1.86); k.box(f(0, .02, 2.78), (4.3, .62, .07), 'shingles', R=R @ rot(rx=-14), tint='#ffffff', lm=.2, bevel=.01); k.light('POINT', f(0, -1.1, 2.5), 60, '#ffe2b8', group=1, radius=.25)
    # an arrow beside the path, for everybody who has just arrived
    p = np.array([4.25, -15.05, .03]); k.tube([p, p + [0, 0, 1.95]], .06, 'trunk', 8, tint=POST, lm=.2, csides=6); q = p + [.25, -.09, 1.55]; A = np.array([[-.80, 0, -.20], [.62, 0, -.20], [.98, 0, 0], [.62, 0, .20], [-.80, 0, .20]]) @ rot(ry=8).T + q; k.poly(A, 'boards', thick=.06, tint=SUN, lm=.3); k.mark('label', q + [-.02, -.066, 0], 180, item='TRAINING YARD', h=.17, index=5)
def dress(k, T):
    from . import plaza; rng = np.random.default_rng(77); [plaza.lamp(k, p, 3.5, 300) for p in ((11.7, -23.6, F), (24.2, -21.0, F), (12.4, -32.3, F), (30.6, -28.6, F))]
    bunting(k, (17.1, -22.0, 5.1), (27.1, -22.0, 5.1), .7, 16, 1); bunting(k, (14.1, -24.9, 5.1), (12.4, -32.3, 3.5), .6, 11, 3); bunting(k, (30.1, -24.9, 5.1), (30.6, -28.6, 3.5), .4, 6, 0)
    for x in np.arange(12.2, 31., 2.6): [puff(k.fol, (x + .7 * np.cos(a), -34.9 + .5 * np.sin(a), 3.0), .85, rng, LEAF[j % 3], 26, .27, .8) for j, a in enumerate((0, 2.1, 4.2))]
    for y in np.arange(-31.6, -17., 2.7): [puff(k.fol, (32.9 + .5 * np.cos(a), y + .7 * np.sin(a), 3.0), .85, rng, LEAF[(j + 1) % 3], 26, .27, .8) for j, a in enumerate((0, 2.1, 4.2))]
    for x, y, yaw in ((12.0, -25.6, 90), (12.0, -28.2, 90)): plaza.bench(k, (x, y, F), yaw)
