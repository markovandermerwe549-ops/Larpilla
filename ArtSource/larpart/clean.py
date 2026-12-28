"""The clean look: calm, painted surfaces for the lake and the plaza. Big soft shapes, few details, no grime."""
import numpy as np, cv2, os, sys
from scipy.spatial import cKDTree
from . import paths
from .noise import *
from .textures import N, mix, col, flat, shade, build

def facets(cells, seed, jitter=.9, stretch=(1, 1)):
    """Flat-sided patches: id, offset from the patch's middle, and how near its edge each pixel is."""
    r = np.random.default_rng(seed); cx, cy = max(2, int(cells * stretch[0])), max(2, int(cells * stretch[1])); gx, gy = np.meshgrid(np.arange(cx), np.arange(cy)); p = np.c_[((gx + .5 + (r.random(gx.shape) - .5) * jitter) / cx).ravel() % 1, ((gy + .5 + (r.random(gy.shape) - .5) * jitter) / cy).ravel() % 1]; sc = np.array([cx, cy], float); v, u = np.mgrid[0:N, 0:N] / N; q = np.c_[u.ravel(), v.ravel()]
    d, i = cKDTree(p * sc, boxsize=sc).query(q * sc, k=2, workers=-1); o = (q - p[i[:, 0]] + .5) % 1 - .5; return i[:, 0].reshape(N, N), (o * sc).reshape(N, N, 2), (d[:, 1] - d[:, 0]).reshape(N, N)
def tilt(i, o, seed, k=1.): r = np.random.default_rng(seed); a = r.uniform(0, 2 * np.pi, i.max() + 1); m = r.uniform(.5, 1., i.max() + 1) * k; return (np.cos(a)[i] * o[..., 0] + np.sin(a)[i] * o[..., 1]) * m[i]
def soft(seed, lo=1, hi=12, beta=2.4): return spectral(N, beta, seed, lo, hi)

def lawn():
    rng = np.random.default_rng(11); a = np.zeros((N * 3, N * 3), np.float32); t = np.zeros_like(a)
    for k in range(5200):
        x, y = rng.random(2) * N + N; L = rng.uniform(14, 34); an = rng.uniform(-2.3, -.85); b = rng.uniform(-.6, .6); p = np.array([(x + np.cos(an + b * s) * L * s, y + np.sin(an + b * s) * L * s) for s in np.linspace(0, 1, 5)]); z = k / 5200; cv2.polylines(a, [np.round(p * 16).astype(np.int32)], False, float(.3 + .7 * z), int(rng.integers(3, 6)), cv2.LINE_AA, 4); cv2.polylines(t, [np.round(p * 16).astype(np.int32)], False, float(rng.random()), int(rng.integers(3, 6)), cv2.LINE_8, 4)
    def fold(q):
        o = q[N:2 * N, N:2 * N].copy()
        for i in range(3):
            for j in range(3):
                if (i, j) != (1, 1): s = q[i * N:(i + 1) * N, j * N:(j + 1) * N]; o = np.where(s > 0, np.maximum(o, s), o)
        return o
    h, tt = fold(a), fold(t); big = soft(12, 1, 7); c = mix(flat('#4b8a35'), flat('#7dbb4c'), np.clip(.22 + .45 * tt + .42 * (big - .5) + .20 * h, 0, 1)); c = mix(c, flat('#a9d25e'), smooth(h, .82, 1.) * .35); c = shade(c, .88 + .16 * smooth(h, .1, .8)); return c, .3 + .5 * h, .95 * np.ones((N, N)), 4
def cushion():
    d, i = worley(N, 26, 21); d2, j = worley(N, 80, 22); h = np.clip(.62 * (1 - np.clip(d[..., 0] * 1.05, 0, 1) ** 1.6) + .30 * (1 - np.clip(d2[..., 0], 0, 1)) + .1 * soft(23, 2, 30), 0, 1); c = mix(flat('#3f7a3a'), flat('#8fc25a'), smooth(h, .2, .85)); return shade(c, .92 + .14 * hash01(i, 24)), h, .97 * np.ones((N, N)), 8
