"""Body plans: how a trout, a catfish, a ray or a crab is put together. Species choose a plan and change what is special about them."""
import numpy as np
from .fishkit import *

def mouth(f, d=.10, y=-.10, gap=.020, tilt=10, lips=0., wide=1.3, open_=1.):
    """A real opening: a wedge cut into the snout that ends in the corner of the mouth. d: how far back, in body lengths."""
    b = f.b; yy = float(b.mid(0) + y * b.H); L = d * b.B; c = np.array([0, yy - np.sin(np.radians(tilt)) * L * .5, .5 - L * .42]); R = turn(rx=-tilt); w = float(b.wide(d)) * wide + .02
    f.carve(lambda P: d_ell(P, c + [0, 0, L * .20], (w, gap * open_, L * .82), R)); f.corner = c
    if lips: z = .5 - L * .10; f.add(lambda P: smin(d_cone(P, (0, yy + gap * .9, z + .004), (float(b.wide(d * .8)) * .9, yy - .004, z - L * .55), lips, lips * .6), d_cone(P, (0, yy - gap * 1.1, z - .002), (float(b.wide(d * .8)) * .9, yy - gap * .8, z - L * .55), lips, lips * .6), .004) if False else np.minimum(sym(P, (0, yy + gap * .95, z + .004), (float(b.wide(d * .75)) * .92, yy + .002, z - L * .5), lips), sym(P, (0, yy - gap * 1.05, z - .002), (float(b.wide(d * .75)) * .92, yy - gap * .7, z - L * .5), lips * .9)), .006)
    return f
def sym(P, a, b, r, r2=None): Q = P.copy(); Q[..., 0] = np.abs(Q[..., 0]); return d_cone(Q, a, b, r, r if r2 is None else r2)
def eyes(f, t=.115, v=.30, r=.021, bulge=.35, **k):
    b = f.b; p = b.side(t, v); f.add(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], p * [.86, 1, 1], (r * 1.02, r * 1.22, r * 1.22)), .018); f.eye(p + [r * (bulge - .30), 0, 0], r, (1, .10, .20), **k); return f
def paired(f, pect=(.255, -.45, .125, .075), pelv=(.50, .075, .05), out=48, down=28, back=52, shape='fan', pout=26):
    b = f.b
    if pect: t, v, L, w = pect; p = b.side(t, v); f.fin(fin_pair(p * [.93, 1, 1], L, w, out, down, back, .22, shape), 7, 3, PECT, soft=.5, flap=1., both=True)
    if pelv: t, L, w = pelv; p = b.side(t, -.86); f.fin(fin_pair(p * [.8, 1, 1], L, w, pout, 62, 48, .12), 5, 2, PELV, soft=.6, flap=.4, both=True)
    return f
def barbels(f, n=2, L=.10, r=.0045, t=.03, v=-.7, sw='back', spread=.8):
    b = f.b
    for i in range(n): a = i / max(1, n - 1); p = b.side(t + .012 * i, v + .25 * i / n); q = p + [L * spread * (.5 + .5 * a), -L * (.55 - .5 * a), -L * .35]; e = q + [L * .25, -L * .10, -L * .55]; f.tube([p * [.8, 1, 1], (p + q) / 2 + [L * .08, -.2 * L * (1 - a), .0], q, e], [r, r * .85, r * .6, r * .2], sw, 5, both=True, soft=.8)
    return f
def teeth(f, n=7, h=.016, r=.0045, up=True, low=True, y=-.10, gap=.02, d=.10, z1=None, sw='tooth'):
    """Little cones along both jaws. They are set when the fish is finished, so each one stands on a jaw that is really there."""
    f.teeth = getattr(f, 'teeth', []) + [(n, h, r, up, low, float(f.b.mid(0) + y * f.b.H), d * f.b.B, sw)]; return f

