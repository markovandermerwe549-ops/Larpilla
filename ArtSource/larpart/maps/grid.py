"""The Grid: an arena drawn on a one-metre lattice, floating in the night. BETA.

Everything stands on whole or half metres, so the lines on the floor run on up the walls and over the blocks. Four
quarters, each the last one turned by ninety degrees: a tower in the corner with a deck and a perch, a ramp up one
side, pillars to leap along the other, and a slab in the air on the way to the core. The core is a deck on four legs
round a pole. A one-metre gap, a pole or a pillar can all be climbed with a hand on each side.
"""
import numpy as np
from ..kit import Kit
from ..textures import LAYERS
CYAN, ORANGE, PINK, SUN, VIOLET, ICE = '#17e0cf', '#ff7a1f', '#ff3f86', '#ffc23a', '#5a63ff', '#9fd8ff'
HALF, TALL = 13, 6
CAMS = [((-7.2, -12.4, 1.1), (3, 4, 1.9), 20), ((12.6, -6.6, 5.6), (-4, 5, .4), 20), ((9.2, 9.2, 3.5), (-4, -5, 1.2), 20), ((3.2, -6.8, .7), (-3, 6, 2.2), 20), ((-12, 2, 5.4), (5, -1, .8), 20), ((6.8, 1.2, .6), (10, 11, 2.6), 20)]
BOX = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) / 2; FACES = dict(x=(0, 1, 3, 2), X=(4, 6, 7, 5), y=(0, 4, 5, 1), Y=(2, 3, 7, 6), z=(0, 2, 6, 4), Z=(1, 5, 7, 3))

class Quarter:
    """Builds in the first quarter of the arena and turns the result into place."""
    def __init__(s, k, q, color): s.k, s.q, s.color = k, q, color; a = q * np.pi / 2; s.R = np.round(np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]]))
    def at(s, *p): return s.R @ np.array(p, float)
    def yaw(s, y=0.): return y - 90 * s.q   # yaw 0 looks along +Y and grows clockwise
    def solid(s, V, F, mat='gridlight', tint='#ffffff', emit=.0, **q): s.k.raw(np.asarray(V, float) @ s.R.T, F, mat, off=(0, 0), tint=tint, emit=emit, **q)
    def block(s, x0, x1, y0, y1, z0, z1, mat='gridlight', tint=None, emit=.34, skip='', edge='tv', **q):
        """A box from corner to corner with glowing edges. edge: t the top ones, v the upright ones, b the bottom ones."""
        lo, hi = np.array([x0, y0, z0], float), np.array([x1, y1, z1], float); V = (lo + hi) / 2 + BOX * (hi - lo); s.solid(V, [t for n, f in FACES.items() if n not in skip for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))], mat, tint or s.color, emit, **q)
        w = .032; c = s.color
        for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):
            for z, on in ((z1, 't' in edge), (z0, 'b' in edge)):
                if on: s.strip((*a, z), (*b, z), w, c)
            if 'v' in edge: s.strip((*a, z0), (*a, z1), w, c)
    def strip(s, a, b, w=.032, color=None, emit=3.4):
        a, b = np.array(a, float), np.array(b, float); d = np.abs(b - a); size = np.where(d > 1e-6, d + w, w); V = (a + b) / 2 + BOX * size; s.solid(V, [t for f in FACES.values() for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))], 'neon_panel', color or s.color, emit, collide=False, lm=.12)
    def light(s, p, power, color=None, r=.15): s.k.light('POINT', s.at(*p), power, color or s.color, radius=r)

def build():
    k = Kit('Grid', LAYERS['interior']); k.flags.update(atlas='interior', pulse='steady', lm_res=2048, sky=('#20264e', 1.5), sky_show=.8, sky_top='#070a1e', sky_low='#5a2a78', exposure=1.7, fog=('#1c1440', .0075), probe_step=(3.0, 3.0, 1.7), probe_top=9.)
    ground(k); core(k)
    for q, c in enumerate((CYAN, ORANGE, CYAN, ORANGE)): quarter(Quarter(k, q, c)); side(Quarter(k, q, (VIOLET, PINK)[q % 2]), q)
    k.light('SUN', (0, 0, 20), 5.2, '#cfd4ff', dir=(-.42, .60, -.80), angle=.05); k.light('AREA', (0, 0, 13), 700, '#8fa6ff', (22, 22)); k.fence(-HALF, HALF, -HALF, HALF, TALL, TALL + 9); k.floor(-HALF, HALF, -HALF, HALF, TALL + 9, 'grid', up=False, visual=False)
    k.mark('ambience', (0, 0, 2.5), item='hangar'); k.mark('music', (0, 0, 3.0), item='grid'); return k

