"""Tileable noise building blocks. Everything here wraps, so any texture built from it tiles."""
import numpy as np, cv2
from scipy.spatial import cKDTree

def norm(a):
    a = a - a.min(); m = a.max()
    return a / m if m > 0 else a

def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo + 1e-9), 0, 1)
    return t * t * (3 - 2 * t)

def spectral(n, beta=2.0, seed=0, lo=1, hi=None, aniso=(1.0, 1.0)):
    """1/f^beta noise from random phases. lo/hi bound the frequencies in cycles per tile."""
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(n)[:, None] * n * aniso[1]
    fx = np.fft.rfftfreq(n)[None, :] * n * aniso[0]
    f = np.sqrt(fx * fx + fy * fy)
    amp = np.zeros_like(f)
    m = (f >= lo) & (f <= (hi or n))
    amp[m] = f[m] ** (-beta / 2)
    spec = amp * np.exp(2j * np.pi * rng.random(f.shape)) * rng.rayleigh(1.0, f.shape)
    a = np.fft.irfft2(spec, s=(n, n))
    return norm((a - a.mean()) / (a.std() + 1e-9) * 0.18 + 0.5) if False else np.clip((a - a.mean()) / (a.std() + 1e-9) * 0.2 + 0.5, 0, 1)

def ridged(n, beta=2.0, seed=0, lo=1, hi=None, aniso=(1, 1)):
    return 1 - np.abs(spectral(n, beta, seed, lo, hi, aniso) * 2 - 1)

def warp(img, dx, dy):
    n = img.shape[0]
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    return cv2.remap(img.astype(np.float32), np.mod(x + dx.astype(np.float32), n), np.mod(y + dy.astype(np.float32), n),
                     cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)

def warped(img, amount, seed, lo=2, hi=12):
    n = img.shape[0]
    return warp(img, (spectral(n, 2.4, seed, lo, hi) - .5) * amount, (spectral(n, 2.4, seed + 1, lo, hi) - .5) * amount)

def worley(n, cells, seed=0, jitter=1.0, stretch=(1, 1), k=2):
    """Periodic cellular noise. Returns distances (sorted, in cell units) and the id of the nearest cell."""
    rng = np.random.default_rng(seed)
    cx, cy = int(cells * stretch[0]), int(cells * stretch[1])
    gx, gy = np.meshgrid(np.arange(cx), np.arange(cy))
    px = (gx + .5 + (rng.random(gx.shape) - .5) * jitter) / cx
    py = (gy + .5 + (rng.random(gy.shape) - .5) * jitter) / cy
    pts = np.c_[px.ravel() % 1, py.ravel() % 1]
    sc = np.array([cx, cy], float)
    tree = cKDTree(pts * sc, boxsize=sc)
    v, u = np.mgrid[0:n, 0:n] / n
    d, i = tree.query(np.c_[u.ravel(), v.ravel()] * sc, k=k, workers=-1)
    return d.reshape(n, n, k), i[:, 0].reshape(n, n)

def hash01(ids, seed=0):
    rng = np.random.default_rng(seed)
    return rng.random(int(ids.max()) + 1)[ids]

def blur(a, s):
    k = max(3, int(s * 6) | 1)
    p = min(k, a.shape[0] - 1)
    b = np.pad(a, [(p, p), (p, p)] + [(0, 0)] * (a.ndim - 2), mode='wrap').astype(np.float32)
    return cv2.GaussianBlur(b, (k, k), s)[p:-p, p:-p]

def normal_from_height(h, strength):
    """OpenGL-style (+Y up) tangent normal, wrapping. h in 0..1, strength in texels of relief."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * .5 * strength
    nz = 1 / np.sqrt(dx * dx + dy * dy + 1)
    return np.stack([-dx * nz, dy * nz, nz], -1)

def cavity(h, s):
    """Cheap occlusion: how far below the local average height a texel sits."""
    return np.clip(1 + (h - blur(h, s)) * 2.2, 0.35, 1.12)

def lines(n, count, seed, length=(.05, .4), width=(.6, 1.6), angle=(0, 180), alpha=(.2, 1)):
    """Random scratches drawn with wraparound."""
    rng = np.random.default_rng(seed)
    a = np.zeros((n * 3, n * 3), np.float32)
    for _ in range(count):
        x, y = rng.random(2) * n + n
        L = rng.uniform(*length) * n; t = np.radians(rng.uniform(*angle)); c = rng.uniform(-.25, .25)
        p = [(x + np.cos(t + c * s) * L * s, y + np.sin(t + c * s) * L * s) for s in np.linspace(0, 1, 7)]
        cv2.polylines(a, [np.round(np.array(p) * 16).astype(np.int32)], False, float(rng.uniform(*alpha)),
                      max(1, int(round(rng.uniform(*width)))), cv2.LINE_AA, 4)
    out = np.zeros((n, n), np.float32)
    for i in range(3):
        for j in range(3):
            out = np.maximum(out, a[i * n:(i + 1) * n, j * n:(j + 1) * n])
    return out
