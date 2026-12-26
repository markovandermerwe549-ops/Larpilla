"""Small textures for water, sky, lava, glow and particles. All tile where they need to."""
from . import paths
import numpy as np, cv2
OUT = paths.ASSETS + '/Textures'
def periodic(n, f, seed, octaves=5, gain=.5):
    """Tileable value noise built in the frequency domain."""
    r = np.random.default_rng(seed); out = np.zeros((n, n)); a = 1.
    for o in range(octaves):
        k = f * 2 ** o; g = r.random((k, k)); g = np.pad(g, 2, 'wrap'); y = np.linspace(2, k + 2, n, endpoint=False); i = np.floor(y).astype(int); t = y - i; t = t * t * t * (t * (t * 6 - 15) + 10); A = g[i][:, i] * (1 - t)[None] + g[i][:, i + 1] * t[None]; B = g[i + 1][:, i] * (1 - t)[None] + g[i + 1][:, i + 1] * t[None]; out += a * (A * (1 - t)[:, None] + B * t[:, None]); a *= gain
    return (out - out.min()) / np.ptp(out)
def cells(n, k, seed):
    r = np.random.default_rng(seed); p = (np.stack(np.meshgrid(np.arange(k), np.arange(k)), -1) + r.random((k, k, 2))) / k; p = np.concatenate([p.reshape(-1, 2) + [i, j] for i in (-1, 0, 1) for j in (-1, 0, 1)]); from scipy.spatial import cKDTree; y, x = np.mgrid[0:n, 0:n] / n; d = cKDTree(p).query(np.c_[x.ravel(), y.ravel()], k=2)[0]; e = (d[:, 1] - d[:, 0]).reshape(n, n) * k; return np.clip(e / .55, 0, 1)
def save(name, a): cv2.imwrite(f'{OUT}/{name}.png', (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)[..., [2, 1, 0, 3] if a.shape[-1] == 4 else [2, 1, 0]])
def build():
    n = 512; h = periodic(n, 6, 1) * .65 + periodic(n, 14, 2) * .35; gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * n / 34; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * n / 34; l = np.sqrt(gx ** 2 + gy ** 2 + 1); warp = periodic(n, 5, 3) - .5; c = cells(n, 7, 4); y, x = np.mgrid[0:n, 0:n]; c = cv2.remap(np.pad(c, 64, 'wrap').astype(np.float32), (x + 64 + warp * 46).astype(np.float32), (y + 64 + np.roll(warp, 90, 0) * 46).astype(np.float32), cv2.INTER_LINEAR); foam = np.clip(1 - c * 1.05, 0, 1) ** 1.6; save('T_Noise', np.stack([-gx / l * .5 + .5, gy / l * .5 + .5, foam], -1))
    m = 256; y, x = (np.mgrid[0:m, 0:m] + .5) / m * 2 - 1; r = np.hypot(x, y); save('T_Glow', np.repeat(np.clip(1 - r, 0, 1)[..., None] ** 2.2, 4, 2))
    f = np.zeros((m, m, 4)); yy = (1 - (np.mgrid[0:m, 0:m][0] + .5) / m); xx = x; wob = .10 * np.sin(yy * 9 + 1) + .05 * np.sin(yy * 21); w = .62 * np.sin(np.pi * np.clip(yy * .86 + .14, 0, 1)) ** .75 * (1 - yy * .45); d = np.clip(1 - np.abs(xx - wob * yy) / np.maximum(w, 1e-3), 0, 1); a = np.clip(d * 2.2, 0, 1) * np.clip((1 - yy) * 3.2, 0, 1) * np.clip(yy * 14, 0, 1); core = np.clip(d * 1.8 - .35 - yy * .55, 0, 1); f[..., 0] = 1; f[..., 1] = .28 + .62 * core + .10 * (1 - yy); f[..., 2] = .04 + .55 * core ** 2; f[..., 3] = a; f[..., :3] *= a[..., None]; save('T_Flame', f)
    # particle sheet, 4 x 1: soft dot, leaf, snowflake, paper scrap
    s = 128; sheet = np.zeros((s, s * 4, 4)); y, x = (np.mgrid[0:s, 0:s] + .5) / s * 2 - 1; r = np.hypot(x, y); sheet[:, :s] = np.clip(1 - r, 0, 1)[..., None] ** 1.5; u, v = (x + y) / 1.414, (x - y) / 1.414; leaf = np.clip((.42 * np.sqrt(np.clip(1 - (u / .92) ** 2, 0, 1)) * (1 - .35 * u) - np.abs(v)) * 24, 0, 1); L = np.repeat((.86 - .35 * (np.abs(v) < .022))[..., None], 3, 2); sheet[:, s:2 * s] = np.concatenate([L * leaf[..., None], leaf[..., None]], 2); an = np.arctan2(y, x); q = np.abs(((an / (np.pi / 3)) % 1) - .5) * (np.pi / 3); arm = np.clip((.055 - np.abs(r * np.sin(q))) * 30, 0, 1) * (r < .9); tw = np.clip((.05 - np.abs(np.abs(r * np.sin(q)) - np.abs(r * np.cos(q) - .55) * .8)) * 26, 0, 1) * (r * np.cos(q) > .55) * (r < .85); sn = np.clip(arm + tw * .8, 0, 1); sn = cv2.GaussianBlur(sn, (0, 0), 1.0); sheet[:, 2 * s:3 * s] = sn[..., None]; pa = np.clip((.62 - np.maximum(np.abs(x * .9 + y * .2), np.abs(y * 1.3 - x * .15))) * 22, 0, 1); sheet[:, 3 * s:] = np.concatenate([np.repeat((pa * .95)[..., None], 3, 2), pa[..., None]], 2); save('T_Particles', sheet)
if __name__ == '__main__': build()
