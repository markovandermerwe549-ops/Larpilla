"""Builds the production ape: low-poly mesh, UVs, skeleton, weights, expressions, LODs. Run steps in order: mesh -> tex -> export."""
from . import paths
import sys, os, time, json, numpy as np, scipy.sparse as sp, scipy.sparse.linalg as sla
from scipy.spatial import cKDTree
import bpy, bmesh
from . import bl, ape_shape as A
CACHE = paths.CACHE + '/ape'; os.makedirs(CACHE, exist_ok=True)

def hires(h=.003):
    f = f'{CACHE}/hi.npz'
    s = A.sculpt(); v, t = s.mesh((-.0045, -.30, -.01), (.80, .20, 1.09), h); v[:, 0] = np.maximum(v[:, 0], 0); np.savez(f, v=v, t=t); return v, t

def lowpoly(target):
    """Curvature-aware reduction that spends its triangles on the face and hands."""
    d = np.load(f'{CACHE}/hi.npz'); o = bl.mesh_obj('half', d['v'], d['t']); q = A.Hinv(d['v']); hd = d['v'][:, 2] > .60
    face = hd & (q[:, 1] < -.035) & (q[:, 0] < .125) & (q[:, 2] < .93); hands = (d['v'][:, 0] > .52) | (q[:, 2] > .955); g = o.vertex_groups.new(name='keep'); keep = np.where(face, .80, np.where(hands, .62, .0))
    for w in (.80, .62): g.add(np.where(keep == w)[0].tolist(), w, 'REPLACE')
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = target / len(d['t']); m.vertex_group = 'keep'; m.invert_vertex_group = True; m.vertex_group_factor = 1.4; bl.active(o); bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges)
    for v in bm.verts:
        if any(e.is_boundary for e in v.link_edges) and v.co.x < .02: v.co.x = 0
    bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); v = bl.coords(o); t, _ = bl.tris(o)
    s = A.sculpt(); M = A.Mirrored(s); p = M.project(v, 3); on = v[:, 0] < 1e-6; p[on, 0] = 0; bad = np.linalg.norm(p - v, axis=1) > .012; p[bad] = v[bad]; bpy.data.objects.remove(o); return p, t

def edges(t): e = np.sort(np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); return np.unique(e, axis=0)
def harmonic(v, t, fixed, val, stiff=0.0):
    """Smoothest displacement that honours the fixed vertices."""
    n = len(v); e = edges(t); w = 1 / (np.linalg.norm(v[e[:, 0]] - v[e[:, 1]], axis=1) + 1e-4); L = sp.coo_matrix((np.r_[w, w], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), (n, n)).tocsr(); L = sp.diags(np.asarray(L.sum(1)).ravel() + stiff * 60) - L
    fr = ~fixed; x = np.array(val, float); x[fr] = 0; b = -(L[fr][:, fixed] @ x[fixed]); x[fr] = sla.spsolve(L[fr][:, fr].tocsc(), b); return x

def close_mouth(v, t):
    m, dz = A.close_targets(v); q = A.Hinv(v); far = (v[:, 2] < .535) | ((q[:, 2] > .800) & ~m) | (q[:, 1] > .045) | (v[:, 0] > .24); d = harmonic(v, t, m | far, np.where(m, dz, 0.), .02); out = v.copy(); out[:, 2] += d; return out