def swimmer(key, seed, col, body={}, m={}, eye={}, dorsal=((.42, .60, .085, .45, 'soft'),), anal=((.70, .82, .060, .5, 'soft'),), tail=(.17, .25, .35, 'fork'), pect=(.255, -.45, .125, .075), pelv=(.50, .075, .05), adipose=False, scale=(.024, .14), head=.23, gillat=.225, pat=(), fp={}, shade={}, out=48, down=28, backp=52, pshape='fan', upper=1., lower=1., rays=13, lat=True, tris=(620, 190), dn=13):
    """Trout, bass, carp, perch, tuna... anything that swims with a tail."""
    b = Body(**body); f = Fish(key, seed, b, 'side', col); f.tris = tris
    if m is not None: mouth(f, **m)
    if eye is not None: eyes(f, **eye)
    if gillat: f.add(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (float(b.wide(gillat * .8)) * .55, float(b.mid(.2)) - b.H * .02, float(b.z(gillat * .82))), (float(b.wide(gillat)) * .52, b.H * .33, gillat * .30)), .02)  # gill covers stand out a little
    for t0, t1, h, le, sh, *o in dorsal: f.fin(fin_back(b, t0, t1, h, le, sh, spines=o[0] if o else 0), dn if sh != 'spiny' else max(dn, (o[0] if o else 8) * 2), 3, soft=.35 if sh == 'spiny' else .7)
    for t0, t1, h, le, sh, *o in anal: f.fin(fin_back(b, t0, t1, h, le, sh, low=True, spines=o[0] if o else 0), 9, 3, soft=.7)
    if tail: L, sp, fk, sh = tail; f.fin(fin_tail(b, L, sp, fk, sh, upper, lower), 14, 4, soft=1., rays=18)
    if adipose: f.fin(fin_back(b, .84, .89, .035, 1.1, 'soft', ends=(.8, .1)), 4, 2, soft=.5)
    paired(f, pect, pelv, out, down, backp, pshape); f.finpaint.update(dict(rays=rays), **fp); c0 = dict(shade)
    f.draw(lambda c: setattr(c, 'img', countershade(c, **c0)))
    if scale: f.draw(lambda c: scales(c, scale[0], scale[1], head))
    for p in pat: f.draw(p)
    if scale and len(pat): f.draw(lambda c: scales(c, scale[0], scale[1] * .45, head))
    if gillat: f.draw(lambda c: gill(c, gillat))
    if lat: f.draw(lambda c: lateral(c))
    return f

def ribbon(key, seed, col, body={}, m=dict(d=.05, y=-.08, gap=.008), eye=dict(t=.03, v=.35, r=.010), top=.030, low=.024, start=.16, pat=(), pect=(.10, -.2, .05, .03), fp={}, crest=None, tris=(560, 170), scale=None, shade={}):
    """Eels and everything else that is mostly length."""
    b = Body(**{**dict(H=.070, W=.056, peak=.16, snout=.62, ped=.10, B=.985, rear=.55, pedw=.10), **body}); f = Fish(key, seed, b, 'side', col); f.tris = tris; f.cell = .0052
    if m: mouth(f, **m)
    if eye: eyes(f, **eye)
    f.fin(fin_back(b, start, .995, top, .25, 'long', sink=.006), 26, 2, soft=.8); f.fin(fin_back(b, max(start, .42), .995, low, .25, 'long', low=True, sink=.006), 20, 2, soft=.8)
    if crest: f.fin(fin_back(b, .015, .13, crest, -.1, 'spiny', spines=6, notch=.8), 12, 3, soft=.9)
    paired(f, pect, None, 50, 10, 60); f.finpaint.update(rays=60, **fp); f.draw(lambda c: setattr(c, 'img', countershade(c, **shade)))
    if scale: f.draw(lambda c: scales(c, *scale))
    [f.draw(p) for p in pat]; return f

