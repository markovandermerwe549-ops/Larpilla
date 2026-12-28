"""Every sound in LARPILLA, synthesised: struck objects as banks of ringing modes, air as shaped noise, tunes as plucked string."""
from . import paths
import os, sys, numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, sosfiltfilt, fftconvolve
SR = 48000; ONE = paths.ASSETS + '/Audio/Resources/Audio'; LOOP = paths.ASSETS + '/Audio/Loops'
R = np.random.default_rng(7)
def t(s): return np.arange(int(s * SR)) / SR
def noise(s): return R.standard_normal(int(s * SR))
def bp(x, lo, hi, o=2): return sosfilt(butter(o, [max(lo, 15) / (SR / 2), min(hi, SR * .49) / (SR / 2)], 'band', output='sos'), x)
def lp(x, f, o=2): return sosfilt(butter(o, min(f, SR * .49) / (SR / 2), output='sos'), x)
def hp(x, f, o=2): return sosfilt(butter(o, f / (SR / 2), 'high', output='sos'), x)
def env(n, a, d): q = np.arange(n) / SR; return np.minimum(1, q / max(a, 1e-4)) * np.exp(-q / d)
def modes(s, F, D, A, jit=.03, soft=.0008):
    q = t(s); x = np.zeros(len(q))
    for f, d, a in zip(F, D, A): x += a * R.uniform(.7, 1.2) * np.sin(2 * np.pi * f * (1 + R.normal(0, jit)) * q + R.uniform(0, 6.28)) * np.exp(-q / (d * R.uniform(.85, 1.15)))
    return x * np.minimum(1, q / soft)
def mix(*xs, s=None):
    n = max(len(x) for x in xs) if s is None else int(s * SR); y = np.zeros(n)
    for x in xs: m = min(n, len(x)); y[:m] += x[:m]
    return y
def at(x, when): return np.r_[np.zeros(int(when * SR)), x]
def grains(s, rate, dur, lo, hi, shape=None):
    """Many tiny bursts: gravel, leaves, snow, crackle."""
    n = int(s * SR); y = np.zeros(n); k = R.poisson(rate * s)
    for i in range(k):
        p = R.random(); a = (shape(p) if shape else 1.) * R.uniform(.2, 1) ** 2; g = noise(dur * R.uniform(.5, 1.6)); g = bp(g, lo * R.uniform(.8, 1.2), hi * R.uniform(.8, 1.2), 1) * env(len(g), .0004, dur * .35) * a; q = int(p * n); m = min(len(g), n - q); y[q:q + m] += g[:m]
    return y
