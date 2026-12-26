"""Reusable set dressing. Every prop is climbable, hideable or throwable; nothing is filler."""
import numpy as np
from .kit import unit, rot, lin

def tube_light(k, c, L=1.3, w=.30, yaw=0, power=70, color='#e9f3ff', group=0, emit=5.5, drop=.0):
    """Caged fluorescent fitting with two visible tubes, and the light it really casts."""
    R = rot(rz=yaw); c = np.array(c, float); f = lambda x, y, z: c + R @ np.array([x, y, z])
    k.box(f(0, 0, -.03), (L, w, .06), 'steel', R=R, tint='#3b3f45', collide=False, lm=.5)
    for y in (-w * .24, w * .24): k.box(f(0, y, -.085), (L * .92, .045, .045), 'neon_panel' if 'neon_panel' in k.atlas else 'plaster', R=R, tint=color, emit=emit, group=group, collide=False, lm=.3)
    for x in np.linspace(-L / 2, L / 2, 4): k.box(f(x, 0, -.075), (.018, w, .075), 'steel', R=R, tint='#24272c', collide=False, lm=.3)
    for y in (-w / 2, w / 2): k.box(f(0, y, -.105), (L, .018, .018), 'steel', R=R, tint='#24272c', collide=False, lm=.3)
    k.light('AREA', f(0, 0, -.14), power * .72, color, (L * .9, w * .8), group=group)
    for x in (-L * .3, L * .3): k.light('POINT', f(x, 0, -.30), power * .20, color, group=group, radius=.10)   # spill that pools on the ceiling around the fitting

def crate(k, c, s=(.8, .8, .7), yaw=0, mat='planks', tint='#d8b48a', dyn=False):
    """Framed wooden crate. c is the centre of its underside."""
    R = rot(rz=yaw); c = np.array(c, float); s = np.array(s, float); m = c + [0, 0, s[2] / 2]; k.box(m, s - .035, mat, R=R, tint=tint, collide=False, lm=.8); b = .085
    for a in range(3):
        i, j = (a + 1) % 3, (a + 2) % 3
        for u in (-1, 1):
            for v in (-1, 1): d = np.zeros(3); d[i] = u * (s[i] / 2 - b / 2); d[j] = v * (s[j] / 2 - b / 2); z = np.full(3, b); z[a] = s[a] - (2 * b if a != 2 else 0); k.box(m + R @ d, z, mat, R=R, tint=tuple(np.array([.62, .46, .31])), collide=False, lm=.4, bevel=.008)
    k.collider(np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * s / 2 @ R.T + m, [[0, 1, 3], [0, 3, 2], [4, 6, 7], [4, 7, 5], [0, 4, 5], [0, 5, 1], [2, 3, 7], [2, 7, 6], [0, 2, 6], [0, 6, 4], [1, 5, 7], [1, 7, 3]], 'Wood')

def cardboard_box(k, c, s=(.55, .45, .4), yaw=0, open_=False, tint='#ffffff'):
    R = rot(rz=yaw); c = np.array(c, float); s = np.array(s, float); m = c + [0, 0, s[2] / 2]; k.box(m, s, 'cardboard', R=R, tint=tint, skip='Z' if open_ else '', lm=.7)
    k.box(m + R @ np.array([0, 0, s[2] / 2 + .002]), (s[0] + .004, .07, .004), 'fabric', R=R, tint='#a9a08e', collide=False, lm=.3) if not open_ else None
    if open_:
        for sg in (-1, 1): k.box(m + R @ np.array([0, sg * (s[1] / 2 + .09), s[2] / 2 + .05]), (s[0], .22, .012), 'cardboard', R=R @ rot(rx=-sg * 32), tint=tint, collide=False, lm=.4)

