"""Key art for the store: the monkeys and the title, see-through.

python -m larpart.cover <hero|landscape|square|portrait|logo> scale samples, for each of them, then python -m larpart.cover_mix scale
"""
import sys, os, json, math, numpy as np
import bpy; from mathutils import Matrix; from . import bl, ape_export as X, ape_preview as PV, cosmetics as C, paths
which, scale, spp = sys.argv[1], float(sys.argv[2]), int(sys.argv[3]); OUT = paths.CACHE + '/store/'; os.makedirs(OUT, exist_ok=True); bl.reset(); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = int(sys.argv[4]) if len(sys.argv) > 4 else 4
def prop_mat(name, atlas, rough):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = rough; t = nt.nodes.new('ShaderNodeTexImage'); t.image = atlas; vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(vc.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs['Base Color']); return m
PM = prop_mat('props', bpy.data.images.load(C.TEX + '/T_Props.png'), .5)
def mesh(name, d, n, M):
    P, N, UV, Cc = (d[f'{n}|{x}'] for x in 'PNUC'); P = P.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; N = N.reshape(-1, 3) @ M[:3, :3].T; o = bl.mesh_obj(name, P, np.arange(len(P)).reshape(-1, 3), uvs={'UVMap': UV.reshape(-1, 2)}, mat=PM); o.data.normals_split_custom_set(N.astype(np.float32).tolist()); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); q = Cc.reshape(-1, 4).copy(); q[:, :3] = q[:, :3] ** 2 * 2; q[:, 3] = 1; a.data.foreach_set('color', q.astype(np.float32).ravel()); return o
def monkey(at, yaw, size, colour, face, arms, wear=(), head=(0, 0, 0), lids=(0, 0), curl=()):
    before = set(bpy.data.materials); rig, objs, _ = X.assemble(False)
    for m in set(bpy.data.materials) - before:
        if m.node_tree and 'FurColor' in m.node_tree.nodes: m.node_tree.nodes['FurColor'].outputs[0].default_value = tuple(2.6 * v for v in bl.srgb(colour)) + (1,)
    for o in objs:
        if o.data.shape_keys:
            for k in o.data.shape_keys.key_blocks[1:]: k.value = face.get(k.name, 0)
    PV.blink(rig, *lids)
    for axis, deg in zip(((1, 0, 0), (0, 1, 0), (0, 0, 1)), head): PV.spin(rig, 'Head', axis, deg)
    for side, (u, f, h) in arms.items(): PV.aim(rig, 'UpperArm' + side, u); PV.aim(rig, 'Forearm' + side, f); PV.aim(rig, 'Hand' + side, h)
    for side, amount in curl: PV.curl(rig, side, amount)
    W = Matrix.Translation(at) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(size, 4); bpy.context.view_layer.update()
    for key in wear:
        d = np.load(f'{C.WORK}/{key}.npz'); info = json.load(open(f'{C.OUT}/{key}.json'))
        for p in info['parts']:
            b = rig.pose.bones[p['bone']]; mesh(key + p['name'], d, p['name'], np.array(W @ b.matrix @ b.bone.matrix_local.inverted()))
    rig.matrix_world = W @ rig.matrix_world; bpy.context.view_layer.update(); return rig
UP = lambda x, out=.62, top=.12, tilt=.08: ((out * x, -.14, .62), (top * x, -.12, 1), (tilt * x, -.10, 1)); DOWN = lambda x: ((.45 * x, -.10, -.85), (.20 * x, -.45, -.80), (.10 * x, -.60, -.70)); WAVE = lambda x: ((.80 * x, -.12, .30), (.16 * x, -.20, 1), (.30 * x, -.10, 1))
if which == 'logo':
    d = np.load(paths.CACHE + '/props/logo.npz'); print('groups', {k.split('|')[0] for k in d.files}); made = [mesh(n, d, n, np.eye(4)) for n in {k.split('|')[0] for k in d.files} if n not in ('8ape', '9crown')]; al = np.concatenate([bl.coords(o) for o in made]); print('bounds', al.min(0).round(3), al.max(0).round(3)); c = (al.min(0) + al.max(0)) / 2; w, h = al.max(0)[0] - al.min(0)[0], al.max(0)[2] - al.min(0)[2]
    bl.world('#ffffff', .9); bl.area((c[0] + 1.5, -3, c[2] + 2.5), tuple(c), 1.5, 160, '#fff2dc'); bl.area((c[0] - 2.5, -2.5, c[2] + .5), tuple(c), 2, 70, '#dfeaff'); W = int(4000 * scale); H = int(W * (h * 1.06) / (w * 1.06)); bl.camera((c[0], c[1] - 6, c[2]), tuple(c), ortho=w * 1.06); bl.render(OUT + 'logo.png', W, H, spp, transparent=True); sys.exit()
SM = dict(Smile=1, MouthOpen=.75)
monkey((0, 0, 0), 0, 1.0, '#2f86e8', SM, {'_L': UP(1), '_R': UP(-1)}, ('crown_cardboard',), (-4, 0, 0))
monkey((-.66, .16, -.07), 14, .97, '#26baba', dict(Smile=1, MouthOpen=.3), {'_L': DOWN(1), '_R': WAVE(-1)}, ('glasses_aviator', 'neck_medallion'), (0, 0, -6))
monkey((.68, .18, -.06), -14, .97, '#f07a28', dict(Smile=1, MouthOpen=1), {'_L': WAVE(1), '_R': DOWN(-1)}, ('hat_propeller',), (0, 0, 8))
monkey((-.38, .74, .16), 8, .97, '#a458e2', dict(Smile=.8, Surprised=.4, MouthOpen=.4), {'_L': DOWN(1), '_R': UP(-1)}, ('hat_wizard', 'neck_scarf'), (0, 0, 4))
monkey((.42, .78, .17), -8, .97, '#e83a2f', dict(Smile=1, MouthOpen=.9), {'_L': UP(1), '_R': DOWN(-1)}, ('helm_horns',), (0, 0, -4))
if which != 'portrait':
    monkey((-1.18, .62, .02), 20, .97, '#3ebe60', dict(Smile=1, MouthOpen=.6), {'_L': DOWN(1), '_R': UP(-1)}, ('hat_banana',), (0, 0, -4)); monkey((1.20, .64, .02), -20, .97, '#f070b0', dict(Smile=1, MouthOpen=.5), {'_L': UP(1), '_R': DOWN(-1)}, ('ears_headphones',), (0, 0, 4))
w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (*bl.srgb('#a99a80'), 1); bg.inputs[1].default_value = .85
bl.area((1.8, -2.6, 2.6), (0, 0, .7), 1.3, 150, '#fff0d8'); bl.area((-2.4, -1.7, 1.2), (0, 0, .7), 1.8, 60, '#cfe2ff'); bl.area((1.6, 2.2, 2.0), (0, .3, .8), 1.4, 260, '#ffe3a8'); bl.area((-1.8, 2.1, 1.7), (0, .3, .8), 1.4, 210, '#fff4e0')
size, cam = dict(hero=((3000, 900), ((0, -4.7, .86), (0, 0, .725), 64.5)), landscape=((2560, 1440), ((0, -3.6, 1.00), (0, 0, 1.09), 54)), square=((1440, 1440), ((0, -3.6, 1.00), (0, 0, 1.075), 76)), portrait=((1008, 1440), ((0, -3.6, 1.00), (0, 0, 1.11), 72)))[which]
bl.camera(*cam); bl.render(OUT + which + '_apes.png', int(size[0] * scale), int(size[1] * scale), spp, transparent=True)
