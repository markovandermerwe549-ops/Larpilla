"""The Den: the one room an ape wakes up in, and the whole world of LARPILLA.

The computer, a mirror, the camera, who is here, what to play, a climbing wall and things to throw. An ape's eyes are
half a metre off the ground when it rests, so everything it reads or presses hangs between knee and chest height for a
person. WHOLE opens the rest of the building: a warehouse, a workshop with a hole in its floor, a hallway and a cave.
"""
import numpy as np
from ..kit import Kit, rot, unit
from ..textures import LAYERS
from .. import props as P
TEAL, RED, SUN, CREAM, NAVY = '#1fae9f', '#d8432f', '#eeb52c', '#efe4cc', '#35608f'

def room(k, x0, x1, y0, y1, z0, z1, wall='plaster', floor='floor_tile', ceil='concrete_ceiling', N=(), S=(), E=(), W=(), holes=(), tint='#ffffff', ftint='#ffffff', ctint='#ffffff', trim='#2a2d32', trim_h=.17, walls='NSEW', chole=()):
    """Interior seen from inside. Openings are (from, to, bottom, top) in world X (N, S) or world Y (E, W)."""
    if floor: k.floor(x0, x1, y0, y1, z0, floor, holes=holes, tint=ftint)
    if ceil: k.floor(x0, x1, y0, y1, z1, ceil, up=False, tint=ctint, lm=.7, holes=chole)
    if 'N' in walls: k.wall((x0, y1), (x1, y1), z0, z1, wall, [(a - x0, b - x0, c, d) for a, b, c, d in N], tint=tint)
    if 'S' in walls: k.wall((x1, y0), (x0, y0), z0, z1, wall, [(x1 - b, x1 - a, c, d) for a, b, c, d in S], tint=tint)
    if 'E' in walls: k.wall((x1, y1), (x1, y0), z0, z1, wall, [(y1 - b, y1 - a, c, d) for a, b, c, d in E], tint=tint)
    if 'W' in walls: k.wall((x0, y0), (x0, y1), z0, z1, wall, [(a - y0, b - y0, c, d) for a, b, c, d in W], tint=tint)
    if trim:
        def run(a, b, op, f):
            t = a
            for o in sorted(op):
                if o[2] <= z0 + .01: 
                    if o[0] > t: f(t, o[0])
                    t = o[1]
            if b > t: f(t, b)
        g = dict(collide=False, tint=trim, lm=.5); h = z0 + trim_h / 2
        if 'N' in walls: run(x0, x1, N, lambda a, b: k.box(((a + b) / 2, y1 - .015, h), (b - a, .03, trim_h), 'concrete', skip='Yxz', **g))
        if 'S' in walls: run(x0, x1, S, lambda a, b: k.box(((a + b) / 2, y0 + .015, h), (b - a, .03, trim_h), 'concrete', skip='yxz', **g))
        if 'E' in walls: run(y0, y1, E, lambda a, b: k.box((x1 - .015, (a + b) / 2, h), (.03, b - a, trim_h), 'concrete', skip='Xyz', **g))
        if 'W' in walls: run(y0, y1, W, lambda a, b: k.box((x0 + .015, (a + b) / 2, h), (.03, b - a, trim_h), 'concrete', skip='xyz', **g))

def tunnel(k, a, b, w, h, wall, floor, ceil, tint='#ffffff', ftint='#ffffff', ctint='#ffffff', z=0., trim='#2a2d32'):
    """Straight corridor between two points along X or Y, open at both ends."""
    a, b = np.array(a, float), np.array(b, float)
    if abs(a[0] - b[0]) > abs(a[1] - b[1]): x0, x1 = sorted((a[0], b[0])); room(k, x0, x1, a[1] - w / 2, a[1] + w / 2, z, z + h, wall, floor, ceil, walls='NS', tint=tint, ftint=ftint, ctint=ctint, trim=trim)
    else: y0, y1 = sorted((a[1], b[1])); room(k, a[0] - w / 2, a[0] + w / 2, y0, y1, z, z + h, wall, floor, ceil, walls='EW', tint=tint, ftint=ftint, ctint=ctint, trim=trim)

WHOLE = False
def build():
    k = Kit('Den', LAYERS['town']); k.flags.update(atlas='town', pulse='steady', lm_res=2048, sky=('#0a0d12', .0), exposure=1.5, fog=('#6a625c', .004)); home(k)
    if WHOLE: warehouse(k); workshop(k); hallway(k); grotto(k)
    return k

def band(k, x0, x1, y0, y1, z0, z1, col, N=(), S=(), E=(), W=(), walls='NSEW', off=.012):
    """A stripe of paint round a room, with the same doorways left out."""
    q = dict(tint=col, collide=False, lm=.35); N, S, E, W = ([(a, b, max(c, z0), min(d, z1)) for a, b, c, d in o if c < z1 and d > z0] for o in (N, S, E, W))
    if 'N' in walls: k.wall((x0, y1 - off), (x1, y1 - off), z0, z1, 'plaster', [(a - x0, b - x0, c, d) for a, b, c, d in N], **q)
    if 'S' in walls: k.wall((x1, y0 + off), (x0, y0 + off), z0, z1, 'plaster', [(x1 - b, x1 - a, c, d) for a, b, c, d in S], **q)
    if 'E' in walls: k.wall((x1 - off, y1), (x1 - off, y0), z0, z1, 'plaster', [(y1 - b, y1 - a, c, d) for a, b, c, d in E], **q)
    if 'W' in walls: k.wall((x0 + off, y0), (x0 + off, y1), z0, z1, 'plaster', [(a - y0, b - y0, c, d) for a, b, c, d in W], **q)
def fill(k, x0, x1, y0, y1, z, power, color='#eef3fa'):
    """Broad, soft light under a ceiling, so no corner is ever black."""
    k.light('AREA', ((x0 + x1) / 2, (y0 + y1) / 2, z - .05), power, color, (abs(x1 - x0) * .82, abs(y1 - y0) * .82))
def holds(k, spots, axis, face, seed):
    """Chunky climbing holds on a wall. axis: which way the wall runs, 'x' or 'y'; face: where it stands on the other axis and which way it looks."""
    from ..nature import rock
    for i, (t, z, col) in enumerate(spots): at, sg = face; c = (t, at + sg * .10, z) if axis == 'x' else (at + sg * .10, t, z); s = (.42, .34, .20) if axis == 'x' else (.34, .42, .20); rock(k, c, s, seed=seed + i, tris=70, mat='rubber', tint=col, moss=0, lm=.4, sharp=.2, flat=.45, res=.035)
