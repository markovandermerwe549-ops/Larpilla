"""UV layout and texture paint for the ape. All paint is a function of 3D position, so UV seams are invisible."""
import sys, time, numpy as np, numba as nb, cv2, xatlas, os
import bpy
from . import bl, ape, ape_shape as A
from .ape_shape import ss, noise3
SRC = f'{ape.CACHE}/half_4700.npz'

def layout():
    d = np.load(SRC); V, C, T, tag = d['open'], d['closed'], d['t'], d['tag']; c = V[T].mean(1); tt = tag[T[:, 0]]; q = A.Hinv(c)
    face = (tt == 0) & (c[:, 2] > .59) & (q[:, 1] < -.030) & (q[:, 0] < .125) & (q[:, 2] < .925); hand = (tt == 0) & (((c - A.W) @ A.FORE) > .004) & (c[:, 0] > .45); m = (np.linalg.norm((c - A.MOUTH_C) / A.MOUTH_R, axis=1) < 1.02) & (tt == 0)
    reg = np.where(m, 3, np.where(face, 1, np.where(hand, 2, 0))); reg[(tt == 1) | (tt == 2)] = 4; reg[tt == 3] = 5; at = xatlas.Atlas(); maps = []
    for r, k in ((0, 1.0), (1, 1.75), (2, 1.35), (3, .55), (4, .9), (5, 1.0)):
        f = T[reg == r]; u, inv = np.unique(f, return_inverse=True); at.add_mesh((V[u] * k).astype(np.float32), inv.reshape(-1, 3).astype(np.uint32)); maps.append(u)
    co = xatlas.ChartOptions(); co.max_iterations = 3; co.normal_deviation_weight = 1.2; co.max_cost = 6.0; po = xatlas.PackOptions(); po.resolution = 1024; po.padding = 5; po.bilinear = True; po.create_image = False; at.generate(co, po)
    NV, NT, NU = [], [], []; o = 0
    for i, u in enumerate(maps): vm, ix, uv = at[i]; NV.append(u[vm]); NT.append(ix.astype(int) + o); NU.append(uv); o += len(vm)
    src = np.concatenate(NV); T2 = np.vstack(NT); UV = np.vstack(NU); print('charts', at.chart_count, 'util', round(float(at.utilization), 3) if not hasattr(at.utilization, '__len__') else at.utilization, 'verts', len(src)); np.savez(f'{ape.CACHE}/uv.npz', src=src, t=T2, uv=UV); return src, T2, UV

@nb.njit(parallel=True, fastmath=True)
def raster(uv, tri, n):
    idx = np.full((n, n), -1, np.int32); bc = np.zeros((n, n, 3), np.float32)
    for t in range(len(tri)):
        a, b, c = uv[tri[t, 0]] * n, uv[tri[t, 1]] * n, uv[tri[t, 2]] * n; x0, x1 = int(min(a[0], b[0], c[0]) - 1.5), int(max(a[0], b[0], c[0]) + 1.5); y0, y1 = int(min(a[1], b[1], c[1]) - 1.5), int(max(a[1], b[1], c[1]) + 1.5); D = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(D) < 1e-9: continue
        for y in range(max(y0, 0), min(y1 + 1, n)):
            for x in range(max(x0, 0), min(x1 + 1, n)):
                px, py = x + .5, y + .5; u = ((b[1] - c[1]) * (px - c[0]) + (c[0] - b[0]) * (py - c[1])) / D; v = ((c[1] - a[1]) * (px - c[0]) + (a[0] - c[0]) * (py - c[1])) / D; w = 1 - u - v
                if u >= -.0001 and v >= -.0001 and w >= -.0001: idx[y, x] = t; bc[y, x, 0], bc[y, x, 1], bc[y, x, 2] = u, v, w
    return idx, bc

@nb.njit(fastmath=True, inline='always')
def _h(ix, iy, iz):
    h = (ix * 73856093) ^ (iy * 19349663) ^ (iz * 83492791); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535.0
