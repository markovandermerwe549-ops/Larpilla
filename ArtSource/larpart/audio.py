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
    save('notify', mix(bell(NOTE(79), .8, .2), at(bell(NOTE(84), 1., .28), .11)), .6); save('checkpoint', mix(bell(NOTE(84), .9, .22), at(bell(NOTE(91), 1., .25) * .8, .05), tick(2000, 9000, .002, .2)), .6)
    fan = lambda notes: mix(*[at(horn(NOTE(m), d) * v + 0, w) for m, w, d, v in notes]); drum = lambda ws: mix(*[at(HIT['cardboard']() * 1.2 + mix(thump(90, .07), s=len(HIT['cardboard']()) / SR * 0 + .3)[:0].sum(), w) for w in ws])
    save('round_start', room(mix(fan([(67, 0, .14, 1), (67, .16, .14, 1), (72, .32, .16, 1), (76, .50, .55, 1.1), (72, .50, .55, .7)]), drum([0, .16, .32, .50, .74]) * .9), .35, .25)); save('win', room(mix(fan([(67, 0, .16, 1), (72, .17, .16, 1), (76, .34, .16, 1), (79, .51, .34, 1.1), (76, .87, .15, 1), (79, 1.03, .9, 1.15), (72, 1.03, .9, .8), (76, 1.03, .9, .7)]), drum([0, .17, .34, .51, .87, 1.03, 1.2, 1.37]) * .8, *[at(bell(NOTE(m), .8, .2) * .35, 1.05 + i * .06) for i, m in enumerate((84, 88, 91, 96, 100))]), .4, .28)); save('round_end', room(mix(fan([(72, 0, .22, 1), (69, .24, .22, 1), (65, .48, .8, 1.05), (60, .48, .8, .7)]), drum([0, .24, .48]) * .9), .35, .25))
    save('tag', mix(slap(), at(bell(NOTE(79), .5, .10) * .6, .02), at(bell(NOTE(86), .7, .16) * .6, .07)), .8); save('tagged', mix(slap() * 1.2, at(horn(NOTE(55), .2) * .8, .06), at(horn(NOTE(51), .5) * .9, .24)), .8); save('freed', mix(*[at(bell(NOTE(m), 1., .22), i * .055) for i, m in enumerate((72, 76, 79, 84, 88))]), .6)
    save('lava_warning', mix(*[at(lp(np.sign(np.sin(2 * np.pi * f * t(.26))), 1800) * env(int(.26 * SR), .01, .3), i * .3) for i, f in enumerate((392, 330, 392, 330))]) , .6); save('lava_on', room(mix(thump(48, .5, 1.5), lp(noise(1.6), 260) * env(int(1.6 * SR), .1, .5) * 2, HIT['lava']() * .7, at(horn(NOTE(43), 1.1) * .8, .05), at(horn(NOTE(46), 1.1) * .6, .05)), .5, .3)); save('lava_hit', mix(HIT['lava'](), slap() * .6, sweep(700, 180, .3, .12) * .4), .85)
    save('fuse', room(mix(HIT['metal']() * .5, thump(70, .10, 1.1), at(hp(noise(.12), 3000) * env(int(.12 * SR), .001, .02) * R.uniform(.8, 1.2), .01), at(np.sin(2 * np.pi * 60 * t(.9)) * np.minimum(1, t(.9) * 3) * np.clip((.9 - t(.9)) * 4, 0, 1) * .5 + np.sin(2 * np.pi * 120 * t(.9)) * np.minimum(1, t(.9) * 3) * np.clip((.9 - t(.9)) * 4, 0, 1) * .3, .08)), .4, .25)); save('metal_bar', room(mix(HIT['metal'](), at(HIT['metal']() * .7, .09), thump(80, .08)), .5, .35)); save('caught', room(mix(thump(41, .7, 1.6), *[horn(f, 1.5, 7.5, .01) * .35 for f in (98, 104, 139, 147)], hp(noise(1.2), 1500) * env(int(1.2 * SR), .005, .3) * .3), .8, .45))
    q = t(1.7); shriek = sum(np.sin(2 * np.pi * np.cumsum(f * (1 + .02 * np.sin(2 * np.pi * (9 + i) * q)) * (1 + .35 * np.exp(-q / .18))) / SR) for i, f in enumerate((932, 988, 1397, 1480, 1865, 2093))) * np.minimum(1, q / .015) * np.exp(-q / .55); save('understudy_sees', room(mix(shriek, thump(50, .4, 2.2), grains(1., 220, .006, 1500, 6000, lambda p: (1 - p) ** 2) * 1.2), 1.1, .5), .95)
    save('gravity', mix(sweep(70, 210, .9), sweep(140, 420, .9) * .4, whoosh(.9, 200, 900) * .6), .7); save('boing', mix(np.sin(2 * np.pi * np.cumsum(150 * (1 + 1.1 * np.exp(-t(.6) / .10)) * (1 + .10 * np.sin(2 * np.pi * 19 * t(.6)))) / SR) * np.exp(-t(.6) / .16), HIT['rubber']() * .7), .85); save('launch', mix(thump(60, .14, 1.4), whoosh(.75, 300, 2600, .18) * 1.2, sweep(120, 760, .4, .2) * .4), .9); save('zip_on', mix(HIT['metal']() * .7, tick(1500, 9000, .003), at(sweep(500, 2100, .35, .2) * .25, .02)), .8)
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
    loop('fire', wide(lambda: lp(noise(14), 420) * slow(14, 7, .3, 1) * 1.2 + grains(14, 26, .004, 1200, 7500) * 2.2 + bp(noise(14), 700, 2200, 1) * slow(14, 4, 0, .4)), .55); loop('lava', wide(lambda: lp(noise(14), 150, 2) * 2.4 * slow(14, 2, .4, 1)) + scatter(14, 7, lambda: sweep(R.uniform(60, 130), R.uniform(150, 300), R.uniform(.08, .22)), .2, .9, .2, .3) + scatter(14, 3, HIT['lava'], .05, .2, .2, .4), .6)
    loop('slide', bp(noise(6), 900, 5200, 1) * slow(6, 14, .55, 1) + bp(noise(6), 250, 600) * .7, .6, .6); loop('rush', windy(9, 300, 1100, .9, .5), .6, .8); q = t(6.); loop('motor', (np.sign(np.sin(2 * np.pi * 38 * q)) * .25 + hum(6., 50) * .3 + bp(noise(6), 700, 2600, 1) * (.35 + .3 * (np.sin(2 * np.pi * 11 * q) > .3))), .5, .4); loop('computer', hum(8., 60) * .12 + bp(noise(8), 250, 900, 1) * .35 + np.sin(2 * np.pi * 7800 * t(8.)) * .01, .3, .6); loop('zip', bp(noise(5), 1200, 4800, 1) * (.6 + .4 * np.sin(2 * np.pi * 42 * t(5.))) + np.sin(2 * np.pi * np.cumsum(620 * (1 + .01 * slow(5, 8, -1, 1))) / SR) * .15, .5, .4)
    def breath(s, inhale): n = int(s * SR); q = np.arange(n) / n; return (bp(noise(s), 500, 1700, 1) if inhale else bp(noise(s), 260, 950, 1) * 1.3) * np.sin(np.pi * q) ** 1.4 * (1 + .5 * np.sin(2 * np.pi * 27 * np.arange(n) / SR))
    b = np.zeros(int(13.5 * SR)); p = 0.
    while p < 11.: a, e = breath(R.uniform(1.0, 1.4), True), breath(R.uniform(1.3, 1.8), False); [b.__setitem__(slice(int(w * SR), int(w * SR) + len(x)), b[int(w * SR):int(w * SR) + len(x)] + x) for w, x in ((p, a), (p + 1.5, e)) if int(w * SR) + len(x) < len(b)]; p += R.uniform(3.3, 3.9)
    loop('understudy_breath', b + grains(13.5, 14, .006, 1500, 5000) * .25, .55, .5); q = t(8.); growl = sum(np.sin(2 * np.pi * np.cumsum(f * (1 + .03 * slow(8, 6, -1, 1))) / SR) for f in (55, 58.3, 82.4, 87.3, 116.5)); loop('understudy_chase', growl * (.6 + .4 * np.sin(2 * np.pi * 5.4 * q)) + sum(np.sin(2 * np.pi * np.cumsum(f * (1 + .012 * np.sin(2 * np.pi * 7 * q + i))) / SR) for i, f in enumerate((622, 659, 932, 988))) * .16 + grains(8, 60, .006, 1200, 5000) * .9, .65, .5)
    w = np.zeros(int(4.4 * SR)); 
    for i in range(8): g = mix(HIT['cardboard']() * .8, thump(60, .08), grains(.16, 240, .006, 1200, 5000, lambda p: (1 - p)) * .7); a = int((i * .5 + .05) * SR); w[a:a + len(g)] += g[:len(w) - a] * (1. if i % 2 else .85)
    os.makedirs(LOOP, exist_ok=True); sf.write(f'{LOOP}/understudy_steps.ogg', (w[:int(4. * SR)] / np.abs(w).max() * .7).astype(np.float32), SR, format='OGG', subtype='VORBIS')