def shelf(k, c, L=3.2, D=.95, H=3.0, levels=3, yaw=0, tint='#5b7393', load=1., seed=0, post='steel'):
    """Pallet racking. Shelves are thick enough to run along and spaced so an ape can sit on each."""
    R = rot(rz=yaw); c = np.array(c, float); f = lambda x, y, z: c + R @ np.array([x, y, z]); rng = np.random.default_rng(seed)
    for x in (-L / 2, L / 2):
        for y in (-D / 2, D / 2): k.box(f(x, y, H / 2), (.09, .09, H), post, R=R, tint=tint, lm=.6)
        for z in np.arange(.35, H - .3, .75): k.plank(f(x, -D / 2, z), f(x, D / 2, z + .5), .045, .03, post, tint=tint, collide=False, lm=.3)
    zs = np.linspace(.55, H - .06, levels)
    for z in zs:
        k.box(f(0, 0, z), (L, D, .06), 'planks', R=R, tint='#9c8468', lm=.8)
        for y in (-D / 2, D / 2): k.box(f(0, y, z - .07), (L, .05, .11), post, R=R, tint='#a5522c', collide=False, lm=.4)
    for i, z in enumerate(zs):
        x = -L / 2 + .45
        while x < L / 2 - .35:
            r = rng.random()
            if r < load * .72:
                w = rng.uniform(.45, .8); h = min(rng.uniform(.35, .62), (zs[1] - zs[0]) - .28 if levels > 1 and i < levels - 1 else .7); yw = yaw + rng.uniform(-9, 9); p = f(x + w / 2 - .2, rng.uniform(-.08, .08), z + .03)
                if r < .30: crate(k, p, (w, min(w, .75), h), yw, tint='#cda276')
                elif r < .62: cardboard_box(k, p, (w, min(w * .85, .7), h * .9), yw, open_=i == levels - 1 and r > .5)
                else: barrel(k, p, .20, .5, tint=('#2f5fa8', '#a83a2c', '#3d7d57')[int(rng.integers(3))])
                x += w + rng.uniform(.06, .3)
            else: x += rng.uniform(.4, .8)

def barrel(k, c, r=.3, h=.9, tint='#2f5fa8', mat='steel', axis=(0, 0, 1)):
    c = np.array(c, float); a = unit(axis); z = np.array([0, .03, .06, .31, .335, .36, .64, .665, .69, .94, .97, 1.]) * h; rr = r * np.array([.965, 1, .965, .965, 1.02, .965, .965, 1.02, .965, .965, 1, .965]); k.tube([c + a * t for t in z], rr, mat, 16, tint=tint, csides=10, lm=.7); return k

def locker(k, c, yaw=0, n=3, tint='#4a76b8'):
    R = rot(rz=yaw); c = np.array(c, float); w = .42
    for i in range(n):
        p = c + R @ np.array([(i - (n - 1) / 2) * w, 0, .95]); k.box(p, (w - .008, .5, 1.9), 'steel', R=R, tint=tint, lm=.7, bevel=.01); k.box(p + R @ np.array([0, -.256, 0]), (w - .05, .012, 1.82), 'steel', R=R, tint=tuple(np.array([.36, .55, .84])), collide=False, lm=.5)
        for z in (.62, .67, .72): k.box(p + R @ np.array([0, -.264, z]), (w * .5, .006, .016), 'steel', R=R, tint='#0c0f14', collide=False, lm=.2)
        k.box(p + R @ np.array([w * .32, -.275, .05]), (.03, .03, .12), 'steel', R=R, tint='#b9bdc3', collide=False, lm=.2)