@nb.njit(parallel=True, fastmath=True)
def lic(P, F, freq, step, n):
    """Averages white noise along the fur direction: the result looks like combed strands."""
    o = np.empty(len(P), np.float32)
    for i in nb.prange(len(P)):
        s = 0.; w = 0.
        for k in range(-n, n + 1):
            t = k * step; x, y, z = (P[i, 0] + F[i, 0] * t) * freq, (P[i, 1] + F[i, 1] * t) * freq, (P[i, 2] + F[i, 2] * t) * freq; ix, iy, iz = int(np.floor(x)), int(np.floor(y)), int(np.floor(z)); fx, fy, fz = x - ix, y - iy, z - iz; g = 1 - abs(k) / (n + 1)
            r = ((_h(ix, iy, iz) * (1 - fx) + _h(ix + 1, iy, iz) * fx) * (1 - fy) + (_h(ix, iy + 1, iz) * (1 - fx) + _h(ix + 1, iy + 1, iz) * fx) * fy) * (1 - fz) + ((_h(ix, iy, iz + 1) * (1 - fx) + _h(ix + 1, iy, iz + 1) * fx) * (1 - fy) + (_h(ix, iy + 1, iz + 1) * (1 - fx) + _h(ix + 1, iy + 1, iz + 1) * fx) * fy) * fz
            s += r * g; w += g
        o[i] = s / w
    return o

def flow(P, N):
    q = A.Hinv(P); d = np.tile([0, .22, -1.], (len(P), 1)); fc = q - np.array([0, -.20, .80]); fc[:, 2] += .02; hd = ss(P[:, 2], .60, .68)[:, None]; d = d * (1 - hd) + hd * (fc / np.linalg.norm(fc, axis=1, keepdims=True) + [0, .5, -.15]); cr = (ss(q[:, 2], .950, .975) * ss(-np.abs(q[:, 0]), -.13, -.10))[:, None]; d = d * (1 - cr) + cr * np.array([.12, -1, .55])
    ar = ss(P[:, 0], .20, .27)[:, None]; el = ss((P - A.E) @ A.ARM, -.04, .04)[:, None]; d = d * (1 - ar) + ar * (A.ARM * (1 - el) + A.FORE * el + [0, .25, -.15]); w = np.stack([noise3(P * 24 + k * 17) - .5 for k in range(3)], 1); d = d / np.linalg.norm(d, axis=1, keepdims=True) + w * .85; d -= (d * N).sum(1, keepdims=True) * N; return d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-9)

