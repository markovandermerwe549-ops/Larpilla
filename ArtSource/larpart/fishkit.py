"""The fish workshop. A fish is an implicit body with a real mouth, sheet fins with rays, bright eyes and a painted picture.

Fish space is Unity's: +Z nose, +Y back, +X the fish's left as it looks at you. Everything is one unit long from nose to
tail, so the game only has to scale it. All fish share one atlas of 512 x 256 pictures: most are painted in side view,
rays and flatfish from above and below.
"""
from . import paths
import numpy as np, cv2
W, H, SS = 512, 256, 2          # one picture, and how much finer it is painted than kept
MAIN = 448                      # the fish itself; the strip to its right holds eye, paired fins and swatches
EYE, PECT, PELV = (448, 0, 64, 64), (448, 64, 64, 80), (448, 144, 64, 48)
SW = {k: i for i, k in enumerate(('mouth', 'tooth', 'horn', 'glow', 'accent', 'dark', 'white', 'metal', 'back', 'side', 'belly', 'fin', 'extra1', 'extra2', 'extra3', 'extra4'))}

def hexc(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
def ss(a, b, x): t = np.clip((x - a) / (b - a + 1e-12), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t)[..., None] if np.ndim(t) else t; return a * (1 - t) + b * t
def unit(v): v = np.asarray(v, float); return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)
def vnoise(h, w, f, seed, oct=3):
    r = np.random.default_rng(seed); o = np.zeros((h, w), np.float32); a = 1.
    for i in range(oct): k = int(round(f * 2 ** i)); o += a * cv2.resize(r.random((max(2, int(k * h / w) + 2), k + 2)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC); a *= .5
    return (o - o.min()) / (np.ptp(o) + 1e-9)
def smin(a, b, k): h = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - h ** 3 * k / 6
def smax(a, b, k): return -smin(-a, -b, k)

# ---- distances ------------------------------------------------------------------------------------------------------
def d_ell(P, c, r, R=None):
    q = P - np.asarray(c, float); q = q if R is None else q @ R; r = np.asarray(r, float); k0 = np.linalg.norm(q / r, axis=-1); k1 = np.linalg.norm(q / r ** 2, axis=-1); return np.where(k0 > 1e-6, k0 * (k0 - 1) / (k1 + 1e-9), -r.min())
def d_cone(P, a, b, r1, r2): a, b = np.asarray(a, float), np.asarray(b, float); v = b - a; t = np.clip(((P - a) @ v) / (v @ v), 0, 1); return np.linalg.norm(P - a - t[..., None] * v, axis=-1) - (r1 + (r2 - r1) * t)
def d_chain(P, pts, rad, k=.01):
    d = None
    for i in range(len(pts) - 1): e = d_cone(P, pts[i], pts[i + 1], rad[i], rad[i + 1]); d = e if d is None else smin(d, e, k)
    return d
def d_box(P, c, h, r=.01, R=None): q = P - np.asarray(c, float); q = q if R is None else q @ R; q = np.abs(q) - np.asarray(h, float) + r; return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - r
def d_torus(P, c, R1, r, axis=2): q = P - np.asarray(c, float); a = [i for i in range(3) if i != axis]; return np.hypot(np.hypot(q[..., a[0]], q[..., a[1]]) - R1, q[..., axis]) - r
def turn(rx=0, ry=0, rz=0):
    a, b, c = np.radians([rx, ry, rz]); X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]); Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]]); Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]]); return Y @ X @ Z

class Body:
    """Outline of an ordinary fish: how high, how deep and how wide it is at every point between nose and tail."""
    def __init__(s, H=.21, W=.115, peak=.38, snout=.7, ped=.36, belly=.5, B=.85, e=2.1, peakb=None, rear=1.1, pedw=.45, flat=0., wpeak=None, droop=0., snoutb=None, wsnout=None, beak=None, z0=.5, arch=0.):
        s.__dict__.update({k: v for k, v in locals().items() if k != 's'}); s.peakb = peakb or peak; s.wpeak = wpeak or peak * .85; s.snoutb = snoutb or snout; s.wsnout = wsnout or snout
    def _p(s, t, peak, sn, ped, rear): f = np.clip(t / peak, 0, 1); g = np.clip((t - peak) / (1 - peak), 0, 1); return np.where(t < peak, np.maximum(1 - (1 - f) ** 2, 0) ** sn, ped + (1 - ped) * (.5 + .5 * np.cos(np.pi * g)) ** rear)
    def up(s, t): return s._beak(t, s.H * (1 - s.belly) * s._p(t, s.peak, s.snout, s.ped, s.rear), 0)
    def down(s, t): return s._beak(t, s.H * s.belly * s._p(t, s.peakb, s.snoutb, s.ped, s.rear), 1)
    def wide(s, t): return s._beak(t, s.W * .5 * s._p(t, s.wpeak, s.wsnout, s.pedw, s.rear), 2)
    def _beak(s, t, v, i):
        """beak: (length in t, half height, half width): the head starts behind a long narrow snout."""
        if s.beak is None: return v
        L, h, w = s.beak; r = (h, h, w)[i]; return np.maximum(v * ss(L * .55, L * 1.5, t), r * (.55 + .45 * np.clip(t / L, 0, 1)) * np.minimum(1, (np.maximum(t, 0) / .02) ** .5))
    def mid(s, t): return -s.droop * ss(.35, 0, t) * s.H + s.arch * (1 - (2 * np.asarray(t, float) - 1) ** 2)
    def t(s, z): return (s.z0 - z) / s.B
    def z(s, t): return s.z0 - np.asarray(t, float) * s.B
    def top(s, t): t = np.asarray(t, float); return s.mid(t) + s.up(t)
    def low(s, t): t = np.asarray(t, float); return s.mid(t) - s.down(t)
    def field(s, P):
        t = s.t(P[..., 2]); c = np.clip(t, 0, 1); y = P[..., 1] - s.mid(c); u, d, w = np.maximum(s.up(c), .003), np.maximum(s.down(c), .003), np.maximum(s.wide(c), .003); h = np.where(y > 0, u, d); r = (np.abs(P[..., 0] / w) ** s.e + np.abs(y / h) ** s.e) ** (1 / s.e); return np.maximum((r - 1) * np.minimum(w, h) * .9, np.abs(P[..., 2] - s.z(.5)) - s.B * .5)
    def side(s, t, v):
        """Point on the left flank at t, with v from -1 (belly) to 1 (back)."""
        y = s.mid(t) + (s.up(t) * v if v > 0 else s.down(t) * v); return np.array([s.wide(t) * max(0., 1 - abs(v) ** s.e) ** (1 / s.e), y, s.z(t)])