def trail():
    a = soft(31, 1, 9); b = warped(soft(32, 3, 30, 2.), 40, 33); c = mix(flat('#b58a58'), flat('#d9b27c'), np.clip(.5 + .7 * (a - .5) + .45 * (b - .5), 0, 1)); d, i = worley(N, 13, 34); r = hash01(i, 35); e = d[..., 0] - (.10 + .20 * r); pb = (1 - smooth(e, -.03, .02)) * (r > .52); c = mix(c, shade(flat('#cbb596'), .82 + .30 * hash01(i, 36)), pb * .95); c = c * (1 - .28 * (smooth(e, -.02, .02) - smooth(e, .02, .11)) * (r > .52))[..., None]; return c, .4 + .22 * (b - .5) + .35 * pb * np.clip(1 - (d[..., 0] / (.10 + .20 * r)) ** 2, 0, 1), .94 * np.ones((N, N)), 7
def beach():
    y, x = np.mgrid[0:N, 0:N] / N; w = (soft(41, 1, 5) - .5) * .55; r = np.sin((y * 9 + w * 3 + .10 * np.sin(2 * np.pi * x)) * 2 * np.pi); fade = smooth(soft(42, 1, 5), .35, .65); g = np.random.default_rng(43).random((N, N)); f = spectral(N, .8, 44, 60); c = mix(flat('#e6c88c'), flat('#f7e2b0'), np.clip(.5 + .22 * r * fade + .5 * (soft(45, 1, 8) - .5) + .10 * (f - .5), 0, 1)); sp = blur((g > .9988).astype(np.float32), .8); c = mix(c, flat('#b9945e'), np.clip(sp * 2.2, 0, .7)); return c, .5 + .14 * r * fade + .05 * (f - .5), .93 * np.ones((N, N)), 6
def cliff():
    i, o, e = facets(4, 51, .95, (1., 1.25)); i2, o2, e2 = facets(11, 52, .95, (1., 1.2)); w = warped(e, 34, 53, 2, 14); h1 = tilt(i, o, 54); h2 = tilt(i2, o2, 55); h = np.clip(.5 + .42 * h1 + .16 * h2, 0, 1); tone = .5 + .20 * (hash01(i, 56) - .5) + .55 * h1 + .22 * h2 + .10 * (hash01(i2, 57) - .5) + .12 * (soft(58, 3, 40) - .5)
    c = mix(flat('#6f7682'), flat('#b9bcbc'), np.clip(tone, 0, 1)); c = mix(c, flat('#dcdccf'), (smooth(w, .00, .035) - smooth(w, .035, .10)) * .45); ck = 1 - smooth(w, .0, .030); c = mix(c, flat('#5a606c'), ck * .45); st = smooth(soft(59, 1, 5), .55, .75); c = mix(c, flat('#a89c86'), st * .30); return c, np.clip(h - .20 * ck, 0, 1), .88 - .05 * tone, 15
def grotto():
    i, o, e = facets(4, 61, .95, (1.1, 1.)); i2, o2, e2 = facets(9, 62); w = warped(e, 34, 63, 2, 14); h1 = tilt(i, o, 64); h2 = tilt(i2, o2, 65); tone = .46 + .22 * (hash01(i, 66) - .5) + .55 * h1 + .22 * h2 + .10 * (soft(67, 3, 40) - .5); c = mix(flat('#3a3f5c'), flat('#7f86a8'), np.clip(tone, 0, 1)); c = mix(c, flat('#a9b2d0'), (smooth(w, .0, .035) - smooth(w, .035, .10)) * .40); ck = 1 - smooth(w, 0, .03); c = mix(c, flat('#23263a'), ck * .75); return c, np.clip(.5 + .42 * h1 + .16 * h2 - .2 * ck, 0, 1), np.clip(.62 - .15 * tone, .3, 1), 14
def powder():
    a = soft(71, 1, 6, 2.8); f = spectral(N, .7, 72, 60); y, x = np.mgrid[0:N, 0:N] / N; r = np.sin((x * 5 + (soft(73, 1, 4) - .5) * 2.2) * 2 * np.pi); c = mix(flat('#cfe0f2'), flat('#ffffff'), np.clip(.55 + .55 * (a - .5) + .12 * r, 0, 1)); s = np.random.default_rng(74).random((N, N)); return c, .5 + .28 * (a - .5) + .08 * r + .05 * (f - .5), np.where(blur((s > .998).astype(np.float32), .7) > .1, .25, .74), 7