def shark(key, seed, col, body={}, m=dict(d=.15, y=-.24, gap=.016, tilt=2), eye=dict(t=.115, v=.10, r=.013, iris='#2a2f33', pupil=.9), dorsal=((.40, .56, .15, .75, 'hook'), (.82, .88, .035, .9, 'hook')), anal=((.80, .87, .035, .9, 'hook'),), tail=(.17, .34, .5, 'lunate'), pect=(.30, -.55, .24, .11), pelv=(.64, .07, .05), upper=1.25, lower=.72, tooth=True, pat=(), tris=(680, 200), **k):
    f = swimmer(key, seed, col, {**dict(H=.175, W=.155, peak=.36, snout=.78, ped=.17, belly=.48, B=.86, rear=1.0), **body}, m, eye, dorsal, anal, tail, pect, pelv, scale=None, gillat=0, pat=pat, upper=upper, lower=lower, out=62, down=26, backp=50, pshape='wing', rays=26, lat=False, tris=tris, **k)
    def slits(c):
        for i in range(5): d = np.abs(c.s - (.235 + i * .017) + .012 * (c.t - .1) ** 2); c.img *= (1 - ss(.0035, .001, d) * ss(-.55, -.4, c.t) * ss(.45, .3, c.t) * .55)[..., None]
    f.draw(slits); f.finpaint.update(inner=k.get('fi'), outer=k.get('fo')) if False else None
    if tooth: teeth(f, 6, .010, .0045, y=m['y'], gap=m['gap'], d=m['d'])
    return f

def flat(key, seed, col, outline, thick=.045, tail=None, span=.5, eye=((.07, .10, .018),), hump=(.10, .06, .22, .10), pat=(), under=(), horns=None, tris=(640, 200), rim=.0055, view='top', cell=.0088, iris='#e9b51b', tailfan=None, camber=.0):
    """Rays and flatfish: a wing with an outline of its own. outline(u) gives half the width at u, 0 at the front edge."""
    f = Fish(key, seed, None, view, col); f.tris = tris; f.cell = cell; f.b = None; z0, z1 = .5, (-.12 if tail else -.40)
    def wing(P):
        u = (z0 - P[..., 2]) / (z0 - z1); c = np.clip(u, 0, 1); w = np.maximum(outline(c), .004) * span; q = np.clip(np.abs(P[..., 0]) / w, 0, 1); h = rim + thick * (1 - q) ** 1.25 * np.sin(np.pi * np.clip(c * .92 + .06, 0, 1)) ** .7; y = P[..., 1] - camber * q ** 2; return np.maximum(np.maximum((np.abs(y) - h) * .75, (np.abs(P[..., 0]) - w) * .45), np.abs(u - .5) * (z0 - z1) - .5 * (z0 - z1))
    f.fields = [(wing, 0.)]; x, y, z, zc = hump; f.add(lambda P: d_ell(P, (0, y * .2, zc), (x, y, z)), .05)
    if tail: L, r = tail; f.add(lambda P: d_chain(P, [(0, .004, z1 + .10), (0, .008, z1 - L * .35), (0, .002, z1 - L)], [r, r * .55, r * .16], .01), .03)
    for ex, ez, er in eye: f.add(lambda P, ex=ex, ez=ez, er=er: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (ex, y * .85, ez), (er * 1.25, er * 1.2, er * 1.35)), .02); f.eye((ex + er * .15, y * .85 + er * .55, ez), er, (.62, .72, .18), iris=iris, pupil=.6)
    if horns: f.add(lambda P: sym(P, (.07, .0, .44), (.055, -.03, .58), .020, .012), .02); f.hi = [span + .03, .16, .62]
    f.lo = [-span - .03, -.12, z1 - (tail[0] if tail else 0) - .03]; f.hi = f.hi or [span + .03, .16, .53]
    if tailfan:
        L, w = tailfan; f.fin(lambda u, v: np.stack([(2 * u - 1) * w * (.35 + .65 * v), .002 + 0 * u, z1 + .03 - L * v * (1 - .25 * (2 * u - 1) ** 2)], -1), 8, 2, soft=.9)
    [f.draw(p) for p in pat]
    def belly(c):
        m = ~c.top; e = ss(.022, .010, np.hypot(c.z - .36, (c.y - .0) * .45)); c.img[m] = mix(c.img, hexc('#7a4a48'), e * .8)[m]
        for i in range(5): d = np.hypot(c.z - (.27 - i * .028), (c.y - .055 - i * .004) * .4); c.img[m] = mix(c.img, hexc('#a98a84'), ss(.007, .003, d) * .7)[m]
    if tail: f.draw(belly)
    [f.draw(p) for p in under]; return f