def crash_mat(k, x, y, w, d, col=NAVY, th=.12): k.box((x, y, th / 2), (w, d, th), 'fabric', tint=col, bevel=.03, surf='Fabric')
def trampoline(k, x, y, r, z, col, speed):
    a = np.linspace(0, 2 * np.pi, 25); k.tube([np.array([x + (r + .10) * np.cos(t), y + (r + .10) * np.sin(t), z + .03]) for t in a], .09, 'rubber', 8, tint=col, caps=False, lm=.5, csides=6); k.cyl((x, y, z - .05), r + .04, .06, 'fabric', 24, tint='#343a44', surf='Rubber', csides=16); [k.tube([(x + (r + .08) * np.cos(t), y + (r + .08) * np.sin(t), 0), (x + (r + .08) * np.cos(t), y + (r + .08) * np.sin(t), z)], .035, 'steel', 6, tint='#8a939d', lm=.2) for t in a[:-1:4]]; k.mark('trampoline', (x, y, z + .02), r=r, h=speed)

def home(k):
    N, W = ([(1.2, 3.8, 0, 2.7)], [(1.6, 4.0, 0, 2.6)]) if WHOLE else ([], []); room(k, -6, 6, -5, 6, 0, 4.0, N=N, W=W, floor='boards', ftint='#e8cfa8', tint='#fff4e2', walls='SEW'); k.wall((-6, 6), (6, 6), 0, 4.0, 'brick', [(a + 6, b + 6, c, d) for a, b, c, d in N], tint='#ffffff'); k.box((0, 5.985, .085), (12, .03, .17), 'concrete', skip='Yxz', tint='#2a2d32', collide=False, lm=.5); band(k, -6, 6, -5, 6, .17, .92, '#4fb3a8', N=N, W=W, walls='SEW'); band(k, -6, 6, -5, 6, .92, 1.0, CREAM, N=N, W=W, walls='SEW')
    for y in (-2.4, 2.9): k.box((0, y, 3.86), (12, .34, .28), 'planks', tint='#b98a5c', skip='Zx', lm=.6)
    for x, y in ((-5.8, -4.8), (5.8, -4.8), (5.8, 5.8), (-5.8, 5.8)): k.box((x, y, 2), (.4, .4, 4), 'plaster', tint='#e6d6b8', skip='zZ', lm=.7, bevel=.02)
    P.pipe(k, [(-5.25, -5.0, 3.05), (-5.25, 5.0, 3.05)], .20, flange=2.6, tint='#4c535c'); P.pipe(k, [(-4.72, -5.0, 3.22), (-4.72, 5.95, 3.22)], .09, tint='#a33d2e', flange=1.7, sides=8); k.tube([(-5.25, 5.0, 3.05), (-5.25, 5.22, 3.05)], .27, 'steel', 14, tint='#3a4048', lm=.4)
    for y in (-3.8, -.6, 4.4): k.box((-5.62, y, 3.08), (.76, .07, .07), 'steel', tint='#3a4048', lm=.3)
    # the one loud lamp in here
    k.box((-5.93, -1.6, 2.25), (.10, .34, .34), 'steel', tint='#3a4048', lm=.4, collide=False); k.tube([(-5.88, -1.6, 2.25), (-5.70, -1.6, 2.25)], [.12, .09], 'neon_panel', 12, tint='#ff3a22', emit=7., group=1, collide=False, lm=.3); k.light('POINT', (-5.45, -1.6, 2.25), 70, '#ff2410', group=1, radius=.12)
    for a in np.linspace(0, 2 * np.pi, 6, endpoint=False): k.tube([(-5.88, -1.6 + .15 * np.cos(a), 2.25 + .15 * np.sin(a)), (-5.62, -1.6 + .11 * np.cos(a), 2.25 + .11 * np.sin(a))], .009, 'steel', 5, tint='#1d2127', collide=False, lm=.1)
    P.tube_light(k, (-1.8, 1.0, 4.0), power=60); P.tube_light(k, (2.4, 1.0, 4.0), power=60); P.tube_light(k, (-1.8, -3.7, 4.0), power=44); P.tube_light(k, (3.0, -3.7, 4.0), power=44); fill(k, -6, 6, -5, 6, 3.7, 190)
    if WHOLE: P.doorframe(k, (2.5, 6.0, 0), 2.6, 2.7, d=.44)
    else: extras(k)
    # straight ahead of where you wake up: the computer, a mirror, and a sign that says what this is
    k.box((-2.72, 5.40, .03), (2.05, 1.15, .06), 'plywood', tint='#e2c79c', bevel=.01); k.mark('computer', (-2.72, 5.44, .06), 180)
    k.box((-.22, 5.965, 1.02), (2.0, .05, 1.84), 'plywood', tint='#b98d5c', lm=.6); k.mark('mirror', (-.22, 5.93, 1.02), 180, w=1.72, h=1.56)
    k.box((-1.75, 5.955, 2.72), (4.5, .06, 1.12), 'plaster', tint='#23282f', bevel=.012, lm=.9); [k.box((-1.75, 5.93, z), (4.5, .05, .10), 'hazard', lm=.6, collide=False) for z in (2.21, 3.23)]; k.mark('label', (-1.75, 5.915, 2.90), 180, item='LARPILLA', h=.36, index=0); k.mark('label', (-1.75, 5.915, 2.48), 180, item='VERY EARLY BETA', h=.27, index=1)
    # the camera waits on a shelf by the door
    k.box((5.83, 3.6, .46), (.30, .74, .05), 'planks', tint='#d2a56c', bevel=.01); [k.box((5.92, 3.6 + s * .28, .34), (.08, .05, .20), 'steel', tint='#4a5058', lm=.3) for s in (-1, 1)]; k.mark('camera', (5.62, 3.6, .72), -90); k.box((5.965, 3.6, 1.24), (.05, 1.02, .40), 'plaster', tint='#23282f', bevel=.01, lm=.7); k.mark('label', (5.93, 3.6, 1.30), -90, item='CAMERA', h=.17, index=2); k.mark('label', (5.93, 3.6, 1.13), -90, item='GRAB IT', h=.09, index=3)
    # who is here, and the notice wall
    k.box((5.965, .55, 1.02), (.05, 2.1, 1.44), 'steel', tint='#4a5058', lm=.6); k.mark('scoreboard', (5.92, .55, 1.02), -90, w=1.98, h=1.32)
    k.box((5.965, -2.2, 1.12), (.05, 2.4, 1.16), 'plywood', tint='#c7a679', lm=.8); [P.sign(k, n, (5.93, y, z), (s, s), yaw=-90, tilt=t) for n, y, z, s, t in (('rules', -1.55, 1.12, .92, 1), ('larp', -2.55, 1.20, .76, -4), ('wanted', -3.12, .92, .44, 6))]
    k.mark('ownerwall', (5.93, 2.36, .62), -90, w=1.36, h=1.14)   # bare wall for everybody but the owner
    # cardboard throne
    k.box((4.6, -4.1, .20), (1.5, 1.4, .40), 'plywood', tint='#ead2a8', bevel=.01); k.box((4.6, -4.35, .62), (.95, .85, .46), 'cardboard', bevel=.012); k.box((4.6, -4.72, 1.20), (1.05, .14, 1.35), 'cardboard', bevel=.012)
    for x in (-1, 1): k.box((4.6 + x * .52, -4.32, .92), (.13, .82, .10), 'cardboard', lm=.4); k.tube([(4.6 + x * .50, -4.72, 1.86), (4.6 + x * .50, -4.72, 2.26)], [.10, .012], 'cardboard', 6, tint=SUN, lm=.3)
    k.tube([(4.6, -4.72, 1.86), (4.6, -4.72, 2.44)], [.14, .012], 'cardboard', 6, tint=SUN, lm=.3); k.box((4.6, -4.30, .88), (.72, .62, .07), 'fabric', tint='#b52a38', lm=.5); P.sign(k, 'crown', (3.15, -4.96, 1.15), (.72, .72), yaw=180, tilt=-3)
    # behind you: a climbing wall up to the beam and the pipes
    k.box((-1.7, -4.95, 1.80), (6.6, .10, 3.3), 'plywood', tint='#f0d8ae', lm=.9); crash_mat(k, -1.7, -4.0, 6.6, 1.7)
    R = np.random.default_rng(5); H = [(x + R.uniform(-.12, .12), z + R.uniform(-.06, .06), c) for c, pts in ((TEAL, ((-4.4, .55), (-3.8, .95), (-4.3, 1.35), (-3.7, 1.75), (-4.2, 2.15), (-3.6, 2.55), (-4.1, 2.95), (-3.4, 3.25))), (SUN, ((-2.3, .60), (-1.6, 1.10), (-2.3, 1.55), (-1.5, 2.00), (-2.1, 2.50), (-1.4, 2.95))), (RED, ((-.2, .75), (.7, 1.25), (-.3, 1.85), (.8, 2.35), (.1, 2.95)))) for x, z in pts]; holds(k, H, 'x', (-4.90, 1), 700)
    k.mark('ropeswing', (1.9, -2.4, 3.72), length=2.9)
    # things to throw, things to hide behind
    P.cardboard_box(k, (-5.45, -.55, 0), (.62, .6, .5), 8); P.cardboard_box(k, (-5.43, -.60, .5), (.46, .42, .36), -14); P.cardboard_box(k, (5.35, -2.75, 0), (.6, .5, .42), 30, True); P.crate(k, (5.45, 5.3, 0), (.8, .8, .62), 6); P.crate(k, (5.42, 5.34, .62), (.56, .56, .46), -12); P.barrel(k, (4.55, 5.55, 0), .26, .78, '#e06a35'); P.banner(k, (3.9, 2.72, 3.72), 1.3, 1.0, TEAL, point=True); k.mark('radio', (-5.35, 5.2, .0), 200); k.mark('ambience', (0, 0, 2), clip='hangar')
    for i, (t, q) in enumerate((('throwable', (-1.0, 2.4, .6)), ('throwable', (1.3, 2.7, .6)), ('ball', (3.3, 3.4, .5)), ('ball', (2.7, 4.0, .5)), ('throwable', (3.6, -1.2, .6)), ('ball', (0.4, 3.6, .5)))): k.mark(t, q, index=i)
    for x, y in ((-.9, .2), (.5, .0), (-1.9, -.7), (1.5, -.8), (-.2, -1.5), (-2.8, .9), (2.6, .4), (1.0, 1.3)): k.mark('spawn', (x, y, .7), 0)

