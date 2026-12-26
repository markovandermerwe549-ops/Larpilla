"""Larpilla Backrooms. You were told not to open that door.

A maze laid out by a seeded algorithm, then checked so that every room connects. Ten fuse sockets, one lift.
The hum is louder where the lights are failing, and that is where it waits.
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from .. import props as P
from .den import room

C = 4.2; NX, NY = 13, 12; H = 2.85; X0, Y0 = -30.0, -6.0          # cells run along +x and -y from the entrance
def cell(i, j): return X0 + (i + .5) * C, Y0 - (j + .5) * C
def layout(seed=7):
    """Growing-tree maze, then doors knocked through until it stops feeling like a maze and starts feeling like an office."""
    rng = np.random.default_rng(seed); E = np.ones((NX + 1, NY), bool); S = np.ones((NX, NY + 1), bool); seen = np.zeros((NX, NY), bool); st = [(6, 0)]; seen[6, 0] = True
    while st:
        i, j = st[-1] if rng.random() < .7 else st[rng.integers(len(st))]; o = [(a, b) for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)) if 0 <= a < NX and 0 <= b < NY and not seen[a, b]]
        if not o: st.remove((i, j)); continue
        a, b = o[rng.integers(len(o))]; seen[a, b] = True; st.append((a, b))
        if a != i: E[max(a, i), j] = False
        else: S[i, max(b, j)] = False
    for i in range(1, NX):
        for j in range(NY): E[i, j] &= rng.random() > .42
    for i in range(NX):
        for j in range(1, NY): S[i, j] &= rng.random() > .42
    for (a, b, w, h) in ((1, 2, 3, 3), (8, 1, 4, 2), (4, 7, 4, 3), (10, 8, 2, 3)): E[a + 1:a + w, b:b + h] = False; S[a:a + w, b + 1:b + h] = False   # halls
    return E, S
def build():
    k = Kit('Backrooms', LAYERS['interior']); k.flags.update(atlas='interior', pulse='tube', lm_res=2048, sky=('#2a2410', .0), exposure=1.5, fog=('#6a5c22', .016), probe_step=(2.4, 2.4, 1.4)); rng = np.random.default_rng(11); E, S = layout(); W = dict(tint='#ffffff'); x1, y1 = X0 + NX * C, Y0 - NY * C
    room(k, -.85, .85, -6.0, 0, 0, 2.3, 'wallpaper', 'carpet', 'ceiling_tile', walls='EW', trim='#6b5b2a'); k.wall((X0, Y0), (x1, Y0), 0, H, 'wallpaper', [(-.85 - X0, .85 - X0, 0, 2.3)], **W)
    pits = {(9, 10)}; tall = {(4, 7), (5, 7), (6, 7), (7, 7), (4, 8), (5, 8), (6, 8), (7, 8), (4, 9), (5, 9), (6, 9), (7, 9)}; HT = 6.4
    for i in range(NX):
        for j in range(NY):
            x, y = cell(i, j); a, b, c, d = x - C / 2, x + C / 2, y - C / 2, y + C / 2
            if (i, j) in pits: k.floor(a, b, c, d, -3.4, 'carpet', off=(0, 0)); [k.wall(p, q, -3.4, 0, 'wallpaper', tint='#c9bfa0') for p, q in (((a, d), (b, d)), ((b, d), (b, c)), ((b, c), (a, c)), ((a, c), (a, d)))]; [k.box((a + .25 + n * .62, d - .35, -3.05 + n * .62), (.7, .7, .7), 'cardboard', bevel=.01) for n in range(5)]
            else: k.floor(a, b, c, d, 0, 'carpet', off=(0, 0))
            h = HT if (i, j) in tall else H; k.floor(a, b, c, d, h, 'ceiling_tile', up=False, off=(0, 0), lm=.8)
    g = dict(collide=False, lm=.4, tint='#7a6a34')
    def wall(p, q, h0, h1, thick=.16):
        """Two-sided partition with skirting."""
        p, q = np.array(p, float), np.array(q, float); d = unit(q - p); n = np.array([d[1], -d[0]]) * thick / 2; k.wall(p + n, q + n, h0, h1, 'wallpaper', **W); k.wall(q - n, p - n, h0, h1, 'wallpaper', **W)
        if h0 == 0: [k.box(((p + q)[0] / 2 + sg * n[0] * 1.12, (p + q)[1] / 2 + sg * n[1] * 1.12, .06), (abs(q - p)[0] + .02 if d[0] else .02, abs(q - p)[1] + .02 if d[1] else .02, .12), 'planks', **g) for sg in (-1, 1)]
        for e in (p, q): k.box((*e, (h0 + h1) / 2), (thick + .02, thick + .02, h1 - h0), 'wallpaper', skip='zZ', lm=.4)
    for i in range(NX + 1):
        for j in range(NY):
            x = X0 + i * C; a, b = Y0 - j * C, Y0 - (j + 1) * C; edge = i in (0, NX)
            if edge or E[i, j]:
                if edge or rng.random() < .55: wall((x, a), (x, b), 0, H)
                else: wall((x, a), (x, a - 1.25), 0, H); wall((x, b + 1.25), (x, b), 0, H); wall((x, a - 1.25), (x, b + 1.25), 2.15, H)
    for j in range(1, NY + 1):
        for i in range(NX):
            y = Y0 - j * C; a, b = X0 + i * C, X0 + (i + 1) * C; edge = j == NY
            if edge or S[i, j]:
                if edge or rng.random() < .55: wall((a, y), (b, y), 0, H)
                elif rng.random() < .25: wall((a, y), (b, y), 0, 1.15)
                else: wall((a, y), (a + 1.25, y), 0, H); wall((b - 1.25, y), (b, y), 0, H); wall((a + 1.25, y), (b - 1.25, y), 2.15, H)
    xs = [cell(i, j) for i, j in tall]; ta, tb, tc, td = min(p[0] for p in xs) - C / 2, max(p[0] for p in xs) + C / 2, min(p[1] for p in xs) - C / 2, max(p[1] for p in xs) + C / 2; [k.wall(p, q, H, HT, 'wallpaper', **W) for p, q in (((ta, td), (tb, td)), ((tb, td), (tb, tc)), ((tb, tc), (ta, tc)), ((ta, tc), (ta, td)))]
    for i in range(3):  # the tall hall: columns, and a shelf nobody should be able to reach
        for j in range(2): x, y = ta + (i + 1) * (tb - ta) / 4, tc + (j + 1) * (td - tc) / 3; k.box((x, y, HT / 2), (.62, .62, HT), 'wallpaper', skip='zZ'); k.box((x, y, .07), (.70, .70, .14), 'planks', **{**g, 'collide': True}); k.box((x + .8, y, 1.2 + (i + j) % 3 * .95), (1.1, .8, .10), 'planks', tint='#8a7440')
    k.box(((ta + tb) / 2, td - .55, 4.3), (tb - ta - 1.5, 1.1, .12), 'planks', tint='#8a7440'); light = 0
    for i in range(NX):
        for j in range(NY):
            x, y = cell(i, j)
            if (i * 5 + j * 3) % 7 < 3 or (i, j) in ((6, 0), (6, 1)): bad = rng.random() < .30 and (i, j) != (6, 0); h = HT if (i, j) in tall else H; P.tube_light(k, (x, y, h - .01), L=1.15, w=.55, power=(58 if h == H else 170), color='#fff1bd', yaw=90 * (j % 2), group=1 if bad else 0); light += 1
    # things left behind
    free = [(i, j) for i in range(NX) for j in range(NY) if (i, j) not in tall and (i, j) not in pits and (i, j) not in ((6, 0),)]; rng.shuffle(free); n = 0
    for i, j in free[:34]:
        x, y = cell(i, j); q = n % 6; n += 1
        if q == 0: k.box((x + .9, y + .9, .74), (1.5, .75, .06), 'planks', tint='#9a8458', bevel=.01); [k.box((x + .9 + s * .66, y + .9, .36), (.06, .68, .72), 'steel', tint='#5a564a', lm=.4) for s in (-1, 1)]; k.box((x + .75, y + 1.0, .98), (.42, .38, .36), 'rubber', tint='#3a3830', bevel=.02); k.box((x + .75, y + .80, .99), (.32, .02, .26), 'neon_panel', tint='#6f8f7a', emit=.6, collide=False)
        elif q == 1: [k.box((x - 1.0, y + s * .5, .24 + t * .24), (.5, .5, .06) if t == 0 else (.06, .5, .5), 'fabric', tint='#6a7a4a', lm=.4, bevel=.02) for s in (-1, 1) for t in (0,)]; [k.box((x - 1.24, y + s * .5, .62), (.06, .5, .55), 'fabric', tint='#6a7a4a', lm=.4, bevel=.02) for s in (-1, 1)]; [k.box((x - 1.0 + a * .2, y + s * .5 + b * .2, .11), (.03, .03, .22), 'steel', tint='#3a3830', collide=False, lm=.1) for s in (-1, 1) for a in (-1, 1) for b in (-1, 1)]
        elif q == 2: P.cardboard_box(k, (x + 1.2, y - 1.1, 0), (.7, .6, .55), 14); P.cardboard_box(k, (x + 1.1, y - 1.15, .55), (.55, .45, .4), -9, True)
        elif q == 3: [k.box((x - 1.3, y - .9 + s * .46, .66), (.62, .44, 1.32), 'steel', tint='#8a8468', bevel=.015) for s in (0, 1)]
        elif q == 4: k.box((x + 1.5, y, 1.35), (.5, 2.2, .06), 'planks', tint='#8a7440'); k.box((x + 1.5, y, .75), (.5, 2.2, .06), 'planks', tint='#8a7440'); [k.box((x + 1.5, y + s * 1.08, .75), (.5, .05, 1.5), 'planks', tint='#8a7440') for s in (-1, 1)]
        else: k.box((x, y, H - .5), (1.1, 1.1, .05), 'ceiling_tile', R=rot(14, 22, 8), lm=.4); k.box((x + .3, y - .2, .04), (.9, .8, .05), 'ceiling_tile', R=rot(5, -6, 31), lm=.4)
    fuses = [(1, 1), (11, 1), (3, 4), (9, 4), (0, 6), (12, 6), (2, 9), (8, 11), (5, 11), (11, 10)]
    for n, (i, j) in enumerate(fuses): x, y = cell(i, j); k.mark('fuse', (x, y, 1.0), 0, index=n)
    way = [(6, 2), (3, 3), (1, 5), (3, 8), (6, 8), (6, 10), (9, 8), (11, 5), (9, 2), (5, 5)]; [k.mark('patrol', (*cell(i, j), .1), index=n) for n, (i, j) in enumerate(way)]
    x, y = cell(6, 11); k.box((x, y - C / 2 + .22, 1.2), (2.2, .16, 2.4), 'steel', tint='#8a8f94', bevel=.02); k.box((x, y - C / 2 + .30, 1.2), (.03, .02, 2.3), 'steel', tint='#2a2d32', collide=False); P.doorframe(k, (x, y - C / 2 + .26, 0), 2.2, 2.4, d=.3); P.sign(k, 'staff', (x + 1.75, y - C / 2 + .12, 1.6), (.7, .7), yaw=180); k.mark('exit', (x, y - C / 2 + .5, 1.2), 0); P.sign(k, 'backrooms', (1.9, Y0 - .10, 1.7), (.8, .8), tilt=5)
    k.mark('gate', (0, -.3, 0), 0, map='Den', w=1.7, h=2.3, at=(0, 0, 0)); k.mark('entry', (0, -3, .8), 180); [k.mark('spawn', (cell(i, 0)[0], cell(i, 0)[1], .8), 180) for i in (5, 6, 7)]; k.mark('ambience', (*cell(6, 6), 2), clip='backrooms'); [k.mark('hide', (*cell(i, j), .6)) for i, j in ((0, 11), (12, 0), (12, 11), (2, 5), (10, 6))]; return k
CAMS = [((-.2, -8.0, 1.7), (-9, -17, 1.2), 17), ((*[a + b for a, b in zip(cell(4, 9), (-1.4, -1.4))], 1.6), (*cell(7, 7), 3.0), 16), ((*cell(9, 9), 1.8), (*cell(9, 10), -2.0), 17), ((*cell(8, 1), 1.7), (*cell(11, 2), 1.3), 17)]