def ball(key, seed, col, body={}, spikes=90, sl=.055, sr=.008, spike='horn', m=dict(d=.045, y=-.02, gap=.014, tilt=0, lips=.012), eye=dict(t=.17, v=.42, r=.040), pat=(), fp={}, tris=(600, 190), glow=False, scale=None, tail=(.13, .13, .0, 'round'), pect=(.36, -.05, .13, .09)):
    """Puffers: round, prickly and offended."""
    b = Body(**{**dict(H=.56, W=.54, peak=.40, snout=.52, ped=.13, B=.88, rear=1.25, pedw=.13, e=2.), **body}); f = Fish(key, seed, b, 'side', col); f.tris = tris; f.cell = .0095; mouth(f, **m); eyes(f, **eye)
    f.fin(fin_back(b, .74, .84, .075, .7, 'soft'), 7, 2); f.fin(fin_back(b, .75, .84, .06, .7, 'soft', low=True), 6, 2); f.fin(fin_tail(b, tail[0], tail[1], tail[2], tail[3]), 9, 3); paired(f, pect, None, 60, 0, 40); g = np.random.default_rng(seed)
    i = np.arange(spikes) + .5; ph = np.arccos(1 - 2 * i / spikes); th = np.pi * (1 + 5 ** .5) * i; D = np.c_[np.sin(ph) * np.cos(th), np.cos(ph), np.sin(ph) * np.sin(th)]
    for d in D:
        t = .40 - d[2] * .34; 
        if t < .20 or t > .74: continue
        s_ = np.sign(d[1]) or 1; hy = float(b.up(t) if d[1] > 0 else b.down(t)); hw = float(b.wide(t)); r = np.hypot(d[0], d[1]) + 1e-6; n = np.array([d[0] / r, d[1] / r, 0]); k = 1 / np.sqrt((n[0] / hw) ** 2 + (n[1] / hy) ** 2); p = np.array([n[0] * k, float(b.mid(t)) + n[1] * k, float(b.z(t))]); q = unit(n + [0, 0, d[2] * .9 - .15]); f.tube([p - q * .01, p + q * sl * .5, p + q * sl], [sr, sr * .6, sr * .05], spike, 4, glow=glow)
    f.finpaint.update(rays=9, **fp); f.draw(lambda c: setattr(c, 'img', countershade(c, .35, -.15, .5)));
    if scale: f.draw(lambda c: scales(c, *scale))
    [f.draw(p) for p in pat]; return f

def seahorse(key, seed, col, pat=(), fp={}, glow=0.):
    f = Fish(key, seed, None, 'side', col); f.tris = (640, 200); f.cell = .0070; a = np.linspace(0, 1, 13); sp = [(0, -.30 - .13 * np.sin(q * 5.2) * (1 - q * .55), -.02 + .13 * (np.cos(q * 5.2) - 1) * (1 - q * .55) * -.8 - .02) for q in a]
    spine = [(0, .30, .02), (0, .20, -.055), (0, .06, -.045), (0, -.08, .0), (0, -.20, -.01)] + sp; rad = [.050, .056, .082, .074, .050] + list(np.linspace(.042, .012, 13)); f.fields = [(lambda P: d_chain(P, spine, rad, .03), 0.)]
    f.add(lambda P: d_ell(P, (0, .335, .035), (.050, .058, .075), turn(rx=12)), .03); f.add(lambda P: d_cone(P, (0, .325, .08), (0, .295, .21), .026, .019), .02); f.add(lambda P: d_ell(P, (0, .294, .215), (.022, .022, .014)), .012)
    for i in range(5): y = .40 + .012 * np.sin(i * 2); f.tube([(0, .385, .035 - i * .017), (0, .385 + .055 - abs(i - 2) * .012, .040 - i * .026)], [.012, .002], 'accent', 5)
    for i in range(16): u = i / 15; k = u * 10; j = int(min(k, 11)); p = np.array(spine[j]) * (1 - (k - j)) + np.array(spine[min(j + 1, 16)]) * (k - j); r = np.interp(k, range(len(rad)), rad); nx = np.array([0, 0, -1.]) if j < 5 else unit(np.array([0, -.4, -1.])); f.tube([p + nx * r * .8, p + nx * (r + .020 * (1 - u * .5))], [.010 * (1 - u * .5), .001], 'accent', 4)
    f.fin(lambda u, v: np.stack([.01 * np.sin(u * 9) * v, .10 - .17 * u + .02 * v, -.115 + .035 * np.sin(np.pi * u) - (.02 + .115 * np.sin(np.pi * np.clip(u * .9 + .05, 0, 1)) ** .6) * v], -1), 9, 3, soft=1.); f.fin(fin_pair((.040, .30, -.01), .055, .05, 70, 10, 60), 4, 2, PECT, soft=.8, flap=1., both=True)
    f.eye((.044, .352, .055), .022, (1, .08, .25), iris='#e9b51b'); f.lo, f.hi = [-.12, -.56, -.20], [.12, .46, .26]; f.finpaint.update(rays=9, **fp); c1, c0, c2 = f.col[1], f.col[0], f.col[2]
    def base(c): c.img = mix(c1, c2, ss(-.05, .09, c.z + .02 * np.sin(c.y * 90))) * np.ones(3); r = np.sin(c.y * 105) * .5 + .5; c.img *= (1 - .20 * ss(.75, 1., r))[..., None]; c.s, c.t = .5 - c.y, c.z * 6
    f.draw(base); [f.draw(p) for p in pat]; return f

