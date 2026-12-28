"""Original tileable PBR layers. Each function returns (albedo rgb linear-ish 0..1 in sRGB space, height 0..1, roughness 0..1, relief)."""
import numpy as np, cv2, sys, os, json
from . import paths
from .noise import *
N = 1024

def mix(a, b, t):
    t = t[..., None] if np.ndim(t) == 2 else t
    return a * (1 - t) + b * t
def col(h):
    h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255.
def flat(c): return np.ones((N, N, 3)) * col(c)
def shade(c, v): return np.clip(c * v[..., None], 0, 1)

def plaster():
    clouds = spectral(N, 2.6, 1, 1, 24); fine = spectral(N, 1.2, 2, 30); trowel = warped(spectral(N, 2.0, 3, 6, 120, (1, 2.2)), 60, 4)
    c = shade(flat('#c9ccd0'), .90 + .13 * clouds + .05 * (fine - .5) + .06 * (trowel - .5))
    drips = smooth(spectral(N, 1.6, 5, 2, 200, (1, 16)), .60, .86) * smooth(spectral(N, 2.4, 6, 1, 6), .42, .75)
    c = mix(c, flat('#9a968d'), drips * .22)
    grime = smooth(warped(spectral(N, 2.5, 7, 1, 60), 60, 8, 1, 4), .56, .88)
    c = mix(c, flat('#a29e97'), grime * .26)
    d, i = worley(N, 5, 9); crack = 1 - smooth(warped(d[..., 1] - d[..., 0], 46, 10, 3, 40), .0, .022)
    crack *= smooth(spectral(N, 2.4, 11, 1, 8), .74, .88)
    chips = smooth(warped(spectral(N, 2.3, 12, 3, 90), 20, 13, 1, 4), .90, .93)
    c = mix(c, flat('#8b8880'), np.maximum(crack * .55, chips * .40))
    sc = lines(N, 46, 14, (.03, .2), (1, 1.6), (0, 180), (.1, .5)); c = mix(c, flat('#e2e4e6'), sc * .18); sm = blur(lines(N, 26, 15, (.04, .16), (5, 16), (0, 180), (.2, .8)), 5.); c = mix(c, flat('#8f8d89'), sm * .16)
    h = .55 + .06 * (trowel - .5) + .04 * (fine - .5) - crack * .20 - chips * .12 + .1 * (clouds - .5)
    return c, h, .88 - .06 * clouds + .04 * grime, 3

def concrete_ceiling():
    a = warped(spectral(N, 2.5, 21, 1, 40), 110, 22, 1, 4); b = warped(spectral(N, 2.0, 23, 3, 160), 40, 24, 1, 5); f = spectral(N, 1.0, 25, 60)
    v = smooth(a * .65 + b * .35, .30, .72)
    c = mix(flat('#a0a3a9'), flat('#b6b9be'), v); c = shade(c, .95 + .10 * f)
    d, _ = worley(N, 46, 26); r = hash01(_, 27); pores = (d[..., 0] < .02 + .16 * (r - .9) * 10 * .8) & (r > .9); pores = blur(pores.astype(np.float32), .9)
    form = np.minimum.reduce([np.abs(((np.arange(N) / N + .5 / 2) * 2 % 1) - .5)] * 1) ; seam = np.tile((form < .004)[None, :], (N, 1)).astype(np.float32); seam = blur(seam, 1.2)
    c = mix(c, flat('#6a6d73'), np.clip(pores * .5 + seam * .6, 0, 1))
    return c, .5 + .16 * (b - .5) + .05 * (f - .5) - .3 * pores - .3 * seam, .92 - .05 * v, 4