def glaze():
    a = soft(81, 1, 6, 2.8); i, o, e = facets(3, 82, .95); w = warped(e, 60, 83, 2, 20); i2, o2, e2 = facets(7, 84, .95); w2 = warped(e2, 40, 85, 2, 20); ck = 1 - smooth(w, 0, .014); ck2 = (1 - smooth(w2, 0, .010)) * smooth(soft(86, 1, 5), .5, .65); c = mix(flat('#6fc0e0'), flat('#c9eefa'), np.clip(.5 + .9 * (a - .5) + .14 * (hash01(i, 87) - .5), 0, 1)); c = mix(c, flat('#ffffff'), np.clip(ck * .85 + ck2 * .5 + .25 * (smooth(w, .0, .02) - smooth(w, .02, .09)), 0, 1)); return c, .5 - .12 * ck, np.clip(.10 + .5 * ck + .12 * a, 0, 1), 4
def trunk():
    y, x = np.mgrid[0:N, 0:N] / N; w = (soft(91, 1, 6, 2.2) - .5) * 1.1 + .10 * np.sin(2 * np.pi * y * 2); s = x * 11 + w; k = np.floor(s) % 11; f = np.abs((s % 1) - .5) * 2; br = warped(spectral(N, 1.6, 92, 3, 30, (.7, 3)), 30, 93); g = np.clip(1 - f ** 2.6, 0, 1) * (.72 + .5 * smooth(br, .30, .62)); r = np.random.default_rng(94).random(12)[k.astype(int)]; c = mix(flat('#5a3d28'), flat('#a97c50'), smooth(g, .12, .95)); c = shade(c, .90 + .22 * r); c = mix(c, flat('#c99c68'), smooth(g, .86, 1.02) * .40); return c, np.clip(g * .85, 0, 1), .94 * np.ones((N, N)), 13
def wood(n, seed, a, b, vertical=False, gap=.0085, nails=True):
    """Boards: a tone each, long calm grain, rounded edges."""
    y, x = np.mgrid[0:N, 0:N] / N; x, y = (y, x) if vertical else (x, y); r = np.random.default_rng(seed); s = y * n; k = np.floor(s).astype(int) % n; f = (s % 1); off = r.random(n)[k]; e = np.minimum(f, 1 - f) / n; bx = (x + off) % 1; ends = np.abs(((bx * 1.) % 1) - .5) if False else np.minimum(bx, 1 - bx); q = np.minimum(e, ends); grain = np.sin((f * (5 + 3 * r.random(n)[k]) + .55 * np.sin(2 * np.pi * (x + off) + r.random(n)[k] * 6) + .20 * np.sin(4 * np.pi * (x + off * 2))) * 2 * np.pi); fine = spectral(N, 1.3, seed + 3, 8, 300, (1, 14) if not vertical else (14, 1)); t = .5 + .40 * (r.random(n)[k] - .5) + .13 * grain + .22 * (fine - .5)
    c = mix(flat(a), flat(b), np.clip(t, 0, 1)); g = 1 - smooth(q, gap * .30, gap * .75); lit = smooth(q, gap * .7, gap * 1.1) - smooth(q, gap * 1.1, gap * 2.6); c = mix(c, flat(b) * 1.12, lit * .35); c = c * (1 - np.array([.46, .56, .66]) * g[..., None])
    if nails: d = np.minimum.reduce([np.hypot((bx - p) * 1.0, (f - u) / n) for p in (.03, .97) for u in (.25, .75)]); c = mix(c, flat('#4a4038'), 1 - smooth(d, .0035, .0055))
    return c, np.clip(.62 + .06 * grain - .5 * g, 0, 1), .80 + .10 * fine, 7
def boards(): return wood(6, 101, '#a8743f', '#d9a566')
def decking(): return wood(8, 111, '#8f7a5c', '#c4ae88')
def shingles():
    y, x = np.mgrid[0:N, 0:N] / N; R, M = 8, 7; r = np.random.default_rng(121); s = y * R; row = np.floor(s).astype(int); f = s % 1; u = x * M + (row % 2) * .5; k = np.floor(u).astype(int); g = u % 1; v = r.random((R, M + 1)); t = v[row % R, k % M]; drop = .10 * r.random((R, M + 1))[row % R, k % M]; low = f > .86 - drop + .10 * (np.abs(g - .5) * 2) ** 3; side = np.minimum(g, 1 - g); grain = spectral(N, 1.4, 122, 6, 200, (10, 1)); c = mix(flat('#b8522f'), flat('#e08a4a'), np.clip(.15 + .6 * t + .35 * (grain - .5) + .25 * f, 0, 1)); sh = smooth(f, .0, .16); c = c * (.62 + .38 * sh)[..., None]; gapd = 1 - smooth(side, .015, .045); c = c * (1 - .55 * gapd * (1 - low))[..., None]; c = np.where(low[..., None], c * .55, c); return c, np.clip(.30 + .6 * f * (1 - low) - .25 * gapd, 0, 1), .88 * np.ones((N, N)), 9