def tune():
    """Den radio: a banjo that has lost a string, a cardboard kit and a toy horn that knows one tune."""
    bpm = 96; b = 60 / bpm; bars = 16; n = int(bars * 4 * b * SR); y = np.zeros((n + SR * 3, 2)); ch = [(48, (60, 64, 67, 72)), (45, (57, 60, 64, 69)), (41, (53, 57, 60, 65)), (43, (55, 59, 62, 67))]; put = lambda x, w, pan=.5, g=1.: (lambda p: (y[p:p + len(x), 0].__iadd__(x[:len(y) - p] * g * np.sqrt(1 - pan)), y[p:p + len(x), 1].__iadd__(x[:len(y) - p] * g * np.sqrt(pan))))(max(0, int(w * SR))); roll = (0, 2, 1, 3, 2, 1, 3, 2); mel = [(0, 76, 1.5), (1.5, 74, .5), (2, 72, 1), (3, 67, 1), (4, 69, 1.5), (5.5, 72, .5), (6, 69, 2), (8, 72, 1), (9, 74, 1), (10, 77, 1.5), (11.5, 76, .5), (12, 74, 3)]
    for bar in range(bars):
        bass, c = ch[bar % 4]; w = bar * 4 * b
        for i, r in enumerate(roll): put(pluck(NOTE(c[r] + (12 if (bar % 8 == 7 and i > 5) else 0)), .8, .55, .990), w + (i * .5 + (.04 if i % 2 else 0)) * b + R.normal(0, .004), .35 + .1 * (i % 3), R.uniform(.75, 1.) * (1.15 if i % 4 == 0 else .85))
        [put(pluck(NOTE(bass + o), 1.4, .15, .995), w + k * b, .5, 1.1) for k, o in ((0, 0), (2, 7 if bar % 2 else 0))]; [put(mix(thump(70, .09, 1.2), HIT['cardboard']() * .35), w + k * b, .5, .75) for k in (0, 2)]; [put(mix(HIT['cardboard'](), bp(noise(.09), 1500, 6000) * env(int(.09 * SR), .001, .025) * .7), w + k * b, .55, .42) for k in (1, 3)]; [put(tick(5000, 14000, .006), w + (k * .5 + (.04 if k % 2 else 0)) * b, .7, .16) for k in range(8)]
        if bar % 8 >= 4: [put(horn(NOTE(m - 12), d * b * .95, 5.5, .04), w + (o - (bar % 4) * 4) * b, .42, .30) for o, m, d in mel if (bar % 4) * 4 <= o < (bar % 4) * 4 + 4]
    y[:SR * 3] += y[n:n + SR * 3]; y = y[:n]; y = np.stack([hp(lp(y[:, i], 5200), 120) for i in (0, 1)], 1); y = np.tanh(y / np.abs(y).max() * 1.8); sf.write(f'{LOOP}/den_radio.ogg', (y / np.abs(y).max() * .75).astype(np.float32), SR, format='OGG', subtype='VORBIS')
if __name__ == '__main__':
    w = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if w in ('all', 'one'): oneshots()
    if w in ('all', 'loops'): loops()
    if w in ('all', 'tune'): tune()