def floor_tile():
    T = 2; g = N // T; y, x = np.mgrid[0:N, 0:N]; fx, fy = x % g, y % g
    e = np.minimum.reduce([fx, fy, g - 1 - fx, g - 1 - fy]).astype(np.float32); wob = (spectral(N, 1.8, 31, 8, 120) - .5) * 5
    grout = 1 - smooth(e + wob, 2.0, 5.0); bevel = smooth(e, 3, 14)
    tid = (y // g) * T + (x // g); tone = np.array([.96, 1.04, 1.02, .97])[tid]
    d, i = worley(N, 190, 32); r = hash01(i, 33); speck = (d[..., 0] < .42)
    c = shade(flat('#757a82'), (.5 + .5 * tone) * (.92 + .12 * spectral(N, 2.4, 34, 1, 20)))
    c = np.where((speck & (r > .80))[..., None], c * 1.09, c); c = np.where((speck & (r < .22))[..., None], c * .90, c)
    scuff = smooth(warped(spectral(N, 2.1, 35, 2, 60), 60, 36), .58, .85); c = mix(c, flat('#666a71'), scuff * .30)
    sc = lines(N, 90, 37, (.03, .25), (1, 2), (0, 180), (.1, .6)); c = mix(c, flat('#a9adb1'), sc * .10)
    c = mix(c, flat('#4c5057'), grout * .85)
    h = .6 * bevel + .3 - grout * .25 + .03 * (spectral(N, 1.4, 38, 20) - .5) - sc * .03
    return c, h, np.clip(.52 + .22 * scuff + .3 * grout + .05 * sc, 0, 1), 4

def concrete():
    a = warped(spectral(N, 2.3, 41, 1, 60), 80, 42, 1, 4); f = spectral(N, .9, 43, 70); m = spectral(N, 1.7, 44, 8, 200)
    c = shade(flat('#8f9399'), .86 + .18 * a + .07 * (f - .5) + .07 * (m - .5))
    d, i = worley(N, 60, 45); r = hash01(i, 46); p = blur(((d[..., 0] < .02 + .14 * (r - .93) * 14) & (r > .93)).astype(np.float32), .8); c = mix(c, flat('#6a6d72'), p * .5)
    st = smooth(warped(spectral(N, 2.4, 47, 1, 24), 60, 48), .62, .8); c = mix(c, flat('#74716b'), st * .28)
    return c, .5 + .14 * (m - .5) + .05 * (f - .5) - .25 * p, .9 - .06 * a, 5

def steel():
    a = spectral(N, 2.2, 51, 2, 60); br = spectral(N, 1.0, 52, 8, 400, (1, 14)); c = shade(flat('#8f959c'), .80 + .22 * a + .14 * (br - .5))
    sc = lines(N, 170, 53, (.02, .30), (1, 1.6), (0, 180), (.15, .9)); c = mix(c, flat('#c8ccd0'), sc * .5)
    w = smooth(warped(spectral(N, 2.3, 54, 2, 90), 40, 55, 1, 4), .70, .88); c = mix(c, flat('#5c4a3b'), w * .55)
    return c, .5 + .06 * (br - .5) + .1 * (a - .5) - .10 * sc - .08 * w, np.clip(.42 + .4 * w + .1 * a - .06 * sc, 0, 1), 6

def rust():
    a = warped(spectral(N, 2.0, 61, 2, 120), 60, 62); b = warped(spectral(N, 1.6, 63, 8, 300), 20, 64); m = smooth(a, .36, .66)
    c = mix(flat('#5a5f66'), mix(flat('#7d4526'), flat('#b4672f'), b), m); c = shade(c, .78 + .4 * spectral(N, 1.2, 65, 40)); pit = smooth(b, .68, .85) * m
    return mix(c, flat('#39231a'), pit * .7), .5 + .28 * m * (b - .3) - .3 * pit, .55 + .38 * m, 12

def _boards(n, seed, tone, dark, gap=.018, grain_amt=.55, knots=7, var=.22, vertical=False):
    y, x = np.mgrid[0:N, 0:N] / N; b = np.floor(y * n).astype(int); fy = y * n - b
    rng = np.random.default_rng(seed); off = rng.random(n) * N; tn = 1 + (rng.random(n) - .5) * 2 * var
    g1 = ridged(N, 1.8, seed + 1, 3, 200, (1, 14)); g2 = spectral(N, 1.1, seed + 2, 10, 420, (1, 22)); g = np.zeros((N, N)); q = np.zeros((N, N))
    for i in range(n):
        r = b[:, 0] == i; g[r] = np.roll(g1, int(off[i]), 1)[r]; q[r] = np.roll(g2, int(off[i] * 1.7), 1)[r]
    kd = np.zeros((N, N))
    for _ in range(knots):
        kx, ky = rng.random(), (rng.integers(n) + rng.uniform(.3, .7)) / n; s = rng.uniform(.010, .024)
        dx = np.abs(x - kx); dx = np.minimum(dx, 1 - dx); dd = np.sqrt((dx / 1.8) ** 2 + (y - ky) ** 2) / s
        kd = np.maximum(kd, np.exp(-dd ** 2 * .5)); g = g * (1 - np.exp(-dd ** 2 * .12)) + (.5 + .5 * np.sin(dd * 9)) * np.exp(-dd ** 2 * .12)
    c = mix(col(dark) * np.ones((N, N, 3)), col(tone) * np.ones((N, N, 3)), np.clip(.30 + grain_amt * g + .35 * (q - .5), 0, 1)); c = shade(c, tn[b]); c = mix(c, c * .42, kd * .8)
    e = np.minimum(fy, 1 - fy); gp = 1 - smooth(e, gap * .5, gap * 1.6); round_ = smooth(e, 0, .10)
    return c, g, q, gp, round_, b

def planks():
    c, g, q, gp, rd, b = _boards(5, 71, '#a98253', '#5a3d22'); w = smooth(spectral(N, 2.3, 75, 2, 40), .5, .8); c = mix(c, flat('#8c857a'), w * .35); c = mix(c, flat('#1a120b'), gp * .95)
    return c, .28 + .5 * rd + .10 * g + .06 * q - .3 * gp, np.clip(.74 + .1 * w, 0, 1), 11
def weathered():
    c, g, q, gp, rd, b = _boards(6, 81, '#a29683', '#544a3e', knots=9, var=.16); mo = smooth(warped(spectral(N, 2.1, 85, 3, 70), 40, 86), .60, .80); c = mix(c, shade(flat('#5d6b34'), .7 + .6 * q), mo * .62)
    ck = lines(N, 60, 87, (.05, .3), (1, 2), (-3, 3), (.3, 1)); c = mix(c, flat('#17130f'), np.maximum(gp * .95, ck * .7))
    return c, .28 + .5 * rd + .14 * g + .08 * q - .3 * gp - .16 * ck, .88 - .02 * g, 13
def plywood():
    fl = warped(ridged(N, 2.0, 91, 2, 60, (1, 5)), 130, 92, 1, 5); q = spectral(N, 1.0, 93, 14, 400, (1, 16)); c = mix(flat('#b98f58'), flat('#e0bd86'), np.clip(fl * .75 + .4 * (q - .5) + .1, 0, 1))
    ch = smooth(spectral(N, 1.6, 94, 20, 300, (1, 5)), .78, .86); c = mix(c, flat('#8a6235'), ch * .5); st = smooth(spectral(N, 2.6, 95, 1, 10), .6, .85); c = mix(c, flat('#7f6a4a'), st * .3)
    return c, .5 + .1 * (fl - .5) + .1 * (q - .5) - .12 * ch, .78 + .05 * st, 5
def cardboard():
    y, x = np.mgrid[0:N, 0:N] / N; fl = .5 + .5 * np.sin(x * 2 * np.pi * 56); fib = spectral(N, .9, 101, 30, 500, (1, 2.2)); cl = spectral(N, 2.4, 102, 1, 18)
    c = shade(flat('#b98c58'), .86 + .16 * cl + .16 * (fib - .5) + .045 * (fl - .5)); cr = lines(N, 9, 103, (.2, .7), (2, 4), (0, 180), (.3, .9)); cr = blur(cr, 2.); c = mix(c, flat('#8d6638'), cr * .5)
    wear = smooth(warped(spectral(N, 2.0, 104, 3, 60), 30, 105), .68, .82); c = mix(c, flat('#d3b182'), wear * .4)
    return c, .5 + .10 * (fl - .5) + .05 * (fib - .5) - .3 * cr, .92 - .04 * wear, 6
def hazard():
    y, x = np.mgrid[0:N, 0:N] / N; s = (x + y) * 4 % 1; d = np.abs(s - .5); stripe = smooth(d, .245, .255)
    p = shade(mix(flat('#17181b'), flat('#e8b41c'), stripe), .86 + .22 * spectral(N, 2.2, 111, 2, 40)); w = smooth(warped(spectral(N, 1.8, 112, 4, 160), 40, 113), .63, .70); sc = lines(N, 140, 114, (.02, .2), (1, 2.4), (0, 180), (.2, 1))
    w = np.clip(w + sc * .6, 0, 1); return mix(p, shade(flat('#6b6e73'), .7 + .5 * spectral(N, 1.5, 115, 10)), w * .85), .5 - .10 * w + .02 * (spectral(N, 1, 116, 40) - .5), np.clip(.5 + .3 * w, 0, 1), 5
def fabric():
    y, x = np.mgrid[0:N, 0:N] / N; k = 120; a = np.sin(x * 2 * np.pi * k) ; b = np.sin(y * 2 * np.pi * k); wv = np.where((np.floor(x * k * 2) + np.floor(y * k * 2)) % 2 == 0, np.abs(a), np.abs(b))
    v = spectral(N, 1.3, 121, 4, 300); c = shade(flat('#c9c6be'), .74 + .22 * wv + .16 * (v - .5) + .08 * spectral(N, 2.4, 122, 1, 10)); fold = warped(ridged(N, 2.8, 123, 1, 7), 50, 124)
    return c, .4 + .16 * wv + .35 * fold, .95 * np.ones((N, N)), 9
def rubber():
    d, i = worley(N, 90, 131); f = spectral(N, 1.2, 132, 30); c = shade(flat('#7c7f84'), .86 + .16 * f + .10 * spectral(N, 2.2, 133, 1, 20)); r = smooth(d[..., 0], .2, .55)
    return c, .5 - .16 * r + .05 * (f - .5), .7 + .1 * r, 5
def wallpaper():
    y, x = np.mgrid[0:N, 0:N] / N; k = 8; fx = (x * k) % 1; st = smooth(np.abs(fx - .5), .30, .34); chev = np.abs(((y * 16 + np.abs(fx - .5) * 1.6) % 1) - .5); pat = (1 - st) * smooth(chev, .28, .40)
    c = shade(flat('#c3ad58'), .84 + .22 * spectral(N, 2.4, 141, 1, 16)); c = mix(c, flat('#a48f3e'), st * .38); c = mix(c, flat('#8f7c33'), pat * .42); damp = smooth(warped(spectral(N, 2.9, 142, 1, 40), 90, 143, 1, 3), .58, .92); c = mix(c, flat('#7a672c'), damp * .55)
    f = spectral(N, 1.0, 144, 50); return shade(c, .94 + .12 * f), .5 + .05 * (f - .5) - .05 * st + .05 * pat, .9 - .12 * damp, 4
def carpet():
    d, i = worley(N, 230, 151); r = hash01(i, 152); f = spectral(N, 1.4, 153, 20); c = shade(flat('#a08f55'), .56 + .34 * r + .3 * (1 - d[..., 0]) * .6 + .12 * f); s = smooth(warped(spectral(N, 2.4, 154, 1, 20), 70, 155), .58, .8); c = mix(c, flat('#5c4f2c'), s * .5)
    return c, .3 + .5 * (1 - np.clip(d[..., 0], 0, 1)) + .15 * r, np.ones((N, N)) * .97, 12
def ceiling_tile():
    T = 2; g = N // T; y, x = np.mgrid[0:N, 0:N]; e = np.minimum.reduce([x % g, y % g, g - 1 - x % g, g - 1 - y % g]).astype(np.float32); rail = 1 - smooth(e, 9, 11); lip = smooth(e, 11, 20)
    d, i = worley(N, 96, 161); r = hash01(i, 162); hole = blur(((d[..., 0] < .08 + .24 * r) & (r > .55)).astype(np.float32), .8); c = shade(flat('#cfc9ae'), .88 + .12 * spectral(N, 2.0, 163, 2, 60)); st = smooth(warped(spectral(N, 2.6, 164, 1, 16), 90, 165), .66, .8); ring = st * (1 - smooth(warped(spectral(N, 2.6, 164, 1, 16), 90, 165), .70, .84) * .6); c = mix(c, flat('#8c6b33'), ring * .55)
    c = mix(c, flat('#6f6950'), hole * .75); c = mix(c, flat('#b9b6a8'), rail); return c, .5 - .4 * hole * (1 - rail) + .2 * rail + .1 * lip, .92 - .3 * rail, 8
def brick():
    rows = 12; cols = 4; y, x = np.mgrid[0:N, 0:N] / N; x2 = warp(x, (spectral(N, 2, 171, 4, 60) - .5) * 0, (spectral(N, 2, 172, 4, 60) - .5) * 0); ry = np.floor(y * rows); ox = (ry % 2) * .5; bx = np.floor(x * cols + ox); fx = x * cols + ox - bx; fy = y * rows - ry
    e = np.minimum(np.minimum(fx, 1 - fx) * (rows / cols), np.minimum(fy, 1 - fy)); e = e + (spectral(N, 1.7, 173, 6, 160) - .5) * .10; m = 1 - smooth(e, .05, .11); idx = (ry * cols + bx % cols).astype(int); tn = hash01(idx, 174); hue = hash01(idx, 175)
    c = mix(flat('#8b4632'), flat('#a9634a'), tn); c = mix(c, flat('#5c3a35'), (hue > .8) * .6); c = shade(c, .74 + .5 * warped(spectral(N, 1.7, 176, 6, 260), 14, 177)); c = mix(c, shade(flat('#8d8a84'), .7 + .5 * spectral(N, 1.2, 178, 30)), m); so = smooth(spectral(N, 2.4, 179, 1, 30), .55, .85); c = mix(c, flat('#38342f'), so * .4)
    return c, .3 + .5 * smooth(e, .04, .18) + .12 * (spectral(N, 1.4, 180, 20) - .5) + .06 * tn, .88 + .06 * m, 14
def asphalt():
    d, i = worley(N, 150, 191); r = hash01(i, 192); c = shade(flat('#55585d'), .55 + .55 * r + .16 * spectral(N, 2.2, 193, 1, 30)); d2, _ = worley(N, 3, 194); ck = 1 - smooth(warped(d2[..., 1] - d2[..., 0], 60, 195, 4, 60), 0, .015); ck *= smooth(spectral(N, 2.2, 196, 1, 8), .48, .62); c = mix(c, flat('#1b1c1e'), ck * .9)
    wet = smooth(warped(spectral(N, 2.6, 197, 1, 12), 80, 198), .52, .66); c = c * (1 - .32 * wet[..., None]); return c, .35 + .4 * (1 - np.clip(d[..., 0], 0, 1)) * (1 - .8 * wet) - .4 * ck, np.clip(.92 - .62 * wet, .12, 1), 9
def neon_panel():
    y, x = np.mgrid[0:N, 0:N] / N; f = spectral(N, 1.6, 201, 6, 200); g = np.minimum.reduce([np.abs((x * 4 + .5) % 1 - .5), np.abs((y * 4 + .5) % 1 - .5)]); s = 1 - smooth(g, .008, .02); c = shade(flat('#d9dbe0'), .86 + .16 * f); return mix(c, flat('#8a8d94'), s * .7), .5 - .25 * s, .35 + .2 * f, 5

def bark():
    n1 = warped(ridged(N, 1.9, 211, 3, 34, (4.2, 1)), 70, 212, 2, 9); d, i = worley(N, 9, 213, stretch=(1.6, .55)); pl = warped(d[..., 1] - d[..., 0], 60, 214, 3, 30); fur = smooth(pl, .03, .34); f = spectral(N, 1.3, 215, 16, 420, (2.4, 1)); h = np.clip(.18 + .62 * fur * (.55 + .5 * n1) + .14 * (f - .5), 0, 1)
    c = mix(flat('#241910'), flat('#7f6446'), smooth(h, .12, .78)); c = shade(c, .80 + .44 * f); li = smooth(warped(spectral(N, 2.0, 216, 3, 90), 30, 217), .66, .80) * fur; c = mix(c, flat('#7f8a68'), li * .45); return c, h, .93 - .05 * fur, 22
def bark_pale():
    f = spectral(N, 1.6, 221, 4, 300, (1, 5)); c = shade(flat('#b9ac93'), .76 + .3 * f); le = smooth(spectral(N, 1.5, 222, 5, 120, (1, 9)), .68, .78) * smooth(spectral(N, 1.6, 223, 6, 60), .42, .60); c = mix(c, flat('#3f352b'), le * .85); pe = smooth(warped(spectral(N, 2.2, 224, 2, 40, (1, 3)), 40, 225), .62, .70); c = mix(c, flat('#8e7657'), pe * .55); return c, .55 + .14 * (f - .5) - .22 * le - .16 * pe, .84 + .06 * f, 9
def grass():
    rng = np.random.default_rng(231); a = np.zeros((N * 3, N * 3), np.float32); t = np.zeros_like(a)
    for k in range(4600):
        x, y = rng.random(2) * N + N; L = rng.uniform(16, 46); an = rng.uniform(0, 2 * np.pi); b = rng.uniform(-.7, .7); p = np.array([(x + np.cos(an + b * s) * L * s, y + np.sin(an + b * s) * L * s) for s in np.linspace(0, 1, 5)]); z = k / 4600
        w = int(rng.integers(2, 5)); cv2.polylines(a, [np.round(p * 16).astype(np.int32)], False, float(.25 + .75 * z), w, cv2.LINE_AA, 4); cv2.polylines(t, [np.round(p * 16).astype(np.int32)], False, float(rng.random()), w, cv2.LINE_8, 4)
    def fold(q):
        o = q[N:2 * N, N:2 * N].copy()
        for i in range(3):
            for j in range(3):
                if (i, j) != (1, 1): s = q[i * N:(i + 1) * N, j * N:(j + 1) * N]; o = np.where(s > 0, np.maximum(o, s), o)
        return o
    h = fold(a); tt = fold(t); c = mix(flat('#33401d'), mix(flat('#5b7a2f'), flat('#96a24a'), tt), smooth(h, .1, .9)); c = shade(c, .72 + .5 * spectral(N, 2.3, 232, 1, 24)); return c, h * .8, .93 * np.ones((N, N)), 7
def dirt():
    a = warped(spectral(N, 2.0, 241, 2, 160), 40, 242); f = spectral(N, 1.1, 243, 40); c = shade(mix(flat('#4e3a27'), flat('#8a6a48'), smooth(a, .28, .72)), .82 + .34 * f); d, i = worley(N, 34, 244); r = hash01(i, 245); pb = (1 - smooth(d[..., 0], .10 + .22 * r, .16 + .24 * r)) * (r > .55); c = mix(c, shade(flat('#8f8574'), .7 + .5 * hash01(i, 246)), pb * .85); return c, .4 + .3 * (a - .5) + .1 * (f - .5) + .35 * pb * np.clip(1 - d[..., 0] * 1.6, 0, 1), .95 - .1 * pb, 12
def litter():
    base, h0, r0, _ = dirt(); rng = np.random.default_rng(251); A = np.zeros((N * 3, N * 3, 3), np.float32); H = np.zeros((N * 3, N * 3), np.float32); pal = [col(k) for k in ('#a4632a', '#8c4a22', '#c08a3a', '#6f5a2e', '#7a6b35', '#5a3a22')]
    for k in range(620):
        x, y = rng.random(2) * N + N; L = rng.uniform(24, 58); an = rng.uniform(0, 2 * np.pi); w = L * rng.uniform(.26, .42); s = np.linspace(0, 1, 9); pr = np.sin(np.pi * s ** .8); u = np.array([np.cos(an), np.sin(an)]); v = np.array([-u[1], u[0]]); top = np.array([np.array([x, y]) + u * L * t + v * w * q for t, q in zip(s, pr)]); bot = np.array([np.array([x, y]) + u * L * t - v * w * q for t, q in zip(s, pr)])[::-1]
        c = pal[rng.integers(len(pal))] * rng.uniform(.7, 1.2); z = .3 + .7 * k / 620; P = np.vstack([top, bot]); 
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                Q = P + [ox, oy]
                if Q.max(0).min() < N or Q.min(0).max() > 2 * N: continue
                cv2.fillPoly(A, [np.round(Q * 16).astype(np.int32)], tuple(float(t) for t in c), cv2.LINE_AA, 4); cv2.fillPoly(H, [np.round(Q * 16).astype(np.int32)], float(z), cv2.LINE_AA, 4); m = np.array([[x + ox, y + oy], [x + ox + u[0] * L, y + oy + u[1] * L]]); cv2.polylines(A, [np.round(m * 16).astype(np.int32)], False, tuple(float(t * .55) for t in c), 2, cv2.LINE_AA, 4)
    a = A[N:2 * N, N:2 * N]; h = H[N:2 * N, N:2 * N]; k = smooth(h, .1, .3); return mix(base * .8, shade(a, .8 + .4 * spectral(N, 1.4, 252, 10)), k), np.clip(h0 * .4 + .5 * h, 0, 1), .92 * np.ones((N, N)), 8
def moss():
    d, i = worley(N, 70, 261); d2, j = worley(N, 220, 262); a = warped(spectral(N, 2.2, 263, 2, 60), 40, 264); h = .35 * (1 - np.clip(d[..., 0], 0, 1)) + .3 * (1 - np.clip(d2[..., 0], 0, 1)) + .35 * a; c = mix(flat('#2c3a16'), flat('#7f9440'), smooth(h, .25, .75)); c = shade(c, .78 + .4 * hash01(j, 265)); return c, h, .97 * np.ones((N, N)), 13
def rock():
    a = warped(ridged(N, 2.1, 271, 1, 30), 130, 272, 1, 6); d, i = worley(N, 6, 273, stretch=(1, 1.5)); fac = warped(d[..., 1] - d[..., 0], 90, 274, 2, 18); st = warped(spectral(N, 2.0, 275, 3, 120, (1, 4)), 60, 276); f = spectral(N, 1.2, 277, 30); h = np.clip(.30 * a + .34 * smooth(fac, 0, .42) + .26 * st + .10 * f, 0, 1); c = mix(flat('#43433f'), flat('#96938a'), smooth(h, .25, .78)); c = shade(c, .82 + .34 * f); w = smooth(spectral(N, 2.4, 278, 1, 20), .55, .8); c = mix(c, flat('#7d6f59'), w * .32); ck = 1 - smooth(fac, 0, .03); c = mix(c, flat('#1f1f1d'), ck * .6); return c, h - .2 * ck, .9 - .08 * a, 20
def boulder():
    a = warped(spectral(N, 2.4, 281, 1, 90), 60, 282, 1, 4); f = spectral(N, 1.2, 283, 24); c = shade(flat('#85827a'), .66 + .42 * a + .3 * (f - .5)); d, i = worley(N, 24, 284); r = hash01(i, 285); li = smooth(warped((1 - d[..., 0]) * (r > .7), 30, 286, 4, 40), .42, .56); c = mix(c, mix(flat('#a8ab8a'), flat('#b98f3f'), (hash01(i, 287) > .7) * 1.), li * .5); return c, .5 + .3 * (a - .5) + .16 * (f - .5) + .05 * li, .9 * np.ones((N, N)), 12
def snow():
    a = spectral(N, 2.6, 291, 1, 24); f = spectral(N, .7, 292, 60); d = warped(ridged(N, 2.4, 293, 2, 20, (1, 3)), 60, 294); c = mix(flat('#b9cbe0'), flat('#f4f8fc'), np.clip(.45 + .5 * a + .2 * (d - .5), 0, 1)); sp = (np.random.default_rng(295).random((N, N)) > .9985); c = np.where(blur(sp.astype(np.float32), .7)[..., None] > .12, 1, c); return c, .5 + .3 * (a - .5) + .2 * (d - .5) + .08 * (f - .5), .72 - .1 * f, 8
def ice():
    d, i = worley(N, 4, 301); ck = 1 - smooth(warped(d[..., 1] - d[..., 0], 100, 302, 2, 40), 0, .018); d2, _ = worley(N, 9, 303); ck2 = 1 - smooth(warped(d2[..., 1] - d2[..., 0], 60, 304, 3, 40), 0, .02); a = warped(spectral(N, 2.6, 305, 1, 20), 90, 306); c = mix(flat('#4f8fb3'), flat('#bfe3f0'), smooth(a, .3, .75)); k = np.clip(ck * .9 + ck2 * .4, 0, 1); c = mix(c, flat('#eefaff'), k * .7); fr = smooth(spectral(N, 1.6, 307, 4, 200), .62, .8); c = mix(c, flat('#e4f1f7'), fr * .5); return c, .5 - .2 * k + .05 * (a - .5) + .06 * fr, np.clip(.08 + .4 * fr + .3 * k, 0, 1), 5
def cave():
    a = warped(ridged(N, 2.6, 311, 1, 40), 90, 312, 1, 3); f = spectral(N, 1.3, 313, 16); d, i = worley(N, 7, 314); b = warped(d[..., 1] - d[..., 0], 70, 315, 1, 5); st = warped(spectral(N, 2.2, 319, 2, 120, (1, 3)), 60, 320, 1, 4); h = np.clip(.34 * a + .26 * smooth(b, 0, .5) + .28 * st + .12 * f, 0, 1)
    c = mix(flat('#22242b'), flat('#74737b'), smooth(h, .25, .78)); c = shade(c, .84 + .32 * f); m = smooth(spectral(N, 2.4, 316, 1, 16), .55, .8); c = mix(c, flat('#4b5a5c'), m * .4); wet = smooth(warped(spectral(N, 2.6, 317, 1, 20, (2, 1)), 50, 318, 1, 4), .45, .7); return c * (1 - .2 * wet[..., None]), h, np.clip(.86 - .55 * wet, .2, 1), 18
def crystal():
    d, i = worley(N, 5, 321, stretch=(1.4, .6)); e = d[..., 1] - d[..., 0]; r = hash01(i, 322); s = spectral(N, 1.8, 323, 2, 100, (1, 6)); c = mix(flat('#3fc8d8'), flat('#d4fbff'), np.clip(.2 + .6 * r + .3 * (s - .5), 0, 1)); c = mix(c, flat('#f4ffff'), (1 - smooth(e, 0, .05)) * .8); return c, .3 + .4 * r + .1 * s, .10 + .15 * s, 6
def rope():
    y, x = np.mgrid[0:N, 0:N] / N; s = (x * 8 + y * 8) % 1; tw = np.sin(np.pi * s); f = spectral(N, 1.2, 331, 20, 500, (1, 1)); st = np.abs(np.sin((x * 8 - y * 40) * np.pi)); c = mix(flat('#4b3a24'), flat('#b2965f'), np.clip(tw * .8 + .2 * st + .3 * (f - .5), 0, 1)); return c, .2 + .6 * tw + .1 * st + .1 * (f - .5), .95 * np.ones((N, N)), 16

def srgb_(v): v = np.clip(v, 0, 1); return np.where(v <= .0031308, v * 12.92, 1.055 * v ** (1 / 2.4) - .055)
def lattice(n, size=2.): y, x = np.mgrid[0:N, 0:N] / N; f = lambda t: np.abs((t * n + .5) % 1 - .5) / n * size; return np.minimum(f(x), f(y)), np.maximum(f(x), f(y))   # metres to the nearest line, and to the nearest crossing
def grid():
    """Dark glass with a bright line every metre and a faint one every quarter. Given a glow, only the lines light up."""
    d, e = lattice(2); q, _ = lattice(8); a = spectral(N, 1.8, 401, 3, 200); line = 1 - smooth(d, .010, .017); halo = .22 * np.exp(-d / .030) + .045 * np.exp(-d / .13); fine = .065 * (1 - smooth(q, .003, .007)); node = .55 * (1 - smooth(e, .030, .036)) * (d < .036); v = np.clip(np.maximum(line, node) + halo + fine, 0, 1)
    return srgb_(np.stack([v * k + (.020 + .012 * a) * t for k, t in ((1., .8), (1., 1.), (1., 1.35))], -1)), .5 + .25 * line, np.clip(.30 + .25 * a + .3 * line, 0, 1), 2
def gridlight():
    """Pale panels for things to climb: half-metre cells, a heavy line on the metre and a small cross in each cell."""
    d, e = lattice(2); h, _ = lattice(4); a = spectral(N, 1.7, 411, 3, 220); s = spectral(N, 2.4, 412, 1, 20); y, x = np.mgrid[0:N, 0:N] / N; cx, cy = np.abs((x * 4) % 1 - .5) * .5, np.abs((y * 4) % 1 - .5) * .5; plus = ((cx < .022) & (cy < .0035)) | ((cy < .022) & (cx < .0035)); line = 1 - smooth(d, .011, .018); thin = 1 - smooth(h, .004, .008); halo = .16 * np.exp(-d / .035); v = np.clip(line + .42 * thin + .35 * plus + halo, 0, 1); b = .098 + .024 * (a - .5) + .034 * (s - .5)
    return srgb_(np.stack([b * t * (1 - v) + v for t in (.86, .96, 1.16)], -1)), .55 - .18 * thin + .20 * line, np.clip(.46 + .20 * a, 0, 1), 3

INTERIOR = [plaster, concrete_ceiling, floor_tile, concrete, steel, rust, planks, plywood, cardboard, hazard, fabric, rubber, grid, carpet, gridlight, brick]
NATURE = [bark, bark_pale, weathered, planks, grass, dirt, litter, moss, rock, boulder, snow, ice, cave, crystal, rope, plywood]
URBAN = [asphalt, neon_panel, brick, concrete, steel, plaster, rubber, hazard, plywood, cardboard, fabric, floor_tile, rust, planks, grass, concrete_ceiling]

# Arrays are 4 pages of 1024 px wide and as many high as it takes. 'signs' is drawn by signs.py.
LAYERS = {'interior': [f.__name__ for f in INTERIOR] + ['dirt', 'cave', 'neon_panel', 'signs'], 'nature': [f.__name__ for f in NATURE] + ['cardboard', 'concrete', 'fabric', 'signs'], 'urban': [f.__name__ for f in URBAN] + ['wallpaper', 'carpet', 'crystal', 'signs']}

LAYERS['lake'] = ['lawn', 'cushion', 'trail', 'beach', 'cliff', 'grotto', 'powder', 'glaze', 'trunk', 'boards', 'decking', 'shingles', 'masonry', 'sheetmetal', 'pebbles', 'canvas', 'leafy', 'crystal', 'rope', 'signs']   # clean.py paints these
LAYERS['town'] = ['boards', 'decking', 'stucco', 'masonry', 'sheetmetal', 'canvas', 'card', 'tiles', 'brick', 'paving', 'terrazzo', 'stripes', 'matting', 'shingles', 'rope', 'neon_panel', 'lawn', 'trunk', 'crystal', 'signs']   # the spawn room and the plaza
LAYERS['neon'] = ['gridlight', 'grid', 'plaster', 'neon_panel']   # all the Grid needs
ATLASES = ('town', 'neon')   # the ones packed anew
def pack(out, dst):
    """Writes each array as a sheet, four pages wide, that Unity slices into a Texture2DArray. Height stays behind: only the baker needs it."""
    for k, names in LAYERS.items():
        if k not in ATLASES: continue
        for ch in 'cn':
            t = [cv2.imread(f'{out}/layers/{n}_{ch}.png', -1)[..., :3] for n in names]; cv2.imwrite(f"{dst}/T_{k.capitalize()}_{'Albedo' if ch == 'c' else 'Surface'}.jpg", np.vstack([np.hstack(t[r * 4:r * 4 + 4]) for r in range(len(t) // 4)]), [cv2.IMWRITE_JPEG_QUALITY, 96, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])

def build(fn):
    c, h, r, relief = fn(); h = np.clip(h, 0, 1); c = np.clip(c * cavity(h, 6)[..., None] ** .7, 0, 1); n = normal_from_height(h, relief)
    # normal map: RG = normal.xy, B = roughness, A = height (used for blending and wetness)
    return (c * 255 + .5).astype(np.uint8), np.dstack([(n[..., 0] * .5 + .5) * 255, (n[..., 1] * .5 + .5) * 255, np.clip(r, 0, 1) * 255, h * 255]).astype(np.uint8)

def main(out, only=()):
    from concurrent.futures import ProcessPoolExecutor
    os.makedirs(out, exist_ok=True); fns = {f.__name__: f for f in INTERIOR + NATURE + URBAN if not only or f.__name__ in only}
    with ProcessPoolExecutor(4) as ex: res = dict(zip(fns, ex.map(build, fns.values())))
    os.makedirs(out + '/layers', exist_ok=True)
    for k, (c, n) in res.items(): cv2.imwrite(f'{out}/layers/{k}_c.png', c[..., ::-1]); cv2.imwrite(f'{out}/layers/{k}_n.png', n[..., [2, 1, 0, 3]])
    json.dump({'interior': [f.__name__ for f in INTERIOR], 'nature': [f.__name__ for f in NATURE], 'urban': [f.__name__ for f in URBAN]}, open(out + '/layers.json', 'w'), indent=1)
    return res
if __name__ == '__main__': pack(paths.CACHE + '/tex', paths.ASSETS + '/Textures') if sys.argv[1:] == ['pack'] else main(paths.CACHE + '/tex', sys.argv[1:])