class Fish:
    """Collects parts, then paints them. field: distance function of the solid body; view: 'side' or 'top'."""
    def __init__(s, key, seed, body=None, view='side', colors=('#5a6b3a', '#a9b36a', '#efe8c8', '#c98a3c', '#e9b51b')):
        s.key, s.seed, s.b, s.view = key, seed, body, view; s.col = [hexc(c) for c in colors]; s.fields = [(body.field, 0.)] if body is not None else []; s.carves = []; s.fins = []; s.parts = []; s.paint = []; s.eyes = []; s.sw = {}; s.finpaint = dict(rays=11, edge=None, inner=None, outer=None, spots=None); s.shell = None; s.lo = None; s.hi = None; s.tris = (620, 190); s.gloss = .5; s.irid = 0.; s.glow = 0.; s.cell = .0082; s.fur = None
    def add(s, f, k=.015): s.fields.append((f, k)); return s
    def carve(s, f, k=.006): s.carves.append((f, k)); return s
    def solid(s, P):
        d = None
        for f, k in s.fields: e = f(P); d = e if d is None else smin(d, e, k) if k else np.minimum(d, e)
        for f, k in s.carves: d = smax(d, -f(P), k)
        return d
    def front(s, x, y):
        """Where the face is, seen from ahead."""
        z = np.linspace(.62, .0, 500); d = s.solid(np.stack([np.full(500, x), np.full(500, y), z], -1)) < 0; return float(z[d.argmax()])
    def slope(s, V, e=.0035):
        if getattr(s, 'mesh', None): return normals(V, s.dense[1])
        return unit(np.stack([s.solid(V + e * np.eye(3)[i]) - s.solid(V - e * np.eye(3)[i]) for i in range(3)], -1))
    # fins: fn(u, v) -> x, y, z with u along the base and v outwards. patch None = painted where it stands, in side view
    def fin(s, fn, nu=12, nv=3, patch=None, soft=1., flap=0., both=False, **paint): s.fins.append(dict(fn=fn, nu=nu, nv=nv, patch=patch, soft=soft, flap=flap, both=both, paint=paint)); return s
    def part(s, V, F, swatch, soft=0., glow=False, both=False, N=None): s.parts.append(dict(V=np.asarray(V, float), F=np.asarray(F, int), sw=swatch, soft=soft, glow=glow, both=both, N=N)); return s
    def tube(s, pts, rad, swatch, sides=5, **k): V, F = tube(pts, rad, sides); return s.part(V, F, swatch, **k)
    def eye(s, at, r, way=(1, .12, .18), iris='#e9b51b', pupil=.52, ring='#1d2127', squash=1., both=True): s.eyes.append(dict(at=np.asarray(at, float), r=r, way=unit(way), both=both, squash=squash)); s.iris = (iris, pupil, ring); return s
    def draw(s, fn): s.paint.append(fn); return s

def tube(pts, rad, sides=5):
    P = np.asarray(pts, float); n = len(P); r = np.broadcast_to(np.asarray(rad, float), (n,)); T = unit(np.gradient(P, axis=0)); u = np.cross(T[0], [0, 1, 0] if abs(T[0][1]) < .9 else [1, 0, 0]); u = unit(u); V = []
    for i in range(n): u = unit(u - T[i] * (u @ T[i])); w = np.cross(T[i], u); a = np.arange(sides) * 2 * np.pi / sides; V.append(P[i] + (np.outer(np.cos(a), u) + np.outer(np.sin(a), w)) * r[i])
    V = np.vstack(V + [P[:1], P[-1:]]); F = [f for i in range(n - 1) for j in range(sides) for f in ([i * sides + j, i * sides + (j + 1) % sides, (i + 1) * sides + (j + 1) % sides], [i * sides + j, (i + 1) * sides + (j + 1) % sides, (i + 1) * sides + j])]; a, b = n * sides, n * sides + 1; F += [[a, (j + 1) % sides, j] for j in range(sides)] + [[b, (n - 1) * sides + j, (n - 1) * sides + (j + 1) % sides] for j in range(sides)]; return V, np.array(F)