def room(x, size=.25, wet=.2, bright=5000): n = int(size * 2.2 * SR); ir = R.standard_normal(n) * np.exp(-np.arange(n) / (size * SR * .33)); ir = lp(ir, bright); ir /= np.sqrt((ir ** 2).sum()) + 1e-9; w = fftconvolve(x, ir); return mix(x, w * wet)
def norm(x, peak=.89): x = x - x.mean(); return x / (np.abs(x).max() + 1e-9) * peak
def tail(x, floor=.0012, fade=.012):
    k = np.where(np.abs(x) > floor * np.abs(x).max())[0]; x = x[:min(len(x), k[-1] + int(.02 * SR))] if len(k) else x; f = min(len(x) // 2, int(fade * SR)); x = x.copy(); x[-f:] *= np.linspace(1, 0, f) ** 2; return x
def save(name, x, peak=.89): os.makedirs(ONE, exist_ok=True); sf.write(f'{ONE}/{name}.wav', norm(tail(x), peak).astype(np.float32), SR, subtype='PCM_16')
def many(name, fn, n=4, peak=.89): [save(f'{name}_{i + 1}', fn(), peak) for i in range(n)]
def loop(name, x, peak=.7, over=1.5):
    """Folds the end over the beginning with an equal-power fade, so the seam is inaudible."""
    x = np.atleast_2d(x.T).T; k = int(over * SR); a = np.sqrt(np.linspace(0, 1, k))[:, None]; y = x[:-k].copy(); y[:k] = x[:k] * a + x[-k:] * a[::-1]; y -= y.mean(0); y /= np.abs(y).max() + 1e-9; os.makedirs(LOOP, exist_ok=True); sf.write(f'{LOOP}/{name}.ogg', (y * peak).astype(np.float32), SR, format='OGG', subtype='VORBIS')
def wide(fn): return np.stack([fn(), fn()], 1)   # two independent takes make a stereo bed

# ---- hands meeting the world ----------------------------------------------------------------------------------------
def thump(f=95, d=.045, a=1.): q = t(.25); return a * np.sin(2 * np.pi * (f * q + f * .5 * .02 * (1 - np.exp(-q / .02)))) * np.exp(-q / d) * np.minimum(1, q / .001)
def tick(lo, hi, d=.004, a=1.): n = noise(.06); return a * bp(n, lo, hi) * env(len(n), .0002, d)
HIT = dict(
    wood=lambda: mix(thump(150, .035), modes(.25, [210, 340, 560, 910], [.045, .035, .025, .015], [1, .6, .35, .2]), tick(300, 1800, .010, .9), grains(.10, 90, .006, 900, 3500, lambda p: (1 - p) ** 2) * .5),
    plank=lambda: mix(thump(115, .05, .8), modes(.4, [196, 402, 655, 1080, 1640], [.10, .075, .05, .03, .02], [1, .8, .5, .35, .2]), tick(500, 4000, .006, .8)),
    metal=lambda: mix(thump(130, .03, .6), modes(1.3, [310, 612, 1043, 1688, 2570, 3710, 5230], [.35, .42, .30, .24, .16, .10, .07], [.7, .8, .7, .5, .4, .28, .18], .05), tick(1500, 9000, .003, .9)),
    tile=lambda: mix(thump(140, .025, .8), modes(.15, [1650, 2730, 4120, 6100], [.014, .011, .008, .005], [.6, .6, .4, .25]), tick(1500, 9000, .003, 1.1)),
    glass=lambda: mix(modes(1.0, [1870, 2960, 4430, 6350, 8900], [.24, .19, .13, .09, .05], [.8, .7, .5, .35, .2], .04), tick(3000, 12000, .002, .9), thump(160, .02, .4)),
    stone=lambda: mix(thump(125, .028), modes(.12, [420, 930, 1710, 2850], [.018, .014, .010, .006], [.7, .6, .4, .3]), tick(700, 5200, .007, 1.1), grains(.09, 120, .003, 2000, 7000, lambda p: (1 - p) ** 3) * .5),
    dirt=lambda: mix(thump(88, .05), lp(noise(.08), 700) * env(int(.08 * SR), .001, .02) * 1.4, grains(.14, 160, .004, 800, 3800, lambda p: (1 - p) ** 2) * .5),
    grass=lambda: mix(thump(82, .045, .8), grains(.22, 420, .007, 1800, 7500, lambda p: (1 - p) ** 1.5) * .9, lp(noise(.06), 600) * env(int(.06 * SR), .001, .016)),
    leaves=lambda: mix(thump(80, .03, .35), grains(.35, 520, .009, 2200, 9500, lambda p: np.sin(np.pi * min(1, p * 1.4 + .15)) ** 2)),
    carpet=lambda: mix(thump(78, .055), lp(noise(.12), 480) * env(int(.12 * SR), .002, .028) * 1.6, bp(noise(.1), 1500, 4500) * env(int(.1 * SR), .004, .02) * .12),
    cardboard=lambda: mix(modes(.3, [128, 236, 371, 560], [.06, .045, .035, .02], [1, .8, .5, .3], .06), tick(400, 2800, .012, .9), grains(.13, 110, .005, 1200, 5000, lambda p: (1 - p) ** 1.4) * .7),
    plastic=lambda: mix(thump(170, .02, .6), modes(.2, [540, 905, 1480, 2310], [.035, .028, .02, .012], [.9, .7, .5, .3]), tick(1200, 6500, .004, .8)),
    rubber=lambda: mix(thump(R.uniform(92, 110), .075, 1.2), modes(.2, [230, 395], [.045, .03], [.5, .25]), tick(300, 1500, .008, .5)),
    snow=lambda: mix(thump(75, .035, .5), grains(.17, 900, .004, 1100, 5200, lambda p: np.sin(np.pi * min(1, p + .12)) ** 1.2), lp(noise(.1), 900) * env(int(.1 * SR), .006, .03) * .8),
    ice=lambda: mix(modes(.5, [1240, 2190, 3480, 5120, 7300], [.07, .06, .045, .03, .02], [.7, .7, .5, .4, .25], .06), tick(1800, 11000, .003), thump(120, .02, .5), grains(.2, 50, .002, 4000, 12000, lambda p: (1 - p) ** 2) * .5),
    water=lambda: mix(bp(noise(.35), 500, 4200) * env(int(.35 * SR), .004, .07), *[at(bubble(), R.uniform(.01, .20)) * R.uniform(.3, .9) for _ in range(6)]),
    rope=lambda: mix(thump(110, .03, .7), creak(.22, 70, 900) * .7, tick(500, 2600, .008, .6)),
    lava=lambda: mix(thump(70, .08), hp(noise(.6), 2500) * env(int(.6 * SR), .01, .16) * .8, grains(.5, 120, .004, 2500, 9000, lambda p: (1 - p)) * .8))
def bubble(): d = R.uniform(.03, .09); q = t(d); f = R.uniform(350, 1100); return np.sin(2 * np.pi * (f * q + f * R.uniform(3, 9) * q * q)) * np.sin(np.pi * q / d) ** .5 * np.exp(-q / (d * .5))
def creak(s, rate, f):
    n = int(s * SR); y = np.zeros(n); p = 0.
    while p < s: q = int(p * SR); g = modes(.03, [f, f * 1.7, f * 2.6], [.006, .005, .003], [1, .6, .3], .08); m = min(len(g), n - q); y[q:q + m] += g[:m] * np.sin(np.pi * p / s); p += R.uniform(.7, 1.3) / rate
    return y

# ---- pitched things -------------------------------------------------------------------------------------------------
NOTE = lambda m: 440 * 2 ** ((m - 69) / 12)
def pluck(f, s=1.2, bright=.5, damp=.996):
    """Karplus-Strong: a burst of noise going round a loop the length of one period."""
    n = int(s * SR); p = SR / f; N = int(p); b = lp(R.standard_normal(N), 1500 + 9000 * bright, 1); y = np.zeros(n + N); y[:N] = b; fr = p - N
    for i in range(N, n, 1024): j = min(i + min(1024, N), n); 
    buf = b.copy(); out = np.empty(n); k = 0; prev = 0.
    period = N; blocks = n // period + 1; cur = b
    for i in range(blocks): seg = cur; a, e = i * period, min(n, (i + 1) * period); out[a:e] = seg[:e - a]; nxt = damp * (.5 * seg + .5 * np.r_[seg[-1], seg[:-1]]); cur = (1 - fr) * nxt + fr * np.r_[nxt[-1], nxt[:-1]]
    return out * np.minimum(1, np.arange(n) / 60) * np.r_[np.ones(n - 800), np.linspace(1, 0, 800)]
def horn(f, s, vib=5.2, a=.03):
    """A toy horn: buzzy, a little flat, played with conviction."""
    q = t(s); w = 1 + .006 * np.sin(2 * np.pi * vib * q) * np.clip((q - .15) * 5, 0, 1) - .03 * np.exp(-q / .03); ph = 2 * np.pi * np.cumsum(f * w) / SR; x = sum(np.sin(ph * k) * (k ** -1.1) * np.exp(-((k * f - 900) / 1500) ** 2 * .5) for k in range(1, 14)); return x * np.minimum(1, q / a) * np.clip((s - q) / .06, 0, 1)
def bell(f, s=.8, d=.25): return modes(s, [f, f * 2.76, f * 5.40, f * 8.93], [d, d * .55, d * .3, d * .15], [1, .5, .25, .12], .001, .0005)
def sweep(f0, f1, s, d=None, shape=1.): q = t(s); f = f0 * (f1 / f0) ** ((q / s) ** shape); return np.sin(2 * np.pi * np.cumsum(f) / SR) * (np.exp(-q / d) if d else np.sin(np.pi * np.clip(q / s, 0, 1)) ** .5)
def whoosh(s, lo, hi, peak=.4):
    n = int(s * SR); x = noise(s); q = np.arange(n) / n; e = np.where(q < peak, (q / peak) ** 1.5, ((1 - q) / (1 - peak)) ** 1.8); y = np.zeros(n); B = 24
    for i in range(B): a, b = i * n // B, (i + 1) * n // B; f = lo * (hi / lo) ** np.sin(np.pi * (i + .5) / B); w = np.hanning(2 * (b - a)); s0 = max(0, a - (b - a) // 2); s1 = min(n, s0 + 2 * (b - a)); y[s0:s1] += bp(x[s0:s1], f * .6, f * 1.6, 1) * w[:s1 - s0]
    return y * e
def slap(): return mix(tick(600, 5000, .008, 1.2), thump(170, .03, .9), bp(noise(.05), 1200, 3000) * env(int(.05 * SR), .0005, .012))

def oneshots():
    for k, f in HIT.items(): many('hit_' + k, f, 5 if k in ('wood', 'plank', 'stone', 'grass', 'dirt', 'metal') else 4)
    many('body_thud', lambda: mix(thump(62, .09, 1.3), lp(noise(.2), 380) * env(int(.2 * SR), .002, .05) * 1.6, HIT['carpet']() * .4), 3)
    many('key', lambda: mix(modes(.09, [1900, 3100, 4700], [.006, .005, .003], [.5, .5, .3], .06), tick(1200, 8000, .0025), thump(210, .012, .5), at(tick(1500, 7000, .002, .45), R.uniform(.045, .06))), 5, .6)
    many('click', lambda: mix(modes(.08, [720, 1350, 2400], [.012, .009, .006], [.8, .6, .3], .04), tick(900, 6000, .003, .8), thump(180, .015, .5)), 3, .6)
    q = t(.14); save('beep', lp(np.sign(np.sin(2 * np.pi * 880 * q)) * np.minimum(1, q / .004) * np.clip((.14 - q) / .01, 0, 1), 3400), .4)
    save('denied', lp(mix(np.sign(np.sin(2 * np.pi * 155 * t(.13))) * env(int(.13 * SR), .003, .12), at(np.sign(np.sin(2 * np.pi * 116 * t(.2))) * env(int(.2 * SR), .003, .10), .13)), 1300), .5)
    many('cloth', lambda: grains(.32, 700, .010, 900, 5200, lambda p: np.sin(np.pi * p) ** 1.5) + whoosh(.32, 500, 1800) * .5, 3, .6); many('grab', lambda: mix(HIT['carpet']() * .7, tick(500, 2600, .008, .5)), 3, .6); save('pop', mix(sweep(260, 900, .06, .03), tick(800, 5000, .002, .3)), .7)
    save('menu_open', mix(HIT['cardboard']() * .5, at(bell(NOTE(76), .5, .10) * .6, .03), at(bell(NOTE(83), .6, .13) * .6, .09)), .55); save('menu_close', mix(HIT['cardboard']() * .5, at(bell(NOTE(83), .5, .08) * .5, .02), at(bell(NOTE(76), .6, .12) * .6, .08)), .55)
    save('notify', mix(bell(NOTE(79), .8, .2), at(bell(NOTE(84), 1., .28), .11)), .6)
    fan = lambda notes: mix(*[at(horn(NOTE(m), d) * v + 0, w) for m, w, d, v in notes]); drum = lambda ws: mix(*[at(HIT['cardboard']() * 1.2 + mix(thump(90, .07), s=len(HIT['cardboard']()) / SR * 0 + .3)[:0].sum(), w) for w in ws])
    save('round_start', room(mix(fan([(67, 0, .14, 1), (67, .16, .14, 1), (72, .32, .16, 1), (76, .50, .55, 1.1), (72, .50, .55, .7)]), drum([0, .16, .32, .50, .74]) * .9), .35, .25)); save('win', room(mix(fan([(67, 0, .16, 1), (72, .17, .16, 1), (76, .34, .16, 1), (79, .51, .34, 1.1), (76, .87, .15, 1), (79, 1.03, .9, 1.15), (72, 1.03, .9, .8), (76, 1.03, .9, .7)]), drum([0, .17, .34, .51, .87, 1.03, 1.2, 1.37]) * .8, *[at(bell(NOTE(m), .8, .2) * .35, 1.05 + i * .06) for i, m in enumerate((84, 88, 91, 96, 100))]), .4, .28)); save('round_end', room(mix(fan([(72, 0, .22, 1), (69, .24, .22, 1), (65, .48, .8, 1.05), (60, .48, .8, .7)]), drum([0, .24, .48]) * .9), .35, .25))
    save('tag', mix(slap(), at(bell(NOTE(79), .5, .10) * .6, .02), at(bell(NOTE(86), .7, .16) * .6, .07)), .8); save('tagged', mix(slap() * 1.2, at(horn(NOTE(55), .2) * .8, .06), at(horn(NOTE(51), .5) * .9, .24)), .8)
    save('metal_bar', room(mix(HIT['metal'](), at(HIT['metal']() * .7, .09), thump(80, .08)), .5, .35))
    save('boing', mix(np.sin(2 * np.pi * np.cumsum(150 * (1 + 1.1 * np.exp(-t(.6) / .10)) * (1 + .10 * np.sin(2 * np.pi * 19 * t(.6)))) / SR) * np.exp(-t(.6) / .16), HIT['rubber']() * .7), .85); save('launch', mix(thump(60, .14, 1.4), whoosh(.75, 300, 2600, .18) * 1.2, sweep(120, 760, .4, .2) * .4), .9); save('zip_on', mix(HIT['metal']() * .7, tick(1500, 9000, .003), at(sweep(500, 2100, .35, .2) * .25, .02)), .8)
    many('splash', lambda: mix(bp(noise(1.1), 300, 5000) * env(int(1.1 * SR), .006, .20), lp(noise(.5), 300) * env(int(.5 * SR), .004, .08) * 2, *[at(bubble(), R.uniform(.05, .7)) * R.uniform(.2, .7) for _ in range(22)]), 3); save('swish', grains(.35, 1300, .006, 2500, 9000, lambda p: np.sin(np.pi * min(1, p * 1.6)) ** 2), .8)
    save('treasure', room(mix(*[at(bell(NOTE(m), 1.6, .42) * .8, i * .085) for i, m in enumerate((72, 76, 79, 83, 84, 88, 91, 96))], *[at(bell(NOTE(m), 1., .15) * .15, .7 + R.uniform(0, .8)) for m in R.integers(88, 108, 14)]), .6, .35), .8); q = t(.42); ph = 2 * np.pi * NOTE(72) * q; save('arcade_note', lp((np.sign(np.sin(ph)) * .6 + np.sign(np.sin(ph * 2 + .3)) * .25) * np.minimum(1, q / .002) * np.exp(-q / .16), 6500), .6)
    many('logo_tap', lambda: mix(HIT['cardboard'](), thump(105, .05, .8)), 4, .8); save('logo_final', room(mix(HIT['cardboard']() * 1.2, thump(64, .16, 1.4), *[at(bell(NOTE(m), 1.6, .4) * .45, .04 + i * .03) for i, m in enumerate((60, 67, 72, 76, 84))], at(horn(NOTE(72), .7) * .3, .05)), .6, .3), .9)

# ---- beds -----------------------------------------------------------------------------------------------------------
def slow(s, rate, lo=0., hi=1.):
    """A wandering control signal."""
    k = int(s * rate) + 4; return np.interp(np.arange(int(s * SR)) / SR * rate, np.arange(k), np.convolve(R.random(k), [.25, .5, .25], 'same')) * (hi - lo) + lo
def windy(s, lo, hi, gust=.25, floor=.25): x = noise(s); return (bp(x, lo, hi, 1) * slow(s, gust, floor, 1.) + bp(x, hi * .8, hi * 2.2, 1) * slow(s, gust * 1.7, 0, .55) ** 2)
def bird(kind):
    if kind == 0: return mix(*[at(sweep(R.uniform(3000, 3600), R.uniform(4200, 5200), .07) * .8, i * .11) for i in range(R.integers(2, 5))])
    if kind == 1: f = R.uniform(2200, 2700); q = t(.5); return np.sin(2 * np.pi * np.cumsum(f * (1 + .09 * np.sin(2 * np.pi * 22 * q))) / SR) * np.sin(np.pi * q / .5) ** 2
    if kind == 2: return mix(*[at(sweep(R.uniform(1500, 1700), R.uniform(1150, 1300), .16) * v, w) for w, v in ((0, 1), (.24, .8))])
    f = R.uniform(700, 820); return mix(*[at(np.sin(2 * np.pi * f * t(.22)) * np.sin(np.pi * t(.22) / .22), i * .38) * .7 for i in range(2)])
def scatter(s, per_s, make, lo=.1, hi=.6, wet=.5, size=1.2):
    y = np.zeros((int(s * SR), 2))
    for _ in range(R.poisson(per_s * s)): g = room(make(), size, wet) * R.uniform(lo, hi); p = R.integers(0, len(y)); m = min(len(g), len(y) - p); w = R.random(); y[p:p + m, 0] += g[:m] * np.sqrt(1 - w); y[p:p + m, 1] += g[:m] * np.sqrt(w)
    return y
def drip(): f = R.uniform(900, 2400); return mix(modes(.25, [f, f * 1.9], [.05, .03], [1, .4], .01), at(sweep(f * .6, f * 1.5, .05, .03) * .7, .012))
def loops():
    S = 26.
    loop('forest', wide(lambda: windy(S, 350, 1400, .22) * .5 + bp(noise(S), 2500, 7000, 1) * slow(S, .5, .05, .5) ** 2 * .35) + scatter(S, .75, lambda: bird(R.integers(0, 4)), .05, .32, .8, 1.4), .55); loop('waterfall', wide(lambda: bp(noise(14), 220, 5200, 1) + lp(noise(14), 260) * 1.6 + hp(noise(14), 4500) * .22), .6); loop('wind', wide(lambda: windy(S, 220, 760, .3, .15) + bp(noise(S), 900, 1300, 2) * slow(S, .4, 0, 1) ** 4 * .8), .6)
    loop('mountain', wide(lambda: windy(S, 160, 620, .2, .3) + grains(S, 60, .003, 4000, 9000) * .10), .5); loop('cave', wide(lambda: lp(noise(S), 130, 2) * 2.2 * slow(S, .15, .5, 1) + bp(noise(S), 250, 500, 2) * slow(S, .2, 0, .4)) + scatter(S, .85, drip, .06, .4, 1.4, 2.6) * 1.1, .55); q = t(S); pad = lambda: sum(np.sin(2 * np.pi * f * (1 + R.normal(0, .001)) * q + R.uniform(0, 6)) * slow(S, .16, 0, 1) for f in (110, 164.8, 220, 329.6, 440, 493.9)); loop('echo', wide(lambda: pad() * .3 + lp(noise(S), 200) * .5) + scatter(S, .3, lambda: bell(R.choice([880, 987.8, 1318.5, 1760]), 2., .6), .1, .35, 1.8, 3.), .45)
    hum = lambda s, f0: (lambda q: sum(np.sin(2 * np.pi * f0 * k * q + R.uniform(0, 6)) * a for k, a in ((1, .5), (2, 1.), (3, .25), (4, .55), (6, .3), (8, .2), (10, .12), (14, .06))))(t(s)); loop('backrooms', wide(lambda: hum(S, 60) * (1 + .06 * slow(S, 1.5, -1, 1)) * .35 + bp(noise(S), 3000, 6500, 1) * .10 + lp(noise(S), 160) * .8) + scatter(S, .05, lambda: mix(HIT['plank'](), at(HIT['carpet'](), .5)), .1, .25, 1.6, 2.4), .42); loop('hangar', wide(lambda: lp(noise(S), 210, 2) * 2 + hum(S, 47) * .12 + bp(noise(S), 500, 1500, 1) * .16 * slow(S, .3, .5, 1)) + scatter(S, .07, HIT['metal'], .04, .16, 1.8, 3.), .42)
    def siren(): q = t(5.); f = 620 + 170 * np.sin(2 * np.pi * .28 * q); return lp(np.sin(2 * np.pi * np.cumsum(f) / SR), 1100) * np.sin(np.pi * q / 5.) ** 2
    loop('city', wide(lambda: lp(noise(S), 170, 2) * 2.2 * slow(S, .25, .5, 1) + windy(S, 300, 900, .2, .2) * .22 + bp(noise(S), 3500, 9000, 1) * .13 + hum(S, 60) * .05) + scatter(S, .16, lambda: whoosh(R.uniform(1.6, 3.), 180, 620, .5) * 2., .3, .9, .6, 1.) + scatter(S, .03, siren, .05, .10, 2., 3.) + scatter(S, .05, lambda: mix(horn(R.uniform(300, 420), .25), at(horn(R.uniform(300, 420), .4), .35)), .03, .08, 1.8, 2.6), .5); loop('rain', wide(lambda: hp(noise(12), 1500) * .5 + grains(12, 700, .003, 2500, 9500) * 1.2), .4)
    loop('fire', wide(lambda: lp(noise(14), 420) * slow(14, 7, .3, 1) * 1.2 + grains(14, 26, .004, 1200, 7500) * 2.2 + bp(noise(14), 700, 2200, 1) * slow(14, 4, 0, .4)), .55)
    loop('slide', bp(noise(6), 900, 5200, 1) * slow(6, 14, .55, 1) + bp(noise(6), 250, 600) * .7, .6, .6); loop('rush', windy(9, 300, 1100, .9, .5), .6, .8); q = t(6.); loop('motor', (np.sign(np.sin(2 * np.pi * 38 * q)) * .25 + hum(6., 50) * .3 + bp(noise(6), 700, 2600, 1) * (.35 + .3 * (np.sin(2 * np.pi * 11 * q) > .3))), .5, .4); loop('computer', hum(8., 60) * .12 + bp(noise(8), 250, 900, 1) * .35 + np.sin(2 * np.pi * 7800 * t(8.)) * .01, .3, .6); loop('zip', bp(noise(5), 1200, 4800, 1) * (.6 + .4 * np.sin(2 * np.pi * 42 * t(5.))) + np.sin(2 * np.pi * np.cumsum(620 * (1 + .01 * slow(5, 8, -1, 1))) / SR) * .15, .5, .4)
def tune():
    """Den radio: a banjo that has lost a string, a cardboard kit and a toy horn that knows one tune."""
    bpm = 96; b = 60 / bpm; bars = 16; n = int(bars * 4 * b * SR); y = np.zeros((n + SR * 3, 2)); ch = [(48, (60, 64, 67, 72)), (45, (57, 60, 64, 69)), (41, (53, 57, 60, 65)), (43, (55, 59, 62, 67))]; put = lambda x, w, pan=.5, g=1.: (lambda p: (y[p:p + len(x), 0].__iadd__(x[:len(y) - p] * g * np.sqrt(1 - pan)), y[p:p + len(x), 1].__iadd__(x[:len(y) - p] * g * np.sqrt(pan))))(max(0, int(w * SR))); roll = (0, 2, 1, 3, 2, 1, 3, 2); mel = [(0, 76, 1.5), (1.5, 74, .5), (2, 72, 1), (3, 67, 1), (4, 69, 1.5), (5.5, 72, .5), (6, 69, 2), (8, 72, 1), (9, 74, 1), (10, 77, 1.5), (11.5, 76, .5), (12, 74, 3)]
    for bar in range(bars):
        bass, c = ch[bar % 4]; w = bar * 4 * b
        for i, r in enumerate(roll): put(pluck(NOTE(c[r] + (12 if (bar % 8 == 7 and i > 5) else 0)), .8, .55, .990), w + (i * .5 + (.04 if i % 2 else 0)) * b + R.normal(0, .004), .35 + .1 * (i % 3), R.uniform(.75, 1.) * (1.15 if i % 4 == 0 else .85))
        [put(pluck(NOTE(bass + o), 1.4, .15, .995), w + k * b, .5, 1.1) for k, o in ((0, 0), (2, 7 if bar % 2 else 0))]; [put(mix(thump(70, .09, 1.2), HIT['cardboard']() * .35), w + k * b, .5, .75) for k in (0, 2)]; [put(mix(HIT['cardboard'](), bp(noise(.09), 1500, 6000) * env(int(.09 * SR), .001, .025) * .7), w + k * b, .55, .42) for k in (1, 3)]; [put(tick(5000, 14000, .006), w + (k * .5 + (.04 if k % 2 else 0)) * b, .7, .16) for k in range(8)]
        if bar % 8 >= 4: [put(horn(NOTE(m - 12), d * b * .95, 5.5, .04), w + (o - (bar % 4) * 4) * b, .42, .30) for o, m, d in mel if (bar % 4) * 4 <= o < (bar % 4) * 4 + 4]
    y[:SR * 3] += y[n:n + SR * 3]; y = y[:n]; y = np.stack([hp(lp(y[:, i], 5200), 120) for i in (0, 1)], 1); y = np.tanh(y / np.abs(y).max() * 1.8); sf.write(f'{LOOP}/den_radio.ogg', (y / np.abs(y).max() * .75).astype(np.float32), SR, format='OGG', subtype='VORBIS')
# ---- the Grid -------------------------------------------------------------------------------------------------------
def clack(f=1900, body=190, a=1.): return a * mix(modes(.14, [f, f * 1.62, f * 2.51, f * 3.4], [.016, .011, .007, .004], [.8, .6, .4, .25], .05), tick(1400, 9000, .003, 1.1), thump(body, .016, .8))
def scrape(s, lo=1800, hi=7000): return grains(s, 1500, .003, lo, hi, lambda p: np.sin(np.pi * p) ** .6) * .5
def grid():
    def shot(): n = noise(.5); x = mix(hp(n, 900) * env(len(n), .0001, .011) * 1.7, bp(noise(.5), 180, 1500, 1) * env(int(.5 * SR), .0004, .045) * 2.4, thump(R.uniform(66, 76), .085, 2.6), at(clack(1500, 160, .35), .045)); return room(np.tanh(x * 1.5), .55, .42, 4200)
    many('gun_shot', shot, 4, .95); save('gun_empty', mix(clack(2300, 260, .8), at(tick(2500, 9000, .002, .3), .03)), .5); save('gun_rack', mix(clack(1700, 170, .8), at(scrape(.09), .02), at(clack(1500, 140, 1.2), .13)), .75)
    save('gun_reload', mix(clack(2600, 300, .4), at(scrape(.16, 900, 4200), .04), at(thump(95, .05, .5), .30), at(scrape(.14, 900, 4600) * .8, .72), at(clack(1150, 120, 1.3), .88), at(scrape(.05), 1.04), at(clack(1500, 140, 1.25), 1.10)), .8)
    many('shell', lambda: mix(*[at(modes(.22, [4100, 6300, 9100], [.05, .035, .02], [1, .7, .4], .06) * v, w + R.uniform(0, .02)) for w, v in ((0, 1), (.11, .55), (.19, .3))]), 4, .45); many('bullet_hit', lambda: mix(tick(1200, 9000, .005, 1.2), sweep(R.uniform(2100, 2900), R.uniform(500, 800), .12, .035) * .5, HIT['stone']() * .5), 4, .7)
    save('hit_mark', mix(tick(2500, 9000, .002, .5), bell(NOTE(93), .22, .035), at(bell(NOTE(93), .2, .03) * .4, .03)), .6); save('hit_head', mix(tick(2500, 9000, .002, .5), bell(NOTE(91), .4, .07), at(bell(NOTE(98), .55, .11), .05)), .7); save('hurt', mix(thump(78, .08, 1.5), lp(noise(.2), 700) * env(int(.2 * SR), .001, .04) * 1.4, sweep(430, 170, .20, .08) * .5), .85)
    many('down', lambda: room(mix(whoosh(.42, 180, 2600, .12) * 1.3, thump(66, .12, 1.7), grains(.45, 500, .010, 700, 4500, lambda p: (1 - p) ** 1.5) * 1.1, sweep(240, 820, .07, .04) * .5), .3, .25), 2); many('target_hit', lambda: mix(HIT['cardboard']() * 1.2, thump(130, .04, .9), at(bell(NOTE(88), .6, .12) * .5, .01)), 2, .85)
    save('grid_in', room(mix(whoosh(.9, 160, 3200, .75) * .9, sweep(90, 720, .8) * .35, *[at(bell(NOTE(m), 1.1, .22) * .5, .28 + i * .075) for i, m in enumerate((57, 64, 69, 76, 81, 88))]), .7, .4), .8); save('grid_out', room(mix(whoosh(.7, 2600, 200, .3) * .8, *[at(bell(NOTE(m), .9, .18) * .5, i * .07) for i, m in enumerate((88, 81, 76, 69, 64))]), .6, .35), .7)
    save('on_fire', room(mix(whoosh(.8, 200, 2400, .3) * 1.4, grains(.9, 60, .004, 1200, 7500) * 1.6, *[at(horn(NOTE(m), d) * .9, w) for m, w, d in ((69, .05, .10), (72, .16, .10), (76, .27, .45), (69, .27, .45))]), .4, .25), .85)
def synth():
    """The Grid at night: four chords, a pulsing bass, and an arpeggio that chases its own echo."""
    bpm = 104; b = 60 / bpm; bars = 16; n = int(bars * 4 * b * SR); y = np.zeros((n + SR * 4, 2)); chords = ((45, (57, 60, 64, 69)), (41, (57, 60, 65, 69)), (48, (55, 60, 64, 67)), (43, (55, 59, 62, 67))); saw = lambda f, s: (lambda q: sum(np.sin(2 * np.pi * f * k * q + R.uniform(0, 6)) / k for k in range(1, 24) if f * k < 9000))(t(s))
    def put(x, w, pan=.5, g=1.): p = int(w * SR); m = min(len(x), len(y) - p); y[p:p + m, 0] += x[:m] * g * np.sqrt(1 - pan); y[p:p + m, 1] += x[:m] * g * np.sqrt(pan)
    duck = lambda s, a=.75: 1 - a * np.exp(-(t(s) % b) / .10)
    for bar in range(bars):
        root_, ch = chords[(bar // 2) % 4]; w = bar * 4 * b
        if bar % 2 == 0:
            s = 8 * b
            for pan in (.2, .8): x = lp(sum(saw(NOTE(m) * (1 + R.normal(0, .0022)), s) for m in ch), 760, 3) * np.minimum(1, t(s) / .5) * np.minimum(1, (s - t(s)) / .25) * duck(s); put(x, w, pan, .055)
        for i in range(8): o = lp(saw(NOTE(root_ - (0 if i % 4 != 3 else -12)), b * .46), 420 + 260 * (i % 2), 3) * env(int(b * .46 * SR), .004, .16); put(o, w + i * b / 2, .5, .34 if i % 2 else .22)
        for i in range(4): put(thump(52, .10, 1.), w + i * b, .5, .60); put(hp(noise(.05), 7000) * env(int(.05 * SR), .0005, .012), w + (i + .5) * b, .6, .05)
        for i in (1, 3): put(room(bp(noise(.16), 900, 6000) * env(int(.16 * SR), .001, .045), .5, .5), w + i * b, .5, .10)
        if bar >= 4:
            for i in range(16):
                m = ch[(0, 2, 1, 3, 2, 3, 1, 2)[i % 8]] + 12 * (1 + (i % 8 == 3)); x = lp(saw(NOTE(m), .22), 1500 + 1500 * abs(np.sin((bar * 16 + i) / 40 * np.pi)), 2) * env(int(.22 * SR), .002, .07)
                for e in range(4): put(x, w + (i * .25 + e * .75) * b, (.3, .7, .2, .8)[e], .085 * .45 ** e)
    y[:SR * 4] += y[n:n + SR * 4]; y = y[:n]; y = np.stack([hp(y[:, i], 38) for i in (0, 1)], 1); y = np.tanh(y / np.abs(y).max() * 1.6); os.makedirs(LOOP, exist_ok=True); sf.write(f'{LOOP}/grid.ogg', (y / np.abs(y).max() * .72).astype(np.float32), SR, format='OGG', subtype='VORBIS')
def fishing():
    """Tackle, water and money."""
    click = lambda f=2600, a=1.: a * mix(modes(.05, [f, f * 1.7, f * 2.6], [.006, .004, .002], [.8, .5, .3], .06), tick(2500, 11000, .0015, .6)); rattle = lambda s, r, f=2400: mix(*[at(click(f * R.uniform(.9, 1.1), R.uniform(.5, 1)), i / r + R.uniform(0, .003)) for i in range(int(s * r))])
    many('reel_click', lambda: mix(click(2900, .9), thump(260, .008, .25)), 4, .5); q = t(1.6); drag = mix(*[at(click(3400 * R.uniform(.95, 1.05), R.uniform(.7, 1)), i / 46) for i in range(int(1.6 * 46))], s=1.6); k = int(.2 * SR); y = drag[:-k].copy(); y[:k] += drag[-k:] * np.linspace(1, 0, k); sf.write(f'{ONE}/reel_drag.wav', norm(y, .5).astype(np.float32), SR, subtype='PCM_16')
    whip = lambda s, lo, hi: whoosh(s, lo, hi, .35) * 1.2; save('cast', mix(whip(.34, 500, 5200), at(whip(.5, 1800, 7000) * .35, .10), at(rattle(.55, 60, 3600) * .22, .14)), .8); save('cast_soft', mix(whip(.30, 400, 2600) * .7, at(rattle(.18, 40, 3000) * .3, .06)), .55)
    save('rod_out', mix(whoosh(.26, 300, 2600, .5) * .9, at(click(900, .8), .20), at(thump(180, .03, .5), .20)), .65); save('rod_in', mix(whoosh(.22, 2400, 300, .4) * .8, at(thump(140, .04, .7), .16), at(click(700, .5), .17)), .6); save('equip', mix(click(1100, .8), at(click(1700, .9), .07), at(bell(NOTE(84), .3, .06) * .5, .08)), .6)
    many('plop', lambda: mix(sweep(R.uniform(300, 380), R.uniform(900, 1200), .07, .05) * 1.1, at(bubble(), .03) * .6, bp(noise(.12), 800, 4500) * env(int(.12 * SR), .002, .025) * .4), 3, .7); many('splash_small', lambda: mix(bp(noise(.5), 500, 5200) * env(int(.5 * SR), .004, .10), thump(110, .05, .6), *[at(bubble(), R.uniform(.02, .32)) * R.uniform(.3, .9) for _ in range(9)]), 3, .8)
    many('nibble', lambda: mix(sweep(420, 760, .05, .03), at(sweep(500, 900, .05, .03) * .7, .11), at(bubble(), .06) * .5), 2, .6); save('bite', mix(bp(noise(.4), 300, 4200) * env(int(.4 * SR), .003, .09) * 1.3, thump(82, .10, 1.4), at(bell(NOTE(81), .5, .09), .02), at(bell(NOTE(88), .6, .10), .11), *[at(bubble(), R.uniform(.05, .4)) for _ in range(7)]), .9)
    save('strike', mix(whip(.24, 900, 6400), at(pluck(196, .6, .8, .99) * .8, .10), at(tick(900, 7000, .008, .8), .10)), .8); many('line_creak', lambda: creak(.35, R.uniform(60, 95), R.uniform(700, 1100)), 3, .45); save('line_snap', mix(tick(1200, 12000, .006, 1.6), pluck(740, .5, 1., .985), at(whip(.4, 2600, 9000) * .8, .02), thump(150, .03, .6)), .9)
    save('bob_ground', mix(HIT['plastic']() * .8, at(HIT['plastic']() * .4, .13)), .6); many('fish_slap', lambda: mix(slap() * .8, bp(noise(.10), 700, 3200) * env(int(.10 * SR), .002, .022) * 1.2, thump(R.uniform(105, 140), .03, .8)), 4, .7)
    tune_ = lambda ms, gap, g=.6: mix(*[at(mix(pluck(NOTE(m), .9, .6), bell(NOTE(m + 12), .7, .10) * .35) * g, i * gap) for i, m in enumerate(ms)]); save('catch', room(tune_((67, 72, 76, 79), .085), .4, .25), .8); save('catch_big', room(mix(tune_((60, 64, 67, 72, 76, 79, 84), .075), *[at(horn(NOTE(m), .9) * .45, .55) for m in (60, 67, 72, 76)], at(whoosh(1.1, 300, 6000, .5) * .3, .3)), .8, .35), .9); save('catch_junk', room(mix(*[at(horn(NOTE(m), .22) * .7, i * .20) for i, m in enumerate((58, 57, 56, 52))]), .3, .2), .7); save('lost', room(mix(*[at(pluck(NOTE(m), .7, .4) * .8, i * .13) for i, m in enumerate((64, 60, 55))]), .3, .2), .6)
    save('box_in', mix(thump(120, .05, .8), HIT['plastic']() * .7, at(slap() * .4, .03), at(thump(95, .05, .7), .17), at(HIT['plastic']() * .8, .17)), .7); save('box_out', mix(HIT['plastic']() * .8, at(whoosh(.2, 400, 2400, .4) * .5, .05), at(slap() * .5, .12)), .65); save('scale', mix(HIT['metal']() * .35, at(creak(.4, 18, 800) * .5, .02), at(modes(.8, [420, 980], [.3, .2], [.5, .3]) * .3, .02)), .6)
    ching = lambda f, d=.18: modes(.9, [f, f * 1.51, f * 2.42, f * 3.37], [d, d * .8, d * .5, d * .3], [1, .7, .5, .3], .01, .0004); many('coin', lambda: mix(ching(R.uniform(2300, 2700), .09), tick(3000, 12000, .001, .5)), 4, .5); save('register', mix(click(900, .9), at(click(1300, .8), .06), at(ching(2093, .30), .13), at(ching(2637, .34) * .8, .15), *[at(ching(R.uniform(2300, 3400), .06) * .3, .20 + i * .035) for i in range(6)]), .8); save('no', mix(horn(NOTE(50), .11) * .8, at(horn(NOTE(46), .20) * .8, .13)), .55)
    save('level_up', room(mix(*[at(bell(NOTE(m), 1.2, .22) * .6, i * .09) for i, m in enumerate((72, 76, 79, 84, 88))], *[at(horn(NOTE(m), .7) * .4, .42) for m in (60, 64, 67, 72)]), .7, .35), .85); save('achievement', room(mix(*[at(bell(NOTE(m), 1., .18) * .6, i * .10) for i, m in enumerate((79, 83, 86, 91))]), .6, .35), .75)
    s = 26
    def sea():
        y = bp(noise(s), 90, 700, 1) * .22
        for w in np.arange(0, s - 5.6, 3.1): w = w + R.uniform(0, .9); q = t(5.6); x = bp(noise(5.6), 200, R.uniform(1500, 3400), 1) * np.clip(q / R.uniform(1.4, 2.2), 0, 1) ** 2 * np.exp(-np.clip(q - 2., 0, None) / R.uniform(.8, 1.4)) * R.uniform(.6, 1.); i = int(w * SR); m = min(len(x), len(y) - i); y[i:i + m] += x[:m]
        return y
    loop('waves', wide(sea), .7, 3.)
    def night():
        y = windy(24, 150, 700, .2, .2) * .10
        for v in range(5):
            f, a, w = R.uniform(3600, 5200), R.uniform(.12, .5), R.uniform(0, 1.)
            while w < 23.4:
                x = mix(*[at(np.sin(2 * np.pi * f * t(.016)) * np.sin(np.pi * t(.016) / .016), i * .024) for i in range(3)]) * a; i = int(w * SR); y[i:i + len(x)] += x[:len(y) - i]; w += R.uniform(.30, .46) if R.random() < .93 else R.uniform(1.5, 4)
        return y
    loop('crickets', wide(night), .55, 2.)
    many('slap', lambda: room(slap() * 1.1, .15, .15), 3, .8)
    many('hit_sand', lambda: mix(thump(72, .04, .7), grains(.20, 1300, .003, 1600, 8000, lambda p: (1 - p) ** 1.6) * .9, lp(noise(.09), 800) * env(int(.09 * SR), .002, .022)), 4); many('hit_mud', lambda: mix(thump(66, .06, 1.1), bp(noise(.22), 180, 1100) * env(int(.22 * SR), .006, .05) * 1.4, at(sweep(R.uniform(240, 320), R.uniform(520, 760), .06, .04) * .5, .05), *[at(bubble(), R.uniform(.03, .16)) * .35 for _ in range(4)]), 4)
def yard():
    """The training yard: a brass bell, pads, rings and two little fanfares."""
    f = NOTE(72); save('bell', room(mix(modes(2.4, [f * .5, f, f * 1.19, f * 1.5, f * 2.0, f * 2.74, f * 3.76, f * 5.1], [.75, .85, .50, .38, .48, .24, .14, .07], [.22, 1., .30, .28, .75, .38, .22, .12], .002, .0004), tick(2200, 11000, .002, .5), modes(.05, [1700, 2900], [.006, .004], [.5, .3], .02)), .5, .16), .85)
    save('pad', mix(HIT['plastic']() * .5, at(bell(NOTE(72), .5, .10) * .6, .02), at(bell(NOTE(79), .7, .16) * .6, .10)), .6); q = t(.30); w = np.sin(2 * np.pi * np.cumsum(2350 + 130 * np.sign(np.sin(2 * np.pi * 34 * q))) / SR) * np.minimum(1, q / .008) * np.clip((.30 - q) / .05, 0, 1); save('run_go', mix(w * .5 + bp(noise(.30), 1900, 3000) * .25 * np.clip((.30 - q) / .05, 0, 1), at(slap() * .6, .0)), .6)
    save('ring', mix(whoosh(.32, 500, 4200, .3) * .8, at(bell(NOTE(84), .9, .20) * .7, .03), at(bell(NOTE(91), .8, .14) * .35, .06)), .65)
    save('run_done', room(mix(*[at(bell(NOTE(m), 1.1, .24) * .7, i * .10) for i, m in enumerate((72, 76, 79))], at(horn(NOTE(72), .35) * .35, .22)), .5, .3), .75); save('run_best', room(mix(*[at(bell(NOTE(m), 1.4, .30) * .6, i * .08) for i, m in enumerate((72, 76, 79, 84, 88, 91))], *[at(horn(NOTE(m), .30) * .5, w_) for m, w_ in ((67, .0), (72, .16), (76, .32))], *[at(horn(NOTE(m), .9) * .42, .50) for m in (60, 67, 72, 76, 79)], *[at(slap() * .5, w_) for w_ in (0, .16, .32, .5, .64)]), .7, .3), .9)
def square(f, s, duty=.5, d=None):
    """The voice of an old machine. f may be a list: its notes one after the other."""
    q = t(s); F = np.interp(q, np.linspace(0, s, len(f)), f) if np.ndim(f) else np.full(len(q), float(f)); x = np.where((np.cumsum(F) / SR) % 1 < duty, 1., -1.); return lp(x, 7000) * (np.exp(-q / d) if d else 1) * np.minimum(1, q / .002) * np.clip((s - q) / .008, 0, 1)
def piano(m, s=2.6):
    """A string struck by a felt hammer: slightly stretched overtones, the high ones gone first."""
    f = NOTE(m); q = t(s); x = np.zeros(len(q)); B = .00035 * 2 ** ((m - 60) / 12)
    for n in range(1, 14):
        fn = n * f * np.sqrt(1 + B * n * n)
        if fn > 12000: break
        d = 1.5 * 2 ** (-(m - 60) / 20) / (1 + .42 * (n - 1)); x += sum(np.sin(2 * np.pi * fn * (1 + e) * q + R.uniform(0, 6)) for e in (-.0004, .0005)) * .5 / n ** 1.15 * (.65 + .35 * np.cos(n * 1.9)) * (.7 * np.exp(-q / d) + .3 * np.exp(-q / (d * .22)))
    return mix(x * np.minimum(1, q / .0015) * np.clip((s - q) / .25, 0, 1), thump(150, .02, .25), tick(500, 3500, .006, .18))
def bar(m, s=1.1, d=.30): f = NOTE(m); return mix(modes(s, [f, f * 3.0, f * 6.0, f * 9.2], [d, d * .35, d * .16, d * .08], [1, .38, .16, .06], .001, .0004), tick(1500, 8000, .003, .30))
def tom(f, s=.45): q = t(s); return mix(np.sin(2 * np.pi * np.cumsum(f * (1 + .55 * np.exp(-q / .03))) / SR) * np.exp(-q / .13) * np.minimum(1, q / .001), tick(400, 3000, .012, .5))
def throat(f, forms, breath=.06, rough=0., tilt=1.15):
    """A small animal's voice: a buzz that follows the pitch curve f, shaped by a mouth. forms: (frequency, or curve), width, loudness."""
    n = len(f); ph = np.cumsum(f) / SR; x = np.zeros(n)
    for k in range(1, 22):
        a = np.where(f * k < 9000, k ** -tilt, 0.); x += a * np.sin(2 * np.pi * k * ph + k * .7)
    if rough: x *= 1 - rough * .5 * (1 + np.sign(np.sin(np.pi * ph)))   # every other pulse weaker: a growl
    x += noise(n / SR + .01)[:n] * breath * 6; y = np.zeros(n)
    for fr, w, g in forms:
        if np.ndim(fr) == 0: y += g * bp(x, fr / 2 ** (w / 2), fr * 2 ** (w / 2)); continue
        h = 1536; win = np.hanning(h * 2 + 1)[:-1]; pad = np.r_[np.zeros(h), x, np.zeros(h * 2)]; out = np.zeros(len(pad))   # a mouth that opens: short pieces, each with its own filter
        for i in range(0, n + h, h): c = fr[min(max(i - h // 2, 0), n - 1)]; out[i:i + 2 * h] += bp(pad[i:i + 2 * h], c / 2 ** (w / 2), c * 2 ** (w / 2)) * win[:len(pad[i:i + 2 * h])]
        y += g * out[h:h + n]
    return y
def glide(pts, s, wob=0., rate=6.): q = t(s); a = np.array(pts, float); f = np.exp(np.interp(q / s, a[:, 0], np.log(a[:, 1]))); return f * (1 + wob * np.sin(2 * np.pi * rate * q))
def swell(n, a, r): q = np.arange(n) / SR; T = n / SR; return np.minimum(1, q / a) * np.minimum(1, (T - q) / r)
def pets():
    """What fourteen pets have to say, three ways each, and the small noises they all make."""
    j = lambda a=.06: R.uniform(1 - a, 1 + a)
    def frog():
        def one(s, f0): q = t(s); p = (np.sin(2 * np.pi * 47 * j() * q) > -.1) * 1.; c = throat(glide([(0, f0), (1, f0 * 1.35)], s), [(950, .7, 1.), (2100, .6, .5)], .05); return c * lp(p, 420) * swell(len(c), .012, .03)
        return mix(one(.17, 150 * j()), at(one(.12, 205 * j()), .21))
    def cat(): s = R.uniform(.38, .55); f = glide([(0, 480 * j()), (.35, 760 * j()), (.7, 690), (1, 430)], s, .012, 7); m = np.interp(np.linspace(0, 1, len(f)), [0, .18, .45, 1], [420, 1050, 1150, 620]); return throat(f, [(m, .8, 1.), (m * 2.3, .5, .55), (3600, .5, .16)], .03) * swell(len(f), .05, .16)
    def dog():
        def yip(): s = R.uniform(.09, .13); f = glide([(0, 420 * j()), (.35, 820 * j()), (1, 380)], s); return throat(f, [(950, .9, 1.), (1900, .8, .6), (3300, .7, .25)], .14, .25) * swell(len(f), .006, .05)
        return mix(yip(), at(yip() * .9, R.uniform(.15, .20))) if R.uniform() < .7 else yip()
    def crab(): return mix(*[at(clack(R.uniform(2300, 3100), 420, R.uniform(.6, 1.)), i * R.uniform(.05, .08)) for i in range(R.integers(2, 5))], at(bubble() * .5, .20))
    def penguin(): s = R.uniform(.30, .42); f = glide([(0, 290 * j()), (.4, 380 * j()), (1, 300)], s); return throat(f, [(720, .6, 1.), (1550, .5, .8), (2900, .6, .3)], .05) * (.62 + .38 * np.sin(2 * np.pi * 27 * t(s))) * swell(len(f), .02, .07)
    def robot(): n = R.integers(3, 6); return lp(mix(*[at(square(NOTE(R.choice([72, 74, 76, 79, 81, 84, 88])), .075, .3, .06), i * .07) for i in range(n)], at(sweep(900, 2100, .10, .08) * .6, n * .07)), 6500)
    def dragon(): s = .42; f = glide([(0, 170 * j()), (.3, 340 * j()), (.7, 260), (1, 150)], s, .03, 19); g = throat(f, [(620, .9, 1.), (1400, .7, .6), (2800, .6, .25)], .16, .7) * swell(len(f), .03, .16); h = noise(.45); return mix(g, at(bp(h, 1800, 6500, 1) * env(len(h), .05, .12) * .35, .32))
    def mini():
        def oo(f0, s): f = glide([(0, f0 * .82), (.4, f0), (1, f0 * .78)], s); return throat(f, [(430, .8, 1.), (900, .6, .5), (2600, .5, .10)], .05) * swell(len(f), .03, .05)
        b = 330 * j(.1); return mix(oo(b, .13), at(oo(b * 1.12, .13), .17), at(oo(b * 1.34, .22), .34))
    def slime(): q = t(.30); return mix(np.sin(2 * np.pi * np.cumsum(150 * j(.1) + 330 * (q / .3) ** 2) / SR) * swell(len(q), .02, .06) * (.7 + .3 * np.sin(2 * np.pi * 21 * q)), *[at(bubble() * .45, R.uniform(.05, .25)) for _ in range(3)])
    def ghost(): s = R.uniform(.75, 1.0); f = glide([(0, 430 * j()), (.4, 640 * j()), (1, 400)], s, .03, 5.5); return room(throat(f, [(520, .8, 1.), (1100, .5, .25)], .10, 0., 2.2) * swell(len(f), .16, .35), .8, .5, 3500)
    def fish(): return mix(*[at(bubble(), i * R.uniform(.06, .11)) for i in range(4)])
    def hog(): x = mix(*[at(bp(noise(.05), 900, 4200) * swell(int(.05 * SR), .008, .03) * R.uniform(.5, 1.), i * .075) for i in range(3)]); f = glide([(0, 1900 * j()), (.5, 2700 * j()), (1, 2200)], .10); return mix(x, at(throat(f, [(2600, 1.2, 1.)], .02) * swell(len(f), .01, .05) * .5, .25))
    def shroom(): m = R.choice([76, 79, 83]); return mix(sweep(380 * j(), 900 * j(), .05, .035), at(bar(m, .5, .12) * .5, .05), at(bar(m + 5, .5, .14) * .5, .15))
    def duck():
        def q_(): s = R.uniform(.12, .16); f = glide([(0, 250 * j()), (.3, 275), (1, 205)], s); return throat(f, [(1150, .5, 1.), (2350, .45, .8), (3500, .5, .25)], .05, .35, .85) * swell(len(f), .010, .05)
        return mix(*[at(q_() * (1 - .12 * i), i * R.uniform(.17, .21)) for i in range(R.integers(1, 4))])
    for n, f in dict(frog=frog, cat=cat, dog=dog, crab=crab, penguin=penguin, robot=robot, dragon=dragon, mini=mini, slime=slime, ghost=ghost, bubble=fish, hedgehog=hog, mushroom=shroom, duck=duck).items(): many('pet_' + n, f, 3, .6)
    many('pet_hop', lambda: mix(thump(R.uniform(150, 190), .02, .7), sweep(260, 520, .05, .03) * .35), 3, .35); many('pet_step', lambda: tick(500, 2600, .006, 1.), 3, .22); save('pet_leap', mix(sweep(320, 1100, .20, .14) * .6, whoosh(.24, 700, 4200, .4) * .5), .45)
    def purr(): s = 1.2; q = t(s); beat = np.maximum(0, np.sin(2 * np.pi * 25 * q)) ** 3 * (.7 + .3 * np.sin(2 * np.pi * 1.6 * q)); return (bp(noise(s), 150, 900) * beat * 2.2 + lp(beat, 420) * .25) * swell(len(q), .12, .25)
    many('pet_purr', purr, 2, .55); many('pet_munch', lambda: mix(*[at(bp(noise(.05), 700, 4800) * env(int(.05 * SR), .003, .014) * R.uniform(.6, 1.), i * .13) for i in range(4)]), 2, .5); save('pet_snore', mix(bp(noise(.8), 180, 900) * swell(int(.8 * SR), .35, .25) * .7, at(sweep(700, 420, .45, .3) * swell(int(.45 * SR), .05, .2) * .18, .85)), .30)
    save('pet_heart', mix(at(bell(NOTE(83), .5, .10) * .6, 0), at(bell(NOTE(88), .6, .14) * .6, .08)), .4); save('pet_friend', mix(*[at(bar(m, .9, .22) * .7, i * .09) for i, m in enumerate((72, 76, 79, 84, 88))], at(bell(NOTE(96), 1., .2) * .3, .45)), .7)
def arcade():
    """Machines and the band: hits, beeps, little jingles, and one note of everything that can be played."""
    save('hoop_in', mix(whoosh(.30, 1800, 7500, .35), at(bell(NOTE(84), .5, .10) * .45, .03), at(bell(NOTE(88), .6, .12) * .45, .10)), .6); many('hoop_rim', lambda: mix(modes(.5, np.array([410, 690, 1130, 1720, 2510]) * R.uniform(.94, 1.06), [.10, .08, .06, .04, .03], [1, .8, .6, .4, .25], .03), tick(800, 6000, .004, .7)), 3, .7)
    many('bonk', lambda: mix(tom(R.uniform(250, 330), .25) * 1.0, modes(.2, np.array([720, 1180]) * R.uniform(.92, 1.1), [.035, .02], [.8, .4], .03), at(sweep(500, 1400, .09, .05) * .35, .01)), 3, .85); save('bonk_clang', mix(modes(.8, [880, 1430, 2210, 3190, 4120], [.22, .18, .12, .08, .05], [1, .8, .6, .4, .3], .01), tick(1500, 9000, .003, .8)), .75); save('bonk_gold', mix(tom(300, .25), *[at(bell(NOTE(m), .7, .14) * .6, .03 + i * .05) for i, m in enumerate((84, 88, 91, 96))]), .8)
    save('bonk_chick', mix(tom(200, .2) * .5, at(sweep(3000, 1900, .13, .09) * .7, .02), at(sweep(2600, 1300, .22, .12) * .7, .17)), .7); many('crab_up', lambda: sweep(R.uniform(300, 380), R.uniform(800, 1000), .07, .05), 3, .35)
    save('arms_hit', mix(thump(62, .13, 1.6), tom(110, .4), tick(200, 2500, .03, .9), at(modes(.7, [180, 291, 433], [.22, .16, .1], [.6, .4, .3], .02), .01)), .95); q = t(1.1); save('arms_rise', lp(np.sin(2 * np.pi * np.cumsum(240 + 900 * (q / 1.1) ** .6) / SR) * (.55 + .45 * np.sign(np.sin(2 * np.pi * 26 * q))) * np.clip((1.1 - q) / .1, 0, 1) * np.minimum(1, q / .02), 3500), .4)
    for n, f, s_, d in (('bounce', 520, .05, None), ('break', [900, 1500, 700], .10, .06), ('eat', [600, 900, 1350], .13, .10), ('lost', [500, 380, 260, 140], .50, .30)): save('chip_' + n, square(f, s_, .5, d), .4)
    jing = lambda notes, step, duty=.5: mix(*[at(square(NOTE(m), step * 1.5, duty, step * 1.1), i * step) for i, m in enumerate(notes)]); save('chip_level', jing((72, 76, 79, 84, 79, 84), .075), .45); save('chip_over', jing((67, 64, 60, 55), .16, .25), .45); save('arcade_start', jing((60, 67, 72, 76, 79, 84), .065), .45); save('arcade_end', mix(jing((79, 76, 79, 84), .10), at(square(NOTE(88), .5, .5, .22), .40)), .45); save('arcade_best', mix(jing((72, 76, 79, 84, 88, 91, 96), .07), *[at(square(NOTE(m), .7, .5, .35) * .5, .50) for m in (84, 88, 91)]), .5); save('arcade_tick', square(NOTE(81), .07, .25, .05), .3)
    q = t(.95); save('claw_down', lp(np.sign(np.sin(2 * np.pi * np.cumsum(96 + 22 * np.sin(q * 7)) / SR)) * .4 + bp(noise(.95), 900, 2600) * .15, 1600) * np.minimum(1, q / .05) * np.clip((.95 - q) / .08, 0, 1), .30); save('claw_shut', mix(clack(1500, 210), at(clack(1900, 260) * .5, .05)), .6); save('claw_win', mix(*[at(bell(NOTE(m), 1., .2) * .6, i * .07) for i, m in enumerate((76, 79, 84, 88))], at(whoosh(.35, 400, 2200), .0)), .65); save('beat_miss', mix(lp(noise(.14), 500) * env(int(.14 * SR), .001, .04), thump(90, .04, .8)), .45)
    save('drum_kick', mix(thump(52, .16, 1.6), tick(900, 5000, .004, .35)), .95); save('drum_snare', mix(tom(190, .2) * .7, bp(noise(.26), 1300, 9000) * env(int(.26 * SR), .0006, .075) * 1.2), .9); save('drum_tom1', tom(150, .6), .9); save('drum_tom2', tom(108, .7), .9); save('drum_hat', hp(noise(.12), 6500) * env(int(.12 * SR), .0004, .028), .5)
    n = noise(2.2); save('drum_crash', mix(hp(n, 3200) * env(len(n), .001, .55), modes(2.0, [420, 733, 1190, 1870, 2933, 4210], [.6, .5, .45, .4, .3, .2], [.3, .3, .3, .3, .3, .25], .02)), .7); save('gong', mix(modes(5.0, [92, 151, 214, 297, 402, 538, 771, 1130], [2.2, 1.9, 1.5, 1.2, .9, .7, .4, .25], [1, .8, .8, .6, .5, .4, .3, .2], .004, .02), at(bp(noise(3.), 500, 4500, 1) * np.sin(np.pi * np.minimum(1, t(3.) / 1.1) * .5) ** 2 * np.exp(-t(3.) / .8) * .28, .02), thump(70, .1, .8)), .9)
    [save(f'xylo_{m}', bar(m), .8) for m in (72, 79, 86, 93)]; [save(f'piano_{m}', piano(m), .85) for m in (60, 66, 72, 78, 84)]

A_ = [[(0, 76), (.5, 79), (1, 81), (2, 79), (2.5, 76), (3, 74)], [(0, 72), (.5, 76), (1, 81), (2, 79), (2.5, 76), (3, 72)], [(0, 69), (.5, 72), (1, 77), (2, 76), (2.5, 72), (3, 69)], [(0, 71), (.5, 74), (1, 79), (2, 77), (2.5, 74), (3, 71)]]
B_ = [[(0, 81), (1, 84), (2, 81), (2.5, 79), (3, 77)], [(0, 79), (1, 76), (2, 79), (3, 84)], [(0, 77), (.5, 81), (1, 86), (2, 84), (2.5, 81), (3, 77)], [(0, 79), (.5, 81), (1, 83), (1.5, 86), (2, 79), (3, 83)]]
SONGS = [
    dict(id='coconut', name='COCONUT BOUNCE', bpm=112, chords=[(48, (60, 64, 67)), (45, (57, 60, 64)), (41, (57, 60, 65)), (43, (55, 59, 62))], lift=[(41, (57, 60, 65)), (48, (60, 64, 67)), (50, (57, 62, 65)), (43, (55, 59, 62))], form='..AABAAB', a=A_, b=B_),
    dict(id='neon', name='NEON BANANA', bpm=128, chords=[(45, (57, 60, 64)), (41, (57, 60, 65)), (48, (55, 60, 64)), (43, (55, 59, 62))], lift=[(45, (57, 60, 64)), (41, (57, 60, 65)), (48, (55, 60, 64)), (43, (55, 59, 62))], form='..AABBAAB',
         a=[[(0, 76), (1, 72), (1.5, 74), (2, 76), (3, 81)], [(0, 79), (.5, 77), (1, 76), (2, 72), (3, 74), (3.5, 76)], [(0, 79), (1, 76), (1.5, 79), (2, 84), (3, 83)], [(0, 81), (.5, 79), (1, 74), (2, 79), (2.5, 81), (3, 83)]],
         b=[[(0, 84), (1, 81), (1.5, 84), (2, 88), (3, 84), (3.5, 83)], [(0, 81), (.5, 84), (1, 81), (2, 77), (2.5, 79), (3, 81), (3.5, 84)], [(0, 79), (.5, 76), (1, 79), (1.5, 84), (2, 88), (3, 86), (3.5, 84)], [(0, 86), (.5, 83), (1, 79), (1.5, 83), (2, 81), (2.5, 83), (3, 86)]]),
]
def beat():
    """Two songs for APE BEAT, and for each the notes that fall: they are the melody, thinned out where the song is still young."""
    import json; book = []
    for S in SONGS:
        b = 60 / S['bpm']; bars = []
        for c in S['form']: bars += [(None, S['chords'][i % 4]) for i in range(2 if S['form'][0] == '.' and c == '.' else 0)] if c == '.' else [((S['a'], S['b'])[c == 'B'][i], (S['chords'], S['lift'])[c == 'B'][i]) for i in range(4)]
        bars = bars[2:] + [('end', S['chords'][0])]; n = int((len(bars) * 4 * b + 2.0) * SR); y = np.zeros((n, 2)); neon = S['id'] == 'neon'; saw = lambda f, s: (lambda q: sum(np.sin(2 * np.pi * f * k * q + R.uniform(0, 6)) / k for k in range(1, 20) if f * k < 9000))(t(s)); notes = []
        def put(x, w, pan=.5, g=1.): i = int(w * SR); m = min(len(x), n - i); y[i:i + m, 0] += x[:m] * g * np.sqrt(1 - pan); y[i:i + m, 1] += x[:m] * g * np.sqrt(pan)
        hat = lambda d=.02: hp(noise(.09), 7000) * env(int(.09 * SR), .0005, d); clap = lambda: room(bp(noise(.16), 900, 6000) * env(int(.16 * SR), .001, .045), .4, .4)
        for i, (mel, (low, ch)) in enumerate(bars):
            w = i * 4 * b; end = mel == 'end'
            if mel is None: [put(square(NOTE(81 if k == 0 else 76), .06, .5, .04), w + k * b, .5, .22) for k in range(4)]
            if end: [put(bar(m, 1.6, .5), w, .5, .30) for m in (60, 64, 67, 72, 76)] if not neon else [put(lp(saw(NOTE(m), 1.6), 1800) * np.exp(-t(1.6) / .6), w, .5, .16) for m in (45, 57, 64, 69, 72)]; put(thump(50, .16, 1.4), w, .5, .7); continue
            for k in range(4): put(thump(54, .11, 1.2), w + k * b, .5, .62) if neon or k % 2 == 0 else None; put(clap(), w + k * b, .5, .16) if k % 2 else None
            for k in range(8): put(hat(.03 if k % 2 else .014), w + k * b / 2, .62, .07 if k % 2 else .045)
            if neon:
                for k in range(8): put(lp(saw(NOTE(low - 12 * (k % 4 != 3)), b * .46), 480 + 240 * (k % 2), 3) * env(int(b * .46 * SR), .004, .15), w + k * b / 2, .5, .34)
                s = 4 * b; [put(lp(sum(saw(NOTE(m) * (1 + R.normal(0, .002)), s) for m in ch), 900, 3) * np.minimum(1, t(s) / .08) * np.minimum(1, (s - t(s)) / .12) * (1 - .7 * np.exp(-(t(s) % b) / .09)), w, pan, .045) for pan in (.2, .8)]
                [put(lp(saw(NOTE(ch[(0, 1, 2, 1)[k % 4]] + 12), .18), 2200) * env(int(.18 * SR), .002, .05), w + k * b / 4, (.3, .7)[k % 2], .055) for k in range(16)]
            else:
                [put(lp(saw(NOTE(low - 12 + o), .34), 520, 3) * env(int(.34 * SR), .004, .16), w + k * b, .5, .50) for k, o in ((0, 0), (1.5, 12), (2, 7), (3.5, 12))]; [put(bar(m, .7, .16), w + k * b, (.25, .75)[j % 2], .085) for k in (.5, 1.5, 2.5, 3.5) for j, m in enumerate(ch)]; [put(tom(f, .22), w + k * b, .35, .13) for k, f in ((.75, 330), (1.5, 260), (2.75, 330), (3.25, 390), (3.5, 260))]
            for j, (at_, m) in enumerate(mel or ()):
                x = bar(m, .9, .26) if not neon else mix(lp(saw(NOTE(m), .36) + saw(NOTE(m) * 1.005, .36), 3200) * env(int(.36 * SR), .004, .16) * .5, bell(NOTE(m), .4, .10) * .3); put(x, w + at_ * b, .5, .42 if not neon else .26); put(x, w + (at_ + .75) * b, .75, .10 if not neon else .07)
                young = i < 6; notes.append((w + at_ * b, m)) if at_ % 1 == 0 or not young else None
        lo, hi = min(m for _, m in notes), max(m for _, m in notes); lanes, last = [], (-9., 0)
        for w, m in notes:
            l = min(3, int((m - lo) / (hi - lo + 1) * 4))
            if w - last[0] < .33 and (l > 1) == (last[1] > 1): l = 3 - l   # the other hand has time
            if w - last[0] < .33 and l == last[1]: l ^= 1
            lanes.append(int(round(w * 1000)) * 4 + l); last = (w, l)
        y = np.stack([hp(y[:, i], 36) for i in (0, 1)], 1); y = np.tanh(y / np.abs(y).max() * 1.5); os.makedirs(LOOP, exist_ok=True); y = (y / np.abs(y).max() * .75).astype(np.float32); o = sf.SoundFile(f"{LOOP}/beat_{S['id']}.ogg", 'w', SR, 2, format='OGG', subtype='VORBIS'); [o.write(y[i:i + 4096]) for i in range(0, len(y), 4096)]; o.close(); book.append(dict(id=S['id'], name=S['name'], clip='beat_' + S['id'], bpm=S['bpm'], length=round(len(bars) * 4 * b + 1.2, 2), notes=lanes)); print(S['name'], len(bars), 'bars', round(n / SR, 1), 's', len(lanes), 'notes, lanes', [sum(1 for q in lanes if q % 4 == i) for i in range(4)])
    json.dump(dict(songs=book), open(paths.ASSETS + '/Resources/Beat.json', 'w'), separators=(',', ':'))
if __name__ == '__main__':
    w = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if w in ('all', 'one'): oneshots()
    if w in ('all', 'loops'): loops()
    if w in ('all', 'tune'): tune()
    if w in ('all', 'grid'): grid(); synth()
    if w in ('all', 'fish'): fishing()
    if w in ('all', 'yard'): yard()
    if w in ('all', 'arcade'): arcade()
    if w in ('all', 'pets'): pets()
    if w in ('all', 'beat'): beat()