def workbench(k, c, yaw=0, L=1.8, back=True):
    R = rot(rz=yaw); c = np.array(c, float); f = lambda x, y, z: c + R @ np.array([x, y, z]); k.box(f(0, 0, .82), (L, .7, .07), 'planks', R=R, tint='#a08a70', lm=.9, bevel=.01)
    for x in (-L / 2 + .06, L / 2 - .06):
        for y in (-.29, .29): k.box(f(x, y, .4), (.055, .055, .8), 'steel', R=R, tint='#2b2f35', lm=.4)
    k.box(f(0, 0, .22), (L - .1, .6, .035), 'steel', R=R, tint='#4a4f57', lm=.5)
    if back:
        k.box(f(0, .33, 1.35), (L, .05, .95), 'plywood', R=R, tint='#8f8a80', lm=.8)
        for i, (x, h, t) in enumerate(((-.62, .34, '#b9bdc3'), (-.36, .26, '#8c4b2e'), (-.08, .40, '#b9bdc3'), (.22, .22, '#c79a2a'), (.52, .32, '#7d858f'))): k.box(f(x * L / 1.8, .29, 1.42), (.035, .03, h), 'steel', R=R, tint=t, collide=False, lm=.2); k.box(f(x * L / 1.8, .285, 1.42 + h / 2), (.13, .035, .055), 'steel', R=R, tint='#5a6068', collide=False, lm=.2)

def pipe(k, pts, r=.14, mat='steel', tint='#31353b', flange=2.4, sides=12, brackets=None):
    P = np.array(pts, float); k.tube(P, r, mat, sides, tint=tint, lm=.7); 
    for a, b in zip(P[:-1], P[1:]):
        L = np.linalg.norm(b - a); d = (b - a) / L
        for t in np.arange(flange / 2, L, flange): k.tube([a + d * (t - .05), a + d * (t + .05)], r * 1.32, mat, sides, tint='#25282d', lm=.3, csides=8)

def doorframe(k, c, w, h, yaw=0, d=.35, mat='hazard', t=.22, tint='#ffffff', top=None):
    """Hazard-striped surround. c is the middle of the threshold; the frame faces +-local Y."""
    R = rot(rz=yaw); c = np.array(c, float); f = lambda x, y, z: c + R @ np.array([x, y, z])
    k.box(f(0, 0, h + t / 2), (w + 2 * t, d, t), top or mat, R=R, tint=tint, lm=.8, bevel=.012)
    for x in (-1, 1): k.box(f(x * (w / 2 + t / 2), 0, h / 2), (t, d, h), 'steel', R=R, tint='#3a3e45', lm=.8, bevel=.012)

def forklift(k, c, yaw=0):
    R = rot(rz=yaw); c = np.array(c, float); f = lambda x, y, z: c + R @ np.array([x, y, z]); Y = '#d99a1c'; D = '#23262b'
    k.box(f(0, .15, .52), (1.0, 1.45, .55), 'steel', R=R, tint=Y, bevel=.05, lm=.9).box(f(0, .72, .95), (.94, .42, .42), 'steel', R=R, tint=Y, bevel=.06, lm=.8).box(f(0, .22, .90), (.52, .5, .14), 'rubber', R=R, tint='#3b3532', bevel=.03, lm=.5).box(f(0, .47, 1.16), (.52, .1, .5), 'rubber', R=R @ rot(rx=-8), tint='#3b3532', bevel=.03, lm=.5)
    for x in (-.44, .44): k.tube([f(x, -.42, .78), f(x, -.34, 1.9), f(x, .62, 1.9), f(x, .86, 1.0)], .035, 'steel', 8, tint=D, lm=.4)
    for y in (-.3, .02, .32, .6): k.box(f(0, y, 1.93), (.92, .06, .04), 'steel', R=R, tint=D, lm=.3)
    for x in (-.32, .32): k.box(f(x, -.78, 1.15), (.09, .12, 2.2), 'steel', R=R, tint=D, lm=.6).box(f(x * .72, -1.25, .13), (.13, .95, .05), 'steel', R=R, tint='#5b6067', lm=.5)
    k.box(f(0, -.82, .42), (.86, .07, .4), 'steel', R=R, tint=D, lm=.5)
    for x in (-.50, .50):
        for y, r in ((-.45, .29), (.62, .24)): a = f(x - .09, y, r); b = f(x + .09, y, r); k.tube([a, a + (b - a) * .12, a + (b - a) * .88, b], [r * .86, r, r, r * .86], 'rubber', 16, tint='#26272a', lm=.5, csides=10); k.tube([f(x - .1, y, r), f(x + .1, y, r)], r * .5, 'steel', 10, tint=Y, collide=False, lm=.3)
    k.tube([f(0, -.32, .95), f(0, -.18, 1.12)], .02, 'steel', 6, tint=D, collide=False, lm=.2); a = np.linspace(0, 2 * np.pi, 13); k.tube([f(.16 * np.cos(t), -.17 - .05 * np.sin(t), 1.13 + .15 * np.sin(t)) for t in a], .016, 'rubber', 6, tint=D, caps=False, collide=False, lm=.2)