# ---- fins ------------------------------------------------------------------------------------------------------------
def fin_back(b, t0, t1, h, lean=.5, shape='soft', low=False, spines=0, notch=.35, wave=.0, ends=(.35, .25), sink=.012):
    """Dorsal fin between t0 and t1 (or anal fin when low). shape: soft, sail, spiny, hook (shark), tall (angelfish)."""
    sg = -1 if low else 1
    def f(u, v):
        t = t0 + (t1 - t0) * u; y0 = (b.low(t) + sink) if low else (b.top(t) - sink); z0 = b.z(t); e0, e1 = ends
        if shape == 'soft': k = np.sin(np.pi * np.clip(e0 * .5 + u * (1 - e0 * .5 - e1 * .3), 0, 1)) ** .6 * (1 - .25 * u)
        elif shape == 'sail': k = np.sin(np.pi * np.clip(.12 + .84 * u, 0, 1)) ** .5
        elif shape == 'spiny': k = np.minimum(1, (u + .12) * 3.2) * (1 - .35 * u); n = spines or 8; k = k * (1 - notch * np.abs(np.sin(np.pi * u * n)) ** .8)
        elif shape == 'hook': k = np.maximum(1 - u, 0) ** .62 * np.minimum(1, .12 + u * 6)
        elif shape == 'tall': k = np.exp(-((u - .26) / .20) ** 2) + .16 * (1 - u)
        elif shape == 'long': k = np.minimum(1, (u + .02) * 7) * np.minimum(1, (1.03 - u) * 5) * (.82 + .18 * np.cos(u * np.pi * 5))
        else: k = np.sin(np.pi * u) ** .5
        L = h * k * v; le = lean * (1.15 - .4 * u) if shape != 'hook' else lean * 1.3; return np.stack([wave * np.sin(u * 9 + v) * v, y0 + sg * (L + sink * v), z0 - L * le], -1)
    return f
def fin_tail(b, L, span, fork=.35, shape='fork', upper=1., low=1., sink=.03, pw=1.):
    """Tail fin. shape: fork, round, lunate, shark (long upper lobe), veil."""
    zt = b.z(1.) + sink; h0, h1 = float(b.down(1.)) * .86, float(b.up(1.)) * .86; m = float(b.mid(1.))
    def f(u, v):
        a = 2 * u - 1; q = np.abs(a); y0 = m + np.where(a > 0, a * h1, a * h0); g = np.where(a > 0, upper, low)
        if shape == 'round': l = L * np.sqrt(np.maximum(0, 1 - (q * .82) ** 2)); y1 = a * span / 2 * (1 - .12 * q)
        elif shape == 'square': l = L * (1 - .10 * q ** 3); y1 = a * span / 2
        elif shape == 'lunate': l = L * (.26 + .74 * q ** 2.2); y1 = np.sign(a) * q ** .82 * span / 2 * g
        elif shape == 'point': l = L * (1 - q) ** .8 + L * .1; y1 = a * span / 2 * (1 - q * .4)
        elif shape == 'veil': l = L * (.75 + .25 * np.cos(q * np.pi * 3)); y1 = a * span / 2
        else: l = L * (1 - fork * (1 - q ** 1.5)); y1 = a * span / 2 * g
        l = l * np.where(shape == 'shark', g, 1.); w = v ** pw; bow = (np.sin(np.pi * np.minimum(v, 1.)) * .10 * span * np.sign(a) * q) if shape in ('fork', 'round', 'square', 'veil') else 0; return np.stack([.012 * np.sin(a * 6) * v, m * 0 + y0 + (y1 - y0 + m) * w - bow * .6, zt - l * v - sink * v], -1)
    return f
def fin_pair(at, L, w, out=55, down=25, back=60, curl=.25, shape='fan'):
    """A paired fin on the left flank: grows from `at`, tilted out, down and back (degrees)."""
    a, d, bk = np.radians([out, down, back]); ax = unit([np.sin(a), -np.sin(d), -np.sin(bk) * np.cos(a)]); side = unit(np.cross(ax, [0, 1, .15])); side = side if side[2] > 0 else -side; n = np.cross(ax, side); at = np.asarray(at, float)
    def f(u, v):
        q = 2 * u - 1; l = L * (np.sqrt(np.maximum(0, 1 - (q * .85) ** 2)) if shape == 'fan' else (1 - np.maximum(0, -q) * .72 - np.maximum(0, q) * .10) if shape == 'wing' else (.55 + .45 * np.cos(q * np.pi * 5)) if shape == 'rays' else 1 - q ** 2 * .3); x = q * w / 2 * (.30 + .70 * v ** .8); return at + (ax * (l * v)[..., None] + side * x[..., None] + n * (curl * L * v ** 2)[..., None])
    return f

