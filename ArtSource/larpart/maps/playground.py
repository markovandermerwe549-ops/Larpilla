"""Larpilla Playground. Site 7's old test hangar, repainted by apes with strong opinions about colour.

Everything moves, bounces or launches. The painted line on the floor is a ten-gate parkour course.
"""
import numpy as np
from ..kit import Kit, rot, unit, lin
from ..textures import LAYERS
from .. import props as P
from .den import room
MAR, TEAL, RED, CRM, NAVY = '#e08a1c', '#1b9f91', '#c8402c', '#efe2c6', '#2c4a72'
X0, X1, Y0, Y1, H = -58, -4, -15.5, 15.5, 13.5
def pad(k, x, y, z, w, d, col, th=.35, mat='rubber', **q): k.box((x, y, z - th / 2), (w, d, th), mat, tint=col, bevel=.05, **q)
def build():
    k = Kit('Playground', LAYERS['interior']); k.flags.update(atlas='interior', pulse='steady', lm_res=2048, sky=('#cfe2f2', .0), exposure=1.85, fog=('#8a8f96', .0045), probe_step=(3.4, 3.4, 3.)); 
    room(k, -4, 0, -1.4, 1.4, 0, 2.9, 'plywood', 'rubber', 'plywood', walls='NS', tint='#f0c27a', ftint=MAR, ctint=TEAL); room(k, X0, X1, Y0, Y1, 0, H, 'plaster', 'rubber', 'concrete_ceiling', E=[(-1.4, 1.4, 0, 2.9)], tint='#f2e6cf', ftint='#6f7f8c'); P.doorframe(k, (X1, 0, 0), 2.8, 2.9, 90, d=.4)
    for i, (a, b, c) in enumerate(((0, 1.5, TEAL), (1.5, 1.8, CRM), (1.8, 2.5, MAR))): [k.wall(p, q, a, b, 'plaster', tint=c, collide=False, lm=.3) for p, q in (((X0, Y1 - .012), (X1, Y1 - .012)), ((X1, Y0 + .012), (X0, Y0 + .012)), ((X0 + .012, Y0), (X0 + .012, Y1)))]
    for x in np.arange(X0 + 4.5, X1, 9): k.box((x, 0, H - .5), (.4, Y1 - Y0, .8), 'steel', tint=RED, lm=.5); [k.plank((x, s * 15.3, H - 3.6), (x, s * 11.6, H - .8), .25, .25, 'steel', tint=RED, lm=.3) for s in (-1, 1)]; [k.box((x, s * 15.3, H / 2 - .4), (.5, .45, H - .8), 'steel', tint='#4a525c', lm=.5) for s in (-1, 1)]
    for x in np.arange(X0 + 9, X1 - 2, 9):
        for y in (-7.5, 7.5): k.box((x, y, H - .06), (5.2, 3.4, .08), 'neon_panel', tint='#eaf3ff', emit=2.6, collide=False, lm=.3); k.light('AREA', (x, y, H - .16), 560, '#f3f6ff', (5.0, 3.2)); k.light('POINT', (x, y, H - 1.4), 90, '#fff4e0', radius=.6)
    trampolines(k); climbing(k); swings(k); court(k); course(k); chamber(k); P.banner(k, (X1 - .1, 6.8, 10.5), 5.2, 3.2, TEAL, yaw=-90, rows=10, cols=14); P.banner(k, (X1 - .1, -6.8, 10.5), 5.2, 3.2, RED, yaw=-90, rows=10, cols=14); P.sign(k, 'playground', (X1 - .06, 0, 4.2), (1.7, 1.7), yaw=-90); P.sign(k, 'danger', (X1 - .06, 2.9, 1.9), (1.0, 1.0), yaw=-90)
    k.mark('gate', (-.35, 0, 0), 90, map='Den', w=2.8, h=2.9, at=(0, 0, 0)); k.mark('entry', (-2.6, 0, .8), -90); [k.mark('spawn', (-8, y, .8), -90) for y in (-3, -1, 1, 3)]; k.mark('ambience', (-30, 0, 6), clip='hangar'); k.mark('dispenser', (-4.1, -6.2, 1.6), -90, w=1.3, h=.8); k.mark('modeboard', (-4.1, 6.2, 1.75), -90, w=1.5, h=1.1); [k.mark('hide', p) for p in ((-56, 13, .6), (-10, -13.5, .6), (-40, 0, .6))]; return k