def extras(k):
    """What the north and west walls hold when there is nothing behind them: a hoop, the game board, free costumes and a trampoline."""
    x, cy, q = 2.75, 5.46, dict(tint=CREAM, collide=False, lm=.2); k.box((x, 4.3, .010), (3.2, 3.3, .020), 'planks', tint='#d08a55', collide=False); [k.box((a, b, .024), (w, d, .006), 'plaster', **q) for a, b, w, d in ((x - 1.56, 4.3, .07, 3.3), (x + 1.56, 4.3, .07, 3.3), (x, 2.69, 3.2, .07), (x - .75, 5.0, .05, 1.9), (x + .75, 5.0, .05, 1.9), (x, 4.05, 1.55, .05))]
    k.box((x, 5.93, 2.05), (1.7, .06, 1.10), 'plywood', tint=CREAM, lm=.9); k.box((x, 5.89, 1.90), (.56, .012, .42), 'plaster', tint=RED, collide=False, lm=.2); k.box((x, 5.88, 1.90), (.46, .012, .32), 'plaster', tint=CREAM, collide=False, lm=.2); a = np.linspace(0, 2 * np.pi, 17); k.tube([(x + .29 * np.cos(t), cy + .29 * np.sin(t), 1.60) for t in a], .022, 'steel', 6, tint='#ff7a2e', caps=False, lm=.1); k.box((x, 5.82, 1.59), (.14, .16, .05), 'steel', tint='#ff7a2e', lm=.1); k.mark('hoop', (x, cy, 1.60), 180, r=.28)
    for t in a[:-1:2]: k.tube([(x + .29 * np.cos(t), cy + .29 * np.sin(t), 1.59), (x + .17 * np.cos(t + .4), cy + .17 * np.sin(t + .4), 1.20)], .008, 'fabric', 4, tint=CREAM, collide=False, lm=.05, caps=False)
    # west wall: what to play, and costumes on low stands
    k.box((-5.965, 3.75, 1.02), (.05, 1.86, 1.40), 'plywood', tint='#b98d5c', lm=.5); k.mark('gridboard', (-5.93, 3.75, .95), 90, w=1.7, h=1.24, index=0)
    for i, y in enumerate((.02, -.72)): k.cyl((-5.45, y, 0), .22, .46, 'cardboard', 12, lm=.6); k.cyl((-5.45, y, .46), .27, .05, 'plywood', 14, tint='#f0dcb4', lm=.5); k.mark('stand', (-5.45, y, .51), 90, index=i)
    k.box((-5.965, 1.56, .98), (.05, 2.16, 1.32), 'plywood', tint='#b98d5c', lm=.6); k.mark('wardrobe', (-5.93, 1.56, .98), 90, w=1.96, h=1.12)
    k.box((-5.965, 1.56, 1.83), (.05, 2.16, .30), 'plaster', tint='#23282f', bevel=.01, lm=.7); k.mark('label', (-5.93, 1.56, 1.83), 90, item='COSTUMES', h=.20, index=0); trampoline(k, 4.35, 1.05, .85, .26, SUN, 7.0)
    for y in (2.2, .9, -.35): k.light('POINT', (-4.75, y, 1.95), 15, '#ffd9a0', radius=.15)
    # worth climbing for: a ledge over the wall with the crown, and something on a shelf where the pipe ends
    k.box((1.10, -4.56, 2.94), (1.30, .74, .07), 'planks', tint='#d2a56c', bevel=.012); [k.box((1.10 + s * .5, -4.74, 2.80), (.06, .40, .22), 'planks', tint='#a5723f', lm=.3) for s in (-1, 1)]; k.mark('crown', (1.10, -4.60, 3.34)); k.light('POINT', (1.10, -4.45, 3.75), 6, '#ffd27a', radius=.10)
    k.box((-5.62, 4.40, 2.02), (.70, 1.00, .06), 'planks', tint='#a5723f', bevel=.01); [k.box((-5.80, y, 1.93), (.34, .05, .14), 'steel', tint='#3a4048', lm=.2) for y in (4.0, 4.8)]; k.mark('secret', (-5.60, 4.40, 2.19), item='golden_banana')
    # a way round above everyone's heads: up the crates or the holds, along the catwalk, over the bars, onto the pipes
    k.box((5.50, .45, 2.24), (.96, 7.3, .08), 'planks', tint='#cf9358', bevel=.012); k.box((5.03, .45, 2.165), (.035, 7.1, .035), 'neon_panel', tint=TEAL, emit=5., collide=False, lm=.3); [k.light('POINT', (4.96, y, 2.10), 7, '#3fe0c8', radius=.12) for y in (-2.2, .45, 3.1)]
    for y in (-3.0, -.75, 1.85, 4.0): k.box((5.52, y, 2.165), (.90, .09, .07), 'steel', tint='#3a4048', lm=.3); k.tube([(5.93, y, 1.66), (5.14, y, 2.14)], .034, 'steel', 7, tint='#3a4048', lm=.3, collide=False)
    holds(k, [(4.72, .62, SUN), (4.42, 1.04, RED), (4.86, 1.46, TEAL), (4.46, 1.88, SUN)], 'y', (5.98, -1), 77)
    x0, x1, ya, yb, z = -3.9, 4.55, .10, 1.00, 2.92; [k.tube([(x0, y, z), (x1, y, z)], .042, 'steel', 8, tint='#3a4048', lm=.5, csides=6) for y in (ya, yb)]; [k.tube([(x, ya, z), (x, yb, z)], .036, 'steel', 8, tint=SUN if i % 2 else '#ff7a2e', lm=.4, csides=6, caps=False) for i, x in enumerate(np.linspace(x0 + .06, x1 - .06, 14))]
    [k.tube([(x, y, z), (x, y, 4.0)], .020, 'steel', 6, tint='#3a4048', lm=.2, collide=False, caps=False) for x in (x0 + .3, -1.1, 1.75, x1 - .3) for y in (ya, yb)]
    # how to move, for someone who has never done this
    k.box((-5.965, -2.35, 1.16), (.05, 2.15, 1.30), 'plaster', tint='#23282f', bevel=.01, lm=.7); k.box((-5.935, -2.35, 1.60), (.02, 1.95, .012), 'neon_panel', tint=TEAL, emit=2., collide=False, lm=.1)
    for z, text, size, style in ((1.70, 'HOW TO MOVE', .15, 0), (1.47, 'PUSH THE FLOOR WITH YOUR HANDS TO RUN', .071, 4), (1.30, 'PUSH DOWN HARD WITH BOTH TO JUMP', .071, 4), (1.13, 'PRESS A HAND ON EACH SIDE TO CLIMB', .071, 4), (.96, 'SQUEEZE GRIP TO GRAB THINGS', .071, 4), (.79, 'Y ON THE LEFT HAND OPENS YOUR MENU', .071, 4)): k.mark('label', (-5.93, -2.35, z), 90, item=text, h=size, index=style)
    # a rug where everyone wakes up
    for i, (rad, c) in enumerate(((1.75, TEAL), (1.60, CREAM), (1.10, '#ff7a2e'), (.95, CREAM))): k.cyl((.1, .1, .001 + .007 * i), rad, .007, 'fabric', 40, tint=c, collide=False, lm=.6)