# ---- pictures ---------------------------------------------------------------------------------------------------------
class Canvas:
    """One picture while it is painted. s and t say where on the body each pixel lies: s 0..1 nose to tail, t -1..1 belly to back."""
    def __init__(c, f):
        c.f = f; c.h, c.w = H * SS, W * SS; c.img = np.zeros((c.h, c.w, 3)); c.cover = np.zeros((c.h, c.w), bool); c.glow = np.zeros((c.h, c.w)); b = f.b; y, x = np.mgrid[0:c.h, 0:c.w].astype(np.float32); c.px, c.py = (x + .5) / SS, (y + .5) / SS
        c.z = (c.px / MAIN - .5) * (MAIN / f.scale) + f.midz
        if f.view == 'side': c.y = (H / 2 - c.py) / f.scale + f.midy; c.top = None
        else: c.top = c.py < H / 2; c.y = np.where(c.top, c.py, H - c.py) / f.scale   # distance from the middle line, seen from above in the upper half and from below in the lower
        c.main = c.px < MAIN
        if b is not None and f.view == 'side': t = b.t(c.z); q = np.clip(t, 0, 1); u = c.y - b.mid(q); c.s = t; c.t = np.where(u > 0, u / np.maximum(b.up(q), .004), u / np.maximum(b.down(q), .004))
        else: c.s = .5 - c.z; c.t = c.y
    def noise(c, f, seed, oct=3): return vnoise(c.h, c.w, f, c.f.seed * 101 + seed, oct)
def countershade(c, back=.55, belly=-.45, soft=.45, wob=.18):
    """Dark back, plain flank, pale belly: how nearly every fish hides."""
    k = c.f.col; n = (c.noise(9, 1) - .5) * wob; t = c.t + n; a = mix(k[1], k[0], ss(back - soft, back + soft * .6, t)); return mix(a, k[2], ss(belly + soft * .5, belly - soft * .5, t))
def scales(c, size=.026, amount=.16, head=.24, fade=.95):
    """Rows of overlapping scales, drawn as soft crescents."""
    q = size; Y = c.y / (q * .5); Z = c.z / q; row = np.floor(Y); best = np.full(c.s.shape, 9.)
    for o in (0, 1): r = row + o; cx = np.round(Z - (r % 2) * .5) + (r % 2) * .5; d = np.hypot((Z - cx) * 1.0 + .18, (Y - r) * .5); best = np.minimum(best, d)
    edge = ss(.40, .60, best) - ss(.30, .05, best) * .55; m = ss(head, head + .10, c.s) * ss(1.02, .9, c.s) * (1 - ss(fade - .25, fade + .05, np.abs(c.t))); c.img *= (1 - edge * amount * m)[..., None]
def spots(col, n, r=(.008, .016), area=(.2, .95, -.1, .95), halo=None, seed=3, squash=1., glow=0., fins=False):
    col = hexc(col)
    def f(c):
        g = np.random.default_rng(c.f.seed * 31 + seed); m = np.zeros((c.h, c.w), np.float32); e = np.zeros_like(m); got = []; b = c.f.b; tries = 0
        while len(got) < n and tries < n * 40:
            tries += 1; s, t = g.uniform(area[0], area[1]), g.uniform(area[2], area[3]); rr = g.uniform(*r); z = b.z(s) if b is not None else .5 - s; y = (b.mid(s) + (b.up(s) if t > 0 else b.down(s)) * t) if b is not None else t; z, y = float(z), float(y)
            if any((z - a) ** 2 + (y - o) ** 2 < (rr + q) ** 2 * 1.5 for a, o, q in got): continue
            got.append((z, y, rr))
        for z, y, rr in got:
            for up in ((1,) if c.f.view == 'side' else (1,)):
                px, py = ((z - c.f.midz) * c.f.scale / MAIN + .5) * MAIN * SS, (H / 2 - (y - c.f.midy) * c.f.scale) * SS if c.f.view == 'side' else y * c.f.scale * SS; ax = (max(1, int(rr * c.f.scale * SS * 8)), max(1, int(rr * c.f.scale * SS * squash * 8))); p = (int(px * 8), int(py * 8))
                if halo: cv2.ellipse(e, p, (int(ax[0] * 1.7), int(ax[1] * 1.7)), 0, 0, 360, 1, -1, cv2.LINE_AA, 3)
                cv2.ellipse(m, p, ax, 0, 0, 360, 1, -1, cv2.LINE_AA, 3)
        if halo: c.img = mix(c.img, hexc(halo), cv2.GaussianBlur(e, (0, 0), 1.2) * .85)
        m = cv2.GaussianBlur(m, (0, 0), .9); c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def bars(col, n=7, width=.028, s=(.24, .95), t=(-.7, 1.1), wob=.03, taper=.4, seed=5, amount=1., glow=0., lean=0.):
    col = hexc(col)
    def f(c):
        w = (c.noise(7, seed) - .5) * wob * 2; m = np.zeros_like(c.s)
        for i in range(n): x = s[0] + (s[1] - s[0]) * (i + .5) / n; d = np.abs(c.s + w + lean * c.t - x); ww = width * (1 - taper + taper * np.clip((c.t - t[0]) / (t[1] - t[0]), 0, 1)); m = np.maximum(m, ss(ww, ww * .62, d))
        m = m * ss(t[0] - .15, t[0] + .15, c.t) * ss(t[1] + .15, t[1] - .15, c.t) * amount; c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def stripe(col, t=.1, width=.16, s=(.02, 1.), wob=.06, seed=7, amount=1., glow=0., bend=0.):
    col = hexc(col)
    def f(c): m = ss(width, width * .55, np.abs(c.t - t - bend * (c.s - .5) + (c.noise(6, seed) - .5) * wob * 2)) * ss(s[0] - .02, s[0] + .02, c.s) * ss(s[1] + .02, s[1] - .02, c.s) * amount; c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def patches(col, freq=5, cut=.55, soft=.03, s=(0., 1.1), t=(-1.5, 1.5), seed=9, amount=1., glow=0.):
    col = hexc(col)
    def f(c): m = ss(cut - soft, cut + soft, c.noise(freq, seed, 3)) * ss(s[0] - .03, s[0] + .03, c.s) * ss(s[1] + .03, s[1] - .03, c.s) * ss(t[0] - .1, t[0] + .1, c.t) * ss(t[1] + .1, t[1] - .1, c.t) * amount; c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def region(col, s=(0, .2), t=(-1.6, 1.6), soft=.05, amount=1., glow=0.):
    col = hexc(col)
    def f(c): m = ss(s[0] - soft, s[0] + soft, c.s) * ss(s[1] + soft, s[1] - soft, c.s) * ss(t[0] - soft * 2, t[0] + soft * 2, c.t) * ss(t[1] + soft * 2, t[1] - soft * 2, c.t) * amount; c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def net(col, n=60, width=.16, seed=11, amount=1., glow=0., s=(.0, 1.1)):
    """Cells with drawn borders: giraffe spots, cracks, turtle shell."""
    col = hexc(col)
    def f(c):
        from scipy.spatial import cKDTree
        g = np.random.default_rng(c.f.seed * 7 + seed); p = np.c_[g.uniform(0, c.w, n * 2), g.uniform(0, c.h, n * 2)]; wx, wy = (c.noise(10, seed + 1) - .5) * 40, (c.noise(10, seed + 2) - .5) * 40; y, x = np.mgrid[0:c.h, 0:c.w]; d, _ = cKDTree(p).query(np.c_[(x + wx).ravel(), (y + wy).ravel()], k=2, workers=2); e = ((d[:, 1] - d[:, 0]) / (d[:, 1] + d[:, 0] + 1e-6)).reshape(c.h, c.w); m = ss(width, width * .45, e) * amount * ss(s[0] - .03, s[0] + .03, c.s) * ss(s[1] + .03, s[1] - .03, c.s); c.img = mix(c.img, col, m); c.glow = np.maximum(c.glow, m * glow)
    return f