def jelly(key, seed, col, arms=8, tent=14, pat=(), glow=.6, bell=(.30, .22)):
    """Bell on +Y, tentacles below. It pulses instead of swimming."""
    f = Fish(key, seed, None, 'side', col); f.tris = (420, 140); f.cell = .0095; R, T = bell; f.fields = [(lambda P: d_ell(P, (0, .22, 0), (R, T, R)), 0.)]; f.carve(lambda P: d_ell(P, (0, .13, 0), (R * .86, T * .92, R * .86)), .012); f.lo, f.hi = [-R - .03, .05, -R - .03], [R + .03, .48, R + .03]
    f.fields.append((lambda P: np.maximum(d_ell(P, (0, .22, 0), (R, T, R)), .10 - P[..., 1] + .018 * np.cos(np.arctan2(P[..., 2], P[..., 0]) * 8)), 0.)); f.fields = [(lambda P: np.maximum(d_ell(P, (0, .22, 0), (R, T, R)), .10 - P[..., 1] + .020 * np.cos(np.arctan2(P[..., 2], P[..., 0]) * 8)), 0.)]
    for i in range(arms):
        a = 2 * np.pi * (i + .5) / arms; c, s_ = np.cos(a), np.sin(a); f.fin(lambda u, v, c=c, s_=s_, a=a: np.stack([(c * .07 + (-s_) * (2 * u - 1) * .045 * (1 - v * .6)) + .02 * np.sin(v * 9 + a), .20 - .52 * v, (s_ * .07 + c * (2 * u - 1) * .045 * (1 - v * .6)) + .02 * np.cos(v * 8 + a)], -1), 2, 7, PECT, soft=1., glow=glow * .6)
    for i in range(tent): a = 2 * np.pi * i / tent; c, s_ = np.cos(a), np.sin(a); f.tube([(c * R * .9, .11, s_ * R * .9), (c * R * .95, -.08, s_ * R * .95), (c * R * .85 + .02, -.28, s_ * R * .85), (c * R * .9, -.46, s_ * R * .9 + .02)], [.006, .005, .004, .001], 'accent', 3, soft=1., glow=True)
    f.finpaint.update(rays=5)
    def base(c): r = np.hypot(c.z, (c.y - .22) * 1.0); c.img = mix(f.col[1], f.col[0], ss(.05, .30, r)) * np.ones(3); a = np.arctan2(c.y - .30, c.z); c.img = mix(c.img, f.col[2], ss(.35, .0, np.abs(np.sin(a * 8))) * ss(.06, .16, r) * .55); c.img = mix(c.img, f.col[4], ss(.13, .11, c.y + .012 * np.cos(c.z * 60)) * .8); c.glow = np.full(c.s.shape, glow * .55); c.s, c.t = .5 - c.y, c.z * 3
    f.draw(base); [f.draw(p) for p in pat]; return f