def mouthparts():
    """Teeth and tongue, modelled on the open mouth. Returns vertices, triangles, tag (1 tooth, 2 tongue), lower-jaw flag."""
    V, T, G, J = [], [], [], []; n = 0; h = A.HEAD_SCALE
    def add(v, f, tag, low):
        nonlocal n; V.append(v); T.append(f + n); G.append(np.full(len(v), tag)); J.append(np.full(len(v), low)); n += len(v)
    def lump(c, r, R, seg=6, ring=4, sq=.55):
        a = np.linspace(0, 2 * np.pi, seg, endpoint=False); b = np.linspace(-np.pi / 2, np.pi / 2, ring + 1)[1:-1]; P = [[0, 0, -1]] + [[np.sign(np.cos(x)) * abs(np.cos(x)) ** sq * np.cos(y) ** .5, np.sign(np.sin(x)) * abs(np.sin(x)) ** sq * np.cos(y) ** .5, np.sin(y)] for y in b for x in a] + [[0, 0, 1]]; P = np.array(P); F = []
        for k in range(seg): F.append([0, 1 + (k + 1) % seg, 1 + k]); F.append([len(P) - 1, len(P) - 1 - seg + k, len(P) - 1 - seg + (k + 1) % seg])
        for j in range(ring - 2):
            for k in range(seg): a0, a1 = 1 + j * seg + k, 1 + j * seg + (k + 1) % seg; F += [[a0, a1, a1 + seg], [a0, a1 + seg, a0 + seg]]
        return (P * r) @ R.T + c, np.array(F)
    for low in (0, 1):
        for i in range(4):  # half arch: incisor, incisor, fang, molar
            u = (i + .5) / 4.6; ang = u * 1.30; rad = np.array([.0560, .0600]) * h; c = np.array([np.sin(ang) * rad[0], -.090 * h - np.cos(ang) * rad[1] - .004, 0]) + [0, .012 * h, 0]; fang = i == 2; ht = (.0118 + (.0052 if fang else 0) - low * .0020) * h; wd = (.0118 if not fang else .0090) * h
            c[2] = A.MOUTH_C[2] + (1 if not low else -1) * (A.mouth_gap(c[None])[0] - .30 * ht); R = A.rot(0, 0, np.degrees(ang)); v, f = lump(c, [wd * .62, .0056 * h, ht], R, 6, 4, .5 if not fang else .9)
            if fang: k = (v[:, 2] - c[2]) * (-1 if not low else 1) > 0; v[k, 0] = c[0] + (v[k, 0] - c[0]) * .55; v[k, 1] = c[1] + (v[k, 1] - c[1]) * .6
            add(v, f, 1, low)
    y0 = A.MOUTH_C[1]; g = np.linspace(-.036, .078, 8) * h; prof = []
    for k, yy in enumerate(g):
        w = .036 * h * np.sin(np.clip((k + .55) / 4.2, 0, 1) * np.pi / 2) ** .8; z = A.MOUTH_C[2] - .0125 * h + .006 * h * np.sin(k / 7 * np.pi) + .004 * h * (k == 0); prof.append([[0, y0 + yy, z - .0030 * h], [w * .55, y0 + yy, z], [w, y0 + yy, z - .0045 * h], [w * .9, y0 + yy, z - .0130 * h], [0, y0 + yy, z - .0150 * h]])
    v = np.array(prof).reshape(-1, 3); f = []
    for i in range(7):
        for j in range(4): a = i * 5 + j; f += [[a, a + 1, a + 6], [a, a + 6, a + 5]]
    f += [[0, 2, 1], [0, 3, 2], [0, 4, 3]]; add(v, np.array(f), 2, 1); return np.vstack(V), np.vstack(T), np.concatenate(G), np.concatenate(J)

EXPR = ['MouthOpen', 'Smile', 'Frown', 'Oh', 'Angry', 'Surprised']
def bumpf(P, c, r): return np.exp(-(np.linalg.norm((P - c) / r, axis=1) ** 2) * 1.6)
def expressions(closed, opened):
    """Blend shapes on the half mesh, as displacements from the closed-mouth rest pose."""
    P = closed; h = A.HEAD_SCALE; q = A.Hinv(P); hd = A.ss(P[:, 2], .585, .640); corner = A.H(.066, -.112, .712); D = {}; z = np.zeros_like(P); D['MouthOpen'] = opened - closed
    def mv(*items): d = z.copy(); [d.__iadd__(bumpf(P, np.array(c), np.array(r) * h)[:, None] * np.array(a) * hd[:, None]) for c, r, a in items]; d[P[:, 0] < 1e-6, 0] = 0; return d
    cheek = A.H(.092, -.100, .765); brow_in, brow_out, brow_mid = A.H(.026, -.125, .900), A.H(.086, -.100, .900), A.H(.055, -.120, .905)
    D['Smile'] = mv((corner, (.040, .060, .034), (.016, .008, .024)), (cheek, (.036, .05, .032), (.007, -.006, .012))); D['Frown'] = mv((corner, (.040, .060, .036), (.004, 0, -.022)), (brow_in, (.032, .05, .026), (0, 0, .010)))
    D['Oh'] = mv((corner, (.042, .070, .045), (-.030, -.016, 0)), (A.H(0, -.170, .712), (.050, .05, .040), (0, -.020, 0))) + D['MouthOpen'] * .42
    D['Angry'] = mv((brow_in, (.034, .05, .026), (-.005, -.007, -.019)), (brow_out, (.030, .05, .026), (0, 0, .009))); D['Surprised'] = mv((brow_mid, (.060, .06, .032), (0, 0, .022))) + D['MouthOpen'] * .55; return D

