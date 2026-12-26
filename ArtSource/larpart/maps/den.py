"""The Den: an abandoned bunker the apes moved into. Spawn, terminal, Prop Dept and a doorway to every map."""
import numpy as np
from ..kit import Kit, rot, unit
from ..textures import LAYERS
from .. import props as P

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

def build():
    k = Kit('Den', LAYERS['interior']); k.flags.update(atlas='interior', pulse='alarm', lm_res=2048, sky=('#0a0d12', .0), exposure=2.3, fog=('#1a1d22', .012)); r = k.rng
    checkpoint(k); warehouse(k); workshop(k); links(k); return k

def checkpoint(k):
    room(k, -6, 6, -5, 6, 0, 4.0, N=[(1.2, 3.8, 0, 2.7)], W=[(1.6, 4.0, 0, 2.6)], S=[(-4.3, -3.0, 0, 2.15)])
    # structure: beams, column casings and the pipe run that doubles as a climb line
    for y in (-2.4, 2.9): k.box((0, y, 3.86), (12, .34, .28), 'concrete', tint='#8b9097', skip='Zx', lm=.6)
    for x, y in ((-5.8, -4.8), (5.8, -4.8), (5.8, 5.8), (-5.8, 5.8)): k.box((x, y, 2), (.4, .4, 4), 'concrete', tint='#7d828a', skip='zZ', lm=.7, bevel=.02)
    P.pipe(k, [(-5.25, -5.0, 3.25), (-5.25, 5.0, 3.25)], .20, flange=2.6); P.pipe(k, [(-4.72, -5.0, 3.42), (-4.72, 5.95, 3.42)], .09, tint='#6a2a22', flange=1.7, sides=8)
    k.tube([(-5.25, 5.0, 3.25), (-5.25, 5.22, 3.25)], .27, 'steel', 14, tint='#25282d', lm=.4)
    for y in (-3.8, -.6, 4.4): k.box((-5.62, y, 3.28), (.76, .07, .07), 'steel', tint='#25282d', lm=.3)
    # the one loud colour in here
    k.box((-5.93, -1.6, 2.35), (.10, .34, .34), 'steel', tint='#25282d', lm=.4, collide=False); k.tube([(-5.88, -1.6, 2.35), (-5.70, -1.6, 2.35)], [.12, .09], 'neon_panel', 12, tint='#ff3a22', emit=7., group=1, collide=False, lm=.3); k.light('POINT', (-5.45, -1.6, 2.35), 95, '#ff2410', group=1, radius=.12)
    for a in np.linspace(0, 2 * np.pi, 6, endpoint=False): k.tube([(-5.88, -1.6 + .15 * np.cos(a), 2.35 + .15 * np.sin(a)), (-5.62, -1.6 + .11 * np.cos(a), 2.35 + .11 * np.sin(a))], .009, 'steel', 5, tint='#1d2127', collide=False, lm=.1)
    P.tube_light(k, (-1.6, .3, 4.0), power=46, yaw=0); P.tube_light(k, (2.9, .3, 4.0), power=46); P.tube_light(k, (3.2, -3.7, 4.0), power=22, L=1.0)
    # doorway to the warehouse
    P.doorframe(k, (2.5, 6.0, 0), 2.6, 2.7, d=.44); k.box((4.28, 5.94, 1.35), (.20, .10, .34), 'steel', tint='#2b2f35', lm=.4, collide=False)
    for z, c in ((1.43, '#4bff7a'), (1.27, '#ff4433')): k.box((4.28, 5.88, z), (.07, .04, .07), 'neon_panel', tint=c, emit=3., collide=False, lm=.2)
    # terminal desk: the computer prefab sits on this
    k.box((-2.4, 5.35, .74), (2.3, .95, .08), 'planks', tint='#8f7a60', bevel=.012); k.box((-3.35, 5.4, .36), (.36, .8, .70), 'steel', tint='#4a5058', bevel=.01); k.box((-1.45, 5.4, .36), (.36, .8, .70), 'steel', tint='#4a5058', bevel=.01)
    k.box((-2.4, 5.965, 1.95), (2.7, .05, 1.5), 'plywood', tint='#8a8378', lm=.8); P.sign(k, 'computer', (-3.35, 5.92, 2.05), (.62, .62), tilt=2); P.sign(k, 'rules', (-1.42, 5.92, 2.02), (.80, .80), tilt=-2); k.mark('computer', (-2.4, 5.42, .78), 180); k.mark('radio', (-3.22, 5.46, .78), 165); [k.mark(t, q, index=i) for i, (t, q) in enumerate((('throwable', (-1.0, 2.4, 1.0)), ('throwable', (1.3, 2.7, 1.0)), ('ball', (5.0, 28.4, 1.0)), ('ball', (5.7, 27.9, 1.0)), ('throwable', (-1.6, 25.8, 1.0))))]
    # notice wall and the cardboard throne
    k.box((5.965, .6, 1.75), (.05, 3.6, 1.7), 'plywood', tint='#8a8378', lm=.8)
    for n, y, z, s, t in (('forest', 1.95, 2.18, .58, 0), ('city', 1.28, 2.18, .58, 1), ('mountains', .60, 2.18, .58, -1), ('caves', 1.95, 1.48, .58, -2), ('playground', 1.28, 1.48, .58, 0), ('wanted', .58, 1.46, .60, 5), ('larp', -.42, 1.86, .86, -4)): P.sign(k, n, (5.93, y, z), (s, s), yaw=-90, tilt=t)
    k.mark('scoreboard', (5.90, -2.9, 1.75), -90, w=2.1, h=1.4); k.box((5.965, -2.9, 1.75), (.05, 2.2, 1.5), 'steel', tint='#2b2f35', lm=.6)
    k.box((4.6, -4.1, .24), (1.5, 1.4, .48), 'plywood', tint='#d8c3a2', bevel=.01); k.box((4.6, -4.35, .78), (.95, .85, .62), 'cardboard', bevel=.012); k.box((4.6, -4.72, 1.45), (1.05, .14, 1.55), 'cardboard', bevel=.012)
    for x in (-1, 1): k.box((4.6 + x * .52, -4.32, 1.12), (.13, .82, .10), 'cardboard', lm=.4); k.tube([(4.6 + x * .50, -4.72, 2.2), (4.6 + x * .50, -4.72, 2.62)], [.10, .012], 'cardboard', 6, tint='#e9b51b', lm=.3)
    k.tube([(4.6, -4.72, 2.2), (4.6, -4.72, 2.80)], [.14, .012], 'cardboard', 6, tint='#e9b51b', lm=.3); k.box((4.6, -4.30, 1.11), (.72, .62, .07), 'fabric', tint='#8f1d2a', lm=.5)
    P.sign(k, 'crown', (2.9, -4.96, 1.7), (.8, .8), yaw=180, tilt=-3); P.sign(k, 'hours', (-1.2, -4.96, 1.8), (.95, .95), yaw=180); P.sign(k, 'backrooms', (-3.65, -4.96, 2.52), (.56, .56), yaw=180, tilt=6)
    P.cardboard_box(k, (-5.3, -4.3, 0), (.7, .6, .55), 8); P.cardboard_box(k, (-5.25, -4.35, .55), (.5, .45, .4), -14); P.cardboard_box(k, (-4.75, -3.6, 0), (.55, .5, .35), 30, True); P.crate(k, (5.35, 4.9, 0), (.95, .95, .85), 6); P.crate(k, (5.3, 5.0, .85), (.7, .7, .6), -12); P.barrel(k, (5.25, 3.9, 0), .3, .9, '#8f2c22')
    P.banner(k, (.2, 5.93, 3.62), 1.5, 1.35, '#17a596', point=True); k.box((.2, 5.86, 3.1), (.5, .012, .34), 'cardboard', tint='#e9b51b', collide=False, lm=.4)
    for i, (x, y) in enumerate(((-1.2, -.6), (.2, -.8), (1.6, -.6), (-.6, -2.0), (.9, -2.0), (2.3, -1.9), (-2.0, .8), (.6, .9))): k.mark('spawn', (x, y, .7), 0)