def warehouse(k):
    X0, X1, Y0, Y1, H = -9, 13, 10.5, 31, 6.6; S, W = [(1.2, 3.8, 0, 2.7)], [(18.9, 21.5, 0, 2.5)]
    tunnel(k, (2.5, 6.0), (2.5, 10.5), 2.6, 2.7, 'plaster', 'floor_tile', 'concrete_ceiling', tint='#dfe5ea'); P.tube_light(k, (2.5, 8.2, 2.7), L=1.0, power=34); k.mark('label', (1.235, 8.2, 1.45), 90, item='WAREHOUSE', h=.20, index=2)
    room(k, X0, X1, Y0, Y1, 0, H, S=S, W=W); band(k, X0, X1, Y0, Y1, .17, 1.15, '#8a97ad', S=S, W=W); band(k, X0, X1, Y0, Y1, 1.15, 1.25, SUN, S=S, W=W)
    for y in (13.6, 17.4, 21.2, 25.0, 28.8):   # roof trusses: a swing route above everything
        for z in (5.05, 5.75): k.box((2, y, z), (22, .16, .14), 'steel', tint='#c4573c', lm=.5)
        for i, x in enumerate(np.arange(-8.2, 12.8, 1.4)): k.plank((x, y, 5.08 if i % 2 else 5.72), (x + 1.4, y, 5.72 if i % 2 else 5.08), .09, .06, 'steel', tint='#c4573c', lm=.25, collide=False)
    k.box((2.0, 20.6, 4.72), (.28, 20.2, .34), 'steel', tint='#f0b73a', lm=.6)
    for x in (-5.0, 2.0, 9.0):
        for y in (15.5, 23.1, 29.6): P.tube_light(k, (x, y, H), L=1.6, w=.36, power=130)
    fill(k, X0, 2, Y0, 20.7, 6.2, 520); fill(k, 2, X1, Y0, 20.7, 6.2, 520); fill(k, X0, 2, 20.7, Y1, 6.2, 520); fill(k, 2, X1, 20.7, Y1, 6.2, 520)
    # racks, set out as a jump line: walk between, or leap along the tops
    P.shelf(k, (-4.6, 15.4, 0), 5.2, 1.0, 3.3, 3, 90, seed=3, tint=NAVY); P.shelf(k, (7.6, 21.4, 0), 6.0, 1.05, 3.2, 3, 90, seed=5, tint=NAVY); P.shelf(k, (12.4, 21.0, 0), 6.4, .95, 2.9, 3, 90, seed=11, tint='#c4573c'); P.shelf(k, (7.6, 11.2, 0), 4.4, 1.0, 2.5, 3, 0, seed=14, tint='#c4573c')
    for x, y, z, s, yw in ((-8.2, 11.4, 0, 1.0, 5), (-7.1, 11.3, 0, .85, -8), (-7.8, 11.35, .92, .7, 14), (12.1, 11.4, 0, .95, 9), (12.2, 12.5, 0, .7, -6), (-3.2, 18.9, 0, .8, 12), (-4.6, 18.9, 0, .8, -6), (-4.5, 18.9, .74, .8, 9)): P.crate(k, (x, y, z), (s, s, s * .92), yw)
    for i in range(3):   # crate steps up to the rack tops
        for j in range(i + 1): P.crate(k, (7.6, 17.7 - (2 - i) * .98, j * .92), (.94, .94, .92), (i * 7 + j * 5) % 12 - 6)
    P.forklift(k, (-7.0, 14.4, 0), 28); [P.barrel(k, (x, y, 0), .3, .92, t) for x, y, t in ((12.5, 24.9, '#3f7fd0'), (11.8, 25.0, '#3f7fd0'), (12.1, 25.6, '#e06a35'), (-8.5, 16.9, '#46a06c'))]
    fort(k); costumes(k); court(k)
    trampoline(k, -1.6, 13.0, 1.15, .30, TEAL, 8.5); trampoline(k, 5.4, 14.4, 1.0, .30, RED, 8.); k.mark('ropeswing', (2.0, 14.9, 4.52), length=3.5); k.mark('ropeswing', (2.0, 26.6, 4.52), length=3.4)
    # a zip line down the east aisle, from a loft you can climb to
    k.box((10.2, 30.25, 3.30), (2.4, 1.4, .14), 'planks', tint='#d8a868', bevel=.01); [k.box((10.2 + s * 1.1, 29.66, 1.62), (.14, .14, 3.24), 'steel', tint=NAVY, lm=.4) for s in (-1, 1)]; k.box((10.2, 30.9, 3.62), (2.4, .12, .5), 'plywood', tint='#f2dcb4', lm=.4)
    holds(k, [(9.4 + (i % 2) * .75, .50 + i * .42, (SUN, RED, TEAL)[i % 3]) for i in range(7)], 'x', (30.95, -1), 760); k.tube([(10.2, 30.9, 5.05), (10.2, 12.5, 2.0)], .024, 'steel', 6, tint='#59616b', lm=.2, collide=False); k.tube([(10.2, 12.3, 0), (10.2, 12.3, 2.35)], .10, 'steel', 8, tint=RED, lm=.4); k.mark('zipline', (10.2, 30.4, 4.97), item='10.20,12.90,2.07'); crash_mat(k, 10.2, 13.4, 2.0, 2.2, RED, .16); k.mark('label', (10.2, 30.93, 2.75), 180, item='ZIP LINE', h=.22, index=2)
    P.pipe(k, [(-8.6, 10.5, 5.9), (-8.6, 31, 5.9)], .16, flange=3.1, tint='#4c535c'); P.sign(k, 'danger', (-3.2, 10.54, 1.5), (.8, .8), yaw=180); P.sign(k, 'hours', (6.2, 10.54, 3.6), (1.1, 1.1), yaw=180)
    k.mark('modeboard', (-.55, 30.93, 1.02), 180, w=1.7, h=1.24); k.box((-.55, 30.965, 1.02), (1.86, .05, 1.40), 'plywood', tint='#b98d5c', lm=.5); k.mark('dispenser', (1.45, 30.93, 1.02), 180, w=1.34, h=.84); k.box((1.45, 30.965, 1.02), (1.5, .05, 1.0), 'plywood', tint='#b98d5c', lm=.5); k.mark('crown', (11.9, 21.2, 6.02)); k.mark('ambience', (2, 20, 3), clip='hangar')
    for p in ((-8.3, 30.2, .6), (12.3, 30.3, .6), (12.3, 16.6, .6), (-6.2, 12.2, .6), (2.0, 21.2, .5)): k.mark('hide', p)

