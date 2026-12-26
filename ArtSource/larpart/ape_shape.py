"""The LARPILLA hero ape: one implicit body, sculpted in metres. Faces -Y, +X is the ape's left. Only the +X half is described.

It has no legs. The body ends in a soft, round base that it rests on, and everything else is done by the arms.
"""
import numpy as np
from .sdf import Sculpt, rot

def unit(v): v = np.array(v, float); return v / np.linalg.norm(v)
HEAD_SCALE, HEAD_SHIFT, HEAD_O = 1.10, np.array([0, -.012, -.062]), np.array([0, 0, .80])
def H(*p): return (np.array(p, float) - HEAD_O) * HEAD_SCALE + HEAD_O + HEAD_SHIFT      # head sketch space -> body space
def Hinv(P): return (np.asarray(P) - HEAD_O - HEAD_SHIFT) / HEAD_SCALE + HEAD_O
hs = lambda *r: tuple(HEAD_SCALE * np.array(r, float))
EYE, EYE_R = H(.0570, -.1010, .8320), .0525 * HEAD_SCALE
MOUTH_C, MOUTH_R = H(0, -.128, .7120), np.array([.0640, .0980, .0250]) * HEAD_SCALE
S = np.array([.190, .006, .535]); ARM = unit([.780, .02, -.625]); E = S + ARM * .255; FORE = unit([.735, -.075, -.672]); W = E + FORE * .255
HX = FORE; HN = unit(np.cross(HX, [0, 1, 0])); HN = HN if HN[2] > 0 else -HN; HY = np.cross(HN, HX); HY = HY if HY[1] > 0 else -HY
HS = 1.16                                                                                   # hand scale
def hand(l, w, n): return W + (HX * l + HY * w + HN * n) * HS
FINGERS = {
    'index':  [hand(.082, -.0285, .000), hand(.114, -.0325, -.002), hand(.139, -.0340, -.009), hand(.158, -.0345, -.018)],
    'middle': [hand(.087, .0005, .002), hand(.122, .0005, .000), hand(.149, .0005, -.008), hand(.170, .0005, -.018)],
    'ring':   [hand(.080, .0290, -.001), hand(.110, .0325, -.003), hand(.134, .0340, -.010), hand(.152, .0345, -.019)],
    'thumb':  [hand(.026, -.0290, -.007), hand(.048, -.0540, -.014), hand(.070, -.0690, -.021), hand(.089, -.0765, -.028)]}
BASE, BASE_R = np.array([0, .010, .325]), np.array([.164, .144, .125])                        # what it sits on. With the eyes 51 cm up, where the game rests them, it just touches the ground
MATHAND = np.stack([HX, HY, HN], 1)

def clump(s, a, b, r, curl, k=.026, tip=.010):
    """A soft lock of fur: fat at the root, bending along 'curl', ending in a rounded tip."""
    a, b, curl = np.array(a, float), np.array(b, float), np.array(curl, float); m1 = a + (b - a) * .38 + curl * .55; m2 = a + (b - a) * .74 + curl * .45
    s.limb(k).chain([a, m1, m2, b], [r, r * .82, r * .52, tip], .012)