def warehouse(k):
    X0, X1, Y0, Y1, H = -9, 13, 10.5, 31, 6.6
    tunnel(k, (2.5, 6.0), (2.5, 10.5), 2.6, 2.7, 'concrete', 'floor_tile', 'concrete_ceiling', tint='#b9bdc3'); P.tube_light(k, (2.5, 8.2, 2.7), L=1.0, power=16)
    room(k, X0, X1, Y0, Y1, 0, H, S=[(1.2, 3.8, 0, 2.7)], N=[(0, 4.6, 0, 3.6)], W=[(18.8, 21.6, 0, 2.9)], E=[(13.8, 16.6, 0, 2.8), (25.2, 28.4, 0, 3.0)])
    # roof trusses: a full swing route eight arms above the floor
    for y in (13.6, 17.4, 21.2, 25.0, 28.8):
        for z in (5.05, 5.75): k.box((2, y, z), (22, .16, .14), 'steel', tint='#5a2f22', lm=.5)
        for i, x in enumerate(np.arange(-8.2, 12.8, 1.4)): k.plank((x, y, 5.08 if i % 2 else 5.72), (x + 1.4, y, 5.72 if i % 2 else 5.08), .09, .06, 'steel', tint='#5a2f22', lm=.25, collide=False)
    k.box((2.0, 20.6, 4.72), (.28, 20.2, .34), 'steel', tint='#c78f1d', lm=.6); k.box((2.0, 18.4, 4.35), (.55, .7, .42), 'steel', tint='#2b2f35', lm=.4); k.tube([(2.0, 18.4, 4.2), (2.0, 18.4, 2.75)], .025, 'steel', 6, tint='#8a9098', lm=.2); k.box((2.0, 18.4, 2.62), (.22, .16, .30), 'steel', tint='#c78f1d', lm=.3)
    for x in (-5.0, 2.0, 9.0):
        for y in (15.5, 23.1, 29.6): P.tube_light(k, (x, y, H), L=1.5, w=.36, power=74, yaw=0)
    # racks, set out as a jump line: walk between, or leap along the tops
    P.shelf(k, (-3.4, 16.2, 0), 5.2, 1.0, 3.9, 3, 90, seed=3); P.shelf(k, (-2.35, 16.2, 0), 5.2, 1.0, 3.9, 3, 90, seed=9, load=.8); P.shelf(k, (7.0, 21.4, 0), 6.0, 1.05, 3.4, 3, 90, seed=5); P.shelf(k, (12.35, 21.0, 0), 6.4, .95, 3.2, 3, 90, seed=11, tint='#5b7393'); P.shelf(k, (6.8, 11.3, 0), 4.4, 1.0, 2.9, 3, 0, seed=14)
    for i, (x, y, s, yw) in enumerate(((-7.9, 11.6, 1.1, 5), (-6.7, 11.4, .95, -8), (-7.6, 11.5, .8, 14), (11.9, 11.6, 1.0, 9), (11.9, 12.7, .8, -6), (3.4, 25.6, 1.0, 10), (4.5, 25.4, .85, -15))): P.crate(k, (x, y, [0, 0, 1.0, 0, 0, 0, 0][i]), (s, s, s * .9), yw)
    for x, y, n in ((-2.9, 20.0, 3), (7.0, 17.4, 3), (4.9, 12.7, 2)):  # crate steps up to the rack tops
        for i in range(n):
            for j in range(i + 1): P.crate(k, (x, y - (n - 1 - i) * -1.02 * (1 if y < 19 else -1) * -1, j * .93), (.96, .96, .93), (i * 7 + j * 5) % 12 - 6)
    P.forklift(k, (-7.0, 15.4, 0), 28); [P.barrel(k, (x, y, 0), .3, .92, t) for x, y, t in ((12.4, 24.4, '#2f5fa8'), (11.7, 24.5, '#2f5fa8'), (12.0, 23.85, '#8f2c22'), (-8.5, 24.3, '#3d7d57'))]
    # Prop Dept: plywood castle front, three steps, stands in a curve and a mirror
    k.box((-5.6, 28.6, .18), (6.6, 4.6, .36), 'plywood', tint='#cdb692', bevel=.012); k.box((-5.6, 26.1, .09), (3.0, .5, .18), 'plywood', tint='#b99f78')
    for x in (-8.5, -2.7):
        k.box((x, 26.75, 1.95), (.95, .10, 3.2), 'cardboard', lm=.9); k.box((x, 26.72, 3.62), (1.15, .12, .22), 'cardboard', tint='#d9b283', lm=.5)
        for i in (-1, 0, 1): k.box((x + i * .40, 26.72, 3.85), (.24, .12, .26), 'cardboard', lm=.4)
        k.tube([(x, 26.75, 3.9), (x, 26.75, 5.0)], .03, 'planks', 6, tint='#7a5a3a', lm=.3)
    P.banner(k, (-8.5, 26.70, 4.95), .7, .75, '#8f1d2a'); P.banner(k, (-2.7, 26.70, 4.95), .7, .75, '#17a596'); k.box((-5.6, 26.75, 3.45), (4.9, .10, .85), 'plywood', tint='#d8c3a2', lm=.9); P.sign(k, 'props', (-5.6, 26.67, 3.45), (1.05, 1.05)); P.sign(k, 'larp', (-7.35, 26.67, 3.42), (.72, .72), tilt=4); P.sign(k, 'crown', (-3.85, 26.67, 3.42), (.72, .72), tilt=-4)
    for i in range(7): t = np.radians(-62 + i * 20.7); x, y = -5.6 + 2.65 * np.sin(t), 28.05 + 2.25 * np.cos(t); k.cyl((x, y, .36), .24, .72, 'cardboard', 12, lm=.6); k.cyl((x, y, 1.08), .29, .05, 'plywood', 14, tint='#e2cda6', lm=.5); k.mark('stand', (x, y, 1.13), 180 + (-62 + i * 20.7), index=i)
    k.box((-5.6, 30.92, 2.0), (2.5, .10, 2.7), 'plywood', tint='#8a6a45', lm=.6); k.mark('mirror', (-5.6, 30.85, 2.0), 180, w=2.2, h=2.4); k.mark('shop', (-5.6, 27.6, .36), 0); k.mark('counter', (-2.7, 26.86, 1.62), 0)
    for x in (-7.6, -3.6): P.lantern(k, (x, 27.3, 3.15), power=20)
    k.mark('modeboard', (5.9, 30.9, 1.75), 180, w=1.5, h=1.1); k.mark('dispenser', (7.9, 30.9, 1.6), 180, w=1.3, h=.8)
    # exits
    P.doorframe(k, (2.3, 31, 0), 4.6, 3.6, d=.5, t=.28); P.sign(k, 'forest', (2.3, 30.72, 4.45), (1.0, 1.0)); P.doorframe(k, (-9, 20.2, 0), 2.8, 2.9, 90, d=.44); P.sign(k, 'playground', (-8.95, 20.2, 3.75), (.95, .95), yaw=90); P.doorframe(k, (13, 15.2, 0), 2.8, 2.8, 90, d=.44); P.sign(k, 'mountains', (12.95, 15.2, 3.6), (.95, .95), yaw=-90); P.doorframe(k, (13, 26.8, 0), 3.2, 3.0, 90, d=.44); P.sign(k, 'city', (12.95, 26.8, 3.85), (.95, .95), yaw=-90)
    P.pipe(k, [(-8.6, 10.5, 5.9), (-8.6, 31, 5.9)], .16, flange=3.1); P.sign(k, 'danger', (-3.2, 10.54, 2.4), (.95, .95), yaw=180); P.sign(k, 'quest', (7.4, 30.95, 1.9), (.9, .9), tilt=-3)