def squid(key, seed, col, pat=(), glow=0., eye='#e9ddc6'):
    f = Fish(key, seed, None, 'side', col); f.tris = (640, 200); f.cell = .0078; f.fields = [(lambda P: d_chain(P, [(0, 0, .49), (0, 0, .30), (0, 0, .10), (0, 0, .0)], [.012, .062, .085, .074], .04), 0.)]; f.add(lambda P: d_ell(P, (0, -.005, -.055), (.062, .058, .07)), .02)
    for i in range(8): a = np.pi * (i + .5) / 4; x, y = np.cos(a), np.sin(a); f.add(lambda P, x=x, y=y, i=i: d_chain(P, [(x * .032, y * .032, -.08), (x * .058, y * .058 - .005, -.20), (x * .052, y * .055 - .02, -.31 - .02 * (i % 3))], [.020, .014, .004], .01), .010)
    for x in (-1, 1): f.tube([(x * .02, -.01, -.10), (x * .035, -.02, -.28), (x * .03, -.035, -.42), (x * .04, -.03, -.49)], [.008, .006, .006, .016], 'accent', 5, soft=1.)
    f.fin(lambda u, v: np.stack([.02 + (.17 * np.sin(np.pi * np.clip(u * .95 + .03, 0, 1)) ** .8) * v, .012 + .02 * np.sin(u * 5) * v, .47 - .27 * u - .03 * v], -1), 8, 3, PECT, soft=.9, flap=.8, both=True); f.eye((.052, .006, -.055), .030, (1, .08, .0), iris=eye, pupil=.62); f.lo, f.hi = [-.13, -.13, -.38], [.13, .13, .52]; f.finpaint.update(rays=14)
    def base(c): c.img = mix(f.col[1], f.col[0], ss(-.01, .06, c.y + (c.noise(12, 1) - .5) * .03)); c.img = mix(c.img, f.col[2], ss(-.02, -.07, c.y)); c.s, c.t = .5 - c.z, c.y * 12
    f.draw(base); f.draw(spots(colhex(f.col[0] * .55), 90, (.003, .008), (.02, .95, -.9, 1.), seed=4)); [f.draw(p) for p in pat]; return f
def colhex(c): return '#' + ''.join(f'{int(np.clip(v, 0, 1) * 255):02x}' for v in c)

def octopus(key, seed, col, pat=(), iris='#e9b51b'):
    f = Fish(key, seed, None, 'side', col); f.tris = (900, 260); f.cell = .0088; f.fields = [(lambda P: d_ell(P, (0, .20, -.05), (.135, .165, .17), turn(rx=-30)), 0.)]; f.add(lambda P: d_ell(P, (0, .06, .06), (.10, .085, .09)), .05); g = np.random.default_rng(seed)
    for i in range(4):
        for s_ in (1,):
            a = np.radians(22 + i * 44); dx, dz = np.sin(a), np.cos(a); L = .40; w = g.uniform(-.06, .06); up = g.uniform(.02, .12); pts = [(dx * .06, .0, dz * .06 + .03), (dx * .17, -.07, dz * .17 + .02), (dx * .30, -.10 + up * .3, dz * .30 + w), (dx * L, -.07 + up, dz * L + w * 1.6), (dx * (L + .01) - .02, -.01 + up * 1.4, dz * (L + .02) + w * 2.4)]; f.add(lambda P, pts=pts: d_chain(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], pts, [.050, .040, .027, .016, .006], .015), .03)
    f.add(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (.075, .13, .085), (.034, .036, .034)), .02); f.eye((.088, .135, .10), .026, (.75, .22, .62), iris=iris, pupil=.5); f.lo, f.hi = [-.50, -.16, -.46], [.50, .42, .50]
    def base(c): n = c.noise(14, 1); c.img = mix(f.col[1], f.col[0], ss(.0, .3, c.y + (n - .5) * .3)); c.img = mix(c.img, f.col[2], ss(-.02, -.11, c.y) * .8); c.s, c.t = .5 - c.z, c.y * 4
    f.draw(base); [f.draw(p) for p in pat]; return f

