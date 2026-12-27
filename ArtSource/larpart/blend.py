"""Soft joins between ground materials.

Each triangle carries one texture layer and one flat projection. Where two of those meet at a shared, smooth-shaded
vertex, both sides get the other one as a second layer and a per-corner weight, so they fade into the same mix along
the edge they share: snow into rock, a path into grass, or a cliff into itself where its projection turns a corner.
"""
import numpy as np
NATURAL = ('grass', 'dirt', 'litter', 'moss', 'rock', 'boulder', 'snow', 'ice', 'cave', 'lawn', 'cushion', 'trail', 'beach', 'cliff', 'grotto', 'powder', 'glaze', 'pebbles', 'leafy')
AXES = ((1, 2), (0, 2), (0, 1))

def projections(P, UV):
    """Axis, scale and offset of each triangle's box projection, and how far off that guess is."""
    T = len(P); res = np.full(T, np.inf); ax = np.zeros(T, int); sc = np.zeros(T); off = np.zeros((T, 2)); uu = np.c_[UV[:, 1] - UV[:, 0], UV[:, 2] - UV[:, 0]]
    for a, ij in enumerate(AXES):
        pp = np.c_[P[:, 1][:, ij] - P[:, 0][:, ij], P[:, 2][:, ij] - P[:, 0][:, ij]]; s = (pp * uu).sum(1) / ((pp * pp).sum(1) + 1e-12); r = np.abs(pp * s[:, None] - uu).max(1); r[(s < .05) | (s > 20)] = np.inf; b = r < res - 1e-5; res[b] = r[b]; ax[b] = a; sc[b] = s[b]; off[b] = (UV[:, 0] - s[:, None] * P[:, 0][:, ij])[b]
    return ax, sc, off, res

def blends(k, g):
    """Second UVs (T,3,2), second layer (T,) and weight (T,3). Weight 0 where nothing meets."""
    names = list(k.atlas); T = len(g['P']); P = g['P'].astype(np.float64); UV = g['UV'].astype(np.float64); L = g['L'].astype(int); U2 = g['UV'].copy(); L2 = L.copy(); W = np.zeros((T, 3), np.float32); nat = np.isin(L, [i for i, n in enumerate(names) if n in NATURAL])
    ax, sc, off, res = projections(P, UV); nat &= res < 4e-3
    if not nat.any(): return U2, L2, W
    idx = np.where(nat)[0]; key = np.c_[L[idx], ax[idx], np.round(sc[idx] * 200), np.round(off[idx] * 50)].astype(np.int64); uk, kid = np.unique(key, axis=0, return_inverse=True); kid = kid.ravel(); K = len(uk); rep = np.zeros((K, 6)); rep[kid] = np.c_[L[idx], ax[idx], sc[idx], off[idx], np.zeros(len(idx))]
    p = P[idx]; v = np.unique(np.round(np.c_[p.reshape(-1, 3) * 1000, g['N'][idx].reshape(-1, 3) * 40]).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1, 3); e = [p[:, (i + 1) % 3] - p[:, i] for i in range(3)]; n = [np.linalg.norm(x, axis=1) + 1e-12 for x in e]; ang = np.stack([np.arccos(np.clip(-(e[i] * e[i - 1]).sum(1) / (n[i] * n[i - 1]), -1, 1)) for i in range(3)], 1)
    pair, inv = np.unique(v.ravel() * K + np.repeat(kid, 3), return_inverse=True); share = np.bincount(inv.ravel(), ang.ravel()); pv, pk = pair // K, pair % K; start = np.searchsorted(pv, np.arange(v.max() + 2)); count = np.diff(start)
    c = count[v.ravel()]; tri = np.repeat(np.repeat(np.arange(len(idx)), 3), c); at = np.repeat(start[v.ravel()], c) + (np.arange(c.sum()) - np.repeat(np.cumsum(c) - c, c)); other = pk[at] != kid[tri]; tri, at = tri[other], at[other]
    if len(tri) == 0: return U2, L2, W
    tk, ti = np.unique(tri.astype(np.int64) * K + pk[at], return_inverse=True); s = np.bincount(ti.ravel(), share[at]); t_, k_ = tk // K, tk % K; s = s * np.where(rep[k_, 0] != rep[kid[t_], 0], 8., 1.);  # another material matters more than another projection of this one
    o = np.lexsort((-s, t_)); first = np.unique(t_[o], return_index=True)[1]; t_, k_ = t_[o][first], k_[o][first]
    lp, li = np.unique(pv * 64 + rep[pk, 0].astype(np.int64), return_inverse=True); lshare = np.bincount(li.ravel(), share)   # the same shares per material, whatever its projection
    def look(keys, vals, q): j = np.minimum(np.searchsorted(keys, q), len(keys) - 1); return np.where(keys[j] == q, vals[j], 0.)
    def of(vv, kk, mat): return np.where(mat, look(lp, lshare, vv * 64 + rep[kk, 0].astype(np.int64)), look(pair, share, vv * K + kk))
    vv = v[t_]; mat = rep[k_, 0] != rep[kid[t_], 0]; mine = np.stack([of(vv[:, i], kid[t_], mat) for i in range(3)], 1); theirs = np.stack([of(vv[:, i], k_, mat) for i in range(3)], 1); r = rep[k_]; a = r[:, 1].astype(int); pt = p[t_]; ij = np.array(AXES)[a]; q = np.take_along_axis(pt, np.repeat(ij[:, None], 3, 1), 2); f = idx[t_]
    U2[f] = (q * r[:, 2, None, None] + r[:, None, 3:5]).astype(np.float32); L2[f] = r[:, 0].astype(int); W[f] = (theirs / (mine + theirs)).astype(np.float32); return U2, L2, W