def stucco(): a = soft(131, 1, 6); f = spectral(N, 1.4, 132, 8, 160); c = mix(flat('#efe8da'), flat('#ffffff'), np.clip(.5 + .7 * (a - .5) + .25 * (f - .5), 0, 1)); return c, .5 + .10 * (f - .5) + .08 * (a - .5), .86 * np.ones((N, N)), 4
def masonry():
    y, x = np.mgrid[0:N, 0:N] / N; R = 6; r = np.random.default_rng(141); wx, wy = (soft(142, 2, 9) - .5) * .05, (soft(143, 2, 9) - .5) * .05; s = ((y + wy) % 1) * R; row = np.floor(s).astype(int) % R; f = s % 1; cuts = [np.sort(np.r_[0, np.cumsum(r.dirichlet(np.ones(4) * 6))[:-1]] + r.random() * .2) % 1 for _ in range(R)]; d = np.ones((N, N)); idn = np.zeros((N, N), int); X = (x + wx) % 1
    for i in range(R):
        q = np.sort(cuts[i]); m = row == i; dd = np.abs(((X[m][:, None] - q[None]) + .5) % 1 - .5); d[m] = dd.min(1); idn[m] = i * 5 + np.searchsorted(q, X[m]) % 4
    e = np.minimum(d, np.minimum(f, 1 - f) / R); g = smooth(e, .003, .014); t = hash01(idn, 144); c = mix(flat('#8d8a86'), flat('#c9c0b0'), np.clip(.2 + .6 * t + .4 * (soft(145, 3, 40) - .5), 0, 1)); c = mix(flat('#928b81'), c, g); c = mix(c, flat('#ece4d2'), (smooth(e, .010, .020) - smooth(e, .020, .040)) * .28); return c, np.clip(.30 + .60 * np.minimum(1, e / .028) ** .5, 0, 1), .90 * np.ones((N, N)), 11
def sheetmetal(): a = soft(151, 1, 6); f = spectral(N, 1.2, 152, 20, 300, (1, 9)); c = shade(flat('#d6dade'), .92 + .10 * (a - .5) + .10 * (f - .5)); return c, .5 + .03 * (f - .5), np.clip(.34 + .16 * a, 0, 1), 2
def pebbles():
    d, i = worley(N, 15, 161); d2, j = worley(N, 34, 162); r = hash01(i, 163); e = d[..., 0] - (.30 + .16 * r); big = 1 - smooth(e, -.04, .02); e2 = d2[..., 0] - .40; sm = 1 - smooth(e2, -.06, .03); pal = np.array([col(k) for k in ('#8fa0a0', '#b9a98a', '#6f8a86', '#a88f74', '#cfd0c0')]); c2 = pal[(hash01(j, 164) * 5).astype(int) % 5] * (.70 + .2 * hash01(j, 165))[..., None]; c = mix(flat('#5a6a60'), c2, sm); c1 = pal[(hash01(i, 166) * 5).astype(int) % 5] * (.92 + .16 * hash01(i, 167))[..., None]; c = mix(c, c1, big); h = np.maximum(big * np.sqrt(np.clip(1 - (d[..., 0] / .46) ** 2, 0, 1)), .55 * sm * np.sqrt(np.clip(1 - (d2[..., 0] / .42) ** 2, 0, 1))); return shade(c, .72 + .36 * h), h, .55 * np.ones((N, N)), 9