def fort(k):
    """Fort Cardboard: a room underneath, a deck, a tower, two ways up and a bridge to the racks."""
    cx, cy, r, z = 2.0, 21.2, 2.2, 1.50; box = lambda x, y, zz, w, d, h, **q: k.box((x, y, zz), (w, d, h), 'cardboard', **{'lm': .6, **q})
    k.box((cx, cy, z), (2 * r, 2 * r, .12), 'plywood', tint='#f0d8ae', bevel=.01); [k.box((cx + a * (r - .09), cy + b * (r - .09), z / 2 - .03), (.18, .18, z - .06), 'planks', tint='#c99658', lm=.4) for a in (-1, 1) for b in (-1, 1)]
    for a in (-1, 1):   # walls with doorways an ape can run through
        for s in (-1, 1): box(cx + a * r, cy + s * 1.42, .72, .07, 1.5, 1.44); box(cx + s * 1.42, cy + a * r, .72, 1.5, .07, 1.44)
        box(cx + a * r, cy, 1.26, .07, 1.4, .36); box(cx, cy + a * r, 1.26, 1.4, .07, .36)
    for t in np.arange(-r + .20, r, .62):   # battlements, with gaps where the ways up arrive
        for a in (-1, 1):
            if not (a < 0 and abs(t) < .75): box(cx + t, cy + a * r, z + .30, .38, .09, .50)
            if not (a > 0 and -.3 < t < 1.2) and not (a < 0 and abs(t) < .5): box(cx + a * r, cy + t, z + .30, .09, .38, .50)
    k.plank((cx, cy - r - 2.7, .03), (cx, cy - r + .02, z + .03), 1.3, .09, 'planks', tint='#d8a868'); [k.plank((cx + s * .66, cy - r - 2.7, .13), (cx + s * .66, cy - r, z + .13), .07, .10, 'planks', tint='#a9743f', collide=False, lm=.3) for s in (-1, 1)]
    k.plank((cx - r - 1.7, cy, .02), (cx - r + .02, cy, z + .02), 1.0, .07, 'rubber', tint=SUN, surf='Ice')   # the way down
    tx, ty, tr, tz = cx + .98, cy + 1.02, .92, 3.05; k.box((tx, ty, tz), (2 * tr, 2 * tr, .12), 'plywood', tint='#f0d8ae', bevel=.01); [k.box((tx + a * (tr - .08), ty + b * (tr - .08), (z + tz) / 2), (.14, .14, tz - z - .1), 'planks', tint='#c99658', lm=.4) for a in (-1, 1) for b in (-1, 1)]
    for a in (-1, 1): box(tx + a * tr, ty, 2.72, .06, 1.7, .56); box(tx, ty + a * tr, 2.72, 1.7, .06, .56)
    for t in (-.72, -.02, .68):
        for a in (-1, 1): box(tx + t, ty + a * tr, tz + .27, .36, .09, .44); (a < 0) and box(tx + a * tr, ty + t, tz + .27, .09, .36, .44)
    [k.box((tx - tr - .10, ty - .1 + (i % 2) * .34 - .1, z + .38 + i * .36), (.20, .42, .09), 'planks', tint=(TEAL, RED, SUN)[i % 3], bevel=.012, lm=.3) for i in range(4)]
    k.plank((tx + tr - .02, ty, tz + .02), (7.12, ty, 3.24), .72, .07, 'planks', tint='#d8a868'); [k.tube([(tx + tr, ty + s * .40, tz + .62), ((tx + tr + 7.1) / 2, ty + s * .42, 3.42), (7.12, ty + s * .40, 3.86)], .022, 'fabric', 6, tint='#d9b98a', lm=.15, collide=False) for s in (-1, 1)]
    k.tube([(tx + .7, ty + .7, tz), (tx + .7, ty + .7, tz + 1.55)], .035, 'planks', 6, tint='#8a5f38', lm=.2); P.banner(k, (tx + .7, ty + .30, tz + 1.50), .75, .62, RED, yaw=90); P.sign(k, 'larp', (cx - 1.42, cy - r - .05, .80), (.72, .72), tilt=-3); k.light('POINT', (cx, cy, 1.15), 26, '#ffc27a', radius=.2); P.lantern(k, (cx, cy, 1.18), power=8)

