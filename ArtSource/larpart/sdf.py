"""Small implicit-surface sculpting kit: smooth unions of ellipsoids, tapered capsules, boxes and tori.

A Sculpt has a base chain plus 'limb' groups. Each limb blends into the base but never into its neighbours,
so fingers and toes stay separate while still flowing out of the palm. Carves are applied last.
"""
import numpy as np, numba as nb
from skimage import measure

ELL, CONE, BOX, TORUS = 0, 1, 2, 3

def rot(rx=0, ry=0, rz=0):
    a, b, c = np.radians([rx, ry, rz]); ca, sa, cb, sb, cc, sc = np.cos(a), np.sin(a), np.cos(b), np.sin(b), np.cos(c), np.sin(c)
    X = np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]]); Y = np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]); Z = np.array([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1]])
    return Z @ Y @ X

@nb.njit(fastmath=True, inline='always')
def _smin(a, b, k):
    if k <= 0: return min(a, b)
    h = max(k - abs(a - b), 0.0) / k
    return min(a, b) - h * h * h * k * (1 / 6.0)

@nb.njit(fastmath=True)
def _prim(q, x, y, z):
    t = q[0]
    if t == 1:  # tapered capsule a->b, radii r1,r2
        ax, ay, az, bx, by, bz, r1, r2 = q[4], q[5], q[6], q[7], q[8], q[9], q[10], q[11]
        px, py, pz = x - ax, y - ay, z - az; vx, vy, vz = bx - ax, by - ay, bz - az
        l2 = vx * vx + vy * vy + vz * vz; h = (px * vx + py * vy + pz * vz) / l2
        h = min(max(h, 0.0), 1.0); h = h * h * (3 - 2 * h) * q[12] + h * (1 - q[12])
        t2 = min(max((px * vx + py * vy + pz * vz) / l2, 0.0), 1.0)
        dx, dy, dz = px - vx * t2, py - vy * t2, pz - vz * t2
        return np.sqrt(dx * dx + dy * dy + dz * dz) - (r1 + (r2 - r1) * h + q[13] * np.sin(np.pi * t2))
    px, py, pz = x - q[4], y - q[5], z - q[6]
    lx = q[7] * px + q[10] * py + q[13] * pz; ly = q[8] * px + q[11] * py + q[14] * pz; lz = q[9] * px + q[12] * py + q[15] * pz
    a, b, c = q[16], q[17], q[18]
    if t == 0:
        k0 = np.sqrt((lx / a) ** 2 + (ly / b) ** 2 + (lz / c) ** 2); k1 = np.sqrt((lx / a / a) ** 2 + (ly / b / b) ** 2 + (lz / c / c) ** 2)
        return k0 * (k0 - 1) / (k1 + 1e-9) if k0 > 1e-6 else -min(a, b, c)
    if t == 2:
        r = q[19]; qx, qy, qz = abs(lx) - a + r, abs(ly) - b + r, abs(lz) - c + r
        o = np.sqrt(max(qx, 0.) ** 2 + max(qy, 0.) ** 2 + max(qz, 0.) ** 2); return o + min(max(qx, max(qy, qz)), 0.0) - r
    m = np.sqrt(lx * lx + ly * ly) - a; return np.sqrt(m * m + lz * lz) - b

@nb.njit(parallel=True, fastmath=True)
def _eval(P, Q, gk, ng):
    out = np.empty(P.shape[0])
    for i in nb.prange(P.shape[0]):
        x, y, z = P[i, 0], P[i, 1], P[i, 2]; base = 1e3; res = 1e3; cur = -1; d = 1e3
        for j in range(Q.shape[0]):
            if Q[j, 1] != 0: continue
            g = int(Q[j, 3])
            if g != cur:
                if cur > 0: res = min(res, _smin(base, d, gk[cur]))
                elif cur == 0: base = d
                cur = g; d = 1e3
            d = _smin(d, _prim(Q[j], x, y, z), Q[j, 2])
        if cur > 0: res = min(res, _smin(base, d, gk[cur]))
        elif cur == 0: base = d
        res = min(res, base)
        for j in range(Q.shape[0]):
            if Q[j, 1] == 1: res = -_smin(-res, _prim(Q[j], x, y, z), Q[j, 2])
        out[i] = res
    return out

class Sculpt:
    def __init__(s): s.q = []; s.gk = [0.0]; s.g = 0
    def limb(s, k): s.gk.append(k); s.g = len(s.gk) - 1; return s
    def base(s): s.g = 0; return s
    def _add(s, t, k, carve, vals):
        r = np.zeros(20); r[0] = t; r[1] = 1 if carve else 0; r[2] = k; r[3] = s.g; r[4:4 + len(vals)] = vals; s.q.append(r); return s
    def ell(s, c, r, k=.03, R=None, carve=False): return s._add(ELL, k, carve, [*c, *(np.eye(3) if R is None else R).ravel(), *r])
    def cone(s, a, b, r1, r2, k=.03, ease=0., bulge=0., carve=False): return s._add(CONE, k, carve, [*a, *b, r1, r2, ease, bulge])
    def box(s, c, h, r=.01, k=.01, R=None, carve=False): return s._add(BOX, k, carve, [*c, *(np.eye(3) if R is None else R).ravel(), *h, r])
    def torus(s, c, R1, r, k=.01, R=None, carve=False): return s._add(TORUS, k, carve, [*c, *(np.eye(3) if R is None else R).ravel(), R1, r])
    def chain(s, pts, radii, k=.01):
        for i in range(len(pts) - 1): s.cone(pts[i], pts[i + 1], radii[i], radii[i + 1], k)
        return s
    def table(s): return np.array(sorted(s.q, key=lambda r: r[3])), np.array(s.gk)
    def __call__(s, P):
        Q, gk = s.table(); return _eval(np.asarray(P, float).reshape(-1, 3), Q, gk, len(gk))
    def grad(s, P, e=6e-4):
        P = np.asarray(P, float); g = np.stack([s(P + e * np.eye(3)[i]) - s(P - e * np.eye(3)[i]) for i in range(3)], -1); return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-12)
    def project(s, P, it=4):
        P = np.array(P, float)
        for _ in range(it): P -= s.grad(P) * np.clip(s(P), -.02, .02)[:, None]
        return P
    def mesh(s, lo, hi, h):
        lo, hi = np.array(lo, float), np.array(hi, float); n = np.ceil((hi - lo) / h).astype(int) + 1
        ax = [lo[i] + np.arange(n[i]) * h for i in range(3)]; vol = np.empty(n, np.float32)
        Y, Z = np.meshgrid(ax[1], ax[2], indexing='ij'); yz = np.c_[Y.ravel(), Z.ravel()]
        for a in range(0, n[0], 24):
            xs = ax[0][a:a + 24]; P = np.empty((len(xs) * len(yz), 3)); P[:, 0] = np.repeat(xs, len(yz)); P[:, 1:] = np.tile(yz, (len(xs), 1)); vol[a:a + 24] = s(P).reshape(len(xs), n[1], n[2])
        v, f, _, _ = measure.marching_cubes(vol, 0, spacing=(h, h, h)); return v + lo, f