def gill(c, at=.225, size=.62, amount=.34):
    """The edge of the gill cover: a dark line with light just in front of it."""
    r = at + .035 * (1 - (c.t * 1.15) ** 2); d = c.s - r; m = (np.abs(c.t) < size) * 1.; m = cv2.GaussianBlur(m.astype(np.float32), (0, 0), 6); c.img *= (1 - ss(.012, .001, np.abs(d)) * amount * m)[..., None]; c.img += (ss(.026, .012, np.abs(d + .022)) * .06 * m)[..., None]
def lateral(c, t=.12, amount=.22, col=None): m = ss(.045, .015, np.abs(c.t - t * (1 - .8 * c.s))) * ss(.26, .32, c.s) * ss(1., .94, c.s) * (np.sin(c.z * 420) > -.4) * amount; c.img = mix(c.img, hexc(col) if col else c.f.col[0] * .7, m)

def paint(f):
    """Paints one fish and returns its picture with glow in the fourth channel."""
    c = Canvas(f); k = f.col; g = f.finpaint; full = np.zeros((c.h, c.w), bool)
    def lay(fn, x0, y0, sx, sy, place, p):
        """Paints a fin by walking over it densely and leaving colour behind."""
        q = {**g, **p}; nu, nv = 560, 300; u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv)); X = place(fn, u, v); ix = np.clip((X[0] * SS).astype(int), 0, c.w - 1); iy = np.clip((X[1] * SS).astype(int), 0, c.h - 1); inner = hexc(q['inner']) if q['inner'] else mix(k[1], k[3], .55); outer = hexc(q['outer']) if q['outer'] else k[3]
        col = mix(inner, outer, ss(.0, .75, v)); r = np.abs(np.sin(u * np.pi * q['rays'])) ** .55; col = col * (1 - (1 - r) * .30 * ss(.02, .2, v))[..., None] + ((r > .8) * .035)[..., None]; col = col * (1 - .22 * ss(.25, 0, v))[..., None]
        if q['edge']: col = mix(col, hexc(q['edge']), ss(.80, .90, v + (np.sin(u * 40) * .015)))
        if q.get('bands'): col = mix(col, hexc(q['bands'][0]), ss(.35, .65, np.sin(v * np.pi * q['bands'][1] * 2) * .5 + .5) * .85)
        if q['spots']:
            r_ = np.random.default_rng(f.seed + 77); 
            for _ in range(q['spots'][1]): a, b = r_.uniform(.06, .94), r_.uniform(.18, .9); col = mix(col, hexc(q['spots'][0]), ss(.035, .02, np.hypot((u - a) * 1.0, (v - b) * .55)))
        col = np.clip(col, 0, 1); [(c.img.__setitem__((np.clip(iy + a, 0, c.h - 1), np.clip(ix + b, 0, c.w - 1)), col), full.__setitem__((np.clip(iy + a, 0, c.h - 1), np.clip(ix + b, 0, c.w - 1)), True)) for a, b in ((0, 1), (1, 0), (1, 1), (0, 0))]; c.glow[iy, ix] = np.maximum(c.glow[iy, ix], q.get('glow', 0.) * v)
    for a in f.fins:
        if a['patch'] is None: lay(a['fn'], 0, 0, 1, 1, lambda fn, u, v: (lambda P: f.pixel(P))(fn(u, v)), a['paint'])
        else: x, y, w, h = a['patch']; lay(a['fn'], 0, 0, 1, 1, lambda fn, u, v, x=x, y=y, w=w, h=h: (x + 2 + u * (w - 4), y + 2 + v * (h - 4)), a['paint'])
    img, glow = c.img.copy(), c.glow.copy(); c.glow[:] = 0
    if f.view == 'side': c.img = countershade(c)
    else: c.img = np.where(c.top[..., None], mix(k[1], k[0], ss(.12, .0, c.y) * .8 + .1), k[2] * np.ones(3))
    for p in f.paint: p(c)
    inside = f.inside(c); c.img = np.clip(c.img, 0, 1); soft = cv2.GaussianBlur(inside.astype(np.float32), (0, 0), 2.2) if f.view == 'side' else np.ones_like(c.s)
    c.img *= (.80 + .20 * ss(.35, .98, soft))[..., None] if f.view == 'side' else 1.; m = inside & c.main; img[m] = c.img[m]; glow[m] = c.glow[m]; full |= m
    # eye: ring, iris that brightens downwards, pupil, two highlights
    iris, pu, rg = getattr(f, 'iris', ('#e9b51b', .52, '#1d2127')); x, y, w, h = EYE; X, Y = (c.px - x - w / 2) / (w / 2 - 2), (c.py - y - h / 2) / (h / 2 - 2); r = np.hypot(X, Y); e = (c.px >= x) & (c.py < y + h); ic = hexc(iris); col = mix(ic * .62, np.clip(ic * 1.25, 0, 1), ss(-.6, .8, Y)); a = np.arctan2(Y, X); col = col * (1 - .12 * (np.sin(a * 26) > .3) * ss(pu, pu + .2, r))[..., None]; col = mix(col, hexc('#0b0d10'), ss(pu + .04, pu - .03, r)); col = mix(col, hexc(rg), ss(.84, .93, r)); col = mix(col, np.ones(3), ss(.20, .14, np.hypot(X + .26, Y + .32))); col = mix(col, np.ones(3), ss(.10, .06, np.hypot(X - .22, Y - .26)) * .8); img[e] = col[e]; full |= e
    sw = dict(mouth='#5a1f24', tooth='#f3efe2', horn='#d9c9a0', glow='#a8fff0', dark='#15181c', white='#f6f4ee', metal='#9aa3ab', extra1='#e3281d', extra2='#17a596', extra3='#b98a55', extra4='#8f6cff'); sw.update(f.sw)
    for n, i in SW.items():
        j, x0, y0 = i, 448 + (i % 4) * 16, 192 + (i // 4) * 16; col = hexc(sw[n]) if n in sw else k[('back', 'side', 'belly', 'fin', 'accent').index(n)]; e = (c.px >= x0) & (c.px < x0 + 16) & (c.py >= y0) & (c.py < y0 + 16); img[e] = col; full |= e
    # fill the gaps with the nearest colour so edges never pick up background
    _, lab = cv2.distanceTransformWithLabels((~full).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); src = np.zeros(lab.max() + 1, int); ys, xs = np.where(full); src[lab[ys, xs]] = ys * c.w + xs; img = img.reshape(-1, 3)[src[lab]]; out = cv2.resize(img.astype(np.float32), (W, H), interpolation=cv2.INTER_AREA); gl = cv2.resize(glow.astype(np.float32), (W, H), interpolation=cv2.INTER_AREA); return np.dstack([np.clip(out, 0, 1), np.clip(gl, 0, 1)])

# ---- geometry --------------------------------------------------------------------------------------------------------
def reduce(V, F, n):
    """Simplifies one half and mirrors it, so both flanks match exactly and the back stays a clean line."""
    import bpy; from . import bl
    if len(F) <= n: return V, F
    half = F[(V[F][:, :, 0] > -1e-7).all(1)]; u, ix = np.unique(half, return_inverse=True); v, f = V[u], ix.reshape(-1, 3); o = bl.mesh_obj('s', v, f); bl.apply_mod(o, 'DECIMATE', ratio=n / 2 / len(f)); v = bl.coords(o); f, _ = bl.tris(o); me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    e = np.sort(np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1); q, c = np.unique(e, axis=0, return_counts=True); rim = np.unique(q[c == 1]); near = rim[np.abs(v[rim, 0]) < .02]; v[near, 0] = 0.; on = np.zeros(len(v), bool); on[near] = True; new = np.cumsum(~on) - 1 + len(v); m = np.where(on, np.arange(len(v)), new); return clean(np.vstack([v, v[~on] * [-1, 1, 1]]), np.vstack([f, m[f][:, ::-1]]))
def clean(V, F):
    """Drops triangles that have collapsed or appear twice."""
    k = np.sort(F, 1); ok = (k[:, 0] != k[:, 1]) & (k[:, 1] != k[:, 2]) & (np.linalg.norm(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), axis=1) > 1e-9); _, i, c = np.unique(k, axis=0, return_inverse=True, return_counts=True); return V, F[ok & (c[i.ravel()] == 1)]