def crab(key, seed, col, claw=1., pat=(), legs=4, wide=.27, spiky=0, iris='#1d2127'):
    f = Fish(key, seed, None, 'top', col); f.tris = (620, 200); f.cell = .0085; f.fields = [(lambda P: d_ell(P, (0, .02, 0), (wide, .085, .175)), 0.)]; f.add(lambda P: d_ell(P, (0, .045, .03), (wide * .72, .075, .13)), .04)
    f.add(lambda P: d_chain(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], [(wide * .74, .0, .10), (wide * 1.05, .0, .20), (wide * .95, .02, .27)], [.034, .036, .030], .01), .012); cx = wide * .80; k = claw
    f.add(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (cx, .025, .335), (.058 * k, .045 * k, .085 * k), turn(ry=-22)), .015); f.carve(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (cx - .035 * k, .025, .405 + .02 * k), (.014 * k, .06, .062 * k), turn(ry=-16)), .004)
    for i in range(legs):
        z = .06 - i * .062; a = np.radians(18 - i * 17); dx, dz = np.cos(a), np.sin(a); f.tube([(wide * .78, .0, z), (wide + .09 * dx, .055, z + .08 * dz), (wide + .19 * dx, .01, z + .17 * dz), (wide + .245 * dx, -.075, z + .23 * dz)], [.022, .020, .014, .003], 'side', 5, both=True)
    for i in range(spiky): a = np.pi * (i + .5) / spiky; f.tube([(np.cos(a) * wide * .93, .03, np.sin(a) * .155), (np.cos(a) * wide * 1.10, .04, np.sin(a) * .20)], [.013, .001], 'horn', 4)
    for x in (-1, 1): f.tube([(x * .055, .06, .14), (x * .062, .115, .175)], [.010, .010], 'side', 5)
    f.eye((.062, .125, .180), .022, (.35, .30, .9), iris=iris, pupil=.75); f.lo, f.hi = [-.56, -.10, -.22], [.56, .17, .50]
    def base(c): c.img = np.where(c.top[..., None], mix(f.col[1], f.col[0], ss(.32, .02, np.hypot(c.y * .8, c.z))), f.col[2] * np.ones(3)); c.img *= (1 - .12 * ss(.55, .75, c.noise(16, 1)) * c.top)[..., None]
    f.draw(base); [f.draw(p) for p in pat]; return f

def lobster(key, seed, col, claw=1., pat=(), long=1.):
    f = Fish(key, seed, None, 'top', col); f.tris = (760, 230); f.cell = .0078; f.fields = [(lambda P: d_ell(P, (0, .02, .10), (.075, .070, .17)), 0.)]
    for i in range(6): z = -.07 - i * .052; r = .064 - i * .0055; f.add(lambda P, z=z, r=r: d_ell(P, (0, .012, z), (r, r * .82, .036)), .006)
    f.add(lambda P: d_chain(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], [(.055, .0, .19), (.115, .0, .245), (.10, .01, .30)], [.018, .020, .018], .01), .01); k = claw
    f.add(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (.105, .012, .385), (.050 * k, .032 * k, .098 * k), turn(ry=-6)), .012); f.carve(lambda P: d_ell(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], (.088, .012, .455), (.010 * k, .05, .070 * k), turn(ry=-4)), .004)
    for i in range(5): a = np.radians(-60 + i * 30); f.fin(lambda u, v, a=a: np.stack([np.sin(a) * (.03 + .115 * v) + np.cos(a) * (2 * u - 1) * .034 * (.4 + v), .012 - .018 * v + 0 * u, -.345 - np.cos(a) * (.0 + .115 * v) + np.sin(a) * (2 * u - 1) * .034 * (.4 + v)], -1), 3, 2, PELV, soft=.4)
    for i in range(4): z = .16 - i * .055; f.tube([(.05, -.02, z), (.125, .015, z + .02 - i * .012), (.175, -.075, z + .03 - i * .03)], [.010, .008, .002], 'side', 4, both=True)
    f.tube([(.02, .03, .26), (.05, .07, .36), (.13, .10, .44), (.24, .11, .46)], [.006, .005, .003, .001], 'accent', 4, both=True, soft=1.); f.eye((.034, .062, .235), .014, (.6, .4, .7), iris='#1d2127', pupil=.8); f.lo, f.hi = [-.20, -.09, -.40], [.20, .13, .53]
    def base(c): c.img = np.where(c.top[..., None], mix(f.col[1], f.col[0], ss(.10, .0, c.y)), f.col[2] * np.ones(3)); c.img *= (1 - .22 * ss(.8, 1., np.cos((c.z + .07) * 2 * np.pi / .052)) * (c.z < -.03))[..., None]
    f.draw(base); [f.draw(p) for p in pat]; return f