def costumes(k):
    """Prop Dept: a plywood castle front, stands in a curve and a mirror, all low enough to look down on."""
    k.box((-5.7, 28.8, .12), (6.4, 4.2, .24), 'plywood', tint='#efd5aa', bevel=.012)
    for x in (-8.5, -2.9):
        k.box((x, 26.85, 1.50), (.95, .10, 2.5), 'cardboard', lm=.9); k.box((x, 26.82, 2.82), (1.15, .12, .20), 'cardboard', tint='#e9c391', lm=.5); [k.box((x + i * .40, 26.82, 3.03), (.24, .12, .24), 'cardboard', lm=.4) for i in (-1, 0, 1)]; k.tube([(x, 26.85, 3.1), (x, 26.85, 4.1)], .03, 'planks', 6, tint='#8a5f38', lm=.3)
    P.banner(k, (-8.5, 26.80, 4.05), .7, .75, RED); P.banner(k, (-2.9, 26.80, 4.05), .7, .75, TEAL); k.box((-5.7, 26.85, 2.62), (4.7, .10, .72), 'plywood', tint='#f2dcb4', lm=.9); k.mark('label', (-5.7, 26.79, 2.70), 0, item='COSTUMES', h=.34, index=0); k.mark('label', (-5.7, 26.79, 2.40), 0, item='TRY EVERYTHING ON', h=.12, index=1)
    for i in range(7): t = np.radians(-62 + i * 20.7); x, y = -5.7 + 2.45 * np.sin(t), 28.35 + 1.95 * np.cos(t); k.cyl((x, y, .24), .22, .30, 'cardboard', 12, lm=.6); k.cyl((x, y, .54), .27, .05, 'plywood', 14, tint='#f0dcb4', lm=.5); k.mark('stand', (x, y, .59), 180 + (-62 + i * 20.7), index=i)
    k.box((-5.7, 30.95, 1.42), (2.4, .08, 2.1), 'plywood', tint='#b98d5c', lm=.6); k.mark('mirror', (-5.7, 30.89, 1.42), 180, w=2.1, h=1.86); k.mark('shop', (-5.7, 27.9, .24), 0); k.mark('counter', (-2.9, 26.78, 1.02), 0); [P.lantern(k, (x, 27.3, 2.35), power=34) for x in (-7.7, -3.7)]

def court(k):
    """Half a basketball court against the back wall."""
    x, y = 5.6, 30.55; k.box((x, 28.6, .012), (5.0, 4.4, .024), 'planks', tint='#d08a55', collide=False); q = dict(tint=CREAM, collide=False, lm=.2)
    for a, b, w, d in ((x - 2.46, 28.6, .08, 4.4), (x + 2.46, 28.6, .08, 4.4), (x, 26.44, 5.0, .08), (x - .9, 29.6, .06, 2.3), (x + .9, 29.6, .06, 2.3), (x, 28.45, 1.86, .06)): k.box((a, b, .028), (w, d, .006), 'plaster', **q)
    k.box((x, 30.92, 1.95), (1.7, .06, 1.10), 'plywood', tint=CREAM, lm=.9); k.box((x, 30.88, 1.80), (.56, .012, .42), 'plaster', tint=RED, collide=False, lm=.2); k.box((x, 30.87, 1.80), (.46, .012, .32), 'plaster', tint=CREAM, collide=False, lm=.2); a = np.linspace(0, 2 * np.pi, 17); cy = 30.46; k.tube([(x + .29 * np.cos(t), cy + .29 * np.sin(t), 1.50) for t in a], .022, 'steel', 6, tint='#ff7a2e', caps=False, lm=.1); k.box((x, 30.82, 1.49), (.14, .16, .05), 'steel', tint='#ff7a2e', lm=.1); k.mark('hoop', (x, cy, 1.50), r=.28)
    for t in a[:-1:2]: k.tube([(x + .29 * np.cos(t), cy + .29 * np.sin(t), 1.49), (x + .17 * np.cos(t + .4), cy + .17 * np.sin(t + .4), 1.10)], .008, 'fabric', 4, tint=CREAM, collide=False, lm=.05, caps=False)

