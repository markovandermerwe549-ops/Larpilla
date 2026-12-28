"""Packs what the robot did in the training yard into one small file for the coach in the game.

Record first:  LARP_COACH=<folder> Tools/HeadlessTests/run.sh --test=Larpilla.Tests.CoachTests
Then:          python -m larpart.coach <folder>
"""
import sys, struct, numpy as np
from . import paths
from .export_map import WORLD
from .maps.yard import BELLS
RATE = 18
def main(folder):
    W = np.array(WORLD['Plaza'], float); off = np.array([-W[0], W[2], -W[1]]); films = []
    for name, *_ in BELLS:
        d = open(f'{folder}/{name.replace(" ", "_")}.film', 'rb').read(); n = struct.unpack('<i', d[:4])[0]; a = np.frombuffer(d[4:], np.dtype([('v', '<f4', (6, 3)), ('t', 'u1')]), n); films.append((name, a['v'].astype(float), a['t']))
    origin = np.mean([f[1][:, 0].mean(0) for f in films], 0); out = struct.pack('<B3f', len(films), *(origin + off).tolist()); s16 = lambda v, u: np.clip(np.round(v / u), -32767, 32767).astype('<i2').tobytes(); s8 = lambda v: np.clip(np.round(v * 127), -127, 127).astype('i1').tobytes()
    for name, v, t in films:
        out += struct.pack('<B', len(name)) + name.encode() + struct.pack('<BH', RATE, len(v))
        for q, k in zip(v, t): out += s16(q[0] - origin, .002) + s8(q[1] / max(np.linalg.norm(q[1]), 1e-6)) + s16(q[2] - q[0], .001) + s16(q[3] - q[0], .001) + s8(q[4]) + s8(q[5]) + bytes([k])
    p = paths.ASSETS + '/Resources/Coach.bytes'; open(p, 'wb').write(out); print(len(out), 'bytes', [(n, round(len(v) / RATE, 1)) for n, v, _ in films])
if __name__ == '__main__': main(sys.argv[1])