def trampolines(k):
    for i, (x, y, r, z) in enumerate(((-12, 10.5, 1.7, .55), (-16.6, 11.2, 1.7, 1.1), (-21.4, 10.4, 1.9, 1.7), (-26.6, 11.0, 2.3, .55))):
        a = np.linspace(0, 2 * np.pi, 25); ring = [np.array([x + (r + .12) * np.cos(t), y + (r + .12) * np.sin(t), z + .04]) for t in a]; k.tube(ring, .11, 'rubber', 8, tint=(MAR, TEAL, RED, MAR)[i], caps=False, lm=.4, csides=6); k.cyl((x, y, z - .05), r + .04, .06, 'fabric', 24, tint='#2a2d33', surf='Rubber', csides=16); [k.tube([(x + (r + .1) * np.cos(t), y + (r + .1) * np.sin(t), 0), (x + (r + .1) * np.cos(t), y + (r + .1) * np.sin(t), z)], .05, 'steel', 6, tint='#59616b', lm=.2) for t in a[:-1:4]]; k.mark('trampoline', (x, y, z + .02), r=r, h=7.5 + i * 1.1)
    for i, (x, y, z) in enumerate(((-14.2, 14.2, 3.8), (-19.0, 14.2, 5.4), (-24.0, 14.2, 7.0), (-29.5, 13.6, 8.8))): pad(k, x, y, z, 3.4, 2.2, (TEAL, MAR, CRM, RED)[i], .3); [k.box((x + s * 1.4, 15.3, z - .55), (.14, .4, 1.0), 'steel', tint='#59616b', lm=.3) for s in (-1, 1)]

def climbing(k):
    """Bouldering wall. Colour is grade: teal, marigold, red."""
    x, y0, y1, hh = X0 + .02, -14.5, -1.0, 9.5; V = []; ys = np.linspace(y0, y1, 10); zs = np.linspace(0, hh, 7); rng = np.random.default_rng(3); D = .22 + rng.uniform(-.12, .14, (10, 7)); D[:, 0] = .2; D[:, -1] = .2; V = np.array([[x + D[i, j], ys[i], zs[j]] for i in range(10) for j in range(7)]); F = np.array([f for i in range(9) for j in range(6) for f in ([i * 7 + j, (i + 1) * 7 + j, (i + 1) * 7 + j + 1], [i * 7 + j, (i + 1) * 7 + j + 1, i * 7 + j + 1])]); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); F = np.where((fn[:, 0] > 0)[:, None], F, F[:, ::-1]); k.raw(V, F, 'plywood', tint='#d9c39a')
    k.box((X0 + .21, (y0 + y1) / 2, hh + .05), (.42, y1 - y0, .2), 'plywood', tint='#b99b6c'); [k.box((X0 + .7, y, hh / 2), (1.6, .16, hh), 'plywood', tint='#b99b6c') for y in (y0 - .05, y1 + .05)]
    from . import playground as me; from ..nature import rock
    for r_, (col, step, cy) in enumerate(((TEAL, .82, -3.4), (MAR, 1.08, -7.4), (RED, 1.24, -11.6))):  # chunky volumes: there is no grip button, so every hold is something you can press down on or stand on
        z, sd = .75, 1; s = (.70, .60, .52)[r_]
        while z < hh - .15: y = cy + sd * .95; dx = np.interp(y, ys, [np.interp(z, zs, D[i]) for i in range(10)]); rock(k, (x + dx + s * .34, y, z), (s * 1.25, s * 1.55, s * .80), seed=int(2000 + r_ * 100 + z * 10), tris=64, mat='rubber', tint=col, moss=0, lm=.4, sharp=.25, flat=.35, res=.06); z += step; sd = -sd
        k.mark('way', (X0 + .25, cy, hh + .3), item='TMR'[r_])
    pad(k, X0 + 3.0, (y0 + y1) / 2, .22, 4.2, y1 - y0, NAVY, .22, 'fabric')

