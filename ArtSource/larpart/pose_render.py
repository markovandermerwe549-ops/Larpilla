"""Renders poses exported by the game's own poser on the real character, to judge the animation before it reaches an engine."""
from . import paths
import sys, json, numpy as np, bpy
from mathutils import Matrix, Vector, Quaternion
from . import bl, ape_export as X
M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float); Mi = np.linalg.inv(M)
def apply(rig, bones, shot):
    for i, b in enumerate(bones):
        pb = rig.pose.bones[b]; q = shot['rot'][i]; R = np.array(Quaternion((q[3], q[0], q[1], q[2])).to_matrix()); Rb = Matrix((Mi @ R @ M).tolist()); p = Vector((Mi @ np.array(shot['pos'][i])).tolist()); pb.matrix = Matrix.Translation(p) @ (Rb @ pb.bone.matrix_local.to_3x3()).to_4x4(); bpy.context.view_layer.update()
if __name__ == '__main__':
    d = json.load(open(paths.CACHE + '/poses.json')); name = sys.argv[1]; shot = next(s for s in d['shots'] if s['name'] == name); bl.reset(); rig, objs, _ = X.assemble(False); apply(rig, d['bones'], shot); z = (Mi @ np.array(shot['pos'][5]))[2]
    if not name.startswith('climb'): g = bl.mesh_obj('g', [[-4, -4, 0], [4, -4, 0], [4, 4, 0], [-4, 4, 0]], [[0, 1, 2, 3]], mat=bl.mat('g', '#5f7a45'))
    else:
        n = 24; a = np.linspace(0, 2 * np.pi, n, endpoint=False); y = -float(sys.argv[2]) if len(sys.argv) > 2 else -.55; V = np.vstack([np.c_[.3 * np.cos(a), y + .3 * np.sin(a), np.full(n, z - 2)], np.c_[.3 * np.cos(a), y + .3 * np.sin(a), np.full(n, z + 2)]]); bl.mesh_obj('t', V, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], mat=bl.mat('t', '#7a5a3a'))
    bl.world('#8fa3b5', .8); bl.area((2.2, -2.2, z + 2), (0, 0, z - .3), 1.4, 110, '#ffe3c0'); bl.area((-2.4, 1.2, z + 1), (0, 0, z - .3), 1.4, 60, '#a9d0ff'); bl.camera((1.9, -1.75, z + .22), (0, 0, z - .28), 48); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = 1; bl.render(paths.CACHE + f'/q_{name}.png', 400, 400, 12)
