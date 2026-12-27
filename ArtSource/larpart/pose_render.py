"""Renders poses exported by the game's own poser on the real character, to judge the animation before it reaches an engine."""
from . import paths
import sys, json, numpy as np, bpy
from mathutils import Matrix, Vector, Quaternion
from . import bl, ape_export as X, legs as L
M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float); Mi = np.linalg.inv(M)
def apply(rig, bones, shot):
    for i, b in enumerate(bones):
        pb = rig.pose.bones[b]; q = shot['rot'][i]; R = np.array(Quaternion((q[3], q[0], q[1], q[2])).to_matrix()); Rb = Matrix((Mi @ R @ M).tolist()); p = Vector((Mi @ np.array(shot['pos'][i])).tolist()); pb.matrix = Matrix.Translation(p) @ (Rb @ pb.bone.matrix_local.to_3x3()).to_4x4(); bpy.context.view_layer.update()
def wear_legs(shot):
    """The clip-on legs, bent the way the game bends them."""
    d = np.load(L.WORK + '/leg.npz'); V, T, U, W = L.both(*(d[k] for k in 'VTUW')); joints = [L.HIP, L.KNEE, L.KNEE, L.ANKLE, L.BALL]; P = np.zeros_like(V)
    for i in range(10):
        q = shot['turns'][i]; R = Mi @ np.array(Quaternion((q[3], q[0], q[1], q[2])).to_matrix()) @ M; P += W[:, i:i + 1] * ((V - joints[i % 5] * [1 if i < 5 else -1, 1, 1]) @ R.T + Mi @ np.array(shot['legs'][i]))
    m = X.material(); [setattr(n, 'image', bpy.data.images.load(L.TEX + ('/T_ApeLegs_Normal.png' if 'Normal' in n.image.name else '/T_ApeLegs_Albedo.png'))) for n in m.node_tree.nodes if n.type == 'TEX_IMAGE']
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE': n.image.alpha_mode = 'CHANNEL_PACKED'; n.image.colorspace_settings.name = 'Non-Color' if 'Normal' in n.image.name else 'sRGB'
    return bl.mesh_obj('legs', P, T, uvs={'UVMap': U.reshape(-1, 2)}, mat=m)
if __name__ == '__main__':
    d = json.load(open(paths.CACHE + '/poses.json')); name = sys.argv[1]; shot = next(s for s in d['shots'] if s['name'] == name); bl.reset(); rig, objs, _ = X.assemble(False); apply(rig, d['bones'], shot); wear_legs(shot); z = (Mi @ np.array(shot['pos'][5]))[2]
    if not name.startswith('climb'): g = bl.mesh_obj('g', [[-4, -4, 0], [4, -4, 0], [4, 4, 0], [-4, 4, 0]], [[0, 1, 2, 3]], mat=bl.mat('g', '#5f7a45'))
    else:
        y = -shot['wall']; bl.mesh_obj('t', [[-3, y, z - 3], [3, y, z - 3], [3, y, z + 3], [-3, y, z + 3]], [[0, 1, 2, 3]], mat=bl.mat('t', '#7a5a3a'))
    bl.world('#8fa3b5', .8); bl.area((2.2, -2.2, z + 2), (0, 0, z - .3), 1.4, 110, '#ffe3c0'); bl.area((-2.4, 1.2, z + 1), (0, 0, z - .3), 1.4, 60, '#a9d0ff'); bl.camera((1.9, .55, z + .15) if name.startswith('climb') else (1.45, -1.55, z + .12), (0, 0, z - .24), 54); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = 1; bl.render(paths.CACHE + f'/q_{name}.png', 400, 400, 12)
