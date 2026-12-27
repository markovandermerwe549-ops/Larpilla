"""Where LarpBux lie about: places an ape can really get to, well apart, the high and far ones first. Reads what the reachability test wrote."""
from . import paths
import csv, json, sys, numpy as np
from .export_map import WORLD
def build(name, reach, n=96):
    R = np.array([[float(v) for v in l] for l in csv.reader(open(reach))]); P = R[R[:, 3] > 0, :3]; W = np.array(WORLD[name], float); off = np.array([-W[0], W[2], -W[1]])
    marks = [l.strip().split(',') for l in open(paths.ASSETS + f'/../../Tools/HeadlessTests/Maps/{name}.marks.csv')]; spawn = np.array([[float(v) for v in m[1:4]] for m in marks if m[0] in ('spawn', 'portal', 'scale', 'questboard', 'fishbook', 'rodrack', 'baitbar')])
    d = np.linalg.norm(P[:, None] - spawn[None], axis=2).min(1); high = np.clip((P[:, 1] - 1) / 8, 0, 1); worth = np.clip(d / 25, .15, 1) * (.75 + .9 * high); got = [int(np.argmax(worth))]; near = np.linalg.norm(P - P[got[0]], axis=1)
    for _ in range(n - 1): i = int(np.argmax(np.minimum(near, 14) * worth)); got.append(i); near = np.minimum(near, np.linalg.norm(P - P[i], axis=1))
    Q = P[got] + off + [0, .50, 0]; rank = np.argsort(np.argsort(worth[got])) / n; json.dump(dict(map=name, spots=[dict(at=dict(zip('xyz', q.round(2).tolist())), worth=int(5 + 5 * (r > .5) + 10 * (r > .85))) for q, r in zip(Q, rank)]), open(paths.ASSETS + f'/Resources/Coins{name}.json', 'w'), separators=(',', ':')); print(len(Q), 'coins, closest two', np.round(min(np.linalg.norm(Q[i] - Q[j]) for i in range(n) for j in range(i)), 1), 'm apart, heights', Q[:, 1].min().round(1), Q[:, 1].max().round(1))
if __name__ == '__main__': build(sys.argv[1], sys.argv[2])