def sculpt(fur=True, carve_mouth=True):
    s = Sculpt(); h = HEAD_SCALE
    s.ell(BASE, BASE_R, .06).ell((0, -.010, .392), (.178, .158, .118), .06).ell((0, .008, .480), (.196, .150, .128), .07)
    s.cone((.040, .026, .590), (.176, .014, .542), .078, .082, .06).cone((0, .020, .560), (0, .012, .690), .122, .112, .06)
    # skull is a wide dome; cheeks sit low and round
    s.ell(H(0, .016, .838), hs(.152, .146, .134), .05).ell(H(0, -.020, .762), hs(.146, .116, .092), .05).ell(H(.092, -.022, .748), hs(.062, .068, .066), .035)
    s.cone(H(0, -.1160, .8860), H(.050, -.1140, .8990), .0230 * h, .0240 * h, .030).cone(H(.050, -.1140, .8990), H(.106, -.076, .8820), .0240 * h, .0190 * h, .026)
    # muzzle: a broad soft loaf with a gentle upper lip
    s.ell(H(0, -.112, .7560), hs(.088, .074, .046), .040).cone(H(0, -.1800, .7440), H(.046, -.156, .7400), .0190 * h, .0170 * h, .024).cone(H(.046, -.156, .7400), H(.076, -.108, .7340), .0170 * h, .0150 * h, .026)
    s.ell(H(0, -.1790, .7790), hs(.0290, .0160, .0140), .022).ell(H(.0165, -.1810, .7750), hs(.0130, .0125, .0110), .012)
    # jaw and lower lip, sculpted open so the mouth has a true inside
    s.ell(H(0, -.080, .6790), hs(.086, .088, .040), .034).ell(H(0, -.126, .6620), hs(.056, .046, .027), .030).cone(H(0, -.1690, .6800), H(.044, -.146, .6830), .0150 * h, .0140 * h, .018).cone(H(.044, -.146, .6830), H(.072, -.104, .7020), .0140 * h, .0130 * h, .020)
    # arms: forearms heavier than upper arms, flaring into a fur cuff above the wrist
    s.ell(S + [.004, 0, .002], (.082, .078, .076), .055).cone(S, E, .068, .055, .03, bulge=.006).cone(E, W - FORE * .030, .054, .0540, .022, bulge=.0090).cone(W - FORE * .034, W + FORE * .010, .0500, .0360, .010)
    s.box(hand(.046, 0, 0), np.array([.048, .0430, .0185]) * HS, .0180 * HS, .020, MATHAND).ell(hand(.026, -.022, -.010), np.array([.028, .020, .015]) * HS, .014, MATHAND)
    for k, r in (('index', .0168), ('middle', .0176), ('ring', .0164), ('thumb', .0182)): s.limb(.013).chain(FINGERS[k], [r * HS, r * HS * .98, r * HS * .95, r * HS * .90], .004)
    Re = rot(0, -8, 26); s.limb(.024).ell(H(.166, .024, .838), hs(.0235, .0480, .0540), .01, Re)
    if fur:
        # crest: a swept-forward quiff of overlapping tapered locks
        for r0, r1, w, c in (((0, -.050, .940), (.004, -.196, .984), .050, [0, -.006, .044]), ((.004, .000, .952), (.010, -.128, 1.042), .050, [.002, -.004, .040]), ((.004, .052, .944), (.014, -.030, 1.074), .048, [.002, .006, .030]),
                             ((.036, -.036, .938), (.070, -.154, .960), .040, [.012, -.004, .030]), ((.040, .024, .938), (.088, -.050, 1.004), .042, [.014, .002, .026])): clump(s, H(*r0), H(*r1), w, c, .036, .0055)
        clump(s, H(.108, -.004, .776), H(.202, .014, .716), .050, [.022, -.004, .012], .036, .006); clump(s, H(.092, -.004, .732), H(.166, .012, .640), .048, [.028, -.004, .000], .036, .006)
        clump(s, E + np.array([-.006, .010, -.004]), E + np.array([.034, .088, -.082]), .046, [.012, .022, .008], .03, .006)
        clump(s, W - FORE * .052 + HN * .012, W + FORE * .026 + HN * .044, .038, HN * .012, .024, .006); clump(s, W - FORE * .052 + HY * .016, W + FORE * .020 + HY * .050, .038, HY * .012, .024, .006); clump(s, W - FORE * .052 - HY * .014, W + FORE * .018 - HY * .046, .036, -HY * .012, .024, .006)
        clump(s, (0, .112, .326), (0, .204, .286), .050, [0, .010, .016], .04, .009)   # one tuft where a tail would be
    s.base()
    s.ell(H(.1810, .0010, .8390), hs(.0165, .0310, .0360), .010, Re, carve=True)
    s.ell(EYE, (EYE_R * 1.05,) * 3, .010, carve=True)
    s.ell(H(.0140, -.1920, .7745), hs(.0062, .0090, .0052), .005, rot(35, 0, 20), carve=True)
    if carve_mouth: s.ell(MOUTH_C, MOUTH_R, .010, carve=True)
    return s

class Mirrored:
    """Evaluates the half sculpt symmetrically."""
    def __init__(m, s): m.s = s
    def __call__(m, P): Q = np.array(P, float).reshape(-1, 3); Q[:, 0] = np.abs(Q[:, 0]); return m.s(Q)
    def grad(m, P, e=6e-4):
        P = np.asarray(P, float); g = np.stack([m(P + e * np.eye(3)[i]) - m(P - e * np.eye(3)[i]) for i in range(3)], -1); return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-12)
    def project(m, P, it=4):
        P = np.array(P, float)
        for _ in range(it): P -= m.grad(P) * np.clip(m(P), -.02, .02)[:, None]
        return P

def ss(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)

def mouth_gap(P):
    """Height of the sculpted-open mouth above each (x, y)."""
    q = (np.asarray(P) - MOUTH_C) / MOUTH_R; return MOUTH_R[2] * np.sqrt(np.clip(1 - q[:, 0] ** 2 - np.clip(np.abs(q[:, 1]) - .12, 0, None) ** 2, 0, None))
def close_targets(P):
    """Where the inner lips have to go for the mouth to shut in a faint smile: (constrained mask, dz)."""
    P = np.asarray(P, float); g = mouth_gap(P); z = P[:, 2] - MOUTH_C[2]; m = np.linalg.norm((P - MOUTH_C) / (MOUTH_R + .004), axis=1) < 1.0
    up = z >= 0; dz = np.where(up, -.78 * g, 1.16 * g); return m, dz

