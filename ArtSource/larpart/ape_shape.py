"""The LARPILLA hero ape: one implicit body, sculpted in metres. Faces -Y, +X is the ape's left. Only the +X half is described.

A plush toy that came alive: one smooth round head, big glossy eyes, a drawn-on mouth, a sewn-on belly patch, three
fat fingers. It has no legs. The body ends in a soft, round base that it rests on.
"""
import numpy as np
from .sdf import Sculpt, rot

def unit(v): v = np.array(v, float); return v / np.linalg.norm(v)
HEAD_SCALE, HEAD_SHIFT, HEAD_O = 1.10, np.array([0, -.012, -.062]), np.array([0, 0, .80])
def H(*p): return (np.array(p, float) - HEAD_O) * HEAD_SCALE + HEAD_O + HEAD_SHIFT      # head sketch space -> body space
def Hinv(P): return (np.asarray(P) - HEAD_O - HEAD_SHIFT) / HEAD_SCALE + HEAD_O
hs = lambda *r: tuple(HEAD_SCALE * np.array(r, float))
EYE, EYE_R = H(.0580, -.0980, .8300), .0540 * HEAD_SCALE
MOUTH_C, MOUTH_R = H(0, -.112, .7180), np.array([.0600, .0840, .0260]) * HEAD_SCALE
S = np.array([.190, .006, .535]); ARM = unit([.780, .02, -.625]); E = S + ARM * .255; FORE = unit([.735, -.075, -.672]); W = E + FORE * .255
HX = FORE; HN = unit(np.cross(HX, [0, 1, 0])); HN = HN if HN[2] > 0 else -HN; HY = np.cross(HN, HX); HY = HY if HY[1] > 0 else -HY
HS = 1.24                                                                                   # hand scale
def hand(l, w, n): return W + (HX * l + HY * w + HN * n) * HS
FINGERS = {   # two fat fingers and a thumb
    'index':  [hand(.074, -.0215, .000), hand(.106, -.0255, -.001), hand(.133, -.0280, -.008), hand(.155, -.0290, -.017)],
    'middle': [hand(.074, .0215, .000), hand(.106, .0255, -.001), hand(.133, .0280, -.008), hand(.155, .0290, -.017)],
    'thumb':  [hand(.022, -.0300, -.006), hand(.045, -.0560, -.012), hand(.067, -.0720, -.019), hand(.086, -.0810, -.026)]}
FINGER_R = {'index': .0205, 'middle': .0205, 'thumb': .0200}
EAR, EAR_TURN = H(.1660, .0120, .8200), (0, -4, -40)
BELLY_C, BELLY_R = np.array([0, .388]), np.array([.1130, .1290])                             # the patch, seen from the front (x, z)
BASE, BASE_R = np.array([0, .010, .325]), np.array([.164, .144, .125])                        # what it sits on. With the eyes 51 cm up, where the game rests them, it just touches the ground
MATHAND = np.stack([HX, HY, HN], 1)

def clump(s, a, b, r, curl, k=.026, tip=.010):
    """A soft lock of fur: fat at the root, bending along 'curl', ending in a rounded tip."""
    a, b, curl = np.array(a, float), np.array(b, float), np.array(curl, float); m1 = a + (b - a) * .38 + curl * .55; m2 = a + (b - a) * .74 + curl * .45
    s.limb(k).chain([a, m1, m2, b], [r, r * .82, r * .52, tip], .012)