def paint(n=2048):
    t0 = time.time(); d = np.load(SRC); m = np.load(f'{ape.CACHE}/uv.npz'); src, T, UV = m['src'], m['t'], m['uv']; V = d['open'][src]; tag = d['tag'][src]
    o = bl.mesh_obj('h', d['open'], d['t']); vn = np.array(bl.normals(o)[src]); mid = np.abs(V[:, 0]) < 1e-6; vn[mid, 0] = 0; vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12   # the finished ape is welded down the middle, so its normals there point straight ahead
    me = bl.mesh_obj('u', V, T, uvs={'UVMap': UV[T].reshape(-1, 2)}); me.data.normals_split_custom_set_from_vertices(vn.astype(np.float32).tolist()); me.data.calc_tangents(); L = len(me.data.loops); tg = np.empty(L * 3, np.float32); me.data.loops.foreach_get('tangent', tg); sg = np.empty(L, np.float32); me.data.loops.foreach_get('bitangent_sign', sg); lv = np.empty(L, np.int32); me.data.loops.foreach_get('vertex_index', lv); vt = np.zeros((len(V), 3)); np.add.at(vt, lv, tg.reshape(-1, 3)); vs = np.zeros(len(V)); vs[lv] = sg
    idx, bc = raster(UV.astype(float), T, n); k = idx >= 0; ti = T[idx[k]]; b = bc[k].astype(float); I = lambda a: (a[ti] * b[..., None]).sum(1) if a.ndim == 2 else (a[ti] * b).sum(1); P, N0, Tn = I(V), I(vn), I(vt); N0 /= np.linalg.norm(N0, axis=1, keepdims=True); tg_ = tag[ti[:, 0]]; body = tg_ == 0; sgn = vs[ti[:, 0]]
    S = A.Mirrored(A.sculpt()); Ph, Nh = P.copy(), N0.copy(); pb = S.project(P[body], 2); far = np.linalg.norm(pb - P[body], axis=1) > .012; pb[far] = P[body][far]; Ph[body] = pb; g = S.grad(pb, 9e-4); g[far] = N0[body][far]; Nh[body] = g
    mid = ss(P[:, 0], .003, .030); Nh[:, 0] = N0[:, 0] + (Nh[:, 0] - N0[:, 0]) * mid; Nh /= np.linalg.norm(Nh, axis=1, keepdims=True) + 1e-12   # the sculpted halves meet at a slight angle; ease it out, or it shows as a line down the face
    ao = np.ones(len(P)); a = 1.
    for r in (.008, .022, .055): a = a * np.clip(.25 + .75 * S(pb + g * r) / r, 0, 1)
    ao[body] = a ** .55; print('surface', round(time.time() - t0, 1))
    fa, be, sk, mo = A.masks(Ph, Nh); fa[~body] = be[~body] = sk[~body] = mo[~body] = 0; bare = np.maximum(np.maximum(fa, sk), mo); F = flow(Ph, Nh); st = lic(Ph, F, 1050., .0011, 10); cl = lic(Ph, F, 260., .0034, 9); z = lambda a: np.clip((a - a.mean()) / (a.std() + 1e-9) * .22 + .5, 0, 1); st, cl = z(st), z(cl); big = noise3(Ph * 15); q = A.Hinv(Ph)
    strand = np.clip(.50 * st + .50 * cl, 0, 1); T3 = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); C = np.ones((len(P), 3)); lay = lambda c, m, h: c * (1 - m[:, None]) + (h if isinstance(h, np.ndarray) else T3(h)) * m[:, None]
    v = (.235 + .50 * strand ** 1.15) * (.90 + .20 * big) * (.62 + .38 * ao); C = np.repeat(v[:, None], 3, 1); tint = np.ones(len(P)); fine = noise3(Ph * 900) * .5 + noise3(Ph * 380) * .5
    # belly keeps its strands but wears its own bone colour; bare skin gets pores, blush and creases
    C = lay(C, be, (T3('#e8dabd') * (.72 + .42 * strand)[:, None] * (.70 + .30 * ao)[:, None])); skin = T3('#d9c2a2') * (.90 + .16 * (fine - .5) + .10 * (big - .5))[:, None]; blush = np.exp(-(((q[:, 0] - .092) / .030) ** 2 + ((q[:, 2] - .762) / .026) ** 2)); skin = lay(skin, blush * .34, '#c9826c'); eye = np.exp(-((np.hypot(q[:, 0] - .057, q[:, 2] - .832) / .072) ** 4)); skin = lay(skin, eye * .30, '#a07c60'); nose = np.exp(-((q[:, 0] / .034) ** 2 + ((q[:, 2] - .777) / .020) ** 2)) * (q[:, 1] < -.15); skin = lay(skin, nose * .55, '#8c6654'); lip = np.exp(-(np.abs(np.linalg.norm((Ph - A.MOUTH_C) / A.MOUTH_R, axis=1) - 1.02) / .10) ** 2); skin = lay(skin, lip * .50, '#a8685a'); skin *= (.62 + .38 * ao)[:, None]
    lx = (Ph - A.W) @ A.HX / A.HS; ln = (Ph - A.W) @ A.HN / A.HS; crease = sum(np.exp(-((lx - c) / .0022) ** 2) for c in (.114, .121, .139, .147)) * (Ph[:, 0] > .5); hsk = T3('#8d6f5d') * (.86 + .22 * (fine - .5) + .16 * (big - .5))[:, None]; pad = ss(-(Nh @ A.HN), .1, .7) * (Ph[:, 0] > .5); hsk = lay(hsk, pad * .55, '#a98470'); hsk = lay(hsk, np.clip(crease, 0, 1) * .40, '#4f3a30'); inner = (Ph[:, 2] > .6) * 1.; hsk = lay(hsk, inner * .8, '#b98f79'); hsk *= (.55 + .45 * ao)[:, None]
    C = lay(C, sk, hsk); C = lay(C, fa, skin); nail = np.zeros(len(P))
    for f, r in (('index', .0168), ('middle', .0176), ('ring', .0164), ('thumb', .0182)): tip = A.FINGERS[f][3]; u = A.unit(A.FINGERS[f][3] - A.FINGERS[f][2]); up = A.HN - (A.HN @ u) * u; up = A.unit(up if f != 'thumb' else up + A.HY * -.5); side = np.cross(u, up); w = Ph - tip; e = np.sqrt(((w @ u - .002) / .0125) ** 2 + ((w @ side) / .0118) ** 2); nail = np.maximum(nail, (1 - ss(e, .86, 1.0)) * ((w @ up) > .006) * (np.linalg.norm(w, axis=1) < .035))
    C = lay(C, nail, T3('#2e2622') * (1 + .5 * (fine[:, None] - .5))); depth = np.clip((Ph[:, 1] - A.MOUTH_C[1]) / A.MOUTH_R[1] * .5 + .5, 0, 1); C = lay(C, mo, T3('#a34a48') * (1 - .82 * depth[:, None]))
    te = tg_ == 1; C[te] = T3('#efe5cd') * (.80 + .20 * np.clip(np.abs(Ph[te, 2] - A.MOUTH_C[2]) * -30 + 1.2, 0, 1))[:, None]; to = tg_ == 2; C[to] = T3('#c8626a') * (.82 + .2 * noise3(Ph[to] * 420) - .28 * np.exp(-(Ph[to, 0] / .004) ** 2))[:, None]; li = tg_ == 3; C[li] = T3('#c3a582') * (.90 + .2 * (fine[li] - .5))[:, None]
    tint = 1 - np.maximum(np.maximum(bare, be), nail); tint[~body] = 0; furm = np.maximum(tint, be); rough = .90 * np.ones(len(P)); rough = rough * (1 - bare) + .58 * bare; rough = rough * (1 - nail) + .28 * nail; rough[te] = .18; rough[to] = .30; rough[li] = .62; rough = rough * (1 - mo) + .35 * mo; print('paint', round(time.time() - t0, 1))
    # normals: sculpt detail in tangent space plus strand relief
    hmap = np.zeros((n, n), np.float32); hmap[k] = furm * (strand - .5) * 1.0 + bare * (fine - .5) * .10 - np.clip(crease, 0, 1) * sk * .3; mk = k.astype(np.uint8); Bn = np.cross(N0, Tn) * sgn[:, None]; Tn /= np.linalg.norm(Tn, axis=1, keepdims=True) + 1e-9; Bn /= np.linalg.norm(Bn, axis=1, keepdims=True) + 1e-9; nx, ny, nz = (Nh * Tn).sum(1), (Nh * Bn).sum(1), np.clip((Nh * N0).sum(1), .2, 1); nx[~body] = ny[~body] = 0; nx, ny = np.clip(nx / nz, -1.2, 1.2), np.clip(ny / nz, -1.2, 1.2)
    gx = cv2.Sobel(hmap, cv2.CV_32F, 1, 0, scale=1 / 8.); gy = cv2.Sobel(hmap, cv2.CV_32F, 0, 1, scale=1 / 8.); er = cv2.erode(mk, np.ones((3, 3), np.uint8)); gx *= er; gy *= er; calm = ss(P[:, 0], 0., .012); nx = nx - gx[k] * 2.6 * calm; ny = ny - gy[k] * 2.6 * calm; l = np.sqrt(nx * nx + ny * ny + 1); nx, ny = nx / l, ny / l
    def img(ch, fill):
        a = np.zeros((n, n, ch.shape[1]), np.float32); a[k] = ch; inv = (1 - mk).astype(np.uint8); _, lab = cv2.distanceTransformWithLabels(inv, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); yy, xx = np.nonzero(k); lut = np.zeros((lab.max() + 1, 2), int); lut[lab[k]] = np.c_[yy, xx]; far = cv2.distanceTransform(inv, cv2.DIST_L2, 5) < 24; m2 = (~k) & far; s = lut[lab[m2]]; a[m2] = a[s[:, 0], s[:, 1]]; a[~k & ~far] = fill; return a[::-1]
    alb = img(np.c_[np.clip(C, 0, 1), tint], (.4, .4, .4, 0)); nrm = img(np.c_[nx * .5 + .5, ny * .5 + .5, rough, furm], (.5, .5, .9, 0)); W8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); out = f'{ape.CACHE}'; cv2.imwrite(out + '/T_Ape_Albedo.png', W8(alb[..., [2, 1, 0, 3]])); cv2.imwrite(out + '/T_Ape_Normal.png', W8(nrm[..., [2, 1, 0, 3]])); print('done', round(time.time() - t0, 1))
if __name__ == '__main__':
    bl.reset(); layout(); paint(int(sys.argv[1]) if len(sys.argv) > 1 else 2048)