def workshop(k):
    X0, X1, Y0, Y1, H = -19, -8, -4, 7.5, 3.7; cx, cy = -13.4, 1.6; tunnel(k, (-8, 2.8), (-6, 2.8), 2.4, 2.6, 'concrete', 'floor_tile', 'concrete_ceiling', tint='#b9bdc3')
    rng = np.random.default_rng(8); n = 22; ang = np.linspace(0, 2 * np.pi, n, endpoint=False); rad = 2.05 + .42 * np.sin(ang * 3 + .6) + .20 * np.sin(ang * 5 + 2) + rng.uniform(-.10, .10, n); ring = np.c_[cx + rad * np.cos(ang), cy + rad * np.sin(ang), np.zeros(n)]
    room(k, X0, X1, Y0, Y1, 0, H, floor=None, E=[(1.6, 4.0, 0, 2.6)]); P.doorframe(k, (-6, 2.8, 0), 2.4, 2.6, 90, d=.4, mat='steel', tint='#3a3e45', t=.18)
    # floor with a real hole: fan the rectangle border onto the broken edge
    sq = []
    for a in ang:
        d = np.array([np.cos(a), np.sin(a)]); t = min(((X1 if d[0] > 0 else X0) - cx) / d[0] if abs(d[0]) > 1e-6 else 1e9, ((Y1 if d[1] > 0 else Y0) - cy) / d[1] if abs(d[1]) > 1e-6 else 1e9); sq.append([cx + d[0] * t, cy + d[1] * t, 0])
    sq = np.array(sq); V, F = [], []
    for i in range(n):
        j = (i + 1) % n; a, b, c, d = ring[i], sq[i], sq[j], ring[j]; q = [a, b]; 
        for co in ((X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)):
            if (abs(b[0] - co[0]) < 1e-6) != (abs(c[0] - co[0]) < 1e-6) and (abs(b[1] - co[1]) < 1e-6 or abs(c[1] - co[1]) < 1e-6) and (abs(b[0] - co[0]) < 1e-6 or abs(c[0] - co[0]) < 1e-6): q.append([*co, 0.])
        q += [c, d]; m = len(V); V += [list(p) for p in q]; F += [[m, m + t, m + t + 1] for t in range(1, len(q) - 1)]
    k.raw(V, F, 'floor_tile', off=(0, 0))
    lip = ring * 1.; under = ring + [0, 0, -.24]; dirt = np.c_[cx + (rad + .05) * np.cos(ang), cy + (rad + .05) * np.sin(ang), np.full(n, -.24)]
    k.raw(np.vstack([lip, under]), [q for i in range(n) for q in ([i, (i + 1) % n, n + (i + 1) % n], [i, n + (i + 1) % n, n + i])], 'concrete', tint='#9aa0a6')
    # the shaft: packed earth with ledges and roots, so you can climb back out
    rows = 9; Z = np.linspace(-.24, -7.4, rows); V = []; m = 28; a2 = np.linspace(0, 2 * np.pi, m, endpoint=False)
    for i, z in enumerate(Z): rr = np.interp(a2, np.r_[ang, 2 * np.pi], np.r_[rad, rad[0]]) if i == 0 else (1.75 + .32 * np.sin(a2 * 2 + z * 1.1) + .22 * np.sin(a2 * 5 - z * 2.3) + rng.uniform(-.14, .14, m)); V.append(np.c_[cx + rr * np.cos(a2), cy + rr * np.sin(a2), np.full(m, z) + (rng.uniform(-.16, .16, m) if 0 < i < rows - 1 else 0)])
    F = [q for i in range(rows - 1) for j in range(m) for q in ([i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m], [i * m + j, (i + 1) * m + (j + 1) % m, (i + 1) * m + j])]; F = [f for f in F if not (np.vstack(V)[f].mean(0)[2] < -4.9 and np.vstack(V)[f].mean(0)[1] < cy - .9 and abs(np.vstack(V)[f].mean(0)[0] - cx) < 1.5)]; k.raw(np.vstack(V), F, 'dirt', smooth=True, lm=.8, tint='#cdb9a2')
    for i in range(13): a = i * 1.35 + .4; z = -.95 - i * .47; rr = 1.62; c = np.array([cx + rr * np.cos(a), cy + rr * np.sin(a), z]); k.box(c, (.95, .70, .34), 'cave' if i % 3 else 'concrete', R=rot(rx=rng.uniform(-8, 8), ry=rng.uniform(-8, 8), rz=np.degrees(a) + 90), tint='#a8a29a', bevel=.07, lm=.6)
    for i in range(5): a = i * 1.27 + 1.0; p = [np.array([cx + (1.95 - .1 * t) * np.cos(a + .10 * np.sin(t * 2)), cy + (1.95 - .1 * t) * np.sin(a + .10 * np.sin(t * 2)), -.30 - t * .75]) for t in range(5)]; k.tube(p, [.055, .05, .045, .035, .018], 'planks', 7, tint='#6b4a2f', surf='Bark', lm=.3)
    k.floor(cx - 2.4, cx + 2.4, .15, cy + 2.4, -7.4, 'dirt', tint='#b9a68f')
    # an older doorway at the bottom, framed so the shaft is sealed around it
    k.wall((cx + 2.4, .15), (cx - 2.4, .15), -7.6, -3.9, 'concrete', [(1.2, 3.6, -7.6, -5.3)], tint='#8f949a'); tunnel(k, (cx, -.9), (cx, .15), 2.4, 2.1, 'concrete', 'dirt', 'concrete', z=-7.4, tint='#8f949a'); P.doorframe(k, (cx, .22, -7.4), 2.4, 2.1, d=.2, t=.2)
    for i in range(12): a = rng.uniform(0, 6.28); rr = rng.uniform(1.9, 3.0); s = rng.uniform(.18, .62); k.box((cx + rr * np.cos(a), cy + rr * np.sin(a), s * .09), (s, s * rng.uniform(.6, 1), s * .26), 'floor_tile' if i % 2 else 'concrete', R=rot(rng.uniform(-14, 14), rng.uniform(-14, 14), rng.uniform(0, 90)), lm=.5)
    for i in range(3): a = 1.1 + i * 2.2; k.box((cx + 1.95 * np.cos(a), cy + 1.95 * np.sin(a), -.16), (1.15, .8, .15), 'floor_tile', R=rot(rz=np.degrees(a)) @ rot(ry=24 + 5 * i), lm=.7)
    # furniture
    P.workbench(k, (-16.6, 7.05, 0), 0); P.workbench(k, (-13.2, 7.05, 0), 0); P.crate(k, (-14.9, 7.0, 0), (.72, .72, .62), 3); P.locker(k, (-18.7, 1.0, 0), 90, 5); P.shelf(k, (-8.55, -1.6, 0), 4.0, .95, 2.9, 3, 90, seed=21); P.shelf(k, (-13.0, -3.45, 0), 4.2, .95, 2.9, 3, 0, seed=24, tint='#4d5b52')
    P.sign(k, 'caves', (-14.9, 7.44, 2.15), (.85, .85)); P.sign(k, 'danger', (-18.94, 4.6, 1.9), (.8, .8), yaw=90, tilt=-3); P.tube_light(k, (-15.6, 4.4, H), power=44, yaw=90); P.tube_light(k, (-10.9, 4.4, H), power=44, yaw=90); P.tube_light(k, (-13.4, -1.9, H), power=30)
    k.light('POINT', (cx, cy, -6.2), 26, '#3fd8f0', radius=.3); P.barrel(k, (-9.0, 6.9, 0), .3, .92, '#2f5fa8'); P.cardboard_box(k, (-17.9, -3.2, 0), (.8, .7, .6), 12); P.cardboard_box(k, (-17.7, -3.1, .6), (.55, .5, .4), -20)