def swings(k):
    for x in (-33.5, -41.5):
        for s in (-1, 1): [k.tube([(x + s * 3.0, 9.0 + t * 1.7, 0), (x + s * 3.0, 9.0, 6.2)], .10, 'steel', 8, tint=TEAL, lm=.4) for t in (-1, 1)]
        k.tube([(x - 3.3, 9, 6.2), (x + 3.3, 9, 6.2)], .11, 'steel', 8, tint=TEAL, lm=.4); [k.mark('swing', (x + d, 9, 6.1), 0, length=5.2) for d in (-1.5, 1.5)]
    for i, (x, y, z) in enumerate(((-36, -4.5, 2.2), (-31, -7.5, 3.4), (-36.5, -10.5, 4.6))): k.mark('platform', (x, y, z), 0, w=2.6, h=.35, length=5.0, index=i)
    k.mark('zipline', (-55.8, 12.6, 10.6), item='-9.50,12.60,3.40'); pad(k, -56.0, 12.8, 9.4, 3.6, 4.6, MAR, .3); [k.box((X0 + .35, 12.8 + s * 2, 8.8), (.6, .16, 1.0), 'steel', tint='#59616b') for s in (-1, 1)]; k.tube([(-57.4, 12.6, 9.4), (-57.4, 12.6, 11.2)], .10, 'steel', 8, tint=RED); k.tube([(-7.2, 12.6, 0), (-7.2, 12.6, 4.0)], .12, 'steel', 8, tint=RED); k.tube([(-57.4, 12.6, 11.0), (-7.2, 12.6, 3.8)], .03, 'steel', 6, tint='#3a3f47', lm=.2, collide=False)
    k.mark('way', (-56, 12.8, 9.7)); k.mark('way', (-42.5, -10, .5)); k.mark('way', (-43.6, 2.2, 6.6))
    for i in range(11): k.box((-53.5 + (i % 2) * 1.25, 14.7, .85 + i * .80), (1.0, 1.0, .12), 'plywood', tint=(CRM, MAR)[i % 2], lm=.4)

def court(k):
    x0, x1 = -29, -15; pad(k, (x0 + x1) / 2, -9.6, .02, x1 - x0, 10.2, '#a4643a', .04, 'planks', collide=False)
    for a, b, w, h in ((x0, x0 + .08, 10.2, 0), (x1 - .08, x1, 10.2, 0), (-22.04, -21.96, 10.2, 0)): k.box(((a + b) / 2, -9.6, .026), (b - a, w, .006), 'plaster', tint=CRM, collide=False, lm=.2)
    [k.box(((x0 + x1) / 2, -9.6 + s * 5.06, .026), (x1 - x0, .08, .006), 'plaster', tint=CRM, collide=False, lm=.2) for s in (-1, 1)]
    for s, x in ((1, x0 + .7), (-1, x1 - .7)):
        k.tube([(x - s * .9, -9.6, 0), (x - s * .9, -9.6, 2.9), (x - s * .1, -9.6, 3.25)], .09, 'steel', 8, tint=NAVY, lm=.4); k.box((x, -9.6, 3.35), (.06, 1.7, 1.15), 'plywood', tint=CRM); k.box((x + s * .034, -9.6, 3.2), (.01, .55, .42), 'plaster', tint=RED, collide=False, lm=.2); a = np.linspace(0, 2 * np.pi, 17); k.tube([(x + s * (.42 + .30 * np.cos(t)), -9.6 + .30 * np.sin(t), 2.85) for t in a], .022, 'steel', 6, tint=MAR, caps=False, lm=.1); k.mark('hoop', (x + s * .42, -9.6, 2.85), r=.29)
        for t in a[:-1:2]: k.tube([(x + s * (.42 + .30 * np.cos(t)), -9.6 + .30 * np.sin(t), 2.84), (x + s * (.42 + .18 * np.cos(t + .4)), -9.6 + .18 * np.sin(t + .4), 2.42)], .008, 'fabric', 4, tint=CRM, collide=False, lm=.05, caps=False)
    [k.mark('ball', (-22 + i * .7, -9.6 + (i % 2) * .6, .5), index=i) for i in range(5)]; k.box((-12.2, -13.6, .45), (2.2, 1.2, .9), 'cardboard', skip='Z'); [k.mark('ball', (-12.7 + i * .5, -13.6, 1.2), index=5 + i) for i in range(3)]; [k.mark('throwable', (-31.2, -13.4 + i * .8, .5), index=i) for i in range(4)]

