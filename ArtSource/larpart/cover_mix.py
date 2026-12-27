"""Puts the monkeys, the backdrop and the title of the store covers together: python -m larpart.cover_mix scale"""
import cv2, sys, numpy as np
from . import paths
O = paths.CACHE + '/store/'; k = float(sys.argv[1]); logo = cv2.imread(O + 'logo.png', -1); ys, xs = np.nonzero(logo[..., 3] > 12); logo = logo[ys.min():ys.max() + 1, xs.min():xs.max() + 1].astype(np.float32)
def back(w, h, cx, cy):
    """A warm cardboard sunburst."""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); dx, dy = xx - cx * w, yy - cy * h; r = np.hypot(dx, dy) / (max(w, h * 1.4) * .62); a = np.arctan2(dy, dx); ray = np.clip(np.sin(a * 14) * 9, -1, 1) * .5 + .5; t = np.clip(r, 0, 1)[..., None] ** 1.15; inner, outer = np.array([92, 214, 255], np.float32), np.array([20, 134, 226], np.float32); c = inner * (1 - t) + outer * t; c *= 1 + .055 * (ray[..., None] - .5) * np.clip(r * 2.2, 0, 1)[..., None]; rng = np.random.default_rng(3); g = cv2.GaussianBlur(rng.normal(0, 1, (h, w)).astype(np.float32), (0, 0), 1.1); return c * (1 + .018 * g[..., None])
def put(c, x, cx, top, w, shadow=True):
    s = w / x.shape[1]; q = x.copy(); q[..., :3] *= q[..., 3:] / 255; q = cv2.resize(q, (int(w), int(x.shape[0] * s)), interpolation=cv2.INTER_AREA if s < 1 else cv2.INTER_CUBIC); h, w = q.shape[:2]; x0, y0 = int(cx - w / 2), int(top); a = np.zeros(c.shape[:2], np.float32); f = np.zeros_like(c); a[y0:y0 + h, x0:x0 + w] = np.clip(q[..., 3], 0, 255) / 255; f[y0:y0 + h, x0:x0 + w] = q[..., :3]
    if shadow: e = max(2, w / 190); d = cv2.GaussianBlur(np.roll(a, (int(e * 1.6), int(e * .7)), (0, 1)), (0, 0), e * 1.3); c = c * (1 - .62 * d[..., None]); o = cv2.dilate(a, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(e * 2.2) | 1,) * 2)); o = cv2.GaussianBlur(o, (0, 0), 1)[..., None]; c = c * (1 - o) + np.array([238, 247, 252], np.float32) * o   # a paper edge, so it reads at any size
    return c * (1 - a[..., None]) + f
PLAN = dict(hero=(3000, 900, .5, .45, .5, .605, .30), landscape=(2560, 1440, .5, .62, .5, .205, .62), square=(1440, 1440, .5, .62, .5, .205, .78), portrait=(1008, 1440, .5, .62, .5, .205, .84))
for name, (w, h, bx, by, lx, top, lw) in PLAN.items():
    p = cv2.imread(O + name + '_apes.png', -1)
    if p is None: continue
    w, h = int(w * k), int(h * k); p = cv2.resize(p, (w, h), interpolation=cv2.INTER_AREA).astype(np.float32); a = p[..., 3:] / 255; c = back(w, h, bx, by); d = cv2.GaussianBlur(a[..., 0], (0, 0), h / 45)[..., None]; c = c * (1 - .30 * d); f = np.linspace(0, 1, h)[:, None, None] ** 6; plain = c * (1 - a) + p[..., :3] * a; plain *= 1 - .28 * f; cv2.imwrite(O + name + '_plain.png', np.clip(plain, 0, 255).astype(np.uint8)); c = put(plain, logo, lx * w, top * h, lw * w); cv2.imwrite(O + name + '.png', np.clip(c, 0, 255).astype(np.uint8))