def masks(P, N):
    """Skin/fur layout in 3D, so the paint never sees a UV seam. Returns face, belly, skin(hands, ears), mouth."""
    P = np.array(P, float); P[:, 0] = np.abs(P[:, 0]); q = Hinv(P); x, y, z = q.T; nz = noise3(P * 46) - .5; nf = noise3(P * 130 + 9) - .5; j = nz * .011 + nf * .007
    eye = np.hypot(x - .0560, (z - .8420) * .96) - .0760; muz = (np.sqrt((x / .110) ** 2 + ((z - .7220) / .083) ** 2) - 1) * .083; k = .034; hh = np.clip(k - np.abs(eye - muz), 0, None) / k; d = np.minimum(eye, muz) - hh ** 3 * k / 6
    face = (1 - ss(d + j, -.004, .004)) * (1 - ss(y, -.030, .002)) * (q[:, 2] > .60)
    bx = np.clip((x - .026) / .058, 0, 1); bz = .9010 + .0100 * np.sin(bx * np.pi) - .004 * bx; bd = np.hypot(x - (.026 + .058 * bx), z - bz) - (.0125 - .0045 * bx); face = face * ss(bd + j * .9, -.003, .003)
    X, Y, Z = P.T; t = np.clip((Z - .258) / .264, 0, 1); w = .130 * np.sin(np.clip(t * 1.22, 0, 1) * np.pi / 2) ** .72; top = .522 + .016 * np.cos(np.clip(X / .125, 0, 1) * np.pi * 2) * 1.0
    sd = np.maximum(X - w, Z - top); belly = (1 - ss(sd + j * 1.2, -.005, .005)) * (1 - ss(N[:, 1], -.12, .10)) * (Z > .245) * (X < .16)
    L = P - W; l, a, n = (L @ HX) / HS, (L @ HY) / HS, (L @ HN) / HS; nn = N @ HN; isarm = X > .42
    pal = ss(l + j, -.002, .010) * (1 - ss(nn, -.40, -.05)); fin = ss(l + j * 1.4, .060, .074); th = ss(-a + j, .036, .046) * ss(l, .012, .03); hands = np.maximum(np.maximum(pal, fin), th) * isarm
    eq = (P - H(.176, .006, .8390)) @ rot(0, -8, 26) / np.array(hs(.0300, .0390, .0445)); ear = (1 - ss(np.linalg.norm(eq, axis=1) + j * 6, .86, 1.0)) * (N[:, 1] < .55)
    m = (P - MOUTH_C) / (MOUTH_R + .0030); mouth = 1 - ss(np.linalg.norm(m, axis=1), .97, 1.02)
    return face, belly, np.clip(hands + ear, 0, 1), mouth

import numba as nb
@nb.njit(parallel=True, fastmath=True)
def noise3(P):
    """Smooth value noise in 0..1."""
    o = np.empty(P.shape[0])
    for i in nb.prange(P.shape[0]):
        x, y, z = P[i, 0], P[i, 1], P[i, 2]; ix, iy, iz = int(np.floor(x)), int(np.floor(y)), int(np.floor(z)); fx, fy, fz = x - ix, y - iy, z - iz; ux, uy, uz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz); r = 0.0
        for a in range(2):
            for b in range(2):
                for c in range(2):
                    h = (ix + a) * 73856093 ^ (iy + b) * 19349663 ^ (iz + c) * 83492791; h = (h ^ (h >> 13)) * 1274126177; h = (h ^ (h >> 16)) & 0xffffff
                    r += h / 16777215.0 * (ux if a else 1 - ux) * (uy if b else 1 - uy) * (uz if c else 1 - uz)
        o[i] = r
    return o
def lid(sign, edge_deg, cover=100, R=None, th=.0042, nu=22, nv=9):
    """Eyelid shell concentric with the eyeball. sign=+1 upper, -1 lower; edge_deg = resting edge above/below the gaze line."""
    R = R or EYE_R * 1.012; a = np.radians(np.linspace(edge_deg, edge_deg + cover, nv)); b = np.radians(np.linspace(-86, 86, nu)); V = []
    prof = [(R, a[0])] + [(R + th * .55 - th * .55 * np.cos(t), a[0] - .055 * np.sin(t)) for t in np.linspace(.5, np.pi - .5, 4)] + [(R + th * 1.1, x) for x in a]
    for r, al in prof:
        for be in b: V.append([r * np.sin(be), -r * np.cos(be) * np.cos(al), sign * r * np.cos(be) * np.sin(al)])
    n = len(prof); F = [[i * nu + j, i * nu + j + 1, (i + 1) * nu + j + 1, (i + 1) * nu + j] for i in range(n - 1) for j in range(nu - 1)]; F = np.array(F); return np.array(V), (F if sign > 0 else F[:, ::-1])
