"""The face of LARPILLA: the ape in its cardboard crown.  python -m larpart.icon [out.png size samples background fur]"""
import sys, numpy as np, bpy
from . import paths, bl, ape, ape_export as X, ape_preview as PV, cosmetics as C
a = sys.argv[1:] + [paths.ASSETS + '/UserInterface/Branding/T_Icon.png', '1024', '72', '#f0b429', '#2f86e8'][len(sys.argv) - 1:]; out, size, spp, back, fur = a[0], int(a[1]), int(a[2]), a[3], a[4]; bl.reset(); rig, objs, _ = X.assemble(False)
def key(n, v): [setattr(o.data.shape_keys.key_blocks[n], 'value', v) for o in objs if o.data.shape_keys and n in o.data.shape_keys.key_blocks]
key('Smile', 1.); key('MouthOpen', .42)
for m in bpy.data.materials:
    if m.node_tree and 'FurColor' in m.node_tree.nodes: m.node_tree.nodes['FurColor'].outputs[0].default_value = tuple(2.6 * c for c in bl.srgb(fur)) + (1,)
PV.spin(rig, 'Head', (0, 0, 1), -5); PV.aim(rig, 'UpperArm_L', (.62, -.10, -.55)); PV.aim(rig, 'UpperArm_R', (-.62, -.10, -.55))
atlas = bpy.data.images.load(C.TEX + '/T_Props.png'); m = bpy.data.materials.new('props'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .62; t = nt.nodes.new('ShaderNodeTexImage'); t.image = atlas; vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1
nt.links.new(t.outputs[0], mx.inputs[6]); nt.links.new(vc.outputs[0], mx.inputs[7]); nt.links.new(mx.outputs[2], b.inputs['Base Color']); d = np.load(f'{C.WORK}/crown_cardboard.npz'); bpy.context.view_layer.update(); hb = rig.pose.bones['Head']; move = np.array(hb.matrix @ hb.bone.matrix_local.inverted())
for n in {k.split('|')[0] for k in d.files}:
    P, Nn, UV, Cc = (d[f'{n}|{x}'] for x in 'PNUC'); P = P.reshape(-1, 3) @ move[:3, :3].T + move[:3, 3]; Nn = Nn.reshape(-1, 3) @ move[:3, :3].T; o = bl.mesh_obj(n, P, np.arange(len(P)).reshape(-1, 3), uvs={'UVMap': UV.reshape(-1, 2)}, mat=m); o.data.normals_split_custom_set(Nn.astype(np.float32).tolist()); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); q = Cc.reshape(-1, 4).copy(); q[:, :3] = q[:, :3] ** 2 * 2; q[:, 3] = 1; a.data.foreach_set('color', q.astype(np.float32).ravel())
w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (*bl.srgb('#7f8a96'), 1); bg.inputs[1].default_value = .8
bl.area((1.3, -1.9, 1.9), (0, 0, .78), .9, 62, '#fff0d8'); bl.area((-1.7, -1.1, .9), (0, 0, .78), 1.3, 26, '#bcd8ff'); bl.area((.9, 1.3, 1.6), (0, 0, .85), .7, 95, '#ffe6b0'); bl.area((-1.1, 1.2, 1.1), (0, 0, .80), .7, 70, '#ffffff')
bl.camera((.10, -1.62, .80), (.0, 0, .818), 95); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = 4; bl.render(out, size, size, spp, transparent=True)
# the backdrop goes in afterwards, so it is exactly the colour that was asked for
import cv2; x = cv2.imread(out, -1).astype(np.float32); A = x[..., 3:] / 255; h = np.array([int(back[i:i + 2], 16) for i in (5, 3, 1)], np.float32); yy, xx = np.mgrid[0:size, 0:size] / size - .5; g = (1.10 - .55 * (xx ** 2 + (yy + .05) ** 2) ** .5)[..., None]; y = x[..., :3] * A + np.clip(h * g, 0, 255) * (1 - A); cv2.imwrite(out, np.clip(y, 0, 255).astype(np.uint8))