def links(k):
    """Tunnels with a shutter at the far end; the next map streams in while you travel them."""
    tunnel(k, (2.3, 31), (2.3, 43), 4.6, 3.6, 'concrete', 'concrete', 'concrete_ceiling', tint='#a8aca6', ftint='#8f8a7d'); rng = np.random.default_rng(4)
    for y in (33.5, 37.0, 40.5): P.tube_light(k, (2.3, y, 3.6), L=1.1, power=20 if y < 38 else 9)
    for i in range(9): y = rng.uniform(37, 42.6); sd = rng.choice([-1, 1]); k.tube([(2.3 + sd * 2.28, y, 3.55), (2.3 + sd * 2.2, y + .2, 2.4), (2.3 + sd * 2.24, y + .1, rng.uniform(.6, 1.5))], [.06, .045, .015], 'planks', 6, tint='#5f4a30', surf='Bark', lm=.3)
    k.light('AREA', (2.3, 42.9, 1.9), 60, '#ffb878', (3.8, 3.0), dir=(0, -1, 0)); k.mark('gate', (2.3, 42.6, 0), 0, map='Forest', w=4.6, h=3.6, at=(2.3, 43, 0))
    tunnel(k, (-21, 20.2), (-9, 20.2), 2.8, 2.9, 'plywood', 'rubber', 'plywood', tint='#f0c27a', ftint='#d98324', ctint='#8fc7bd'); [P.tube_light(k, (x, 20.2, 2.9), L=1.0, power=18, color='#fff0d0', yaw=90) for x in (-12, -17)]; k.mark('gate', (-20.6, 20.2, 0), -90, map='Playground', w=2.8, h=2.9, at=(-21, 20.2, 0))
    tunnel(k, (13, 15.2), (25, 15.2), 2.8, 2.8, 'steel', 'steel', 'steel', tint='#c6dcea', ftint='#9fb6c4', ctint='#c6dcea'); [P.tube_light(k, (x, 15.2, 2.8), L=1.0, power=16, color='#bfe4ff', yaw=90) for x in (16, 21)]; k.light('AREA', (24.9, 15.2, 1.4), 26, '#a9dcff', (2.4, 2.4), dir=(-1, 0, 0)); k.mark('gate', (24.6, 15.2, 0), 90, map='Mountains', w=2.8, h=2.8, at=(25, 15.2, 0))
    tunnel(k, (13, 26.8), (27, 26.8), 3.2, 3.0, 'brick', 'concrete', 'brick', tint='#c9b3ad', ftint='#7d7a7c', ctint='#8b7a78'); P.pipe(k, [(13, 28.1, 2.6), (27, 28.1, 2.6)], .1, flange=2.2, sides=8, tint='#4b3a36'); [P.tube_light(k, (x, 26.8, 3.0), L=1.0, power=14, color='#ffd9ee', yaw=90) for x in (16, 23)]; k.light('AREA', (26.9, 26.8, 1.6), 34, '#ff4fb0', (2.6, 2.6), dir=(-1, 0, 0)); k.mark('gate', (26.6, 26.8, 0), 90, map='City', w=3.2, h=3.0, at=(27, 26.8, 0))
    tunnel(k, (-3.65, -12), (-3.65, -5), 1.7, 2.3, 'wallpaper', 'carpet', 'ceiling_tile', trim='#6b5b2a'); k.box((-3.65, -5.0, 2.23), (1.5, .30, .16), 'planks', tint='#6b5230', lm=.4); [k.box((-3.65 + s * .72, -5.0, 1.07), (.14, .30, 2.15), 'planks', tint='#6b5230', lm=.4) for s in (-1, 1)]; P.tube_light(k, (-3.65, -7.6, 2.3), L=1.0, power=15, color='#ffeeb0', yaw=90); P.tube_light(k, (-3.65, -10.8, 2.3), L=1.0, power=12, color='#ffeeb0', yaw=90, group=1); k.mark('gate', (-3.65, -11.7, 0), 180, map='Backrooms', w=1.7, h=2.3, at=(-3.65, -12, 0)); k.mark('gate', (-13.4, -.65, -7.4), 180, map='Caves', w=2.4, h=2.1, at=(-13.4, -.9, -7.4))

CAMS = [((4.6, -4.2, 1.9), (-2.6, 4.2, 1.5), 19), ((2.6, 11.0, 2.0), (1.2, 24, 2.0), 17), ((-9.4, -2.6, 2.1), (-14.6, 3.6, .4), 18), ((-2.2, 22.6, 2.3), (-6.2, 29.4, 1.9), 20)]