def sculpt(fur=True, carve_mouth=True):
    s = Sculpt()
    # a smooth pear, narrow at the shoulders
    s.ell(BASE, BASE_R, .06).ell((0, -.008, .392), (.177, .156, .120), .06).ell((0, .008, .482), (.180, .146, .126), .08)
    s.cone((.036, .024, .588), (.170, .012, .540), .074, .074, .08).cone((0, .018, .560), (0, .010, .690), .118, .112, .07)
    # one round head: a dome, and a soft pouch for the lower face
    s.ell(H(0, .012, .826), hs(.158, .150, .142), .05).ell(H(0, -.046, .7480), hs(.128, .106, .088), .075).ell(H(0, -.102, .7440), hs(.082, .056, .056), .060)
    # arms: plain soft tubes
    s.ell(S + [.000, 0, .000], (.076, .073, .070), .070).cone(S, E, .064, .055, .04, bulge=.002).cone(E, W - FORE * .020, .055, .0480, .035, bulge=.0050).cone(W - FORE * .03, W + FORE * .02, .0470, .0420, .03)
    s.box(hand(.042, 0, 0), np.array([.044, .0420, .0225]) * HS, .0220 * HS, .034, MATHAND).ell(hand(.030, -.022, -.008), np.array([.030, .024, .019]) * HS, .020, MATHAND)
    for k in FINGERS: r = FINGER_R[k] * HS; s.limb(.020).chain(FINGERS[k], [r, r, r * .98, r * .94], .006)
    Re = rot(*EAR_TURN); s.limb(.022).ell(EAR, hs(.0225, .0500, .0540), .01, Re)
    if fur:
        s.limb(.03).ell((0, .160, .300), (.040, .038, .040), .01)   # a pompom for a tail
    s.base()
    s.ell(EAR + Re @ np.array([.0190, 0, 0]) * HEAD_SCALE, hs(.0150, .0335, .0370), .010, Re, carve=True)
    s.ell(EYE, (EYE_R * 1.035,) * 3, .012, carve=True)
    s.ell(H(.0135, -.1560, .7760), hs(.0046, .0110, .0056), .004, rot(0, 0, 8), carve=True)
    if carve_mouth: s.ell(MOUTH_C, MOUTH_R, .008, carve=True)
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
SMILE = .16
def close_targets(P):
    """Where the inner lips have to go for the mouth to shut in one plain line, a little lower in the middle: (constrained mask, dz)."""
    P = np.asarray(P, float); g = mouth_gap(P); z = P[:, 2] - MOUTH_C[2]; m = np.linalg.norm((P - MOUTH_C) / (MOUTH_R + .004), axis=1) < 1.0
    up = z >= 0; dz = np.where(up, -(1 + SMILE) * g, (1 - SMILE) * g); return m, dz

def belly_edge(P):
    """Metres outside (+) or inside (-) the belly patch, and how far round it a point is, 0..1."""
    X, Z = P[:, 0] / BELLY_R[0], (P[:, 2] - BELLY_C[1]) / BELLY_R[1]; Z = Z * (1 - .10 * Z)   # a little fuller at the bottom, like an egg
    return (np.sqrt(np.abs(X) ** 2.2 + np.abs(Z) ** 2.2) - 1) * BELLY_R[0], np.arctan2(X, Z) / (2 * np.pi) + .5

def masks(P, N):
    """Skin/fur layout in 3D, so the paint never sees a UV seam. Returns face, belly, skin(palms, ears), mouth."""
    P = np.array(P, float); P[:, 0] = np.abs(P[:, 0]); q = Hinv(P); x, y, z = q.T; nz = noise3(P * 46) - .5; nf = noise3(P * 150 + 9) - .5; j = nz * .003 + nf * .004
    eye = np.hypot(x - .0585, (z - .8330)) - .0735; muz = (np.sqrt((np.abs(x) / .1120) ** 2.3 + (np.abs(z - .7420) / .0930) ** 2.3) - 1) * .093; k = .036; hh = np.clip(k - np.abs(eye - muz), 0, None) / k; d = np.minimum(eye, muz) - hh ** 3 * k / 6
    face = (1 - ss(d + j, -.0025, .0025)) * (1 - ss(y, -.030, .002)) * (q[:, 2] > .60)
    sd, _ = belly_edge(P); belly = (1 - ss(sd + j, -.0025, .0025)) * (1 - ss(N[:, 1], -.12, .10)) * (P[:, 2] > .245) * (P[:, 0] < .16)
    L = P - W; l, a, n = (L @ HX) / HS, (L @ HY) / HS, (L @ HN) / HS; nn = N @ HN; isarm = P[:, 0] > .42
    palm = ss(l + j, -.002, .008) * (1 - ss(nn + j * 14, -.34, -.12)) * isarm
    eq = (P - (EAR + rot(*EAR_TURN) @ np.array([.0190, 0, 0]) * HEAD_SCALE)) @ rot(*EAR_TURN) / np.array(hs(.0300, .0375, .0410)); ear = (1 - ss(np.linalg.norm(eq, axis=1) + j * 8, .92, 1.0)) * (N[:, 1] < .60)
    m = (P - MOUTH_C) / (MOUTH_R + .0022); mouth = 1 - ss(np.linalg.norm(m, axis=1), .975, 1.015)
    return face, belly, np.clip(palm + ear, 0, 1), mouth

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