def axolotl(key, seed, col, pat=(), glow=0.):
    b = Body(H=.155, W=.15, peak=.16, snout=.42, ped=.16, B=.97, rear=.8, pedw=.05, wsnout=.36, wpeak=.12); f = Fish(key, seed, b, 'side', col); f.tris = (760, 220); f.cell = .0076; mouth(f, d=.10, y=-.14, gap=.008, tilt=-6); eyes(f, t=.075, v=.42, r=.013, iris='#1d2127', pupil=.9); f.fin(fin_back(b, .34, .99, .055, .2, 'long', sink=.01), 16, 2, soft=.8); f.fin(fin_back(b, .62, .99, .045, .2, 'long', low=True, sink=.01), 9, 2, soft=.8)
    for z, s_ in ((.30, 1), (-.04, -1)): f.add(lambda P, z=z, s_=s_: d_chain(np.abs(P * [1, 0, 0]) + P * [0, 1, 1], [(.04, -.035, z), (.095, -.075, z + .015 * s_), (.12, -.12, z + .045)], [.022, .017, .012], .01), .015); [f.tube([(.12, -.118, z + .045), (.135 + .012 * i, -.128, z + .078 - .014 * i)], [.007, .003], 'side', 4, both=True) for i in range(3)]
    for i in range(3): a = np.radians(35 + i * 30); f.fin(lambda u, v, a=a, i=i: np.stack([.055 + .13 * v * np.cos(a * .55), .035 + .02 * i + .12 * v * np.sin(a) + (2 * u - 1) * .020 * np.sin(np.pi * v), .315 - .012 * i - .07 * v], -1), 2, 5, PECT, soft=1., both=True, glow=glow)
    f.finpaint.update(rays=9, outer=colhex(f.col[4]), inner=colhex(f.col[4] * .8)); f.lo, f.hi = [-.16, -.15, -.50], [.16, .13, .53]; f.draw(lambda c: setattr(c, 'img', countershade(c, .7, -.35, .5))); [f.draw(p) for p in pat]; return f

def whale(key, seed, col, pat=(), eye=dict(t=.20, v=-.10, r=.020), grooves=True, m=dict(d=.24, y=-.14, gap=.012, tilt=-7), body={}):
    b = Body(**{**dict(H=.27, W=.27, peak=.30, snout=.46, ped=.10, B=.93, rear=1.05, belly=.52, pedw=.16), **body}); f = Fish(key, seed, b, 'side', col); f.tris = (760, 220); mouth(f, **m); eyes(f, **eye); f.fin(fin_back(b, .66, .76, .055, .9, 'hook'), 6, 2, soft=.1); paired(f, (.32, -.62, .23, .10), None, 58, 34, 58, 'wing'); zt = b.z(1.)
    f.fin(lambda u, v: np.stack([.02 + .20 * u ** .9, .0 * u + .012 * np.sin(u * 3), zt + .055 - .05 * u ** 2 - (.09 - .055 * u + .05 * (u - .1) ** 2) * v - .06 * u ** 1.5], -1), 8, 3, PECT, soft=.5, both=True); f.finpaint.update(rays=5); f.draw(lambda c: setattr(c, 'img', countershade(c, .3, -.25, .25)))
    if grooves: f.draw(lambda c: c.img.__imul__((1 - .20 * ss(.6, 1., np.sin(c.t * 42)) * ss(-.35, -.55, c.t) * ss(.55, .42, c.s))[..., None]))
    [f.draw(p) for p in pat]; return f

def solidthing(key, seed, col, fields, lo, hi, paintfn, tris=(420, 140), cell=.0085, view='side'):
    """Things that are not fish at all, but come up on the hook anyway."""
    f = Fish(key, seed, None, view, col); f.tris = tris; f.cell = cell; f.fields = fields; f.lo, f.hi = lo, hi; f.draw(paintfn); return f