def course(k):
    """Ten gates, one lap. Under a minute earns the glitter."""
    st = [(-9.5, 5.0, 1.0, 1.9, 1.9, MAR), (-13.0, 5.6, 1.9, 1.5, 1.5, TEAL), (-16.6, 4.4, 2.7, 1.5, 1.5, CRM), (-20.4, 5.4, 3.4, 2.6, .55, RED), (-24.6, 4.0, 3.9, 1.3, 1.3, MAR), (-28.0, 1.4, 4.5, 1.3, 1.3, TEAL), (-31.4, 3.8, 5.0, .55, 2.8, CRM), (-35.4, 2.6, 5.4, 1.4, 1.4, RED), (-39.4, 3.6, 5.9, 1.4, 1.4, MAR), (-43.6, 2.2, 6.3, 2.4, 2.4, TEAL), (-47.6, 4.6, 5.0, 1.4, 1.4, CRM), (-51.0, 6.6, 3.6, 1.6, 1.6, RED), (-52.4, 2.8, 2.2, 1.8, 1.8, MAR)]
    for i, (x, y, z, w, d, c) in enumerate(st): pad(k, x, y, z, w, d, c, .4); k.box((x, y, (z - .4) / 2), (.42, .42, z - .4), 'steel', tint='#59616b', lm=.4)
    k.tube([(-41.4, 2.9, 7.9), (-45.8, 3.4, 7.9)], .07, 'steel', 8, tint=RED); [k.tube([(x, y, 6.0 if x > -43 else 5.0), (x, y, 7.95)], .06, 'steel', 7, tint='#59616b', lm=.2) for x, y in ((-41.4, 2.9), (-45.8, 3.4))]
    g = [(-9.5, 5.0, 1.0), (-13.0, 5.6, 1.9), (-20.4, 5.4, 3.4), (-24.6, 4.0, 3.9), (-28.0, 1.4, 4.5), (-31.4, 3.8, 5.0), (-39.4, 3.6, 5.9), (-43.6, 2.2, 6.3), (-51.0, 6.6, 3.6), (-52.4, 2.8, 2.2), (-50.4, -.6, .0)]; [k.mark('checkpoint', (x, y, z + .7), index=i, r=1.35) for i, (x, y, z) in enumerate(g)]
    k.mark('parkourboard', (-7.4, 7.6, 1.8), 200, w=1.8, h=1.3); [k.mark('launchpad', p, 0, h=v, index=i) for i, (p, v) in enumerate((((-36, 13.2, .06), 11.5), ((-48.5, -12.8, .06), 12.5), ((-9, -9.5, .06), 10.5)))]

def chamber(k):
    """Low-gravity room: a glass-fronted box where a hop takes four seconds."""
    x0, x1, y0, y1 = -47.5, -37.5, -15.4, -13.0 + 7.4; h = 8.6; Q = dict(tint='#c9d6df'); k.box(((x0 + x1) / 2, y1, 1.0), (x1 - x0, .2, .5), 'steel', **Q)
    for x in (x0, x1): k.box((x, (y0 + y1) / 2, h / 2), (.22, y1 - y0, h), 'neon_panel', tint='#dfe9f2')
    k.box(((x0 + x1) / 2, (y0 + y1) / 2, h), (x1 - x0 + .2, y1 - y0 + .2, .25), 'neon_panel', tint='#dfe9f2'); [k.box((x, y1, h / 2), (.16, .16, h), 'steel', tint=NAVY, lm=.4) for x in np.linspace(x0, x1, 5)]; k.box(((x0 + x1) / 2, y1, h - .3), (x1 - x0, .2, .6), 'steel', tint=NAVY); P.sign(k, 'caves' if False else 'staff', ((x0 + x1) / 2 + 3.4, y1 + .14, h - 1.4), (1.2, 1.2), yaw=180); [k.box((x0 + 1.4 + (i * 3.1) % 7.6, y0 + 1.3 + (i * 2.3) % 6.4, 1.0 + i * .95), (.9, .9, .9), 'neon_panel', tint=(TEAL, MAR, RED, CRM)[i % 4], bevel=.08) for i in range(8)]; k.light('AREA', ((x0 + x1) / 2, (y0 + y1) / 2, h - .3), 330, '#bfe0ff', (7, 6)); k.mark('gravitydial', (x1 + .9, y1 + .3, 1.35), 0); k.mark('gravity', ((x0 + x1) / 2, (y0 + y1) / 2, h / 2), 0, w=x1 - x0, h=h, length=y1 - y0, depth=.22)
CAMS = [((-5.2, -4.2, 2.6), (-36, 3.5, 4.2), 17), ((-26, 13.4, 10.2), (-34, -8, 2.6), 16), ((-46, -2, 6.4), (-57, -9, 4.2), 18), ((-30.5, -4.0, 2.6), (-15, -11.0, 2.0), 19)]