def normals(V, F): N = np.zeros_like(V); np.add.at(N, F.ravel(), np.repeat(np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]), 3, 0)); return unit(N)

def set_teeth(f):
    for n, h, r, up, low, y0, d, sw in getattr(f, 'teeth', []):
        for s_ in ([1] if up else []) + ([-1] if low else []):
            for i in range(n):
                z = .497 - .012 - d * .72 * (i + .3) / n; ys = np.arange(0, .13, .0025); xs = np.linspace(f.b.W * .6, .004, 40); X, Y = np.meshgrid(xs, ys, indexing='ij'); q = np.stack([X, y0 - np.tan(np.radians(8)) * (.5 - z) * .5 + s_ * Y, np.full(X.shape, z)], -1); hit = f.solid(q.reshape(-1, 3)).reshape(X.shape) < 0; ok = hit.any(1) & ~hit[:, 0]
                if not ok.any(): continue
                a = np.where(ok)[0][min(2, ok.sum() - 1)]; b = hit[a].argmax(); 
                if ys[b] > .085: continue
                c = q[a, b]; hh = h * (1 - .4 * i / n) * (1.15 if i % 2 == 0 else .8); f.tube([c + [-.001, s_ * hh * .3, 0], c - [0, s_ * hh, -.002]], [r, r * .1], sw, 4, both=True)