def banner(k, top, w, h, tint, yaw=0, sag=.06, point=True, rows=8, cols=8, mat='fabric'):
    """Bedsheet banner with folds, hung from a pole."""
    R = rot(rz=yaw); t = np.array(top, float); V, F, UV = [], [], []
    for i in range(rows + 1):
        for j in range(cols + 1):
            u, v = j / cols - .5, i / rows; z = -h * v * (1 - (.22 * abs(u) * 2 if point else 0) * v); y = sag * np.sin(u * 9.4 + 1.3) * (.25 + v) + .03 * np.sin(v * 7 + u * 4); V.append(t + R @ np.array([u * w * (1 - .05 * v), y, z])); UV.append((u * w, -v * h))
    for i in range(rows):
        for j in range(cols): a = i * (cols + 1) + j; F += [[a, a + cols + 1, a + cols + 2], [a, a + cols + 2, a + 1]]
    V, F = np.array(V), np.array(F); U = np.array(UV)[F]; k.raw(V, F, mat, uv=U, tint=tint, smooth=True, collide=False, lm=.8); B = V + R @ np.array([0, .012, 0]); k.raw(B, F[:, ::-1], mat, uv=U[:, ::-1], tint=tint, smooth=True, collide=False, lm=.8)
    k.tube([t + R @ np.array([-w / 2 - .12, 0, .01]), t + R @ np.array([w / 2 + .12, 0, .01])], .022, 'planks', 8, tint='#7a5a3a', lm=.3)
def lantern(k, c, color='#ffb45a', power=16, group=0, scale=1.):
    c = np.array(c, float); s = scale; k.box(c, (.15 * s, .15 * s, .20 * s), 'fabric' if 'fabric' in k.atlas else 'plywood', tint=color, emit=3.6, group=group, collide=False, lm=.3)
    for x in (-1, 1):
        for y in (-1, 1): k.box(c + np.array([x, y, 0]) * .085 * s, (.02 * s, .02 * s, .24 * s), 'planks', tint='#3c2b1d', collide=False, lm=.2)
    for z in (-.12, .12): k.box(c + [0, 0, z * s], (.21 * s, .21 * s, .03 * s), 'planks', tint='#4a3523', collide=False, lm=.2)
    k.tube([c + [0, 0, .13 * s], c + [0, 0, .24 * s]], .012 * s, 'rope' if 'rope' in k.atlas else 'steel', 5, tint='#6b5a3c', collide=False, lm=.1); k.light('POINT', c, power, color, group=group, radius=.19 * s)   # wider than the glass, or the lantern would shade its own light

def sign(k, name, c, size, yaw=0, tilt=0, emit=0., back='cardboard', th=.02, group=0):
    """A sign from the atlas on a thin backing board. Faces local -Y."""
    from . import signs; R = rot(rz=yaw) @ rot(ry=tilt); c = np.array(c, float); w, h = size; u0, v0, u1, v1 = signs.uv(name); P = np.array([[-w / 2, -th / 2 - .001, -h / 2], [w / 2, -th / 2 - .001, -h / 2], [w / 2, -th / 2 - .001, h / 2], [-w / 2, -th / 2 - .001, h / 2]]) @ R.T + c; U = np.array([[(u0, v0), (u1, v0), (u1, v1)], [(u0, v0), (u1, v1), (u0, v1)]]); k.raw(P, [[0, 1, 2], [0, 2, 3]], 'signs', uv=U, collide=False, emit=emit, group=group, lm=1.2); k.box(c, (w, th, h), back, R=R, skip='y', lm=.3, collide=False)