def endgrain(): y, x = np.mgrid[0:N, 0:N] / N - .5; r = np.hypot(x, y) + (soft(171, 1, 5) - .5) * .03; s = np.sin(r * 2 * np.pi * 26); a = np.arctan2(y, x); ck = (np.abs(np.sin(a * 3.5 + 1)) < .02) * smooth(r, .06, .3); c = mix(flat('#c58f55'), flat('#ecc88e'), .5 + .5 * s * .7); c = mix(c, flat('#7a5230'), np.clip(smooth(r, .46, .49) + ck * .6, 0, 1)); return c, .6 + .06 * s - .2 * ck, .86 * np.ones((N, N)), 4
def canvas(): y, x = np.mgrid[0:N, 0:N] / N; w = np.sin(x * 2 * np.pi * 90) * np.sin(y * 2 * np.pi * 90); a = soft(181, 1, 7); c = shade(flat('#f1eee6'), .95 + .06 * (a - .5) + .035 * w); return c, .5 + .2 * w, .97 * np.ones((N, N)), 2
def tiles():
    """Big glazed floor tiles in two quiet tones, with a soft edge that catches the light."""
    y, x = np.mgrid[0:N, 0:N] / N; T = 4; fx, fy = x * T % 1, y * T % 1; i = np.floor(x * T).astype(int) + np.floor(y * T).astype(int) * T; e = np.minimum.reduce([fx, 1 - fx, fy, 1 - fy]) / T; g = smooth(e, .0016, .0050); t = hash01(i, 191); two = (np.floor(x * T) + np.floor(y * T)) % 2; c = mix(flat('#c8cdd0'), flat('#eceae2'), two * .85 + .15 * t); c = shade(c, .97 + .05 * (soft(192, 1, 8) - .5) + .03 * (fx - fy)); c = mix(flat('#8a8d8e'), c, g); c = mix(c, flat('#ffffff'), (smooth(e, .006, .009) - smooth(e, .009, .016)) * .30); return c, np.clip(.25 + .70 * smooth(e, .002, .012), 0, 1), np.clip(.30 + .12 * t + .3 * (1 - g), 0, 1), 5
def brick():
    y, x = np.mgrid[0:N, 0:N] / N; R, M = 10, 5; wy = (soft(201, 2, 9) - .5) * .012; s = (y + wy) % 1 * R; row = np.floor(s).astype(int) % R; f = s % 1; u = x * M + (row % 2) * .5; k = np.floor(u).astype(int) % M; g = u % 1; e = np.minimum(np.minimum(f, 1 - f) / R, np.minimum(g, 1 - g) / M); m = smooth(e, .0040, .0095); t = hash01(row * 17 + k, 202); q = hash01(row * 13 + k, 203); fine = spectral(N, 1.3, 204, 8, 200); c = mix(flat('#a8482f'), flat('#dc7a50'), np.clip(.15 + .7 * t + .3 * (fine - .5), 0, 1)); c = mix(c, flat('#8a3a2e'), (q > .86) * .55); c = mix(flat('#cdbfa8'), c, m); c = mix(c, flat('#f0a47a'), (smooth(e, .010, .014) - smooth(e, .014, .026)) * .30); return c, np.clip(.25 + .60 * np.minimum(1, e / .022) ** .5 + .06 * (fine - .5), 0, 1), .88 * np.ones((N, N)), 9
def paving():
    """Large flagstones laid like a town square."""
    i, o, e = facets(5, 211, .62); g = smooth(e, .05, .13); t = hash01(i, 212); a = soft(213, 2, 30); h = .55 + .16 * tilt(i, o, 214); c = mix(flat('#a89c8c'), flat('#d9cdb8'), np.clip(.15 + .7 * t + .35 * (a - .5), 0, 1)); c = shade(c, .93 + .16 * (h - .5)); c = mix(flat('#7d8a62'), c, g); c = mix(c, flat('#fbf1dc'), (smooth(e, .13, .17) - smooth(e, .17, .30)) * .30); return c, np.clip(.2 + g * h, 0, 1), .86 * np.ones((N, N)), 10
def terrazzo():
    c = shade(flat('#ede7dc'), .97 + .05 * (soft(221, 1, 7) - .5)); h = .5 * np.ones((N, N)); pal = np.array([col(k) for k in ('#1fae9f', '#e9a23b', '#d8573f', '#5a6472', '#c9b79a', '#f6f2ea')])
    for k_, sd, lim in ((16, 222, .30), (30, 224, .30), (52, 226, .26)): d, j = worley(N, k_, sd); r_ = hash01(j, sd + 1); on = 1 - smooth(d[..., 0] - lim * (.55 + .6 * r_), -.03, .01); on = on * (hash01(j, sd + 7) > .45); c = mix(c, pal[(hash01(j, sd + 3) * 6).astype(int) % 6], on)
    return c, h, .24 * np.ones((N, N)), 1