def finish(f):
    """Meshes the solid, measures the picture, and fixes the projection every part shares."""
    from skimage import measure
    if getattr(f, 'mesh', None): f.dense = f.mesh; pts = []; return measure_picture(f, pts)
    pts = [a['fn'](*np.meshgrid(np.linspace(0, 1, 24), np.linspace(0, 1, 8))).reshape(-1, 3) for a in f.fins if a['patch'] is None]
    lo, hi = np.array(f.lo if f.lo is not None else [-f.b.W * .75 - .03, float(np.min(f.b.low(np.linspace(0, 1, 40)))) - .04, f.b.z(1.) - .03]), np.array(f.hi if f.hi is not None else [f.b.W * .75 + .03, float(np.max(f.b.top(np.linspace(0, 1, 40)))) + .04, .53]); g = f.cell; ax = [np.arange(lo[i], hi[i] + g, g) for i in range(3)]; n0 = int(np.ceil(hi[0] / g)); ax[0] = np.arange(-n0, n0 + 1) * g; G = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3); vol = f.solid(G).reshape([len(a) for a in ax]).astype(np.float32); from scipy import ndimage; lab, many = ndimage.label(vol < 0); big = np.bincount(lab.ravel())[1:].argmax() + 1 if many else 0; vol[(lab > 0) & (lab != big)] = g; set_teeth(f); V, F, _, _ = measure.marching_cubes(vol, 0, spacing=(g,) * 3); V = V + [ax[0][0], ax[1][0], ax[2][0]]
    Nv = normals(V, F); c = V[F].mean(1); fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); e = .004
    if ((f.solid(c + unit(fn) * e) < f.solid(c - unit(fn) * e)).mean() > .5): F = F[:, ::-1]
    f.dense = (V, F); return measure_picture(f, pts)
def measure_picture(f, pts):
    V, F = f.dense; every = np.vstack([V] + pts); f.bounds = (every.min(0), every.max(0)); a, b = f.bounds
    if f.view == 'side': f.scale = min((MAIN - 6) / (b[2] - a[2]), (H - 6) / (b[1] - a[1])); f.midz = (a[2] + b[2]) / 2; f.midy = (a[1] + b[1]) / 2
    else: f.scale = min((MAIN - 6) / (b[2] - a[2]), (H / 2 - 4) / max(b[0], -a[0])); f.midz = (a[2] + b[2]) / 2; f.midy = 0.
    dv, df = f.dense; sil = np.zeros((H * SS, W * SS), np.uint8); q = f.pixel(dv); xy = (np.stack(q, -1) * SS * 8).astype(np.int32)
    if f.view == 'side': [cv2.fillConvexPoly(sil, xy[t], 1, cv2.LINE_8, 3) for t in df]
    else: up = normals(dv, df)[:, 1] > 0; xy2 = f.pixel(dv, np.ones(len(dv), bool)); a1 = (np.stack(xy2, -1) * SS * 8).astype(np.int32); xy3 = f.pixel(dv, np.zeros(len(dv), bool)); a2 = (np.stack(xy3, -1) * SS * 8).astype(np.int32); [(cv2.fillConvexPoly(sil, a1[t], 1, cv2.LINE_8, 3), cv2.fillConvexPoly(sil, a2[t], 1, cv2.LINE_8, 3)) for t in df]
    f.sil = sil > 0; return f
def pixel(f, P, up=None):
    """Where a point of the fish lies in its picture, in pixels."""
    P = np.asarray(P, float); x = ((P[..., 2] - f.midz) * f.scale / MAIN + .5) * MAIN
    if f.view == 'side': return x, H / 2 - (P[..., 1] - f.midy) * f.scale
    d = np.abs(P[..., 0]) * f.scale; up = np.ones(P.shape[:-1], bool) if up is None else up; return x, np.where(up, d + 1, H - 1 - d)
Fish.pixel = pixel; Fish.inside = lambda f, c: f.sil

