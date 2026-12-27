"""Contact sheets of fish, rendered with their real texture. python -m larpart.fishview out.png key,key... [size]"""
import sys, os, numpy as np, cv2
from . import paths, bl
from .fishkit import *
def show(items, out, cols=5, w=420, h=230, lod=0, turnby=28, up=.22):
    import bpy; bl.reset(); bl.world('#7f97a5', 1.0); bl.area((1.6, -1.4, 1.8), (0, 0, 0), 1.2, 70); bl.area((-1.2, -1.2, -.6), (0, 0, 0), 1.0, 14, '#9fd0ff'); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 14; s.cycles.use_denoising = False; s.cycles.max_bounces = 2; s.render.resolution_x, s.render.resolution_y = w, h; s.render.threads_mode = 'FIXED'; s.render.threads = 2; s.view_settings.view_transform = 'Standard'; ims = []; tmp = f'{paths.CACHE}/_fish{os.getpid()}'
    for b_ in items:
        pic = b_['pic']; f = type('F', (), dict(key=b_['key'])); cv2.imwrite(tmp + '.png', (np.clip(pic[..., 2::-1], 0, 1) * 255 + .5).astype(np.uint8)); a = b_['lod'][lod]; F = a['F'][:, ::-1]; P = np.c_[a['P'][:, 2], -a['P'][:, 0], a['P'][:, 1]]; N = np.c_[a['N'][:, 2], -a['N'][:, 0], a['N'][:, 1]]; uv = a['UV'] / [W, H]; uv[:, 1] = 1 - uv[:, 1]
        im = bpy.data.images.load(tmp + '.png', check_existing=False); im.pack(); m = bpy.data.materials.new(f.key); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .38; b.inputs['Specular IOR Level'].default_value = .4
        if pic[..., 3].max() > .05 or (a['C'][:, 3] < .5).any(): b.inputs['Emission Strength'].default_value = 0.
        o = bl.mesh_obj(f.key, P, F, uvs={'UVMap': uv[F].reshape(-1, 2)}, mat=m); o.data.normals_split_custom_set_from_vertices(N.astype(np.float32).tolist()); lo, hi = P.min(0), P.max(0); c = (lo + hi) / 2; r = max((hi - lo)[0] * .56, (hi - lo)[2] * .56 * w / h, (hi - lo)[1] * .5); q = np.radians(turnby); d = np.array([np.sin(q), -np.cos(q), up]); d /= np.linalg.norm(d); bl.camera(tuple(c + d * r * 4.3), tuple(c), 70); s.render.filepath = tmp + 'r.png'; bpy.ops.render.render(write_still=True); q = cv2.imread(tmp + 'r.png'); cv2.putText(q, f'{f.key} {len(F)}', (6, h - 8), cv2.FONT_HERSHEY_SIMPLEX, .42, (20, 20, 20), 2, cv2.LINE_AA); cv2.putText(q, f'{f.key} {len(F)}', (6, h - 8), cv2.FONT_HERSHEY_SIMPLEX, .42, (240, 240, 240), 1, cv2.LINE_AA); ims.append(q); bpy.data.objects.remove(o)
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    cv2.imwrite(out, np.vstack([np.hstack(ims[i:i + cols]) for i in range(0, len(ims), cols)]))