def bones():
    """name: (parent, head, tail). Left side only for paired bones; mirrored on export."""
    A_ = A; hp = A_.H(0, .012, .705); B = {'Hips': (None, (0, .018, .300), (0, .016, .365)), 'Spine': ('Hips', (0, .016, .365), (0, .014, .450)), 'Chest': ('Spine', (0, .014, .450), (0, .016, .570)), 'Neck': ('Chest', (0, .016, .570), hp), 'Head': ('Neck', hp, hp + [0, 0, .20])}
    L = {'Clavicle': ('Chest', (.050, .016, .545), A.S), 'UpperArm': ('Clavicle', A.S, A.E), 'Forearm': ('UpperArm', A.E, A.W), 'Hand': ('Forearm', A.W, A.hand(.084, 0, 0)),
         'Eye': ('Head', A.EYE, A.EYE + [0, -.05, 0]), 'LidUpper': ('Head', A.EYE, A.EYE + [0, -.05, .02]), 'LidLower': ('Head', A.EYE, A.EYE + [0, -.05, -.02])}
    for f in A.FINGERS:
        p = A.FINGERS[f]
        for i in range(3): L[f.capitalize() + str(i + 1)] = ('Hand' if i == 0 else f.capitalize() + str(i), p[i], p[i + 1])
    return {k: (a, np.array(b, float), np.array(c, float)) for k, (a, b, c) in B.items()}, {k: (a, np.array(b, float), np.array(c, float)) for k, (a, b, c) in L.items()}