def workshop(k):
    X0, X1, Y0, Y1, H = -19, -8, -4, 7.5, 3.7; cx, cy = -13.4, 1.6; tunnel(k, (-8, 2.8), (-6, 2.8), 2.4, 2.6, 'plaster', 'floor_tile', 'concrete_ceiling', tint='#dfe5ea'); E, N = [(1.6, 4.0, 0, 2.6)], [(-16.9, -14.3, 0, 2.5)]
    rng = np.random.default_rng(8); n = 22; ang = np.linspace(0, 2 * np.pi, n, endpoint=False); rad = 2.05 + .42 * np.sin(ang * 3 + .6) + .20 * np.sin(ang * 5 + 2) + rng.uniform(-.10, .10, n); ring = np.c_[cx + rad * np.cos(ang), cy + rad * np.sin(ang), np.zeros(n)]
    room(k, X0, X1, Y0, Y1, 0, H, floor=None, E=E, N=N); band(k, X0, X1, Y0, Y1, .17, 1.0, '#c9b48c', E=E, N=N); band(k, X0, X1, Y0, Y1, 1.0, 1.08, RED, E=E, N=N); P.doorframe(k, (-6, 2.8, 0), 2.4, 2.6, 90, d=.4, mat='steel', tint='#5a626c', t=.18)
    # floor with a real hole: fan the rectangle border onto the broken edge
    sq = []
    for a in ang:
        d = np.array([np.cos(a), np.sin(a)]); t = min(((X1 if d[0] > 0 else X0) - cx) / d[0] if abs(d[0]) > 1e-6 else 1e9, ((Y1 if d[1] > 0 else Y0) - cy) / d[1] if abs(d[1]) > 1e-6 else 1e9); sq.append([cx + d[0] * t, cy + d[1] * t, 0])
    sq = np.array(sq); V, F = [], []
    for i in range(n):
        j = (i + 1) % n; a, b, c, d = ring[i], sq[i], sq[j], ring[j]; q = [a, b]
        for co in ((X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)):
            if (abs(b[0] - co[0]) < 1e-6) != (abs(c[0] - co[0]) < 1e-6) and (abs(b[1] - co[1]) < 1e-6 or abs(c[1] - co[1]) < 1e-6) and (abs(b[0] - co[0]) < 1e-6 or abs(c[0] - co[0]) < 1e-6): q.append([*co, 0.])
        q += [c, d]; m = len(V); V += [list(p) for p in q]; F += [[m, m + t, m + t + 1] for t in range(1, len(q) - 1)]
    k.raw(V, F, 'floor_tile', off=(0, 0))
    under = ring + [0, 0, -.24]; k.raw(np.vstack([ring, under]), [q for i in range(n) for q in ([i, (i + 1) % n, n + (i + 1) % n], [i, n + (i + 1) % n, n + i])], 'concrete', tint='#c2c6cc')
    # the shaft: packed earth with ledges and roots, so you can climb back out
    rows = 9; Z = np.linspace(-.24, -7.4, rows); V = []; m = 28; a2 = np.linspace(0, 2 * np.pi, m, endpoint=False)
    for i, z in enumerate(Z): rr = np.interp(a2, np.r_[ang, 2 * np.pi], np.r_[rad, rad[0]]) if i == 0 else (1.75 + .32 * np.sin(a2 * 2 + z * 1.1) + .22 * np.sin(a2 * 5 - z * 2.3) + rng.uniform(-.14, .14, m)); V.append(np.c_[cx + rr * np.cos(a2), cy + rr * np.sin(a2), np.full(m, z) + (rng.uniform(-.16, .16, m) if 0 < i < rows - 1 else 0)])
    F = [q for i in range(rows - 1) for j in range(m) for q in ([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m], [i * m + j, (i + 1) * m + (j + 1) % m, (i + 1) * m + j])]; F = [f for f in F if not (np.vstack(V)[f].mean(0)[2] < -4.9 and np.vstack(V)[f].mean(0)[1] < cy - .9 and abs(np.vstack(V)[f].mean(0)[0] - cx) < 1.5)]; k.raw(np.vstack(V), F, 'dirt', smooth=True, lm=.8, tint='#e2c9a8')
    for i in range(13): a = i * 1.35 + .4; z = -.95 - i * .47; rr = 1.62; c = np.array([cx + rr * np.cos(a), cy + rr * np.sin(a), z]); k.box(c, (.95, .70, .34), 'cave' if i % 3 else 'concrete', R=rot(rx=rng.uniform(-8, 8), ry=rng.uniform(-8, 8), rz=np.degrees(a) + 90), tint='#d2ccc4', bevel=.07, lm=.6)
    for i in range(5): a = i * 1.27 + 1.0; p = [np.array([cx + (1.95 - .1 * t) * np.cos(a + .10 * np.sin(t * 2)), cy + (1.95 - .1 * t) * np.sin(a + .10 * np.sin(t * 2)), -.30 - t * .75]) for t in range(5)]; k.tube(p, [.055, .05, .045, .035, .018], 'planks', 7, tint='#9a6d45', surf='Bark', lm=.3)
    k.floor(cx - 2.4, cx + 2.4, .15, cy + 2.4, -7.4, 'dirt', tint='#d8c3a6'); k.mark('launchpad', (cx, cy + .25, -7.36), 0, h=12.7)
    k.wall((cx + 2.4, .15), (cx - 2.4, .15), -7.6, -3.9, 'concrete', [(1.2, 3.6, -7.6, -5.3)], tint='#aab0b8'); tunnel(k, (cx, -.9), (cx, .15), 2.4, 2.1, 'concrete', 'dirt', 'concrete', z=-7.4, tint='#aab0b8'); P.doorframe(k, (cx, .22, -7.4), 2.4, 2.1, d=.2, t=.2)
    for i in range(12): a = rng.uniform(0, 6.28); rr = rng.uniform(1.9, 3.0); s = rng.uniform(.18, .62); k.box((cx + rr * np.cos(a), cy + rr * np.sin(a), s * .09), (s, s * rng.uniform(.6, 1), s * .26), 'floor_tile' if i % 2 else 'concrete', R=rot(rng.uniform(-14, 14), rng.uniform(-14, 14), rng.uniform(0, 90)), lm=.5)
    for i in range(3): a = 1.1 + i * 2.2; k.box((cx + 1.95 * np.cos(a), cy + 1.95 * np.sin(a), -.16), (1.15, .8, .15), 'floor_tile', R=rot(rz=np.degrees(a)) @ rot(ry=24 + 5 * i), lm=.7)
    k.plank((cx - 2.9, cy + 1.0, .06), (cx + 2.9, cy - .5, .06), .52, .07, 'planks', tint='#d8a868')   # walk the plank
    P.workbench(k, (-11.4, 7.05, 0), 0); P.crate(k, (-9.4, 6.9, 0), (.72, .72, .62), 3); P.locker(k, (-18.7, .6, 0), 90, 5, tint='#5a8bd6'); P.shelf(k, (-8.55, -1.6, 0), 4.0, .95, 2.6, 3, 90, seed=21, tint=NAVY); P.shelf(k, (-13.0, -3.45, 0), 4.2, .95, 2.6, 3, 0, seed=24, tint='#4f9a74')
    P.sign(k, 'danger', (-18.94, 4.3, 1.2), (.8, .8), yaw=90, tilt=-3); P.sign(k, 'quest', (-12.9, 7.44, 1.9), (.95, .95), tilt=3); [P.tube_light(k, q, H and H, power=w, yaw=y_) if False else P.tube_light(k, q, power=w, yaw=y_) for q, w, y_ in (((-16.6, 4.2, H), 66, 90), ((-10.6, 4.2, H), 66, 90), ((-13.4, -2.2, H), 56, 0))]; fill(k, X0, X1, Y0, Y1, 3.4, 170)
    k.light('POINT', (cx, cy, -6.0), 60, '#3fd8f0', radius=.3); P.barrel(k, (-8.9, 5.4, 0), .3, .92, '#3f7fd0'); P.cardboard_box(k, (-17.9, -3.2, 0), (.8, .7, .6), 12); P.cardboard_box(k, (-17.7, -3.1, .6), (.55, .5, .4), -20); k.mark('hide', (-18.2, -2.2, .6)); k.mark('entry', (-10.5, -2.0, .8), 90)