def card():
    y, x = np.mgrid[0:N, 0:N] / N; fl = np.sin(x * 2 * np.pi * 40); a = soft(231, 1, 7); f = spectral(N, 1.2, 232, 20, 260, (1, 5)); c = mix(flat('#c08d55'), flat('#dcae76'), np.clip(.5 + .6 * (a - .5) + .25 * (f - .5) + .05 * fl, 0, 1)); return c, .5 + .06 * fl, .92 * np.ones((N, N)), 3
def stripes(): y, x = np.mgrid[0:N, 0:N] / N; s = (x + y) * 4 % 1; d = np.abs(s - .5); m = smooth(d, .245, .255); a = soft(241, 1, 8); return mix(flat('#23262c'), flat('#ffc21f'), m) * (.96 + .08 * (a - .5))[..., None], .5 * np.ones((N, N)), .55 * np.ones((N, N)), 1
def matting(): d, i = worley(N, 40, 251); e = d[..., 1] - d[..., 0]; b = 1 - smooth(d[..., 0], .22, .34); a = soft(252, 1, 7); c = shade(flat('#ebe9e4'), .955 + .035 * b + .06 * (a - .5)); return c, .4 + .25 * b, .90 * np.ones((N, N)), 5
def leafy():
    """Fallen leaves on soft ground, for under the big trees."""
    base, h0, r0, _ = cushion(); rng = np.random.default_rng(191); A = np.zeros((N * 3, N * 3, 3), np.float32); H_ = np.zeros((N * 3, N * 3), np.float32); pal = [col(k) for k in ('#e0a23c', '#d9773a', '#c9c04a', '#e6c65a', '#b8562e')]
    for k in range(150):
        x, y = rng.random(2) * N + N; L = rng.uniform(34, 62); an = rng.uniform(0, 2 * np.pi); w = L * rng.uniform(.30, .42); s = np.linspace(0, 1, 9); pr = np.sin(np.pi * s ** .8); u = np.array([np.cos(an), np.sin(an)]); v = np.array([-u[1], u[0]]); P = np.vstack([[np.array([x, y]) + u * L * t + v * w * q for t, q in zip(s, pr)], [np.array([x, y]) + u * L * t - v * w * q for t, q in zip(s, pr)][::-1]]); c = pal[rng.integers(len(pal))] * rng.uniform(.9, 1.08)
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                Q = P + [ox, oy]
                if Q.max(0).min() < N or Q.min(0).max() > 2 * N: continue
                cv2.fillPoly(A, [np.round(Q * 16).astype(np.int32)], tuple(float(t) for t in c), cv2.LINE_AA, 4); cv2.fillPoly(H_, [np.round(Q * 16).astype(np.int32)], 1., cv2.LINE_AA, 4); m = np.array([[x + ox, y + oy], [x + ox + u[0] * L, y + oy + u[1] * L]]); cv2.polylines(A, [np.round(m * 16).astype(np.int32)], False, tuple(float(t * .75) for t in c), 3, cv2.LINE_AA, 4)
    a, k = A[N:2 * N, N:2 * N], H_[N:2 * N, N:2 * N]; sh = blur(np.roll(k, (5, 4), (0, 1)), 4.) * (1 - k); c = base * (1 - .30 * sh)[..., None]; return mix(c, a, k), np.clip(h0 * .7 * (1 - k) + .8 * k, 0, 1), .94 * np.ones((N, N)), 6
OUT = paths.CACHE + '/tex/layers'
SET = [lawn, cushion, trail, beach, cliff, grotto, powder, glaze, trunk, boards, decking, shingles, masonry, sheetmetal, pebbles, canvas, leafy, stucco, endgrain, tiles, brick, paving, terrazzo, card, stripes, matting]
def main(only=()):
    from concurrent.futures import ProcessPoolExecutor; os.makedirs(OUT, exist_ok=True); fn = [f for f in SET if not only or f.__name__ in only]
    with ProcessPoolExecutor(4) as ex:
        for f, (c, n) in zip(fn, ex.map(build, fn)): cv2.imwrite(f'{OUT}/{f.__name__}_c.png', c[..., ::-1]); cv2.imwrite(f'{OUT}/{f.__name__}_n.png', n[..., [2, 1, 0, 3]])
if __name__ == '__main__': main(sys.argv[1:])