def segdist(P, a, b): d = b - a; t = np.clip(((P - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(P - a - t[:, None] * d, axis=1), ((P - a) @ d) / (d @ d)
def weights(P, Nv=None):
    """Smooth, hand-tuned weights in anatomical order (+X half). Returns names, W (n x bones)."""
    c, l = bones(); names = list(c) + list(l); I = {k: i for i, k in enumerate(names)}; W = np.zeros((len(P), len(names))); ss = A.ss
    z = P[:, 2]; x = P[:, 0]; sp_ = ss(z, .330, .405); ch = ss(z, .425, .500); nk = ss(z, .560, .618); hd = ss(z, .600, .652)
    if Nv is not None:  # the jaw hangs below the neck joint but belongs entirely to the head; the chest just beneath it faces up
        j = np.linalg.norm((P - A.H(0, -.088, .688)) / (np.array([.112, .118, .064]) * A.HEAD_SCALE), axis=1); hd = np.maximum(hd, (1 - ss(j, 1.02, 1.30)) * np.where(z > .600, 1., 1 - ss(Nv[:, 2], .15, .45)) * ss(-P[:, 1], .015, .060))
    t = np.zeros((len(P), 5)); t[:, 4] = hd; t[:, 3] = nk * (1 - hd); t[:, 2] = ch * (1 - nk); t[:, 1] = sp_ * (1 - ch); t[:, 0] = 1 - sp_
    # arm chain by projected distance along each segment
    s_in = (P - A.S) @ A.ARM; da = segdist(P, A.S, A.E)[0] - .066; dt = segdist(P, np.array([0, .01, .26]), np.array([0, .01, .47]))[0] - .176; sh = ss(s_in, -.066, .050) * ss(dt - da, -.030, .034) * (z < .70); cl = ss(x, .070, .165) * ss(z, .43, .50) * (1 - ss(z, .60, .66)) * .55 * (1 - sh)
    el = ss(((P - A.E) @ A.unit(A.ARM + A.FORE)), -.034, .034) * (x > .3); wr = ss((P - A.W) @ A.FORE, -.020, .026) * (x > .45); arm = np.where(x > .33, 1., sh); arm = np.where((z < .40) & (x < .20), 0, arm)
    body = 1 - arm; W[:, :5] = t * (body * (1 - cl))[:, None]; W[:, I['Clavicle']] = body * cl; W[:, I['UpperArm']] = arm * (1 - el); W[:, I['Forearm']] = arm * el * (1 - wr); hand = arm * el * wr
    # fingers: nearest chain wins, blending into the palm across the knuckle
    D = np.stack([np.min([segdist(P, A.FINGERS[f][i], A.FINGERS[f][i + 1])[0] for i in range(3)], 0) for f in A.FINGERS], 1); near = D.argmin(1); rest = hand.copy()
    for k, f in enumerate(A.FINGERS):
        p = A.FINGERS[f]; on = (near == k) & (hand > 0); u0 = A.unit(p[1] - p[0]); a0 = ss((P - p[0]) @ u0, -.012, .016) * on; j1 = ss((P - p[1]) @ A.unit(p[2] - p[0]), -.009, .009); j2 = ss((P - p[2]) @ A.unit(p[3] - p[1]), -.008, .008); F = f.capitalize()
        W[:, I[F + '1']] = hand * a0 * (1 - j1); W[:, I[F + '2']] = hand * a0 * j1 * (1 - j2); W[:, I[F + '3']] = hand * a0 * j1 * j2; rest -= hand * a0
    W[:, I['Hand']] = rest; return names, W / (W.sum(1, keepdims=True) + 1e-9)

def build_half(target):
    v, t = lowpoly(target); closed = close_mouth(v, t); mv, mt, mg, mj = mouthparts(); g = A.mouth_gap(mv); cl = mv.copy(); cl[:, 2] += np.where(mj == 1, 1.16, -.78) * A.mouth_gap(np.tile(A.MOUTH_C + [0, -.012, 0], (1, 1)))[0]
    E = np.concatenate; n = len(v); lv, lt, lg, lb = [], [], [], []; o = n + len(mv)
    for sg, ed, nm in ((1, 38, 'LidUpper'), (-1, 48, 'LidLower')):
        a, f = A.lid(sg, ed, nu=15, nv=5); f = np.vstack([f[:, [0, 1, 2]], f[:, [0, 2, 3]]]); lv.append(a + A.EYE); lt.append(f + o); lg.append(np.full(len(a), 3)); lb += [nm] * len(a); o += len(a)
    V = np.vstack([v, mv] + lv); C = np.vstack([closed, cl] + lv); T = np.vstack([t, mt + n] + lt); tag = E([np.zeros(n), mg] + lg).astype(int); nv = np.zeros_like(V); np.add.at(nv, t.ravel(), np.repeat(np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]), 3, 0)); nv /= np.linalg.norm(nv, axis=1, keepdims=True) + 1e-12; names, W = weights(V, nv); I = {k: i for i, k in enumerate(names)}
    k = tag > 0; W[k] = 0; W[(tag == 1) | (tag == 2), I['Head']] = 1
    for i, nm in enumerate(lb): W[n + len(mv) + i, I[nm]] = 1
    D = expressions(C, V); d = D['MouthOpen'][n:n + len(mv)]
    for e in EXPR:
        s = {'MouthOpen': 1, 'Oh': .42, 'Surprised': .55}.get(e, 0); D[e][n:n + len(mv)] = d * s; D[e][n + len(mv):] = 0
    np.savez(f'{CACHE}/half_{target}.npz', open=V, closed=C, t=T, tag=tag, W=W, names=np.array(names), **{'D_' + e: D[e] for e in EXPR}); print('half', target, 'verts', len(V), 'tris', len(T)); return V, C, T, tag, names, W, D
if __name__ == '__main__':
    bl.reset(); t0 = time.time()
    if sys.argv[1] == 'hires': print(len(hires()[0]))
    if sys.argv[1] == 'half': build_half(int(sys.argv[2]))
    print(round(time.time() - t0, 1), 's')