def hallway(k):
    """Yellow, humming, and slightly wrong. It joins the workshop to the warehouse, so a chase never has to end."""
    q = dict(wall='wallpaper', floor='carpet', ceil='ceiling_tile', trim='#8a7538', tint='#fff2c0', ftint='#fff0c4'); room(k, -16.9, -14.3, 7.5, 21.5, 0, 2.5, E=[(18.9, 21.5, 0, 2.5)], walls='NEW', **q); room(k, -14.3, -9.0, 18.9, 21.5, 0, 2.5, walls='NS', **q)
    for x, y, w, g, yw in ((-15.6, 9.8, 40, 0, 90), (-15.6, 13.6, 34, 1, 90), (-15.6, 17.4, 40, 0, 90), (-12.2, 20.2, 40, 0, 0)): P.tube_light(k, (x, y, 2.5), L=1.0, power=w, color='#fff0c0', yaw=yw, group=g)
    P.doorframe(k, (-15.6, 7.5, 0), 2.6, 2.5, d=.36, mat='planks', t=.16, tint='#a98650'); P.doorframe(k, (-9.0, 20.2, 0), 2.6, 2.5, 90, d=.36, mat='planks', t=.16, tint='#a98650'); P.sign(k, 'backrooms', (-14.32, 12.0, 1.35), (.62, .62), yaw=-90, tilt=5)
    k.box((-16.55, 20.9, .30), (.6, .6, .60), 'cardboard', lm=.5); k.box((-14.62, 15.4, .02), (.5, 1.3, .04), 'fabric', tint='#7a3a8a', lm=.4, collide=False); k.mark('hide', (-16.2, 20.2, .6))

def grotto(k):
    """What the hole was hiding: a warm fire, blue crystals and a banana."""
    from .forest import crystal
    from ..nature import rock
    cx, z = -13.4, -7.4; x0, x1, y0, y1 = cx - 4.6, cx + 4.6, -9.0, -.9; room(k, x0, x1, y0, y1, z, z + 3.5, 'cave', 'dirt', 'cave', N=[(cx - 1.2, cx + 1.2, z, z + 2.1)], trim=0, tint='#dcd6ce', ftint='#d8c3a6', ctint='#cfc9c2'); r = np.random.default_rng(31)
    for i in range(26):   # break up the box until it reads as a cave
        a = i / 26 * 2 * np.pi; sx, sy = np.cos(a), np.sin(a); t = min(4.6 / max(abs(sx), 1e-6), 4.05 / max(abs(sy), 1e-6)); p = np.array([cx + sx * t, (y0 + y1) / 2 + sy * t])
        if p[1] > -1.6 and abs(p[0] - cx) < 2.3: continue
        for zz, s in ((z + .25, r.uniform(1.0, 1.7)), (z + 1.7, r.uniform(1.1, 1.8)), (z + 3.2, r.uniform(1.2, 2.0))): rock(k, (p[0], p[1], zz), (s * 1.15, s * 1.15, s * r.uniform(.8, 1.1)), seed=int(400 + i * 3 + zz * 7), tris=90, mat='cave', tint='#dcd6ce', moss=0, lm=.6, flat=.5 if zz < z + 1 else 0, res=.09)
    for i in range(9): p = r.uniform((x0 + 1.4, y0 + 1.4), (x1 - 1.4, y1 - 2.2)); L = r.uniform(.5, 1.1); k.tube([(p[0], p[1], z + 3.55), (p[0] + .03, p[1], z + 3.5 - L * .6), (p[0] + .05, p[1] + .02, z + 3.5 - L)], [.20, .11, .015], 'cave', 8, tint='#dcd6ce', lm=.4)
    for i, (dx, y, s, c) in enumerate(((-3.6, -7.9, 1.25, '#46d9ee'), (3.7, -7.6, 1.1, '#8a7bff'), (-3.9, -3.2, .8, '#4ff0b8'), (3.9, -3.6, .9, '#46d9ee'), (-1.6, -8.5, .7, '#8a7bff'), (1.9, -8.6, .85, '#4ff0b8'))): crystal(k, (cx + dx, y, z + .05), s, seed=40 + i, color=c, n=6, power=95, group=0)
    k.box((cx, -7.7, z + .22), (1.2, .9, .44), 'planks', tint='#d8a868', bevel=.02); k.mark('secret', (cx, -7.7, z + .95), item='golden_banana'); fx, fy = cx, -4.8; k.mark('campfire', (fx, fy, z + .10)); k.light('POINT', (fx, fy, z + .7), 120, '#ff9a3c', group=0, radius=.3)
    for i in range(8): a = i * np.pi / 4; rock(k, (fx + .52 * np.cos(a), fy + .52 * np.sin(a), z + .10), (.34, .30, .26), seed=560 + i, tris=50, mat='concrete', tint='#b9bec6', moss=0, lm=.3, res=.03)
    for i in range(3): a = i * 2.1 + .3; k.tube([(fx + .30 * np.cos(a), fy + .30 * np.sin(a), z + .05), (fx - .12 * np.cos(a), fy - .12 * np.sin(a), z + .34)], .06, 'planks', 7, tint='#6b4630', lm=.2)
    for a in (.5, 2.3, 4.2): c, d = np.array([fx + 1.55 * np.cos(a), fy + 1.45 * np.sin(a), z + .17]), np.array([-np.sin(a), np.cos(a), 0]) * .6; k.tube([c - d, c + d], .17, 'planks', 10, tint='#a9764a', surf='Bark', lm=.4)
    k.mark('hide', (cx + 3.4, -8.2, z + .6))

CAMS = [((.3, -2.2, .75), (-.6, 6, 1.35), 15), ((3.4, 3.6, .9), (-1.7, -5, 1.5), 16), ((3.6, -2.6, .8), (-5.2, 3.0, 1.0), 15), ((-4.2, -2.2, .8), (5.4, 2.6, 1.2), 15), ((2.5, 11.0, .8), (2.0, 22, 1.9), 16), ((11.6, 12.0, 2.4), (-2.5, 27, 1.2), 15), ((-2.2, 25.0, .9), (-6.2, 30.4, 1.2), 17), ((-9.6, -2.4, 1.7), (-14.6, 3.6, .2), 16), ((-15.6, 8.4, .8), (-15.4, 21, 1.1), 17), ((-13.4, -1.3, -6.6), (-13.4, -8, -6.4), 15)]
