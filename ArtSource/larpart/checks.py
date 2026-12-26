"""Sanity checks that catch export mistakes a renderer would hide (Blender draws both sides of a face, Unity does not)."""
import numpy as np
from . import bl, ape, ape_shape as A
def ape_orientation():
    d = np.load(ape.CACHE + '/half_6200.npz'); V, T, tag = d['open'], d['t'], d['tag']; fn = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12; c = V[T].mean(1); tt = tag[T[:, 0]]; r = {}
    S = A.Mirrored(A.sculpt()); b = tt == 0; r['body'] = float(((fn[b] * S.grad(c[b])).sum(1) > 0).mean()); k = tt == 2; r['tongue_top'] = float((fn[k & (c[:, 2] > np.median(c[k, 2]))][:, 2] > 0).mean())
    k = tt == 3; q = c[k] - A.EYE; rad = np.linalg.norm(q, axis=1); out = rad > A.EYE_R * 1.012 + .0035; r['lids_outer'] = float(((fn[k][out] * q[out]).sum(1) > 0).mean())
    k = np.where(tt == 1)[0]; vals = []; 
    for i in range(8): j = k[i * len(k) // 8:(i + 1) * len(k) // 8]; m = c[j].mean(0); vals.append(((fn[j] * (c[j] - m)).sum(1) > 0).mean())
    r['teeth'] = float(np.mean(vals)); return r
if __name__ == '__main__': bl.reset(); print(ape_orientation())