def ground(k):
    H = HALF; k.floor(-H, H, -H, H, 0, 'grid', tint=CYAN, emit=1.05, holes=[(-3, 3, -3, 3)]); k.floor(-3, 3, -3, 3, 0, 'grid', tint=SUN, emit=1.05)

def side(s, q):
    """One wall with the name on it, and the things that hang there."""
    H, T = HALF, TALL; s.solid([(H, H, 0), (-H, H, 0), (-H, H, T), (H, H, T)], [(0, 2, 1), (0, 3, 2)], 'grid', s.color, .80, lm=.7); s.strip((-H, H, T), (H, H, T), .07); s.strip((-H, H - .01, .02), (H, H - .01, .02), .05); s.strip((H, H, 0), (H, H, T), .05)
    a = s.yaw(180); k = s.k; k.mark('label', s.at(0, H - .04, 5.12), a, item='GRID', h=1.05, index=0); k.mark('label', s.at(0, H - .04, 4.30), a, item='BETA', h=.42, index=1); s.light((0, H - 1.2, 4.9), 26)
    # an island in the middle, high up
    s.block(-1.5, 1.5, 10, 12, 3.25, 3.5, edge='tb', tint=ICE); s.block(-.5, .5, 10.5, 11.5, 0, 3.25, skip='zZ', edge='', tint=ICE); s.light((0, 10.2, 2.7), 14)
    panel = lambda x, z, w, h: s.solid(np.array([x, H - .025, z]) + BOX * [w, .05, h], [t for n, f in FACES.items() if n != 'Y' for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))], 'plaster', '#23282f', lm=.7)
    if q % 2 == 0: panel(-1.62, 1.12, 2.12, 1.48); k.mark('scoreboard', s.at(-1.62, H - .08, 1.12), a, w=1.98, h=1.32); panel(1.45, 1.02, 1.42, 1.04); k.mark('gridboard', s.at(1.45, H - .08, 1.02), a, w=1.30, h=.92, index=1)
    else:
        panel(0, 1.55, 2.5, 1.36)
        for z, text, size, style in ((2.02, 'HOW TO PLAY', .16, 0), (1.76, 'PULL THE TRIGGER TO SHOOT', .078, 4), (1.57, 'B LOADS THE GUN. EMPTY LOADS ITSELF', .078, 4), (1.38, 'HEADSHOTS HURT TWICE AS MUCH', .078, 4), (1.19, 'FIRST TO 15 POINTS WINS', .078, 4), (1.00, 'Y ON YOUR LEFT HAND TAKES YOU HOME', .078, 4)): k.mark('label', s.at(0, H - .06, z), a, item=text, h=size, index=style)
    k.mark('launchpad', s.at(0, 6.5, .0), 0, h=4.6)
    k.mark('spawn', s.at(3.0, 12.2, .7), s.yaw(180)); k.mark('target', s.at(0, 11.2, 3.5), s.yaw(180), index=q)