def assemble(f, lod=0):
    """All parts as one mesh: positions, normals, uv in pixels, and colour = (soft, flap, shade, not glowing)."""
    out = []
    def put(V, F, N, UV, soft, flap, shade, glow): n = len(V); out.append((V, F, N, UV, np.stack([np.broadcast_to(x, (n,)).astype(float) for x in (soft, flap, shade, glow)], -1)))
    V, F = reduce(*f.dense, f.tris[lod]) if not getattr(f, 'mesh', None) else f.dense; N = f.slope(V); c = V[F].mean(1); inmouth = np.zeros(len(F), bool)
    for q, _ in f.carves: inmouth |= q(c) < .0035
    for sel, dark in ((~inmouth, False), (inmouth, True)):
        if not sel.any(): continue
        t = F[sel]
        if dark: i = SW['mouth']; u, ix = np.unique(t, return_inverse=True); put(V[u], ix.reshape(-1, 3), N[u], np.tile([448 + (i % 4) * 16 + 8, 192 + (i // 4) * 16 + 8], (len(u), 1)), 0, 0, .8, 1); continue
        if f.view == 'side': u, ix = np.unique(t, return_inverse=True); put(V[u], ix.reshape(-1, 3), N[u], np.stack(f.pixel(V[u]), -1), 0, 0, 1, 1)
        else:
            up = N[t].mean(1)[:, 1] > 0
            for w in (True, False): q = t[up == w]; u, ix = np.unique(q, return_inverse=True); put(V[u], ix.reshape(-1, 3), N[u], np.stack(f.pixel(V[u], np.full(len(u), w)), -1), 0, 0, 1, 1)
    for a in f.fins:
        nu, nv = (a['nu'], a['nv']) if lod == 0 else (max(3, a['nu'] // 2), max(1, a['nv'] // 2)); u, v = np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1)); P = a['fn'](u, v).reshape(-1, 3); w = nu + 1; T = np.array([t for j in range(nv) for i in range(nu) for t in ([j * w + i, j * w + i + 1, (j + 1) * w + i + 1], [j * w + i, (j + 1) * w + i + 1, (j + 1) * w + i])]); Nn = normals(P, T)
        uv = np.stack(f.pixel(P), -1) if a['patch'] is None else np.stack([a['patch'][0] + 2 + u.ravel() * (a['patch'][2] - 4), a['patch'][1] + 2 + v.ravel() * (a['patch'][3] - 4)], -1); so = v.ravel() * a['soft']; fl = v.ravel() * a['flap']; sh = .72 + .28 * ss(0, .4, v.ravel())
        put(P, T, Nn, uv, so, fl, sh, 1)
        if a['both']: put(P * [-1, 1, 1], T[:, ::-1], Nn * [-1, 1, 1], uv, so, fl, sh, 1)
    for p in f.parts:
        i = SW[p['sw']]; Nn = normals(p['V'], p['F']) if p['N'] is None else p['N']; uv = np.tile([448 + (i % 4) * 16 + 8, 192 + (i // 4) * 16 + 8], (len(p['V']), 1)); put(p['V'], p['F'], Nn, uv, p['soft'], 0, 1, 0 if p['glow'] else 1)
        if p['both']: put(p['V'] * [-1, 1, 1], p['F'][:, ::-1], Nn * [-1, 1, 1], uv, p['soft'], 0, 1, 0 if p['glow'] else 1)
    for e in f.eyes:
        A, B = (12, 4) if lod == 0 else (6, 2); w = e['way']; r = e['r']; up = unit(np.array([0, 1, 0]) - w * w[1]); sd = np.cross(up, w); P, Nn, uv = [e['at'] + w * r * .92 * e['squash']], [w], [[EYE[0] + 32, EYE[1] + 32]]
        for j in range(1, B + 1):
            a = np.pi * .5 * j / B
            for i in range(A): q = 2 * np.pi * i / A; d = (sd * np.cos(q) + up * np.sin(q)) * np.sin(a) + w * np.cos(a) * e['squash']; P.append(e['at'] + d * r * [1, 1, 1] - w * r * .08); Nn.append(unit(d)); uv.append([EYE[0] + 32 - np.cos(q) * np.sin(a) * 29, EYE[1] + 32 - np.sin(q) * np.sin(a) * 29])
        T = [[0, 1 + i, 1 + (i + 1) % A] for i in range(A)] + [t for j in range(B - 1) for i in range(A) for t in ([1 + j * A + i, 1 + (j + 1) * A + i, 1 + (j + 1) * A + (i + 1) % A], [1 + j * A + i, 1 + (j + 1) * A + (i + 1) % A, 1 + j * A + (i + 1) % A])]; P, Nn, uv, T = np.array(P), np.array(Nn), np.array(uv, float), np.array(T); fn = np.cross(P[T[0][1]] - P[T[0][0]], P[T[0][2]] - P[T[0][0]]); T = T if fn @ w > 0 else T[:, ::-1]
        put(P, T, Nn, uv, 0, 0, 1, 1)
        if e['both']: put(P * [-1, 1, 1], T[:, ::-1], Nn * [-1, 1, 1], uv, 0, 0, 1, 1)
    n = np.cumsum([0] + [len(o[0]) for o in out]); P = np.vstack([o[0] for o in out]); return dict(P=P, F=clean(P, np.vstack([o[1] + n[i] for i, o in enumerate(out)]))[1], N=np.vstack([o[2] for o in out]), UV=np.vstack([o[3] for o in out]), C=np.vstack([o[4] for o in out]))