def quarter(s):
    # the tower: a deck on four legs, a perch on the deck, low walls to duck behind
    s.block(8, 12, 8, 12, 2.25, 2.5, edge='tb'); [s.block(x, x + .5, y, y + .5, 0, 2.25, skip='zZ', edge='v') for x in (8, 11.5) for y in (8, 11.5)]
    s.block(10, 12, 10, 12, 2.5, 4.5, skip='z'); s.block(8, 8.25, 9, 11, 2.5, 3.0, skip='z'); s.block(9, 11, 8, 8.25, 2.5, 3.0, skip='z'); s.block(11.75, 12, 10, 12, 4.5, 5.0, skip='z'); s.block(10, 11.75, 11.75, 12, 4.5, 5.0, skip='z')
    s.light((10, 10, 1.7), 26); s.light((9.2, 9.2, 4.1), 15)
    # the ramp up to it
    V = [(10.5, 3, 0), (12, 3, 0), (12, 8, 2.5), (10.5, 8, 2.5), (10.5, 8, 2.25), (12, 8, 2.25), (12, 3.5, 0), (10.5, 3.5, 0)]; s.solid(V, [(0, 1, 2), (0, 2, 3), (7, 4, 5), (7, 5, 6), (0, 3, 4), (0, 4, 7), (1, 6, 5), (1, 5, 2)], 'gridlight', s.color, .34)
    for x in (10.5, 12): slope(s, (x, 3, 0), (x, 8, 2.5))
    # pillars to leap along on the other side, with a step up to the first
    s.block(4, 5, 10.5, 11.5, 0, 3, skip='z'); s.block(3, 4, 10.5, 11.5, 0, 1, skip='z'); s.block(6, 6.5, 10.75, 11.25, 0, 3, skip='z')
    # things to hide behind on the way in
    s.block(4, 6, 7, 7.5, 0, 1.5, skip='z'); s.block(7, 7.5, 4, 6, 0, 1.0, skip='z'); s.block(8, 9, 1.5, 2.5, 0, 1, skip='z'); s.block(1.5, 2.5, 8.5, 9, 0, 1, skip='z'); s.block(-4, -3.5, 4.5, 6, 0, 1.5, skip='z')
    # a slab in the air between the core and the tower
    s.block(5, 6.5, 5, 6.5, 2.75, 3.0, edge='tb'); s.light((5.75, 5.75, 2.4), 9)
    for p, a in (((9.4, 10.6, .7), 225), ((10.6, 9.4, .7), 225), ((9.2, 11.2, 3.2), 225)): s.k.mark('spawn', s.at(*p), s.yaw(a))
    s.k.mark('target', s.at(9.0, 9.0, 2.5), s.yaw(225), index=4 + s.q); s.k.mark('target', s.at(5.75, 5.75, 3.0), s.yaw(225), index=8 + s.q); s.k.mark('target', s.at(5.0, 8.6, 0), s.yaw(205), index=12 + s.q)

def slope(s, a, b, w=.032, emit=3.4):
    a, b = np.array(a, float), np.array(b, float); h = w / 2; V = [p + np.array([x * h, 0, z * h]) for p in (a, b) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; F = [t for i in range(4) for t in ((i, i + 4, (i + 1) % 4 + 4), (i, (i + 1) % 4 + 4, (i + 1) % 4))]; s.solid(V, [f[::-1] for f in F], 'neon_panel', s.color, emit, collide=False, lm=.12)

def core(k):
    c = Quarter(k, 0, SUN)
    for x0, x1, y0, y1 in ((-3, 3, -3, -1), (-3, 3, 1, 3), (-3, -1, -1, 1), (1, 3, -1, 1)): c.solid(np.array([(x0 + x1) / 2, (y0 + y1) / 2, 3.375]) + BOX * [x1 - x0, y1 - y0, .25], [t for n, f in FACES.items() for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3]))], 'gridlight', SUN, .34)
    for r in (3, 1):
        for z in (3.25, 3.5): [c.strip((*a, z), (*b, z)) for a, b in (((-r, -r), (r, -r)), ((r, -r), (r, r)), ((r, r), (-r, r)), ((-r, r), (-r, -r)))]
    for x in (-3, 2): [c.block(x, x + 1, y, y + 1, 0, 3.25, skip='zZ', edge='v') for y in (-3, 2)]
    c.block(-.25, .25, -.25, .25, 0, 6, skip='z', tint=ICE); k.light('POINT', (0, 0, 2.7), 34, SUN, radius=.2); k.light('POINT', (0, 0, 6.6), 40, SUN, radius=.2); k.mark('gridcube', (0, 0, 7.1))
    for q in range(4): s = Quarter(k, q, SUN); s.block(1.0, 3.0, 1.5, 1.75, 0, 1.0, skip='z'); s.block(-1, 1, 2.75, 3, 3.5, 4.0, skip='z')
