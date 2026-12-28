"""Kit -> lightmap UVs -> Cycles light bake (static group A, animated group B) -> encoded lightmaps -> FBX + collision + layout."""
from . import paths
import sys, os, json, time, importlib, numpy as np
WORK = paths.CACHE + '/maps'; ASSETS = paths.ASSETS; LM_RANGE = 6.0
sys.setrecursionlimit(10000)

def geometry(k):
    """Flattens the kit into arrays and packs a lightmap chart for every surface."""
    import xatlas
    p = k.p; n = [len(q['P']) for q in p]; cat = lambda key: np.concatenate([np.asarray(q[key], np.float32) for q in p]); rep = lambda key: np.repeat(np.array([float(q[key]) for q in p], np.float32), n)
    g = dict(P=cat('P'), UV=cat('UV'), N=cat('N'), C=cat('C'), L=rep('L'), E=rep('E'), G=rep('G'), lm=rep('lm')); t0 = time.time()
    # weld corners that share position and normal so charts can span smooth surfaces; planar neighbours merge too
    T = len(g['P']); pos = g['P'].reshape(-1, 3); nor = g['N'].reshape(-1, 3); key = np.round(np.c_[pos * 2000, nor * 40]).astype(np.int64); key = np.c_[key, np.repeat((g['lm'] * 100).astype(np.int64), 3)]; _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); F = inv.reshape(-1, 3); at = xatlas.Atlas(); order = []
    for s in np.unique(g['lm']):
        f = np.where(g['lm'] == s)[0]
        for part in np.array_split(f, max(1, len(f) // 9000)): u, ix = np.unique(F[part], return_inverse=True); at.add_mesh((pos[first[u]] * float(s)).astype(np.float32), ix.reshape(-1, 3).astype(np.uint32), nor[first[u]].astype(np.float32)); order.append(part)
    co = xatlas.ChartOptions(); co.max_iterations = 1; co.normal_deviation_weight = 2.0; co.max_cost = 3.0; po = xatlas.PackOptions(); po.resolution = k.flags.get('lm_res', 2048); po.padding = 3; po.bilinear = True; po.create_image = False; po.bruteForce = False; at.generate(co, po); LU = np.zeros((T, 3, 2), np.float32)
    for i, part in enumerate(order): vm, ix, uv = at[i]; LU[part] = uv[ix]
    g['LU'] = LU; A = np.linalg.norm(np.cross(g['P'][:, 1] - g['P'][:, 0], g['P'][:, 2] - g['P'][:, 0]), axis=1).sum() / 2; e1, e2 = LU[:, 1] - LU[:, 0], LU[:, 2] - LU[:, 0]; ua = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum() / 2; print(f'{k.name}: {T} tris, {A:.0f} m2, charts {at.chart_count}, atlases {at.atlas_count}, coverage {ua:.2f}, {np.sqrt(ua * po.resolution ** 2 / A):.1f} texels/m, {time.time() - t0:.1f}s'); assert at.atlas_count == 1, 'lightmap spilled to a second page'; return g

def to_blender(k, g, name='bake'):
    import bpy; from . import bl; from .kit import average
    T = len(g['P']); names = list(k.atlas); avg = np.array([average(n) for n in names]); o = bl.mesh_obj(name, g['P'].reshape(-1, 3), np.arange(T * 3).reshape(-1, 3), uvs={'UVMap': g['UV'].reshape(-1, 2), 'Lightmap': g['LU'].reshape(-1, 2)}); me = o.data; assert len(me.polygons) == T, (len(me.polygons), T); me.normals_split_custom_set(g['N'].reshape(-1, 3).tolist()); col = np.ones((T * 3, 4), np.float32); col[:, :3] = np.clip(avg[g['L'].astype(int)][:, None] * g['C'][..., :3] * .92, 0, .88).reshape(-1, 3); a = me.color_attributes.new('Alb', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', col.ravel()); return o

def lights(k, group):
    import bpy; from . import bl; from mathutils import Vector; r = []
    for l in k.lights:
        if group is not None and l['group'] != group: continue
        d = bpy.data.lights.new('L', l['kind']); d.energy = l['power']; d.color = bl.srgb(l['color'])
        if l['kind'] == 'AREA': d.shape = 'RECTANGLE'; d.size, d.size_y = l['size']; d.spread = np.radians(160)
        elif l['kind'] == 'SUN': d.angle = l['angle'] or .02
        elif l['kind'] == 'SPOT': d.spot_size = np.radians(l['angle'] or 60); d.spot_blend = .6; d.shadow_soft_size = l['radius']
        else: d.shadow_soft_size = l['radius']
        o = bl.link(bpy.data.objects.new('L', d)); o.location = l['pos']; o.rotation_euler = Vector(l['dir']).to_track_quat('-Z', 'Y').to_euler(); r.append(o)
    return r

def denoise(img, tmp):
    """Intel Open Image Denoise with its lightmap filter."""
    import subprocess, pyoidn; root = os.path.dirname(pyoidn.__file__) + '/oidn'; h, w = img.shape[:2]
    with open(tmp + '_in.pfm', 'wb') as f: f.write(f'PF\n{w} {h}\n-1.0\n'.encode()); f.write(np.ascontiguousarray(img, '<f4').tobytes())
    subprocess.run([root + '/bin/oidnDenoise', '-f', 'RTLightmap', '--hdr', tmp + '_in.pfm', '-o', tmp + '_out.pfm', '-d', 'cpu'], check=True, env={**os.environ, 'LD_LIBRARY_PATH': root + '/lib'}, stdout=subprocess.DEVNULL)
    with open(tmp + '_out.pfm', 'rb') as f: f.readline(); f.readline(); f.readline(); r = np.frombuffer(f.read(), '<f4').reshape(h, w, 3).copy()
    os.remove(tmp + '_in.pfm'); os.remove(tmp + '_out.pfm'); return r

def sky(k, on=True, show=False):
    """World light. A flat colour indoors, a horizon-to-zenith gradient outdoors."""
    import bpy; from . import bl; c, e = k.flags.get('sky', ('#000000', 0.)); e = k.flags.get('sky_show', e) if show else e; bl.world(c, e if on else 0.)
    if not on or not k.flags.get('sky_top'): return
    nt = bpy.context.scene.world.node_tree; bg = nt.nodes['Background']; tc = nt.nodes.new('ShaderNodeTexCoord'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); cr = nt.nodes.new('ShaderNodeValToRGB'); mp = nt.nodes.new('ShaderNodeMapRange'); mp.inputs[1].default_value = -.15; nt.links.new(tc.outputs['Generated'], sp.inputs[0]); nt.links.new(sp.outputs[2], mp.inputs[0]); nt.links.new(mp.outputs[0], cr.inputs[0]); el = cr.color_ramp.elements; el[0].color = (*bl.srgb(k.flags['sky_low']), 1); el[0].position = .12; el[1].color = (*bl.srgb(k.flags['sky_top']), 1); el[1].position = .72; nt.links.new(cr.outputs[0], bg.inputs[0])

def foliage_obj(k, attr=None):
    """Greenery as one double-sided mesh. attr: per-vertex colour to attach."""
    import bpy; from . import bl; a = k.fol.arrays() if getattr(k, 'fol', None) else None
    if not a: return None, None
    o = bl.mesh_obj('Foliage', a['V'], a['F']); o.data.normals_split_custom_set_from_vertices(a['N'].astype(np.float32).tolist()); c = np.ones((len(a['V']), 4), np.float32); c[:, :3] = np.clip(a['C'] if attr is None else attr, 0, None); ca = o.data.color_attributes.new('Alb', 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set('color', c.ravel()); return o, a

def bake(k, g, group, spp, threads=4, res=None):
    import bpy; from . import bl
    bl.reset(); o = to_blender(k, g); m = bl.mat('m', rough=1.); nt = m.node_tree; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Alb'; b = nt.nodes['Principled BSDF']; b.inputs['Specular IOR Level'].default_value = 0; nt.links.new(a.outputs[0], b.inputs['Base Color']); res = res or k.flags.get('lm_res', 2048); im = bpy.data.images.new('lm', res, res, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'; im.generated_color = (0, 0, 0, 0); t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.nodes.active = t; o.data.materials.append(m); lights(k, group); sky(k, group == 0); fo, fa = foliage_obj(k)
    if fo: fm = m.copy(); fo.data.materials.append(fm); fm.node_tree.nodes.active = fm.node_tree.nodes['Principled BSDF']
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = spp; s.cycles.max_bounces = 5; s.cycles.diffuse_bounces = 4; s.cycles.use_adaptive_sampling = False; s.cycles.sample_clamp_indirect = 8; s.render.threads_mode = 'FIXED'; s.render.threads = threads; o.data.uv_layers.active = o.data.uv_layers['Lightmap']; bl.active(o); t0 = time.time(); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=6, margin_type='EXTEND', use_clear=True, uv_layer='Lightmap'); px = np.empty(res * res * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(res, res, 4)[..., :3]; d = f'{WORK}/{k.name}'; np.save(f'{d}/raw{group}.npy', px.astype(np.float16)); r = np.maximum(denoise(px, f'{d}/g{group}'), 0); np.save(f'{d}/lm{group}.npy', r.astype(np.float16)); print(f'{k.name} group {group}: baked {spp} spp in {time.time() - t0:.0f}s, mean {r.mean():.3f}, p99 {np.percentile(r, 99):.2f}')
    if fo:
        t0 = time.time(); ca = fo.data.color_attributes.new('Lit', 'FLOAT_COLOR', 'POINT'); fo.data.color_attributes.active_color = ca; s.render.bake.target = 'VERTEX_COLORS'; s.cycles.samples = max(48, spp); bl.active(fo); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, target='VERTEX_COLORS'); px = np.empty(len(fa['V']) * 4, np.float32); fo.data.color_attributes['Lit'].data.foreach_get('color', px); np.save(f'{d}/fol{group}.npy', k.fol.settle(px.reshape(-1, 4)[:, :3].copy())); print(f'{k.name} foliage group {group}: {len(fa["F"])} tris in {time.time() - t0:.0f}s')

def encode(k):
    """Square-root encoding over LM_RANGE keeps dark corners smooth in 8 bits."""
    import cv2; d = f'{WORK}/{k.name}'; out = f'{ASSETS}/Maps/{k.name}'; os.makedirs(out, exist_ok=True)
    for i, nm in ((0, 'A'), (1, 'B')):
        if not os.path.exists(f'{d}/lm{i}.npy'): continue
        a = np.load(f'{d}/lm{i}.npy').astype(np.float32) * k.flags.get('exposure', 1.); rng = np.random.default_rng(1); e = np.sqrt(np.clip(a / LM_RANGE, 0, 1)) * 255; e = np.clip(e + rng.random(e.shape) - .0, 0, 255); cv2.imwrite(f'{out}/T_{k.name}_Light{nm}.png', e.astype(np.uint8)[::-1, :, ::-1])

def fogged(nt, col, fog, k):
    """Distance fog, matched to the shader: colour is authored after exposure, so divide it back out."""
    if not fog: return col
    from . import bl; N = nt.nodes.new; L = nt.links.new; ex = k.flags.get('exposure', 1.); cd = N('ShaderNodeCameraData'); m = N('ShaderNodeMath'); m.operation = 'MULTIPLY'; m.inputs[1].default_value = -fog[1]; L(cd.outputs['View Distance'], m.inputs[0]); e = N('ShaderNodeMath'); e.operation = 'EXPONENT'; L(m.outputs[0], e.inputs[0]); mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; cool = [c / ex for c in bl.srgb(fog[0])]; mx.inputs[6].default_value = (*cool, 1); L(e.outputs[0], mx.inputs[0]); L(col, mx.inputs[7])
    if k.flags.get('fog_sun'):  # haze glows toward the sun
        c, dr = k.flags['fog_sun']; dr = np.array(dr, float); dr /= np.linalg.norm(dr); g = N('ShaderNodeNewGeometry'); dt = N('ShaderNodeVectorMath'); dt.operation = 'DOT_PRODUCT'; L(g.outputs['Incoming'], dt.inputs[0]); dt.inputs[1].default_value = dr; mr = N('ShaderNodeMapRange'); mr.inputs[1].default_value = .1; mr.inputs[2].default_value = 1.; pw = N('ShaderNodeMath'); pw.operation = 'POWER'; pw.inputs[1].default_value = 3.; L(dt.outputs['Value'], mr.inputs[0]); L(mr.outputs[0], pw.inputs[0]); f = N('ShaderNodeMix'); f.data_type = 'RGBA'; f.inputs[6].default_value = (*cool, 1); f.inputs[7].default_value = (*[x / ex for x in bl.srgb(c)], 1); L(pw.outputs[0], f.inputs[0]); L(f.outputs[2], mx.inputs[6])
    return mx.outputs[2]
def film(x): return 1 - np.exp(-1.7 * np.clip(x, 0, None))   # the same curve as LarpFilm in LarpillaCommon.hlsl
def preview(k, g, cams, out, w=640, h=400, threads=4, pulse=1.0, pano=None):
    """Renders with exactly the in-game shading model: albedo x baked light + emission, fog, filmic curve. pano: a point to look around from; returns raw light."""
    import bpy, cv2; from . import bl; bl.reset(); names = list(k.atlas); objs = []; d = f'{WORK}/{k.name}'; lm = np.load(f'{d}/lm0.npy').astype(np.float32); res = lm.shape[0]; f1 = f'{d}/lm1.npy'; lmb = np.load(f1).astype(np.float32) if os.path.exists(f1) else np.zeros_like(lm); lmb = lmb if lmb.shape == lm.shape else np.zeros_like(lm); im = bpy.data.images.new('lm', res, res, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'; px = np.ones((res, res, 4), np.float32); px[..., :3] = lm + lmb * pulse; im.pixels.foreach_set(px.ravel()); fog = k.flags.get('fog')
    from .blend import blends; U2, L2, BW = blends(k, g); L2 = np.where(BW.max(1) > 0, L2, -1); tex = lambda t: bpy.data.images.load(paths.CACHE + f'/tex/layers/{t}_c.png', check_existing=True)
    for li, l2 in np.unique(np.c_[g['L'].astype(int), L2], axis=0):
        f = (g['L'] == li) & (L2 == l2); t = names[li]; q = {a: g[a][f] for a in ('P', 'UV', 'LU', 'C', 'E', 'G')}; n = f.sum(); o = bl.mesh_obj(t, q['P'].reshape(-1, 3), np.arange(n * 3).reshape(-1, 3), uvs={'UVMap': q['UV'].reshape(-1, 2), 'Lightmap': q['LU'].reshape(-1, 2), 'Second': U2[f].reshape(-1, 2), 'Weight': np.repeat(BW[f].reshape(-1, 1), 2, 1)}); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'CORNER'); c = q['C'].reshape(-1, 4).copy(); c[:, 3] = np.repeat(np.where(q['G'] > 0, q['E'] * pulse, q['E']), 3); a.data.foreach_set('color', c.ravel())
        m = bpy.data.materials.new(t); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
        def image(im, uv): ti = N('ShaderNodeTexImage'); ti.image = im; u = N('ShaderNodeUVMap'); u.uv_map = uv; L(u.outputs[0], ti.inputs[0]); return ti.outputs[0]
        def vec(op, a, b, out=0): v = N('ShaderNodeVectorMath'); v.operation = op; L(a, v.inputs[0]); L(b, v.inputs[1]) if not isinstance(b, tuple) else setattr(v.inputs[1], 'default_value', b); return v.outputs[out]
        alb = image(tex(t), 'UVMap')
        if l2 >= 0:  # the same mix as LarpillaWorld.shader
            two = image(tex(names[l2]), 'Second'); wt = N('ShaderNodeUVMap'); wt.uv_map = 'Weight'; sx = N('ShaderNodeSeparateXYZ'); L(wt.outputs[0], sx.inputs[0]); lift = vec('DOT_PRODUCT', vec('SUBTRACT', two, alb), (.5, .5, .5), 1); num = lambda op, a, b: (lambda n: (setattr(n, 'operation', op), [L(x, n.inputs[i]) if not isinstance(x, float) else setattr(n.inputs[i], 'default_value', x) for i, x in enumerate((a, b))], n.outputs[0])[-1])(N('ShaderNodeMath')); wgt = sx.outputs[0]; lift = num('MINIMUM', num('MAXIMUM', lift, -.35), .35); su = num('ADD', wgt, num('MULTIPLY', num('MULTIPLY', lift, 4.), num('MULTIPLY', wgt, num('SUBTRACT', 1., wgt)))); mr = N('ShaderNodeMapRange'); mr.interpolation_type = 'SMOOTHSTEP'; mr.inputs[1].default_value = .15; mr.inputs[2].default_value = .85; L(su, mr.inputs[0]); mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; L(mr.outputs[0], mx.inputs[0]); L(alb, mx.inputs[6]); L(two, mx.inputs[7]); alb = mx.outputs[2]
        vc = N('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; cb = N('ShaderNodeCombineXYZ'); [L(vc.outputs[1], cb.inputs[i]) for i in range(3)]; lit = vec('MULTIPLY', vec('MULTIPLY', alb, vc.outputs[0]), vec('ADD', image(im, 'Lightmap'), cb.outputs[0])); em = N('ShaderNodeEmission'); L(fogged(nt, lit, fog, k), em.inputs[0]); ou = N('ShaderNodeOutputMaterial'); bf = N('ShaderNodeNewGeometry'); mxs = N('ShaderNodeMixShader'); tr = N('ShaderNodeBsdfTransparent'); L(bf.outputs['Backfacing'], mxs.inputs[0]); L(em.outputs[0], mxs.inputs[1]); L(tr.outputs[0], mxs.inputs[2]); L(mxs.outputs[0], ou.inputs[0]); o.data.materials.append(m)
    sky(k, bool(k.flags.get('sky_top')), True)
    def flat(name, V, F, col, alpha=1.):
        o = bl.mesh_obj(name, V, F); a = o.data.color_attributes.new('Tint', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.broadcast_to(col, (len(V), 3)), np.ones(len(V))].astype(np.float32).ravel()); m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new; vc = N('ShaderNodeVertexColor'); vc.layer_name = 'Tint'; em = N('ShaderNodeEmission'); L(fogged(nt, vc.outputs[0], fog, k), em.inputs[0]); ou = N('ShaderNodeOutputMaterial'); mxs = N('ShaderNodeMixShader'); mxs.inputs[0].default_value = alpha; tr = N('ShaderNodeBsdfTransparent'); L(tr.outputs[0], mxs.inputs[1]); L(em.outputs[0], mxs.inputs[2]); L(mxs.outputs[0], ou.inputs[0]); o.data.materials.append(m)
    if getattr(k, 'fol', None) and os.path.exists(f'{d}/fol0.npy'): a = k.fol.arrays(); li = np.load(f'{d}/fol0.npy') + (np.load(f'{d}/fol1.npy') * pulse if os.path.exists(f'{d}/fol1.npy') else 0); flat('fol', a['V'], a['F'], a['C'] * li)
    for nm, V, F, *_ in k.flags.get('water', []): flat('w' + nm, V, F, [x / k.flags.get('exposure', 1.) for x in bl.srgb('#2a4f55')], .80)
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 6; s.cycles.max_bounces = 1; s.cycles.transparent_max_bounces = 12; s.cycles.use_denoising = False; s.render.resolution_x, s.render.resolution_y = w, h; s.render.threads_mode = 'FIXED'; s.render.threads = threads; s.render.image_settings.file_format = 'OPEN_EXR'; s.view_settings.view_transform = 'Standard'; vl = s.view_layers[0]; vl.use_pass_z = True; ims = []
    if pano is not None:
        bl.camera(pano, np.array(pano) + [0, 1, 0], 20); c = s.camera.data; c.type = 'PANO'; c.panorama_type = 'EQUIRECTANGULAR'; s.cycles.samples = 24; f = f'{d}/v{os.getpid()}.exr'; s.render.filepath = f; bpy.ops.render.render(write_still=True); r = bpy.data.images.load(f, check_existing=False); r.colorspace_settings.name = 'Non-Color'; b = np.empty(w * h * 4, np.float32); r.pixels.foreach_get(b); os.remove(f); return b.reshape(h, w, 4)[::-1, :, :3] * k.flags.get('exposure', 1.)
    for i, (p, t, lens) in enumerate(cams):
        bl.camera(p, t, lens); s.render.filepath = f'{d}/v{os.getpid()}.exr'; bpy.ops.render.render(write_still=True); r = bpy.data.images.load(f'{d}/v{os.getpid()}.exr', check_existing=False); r.colorspace_settings.name = 'Non-Color'; b = np.empty(w * h * 4, np.float32); r.pixels.foreach_get(b); c = film(b.reshape(h, w, 4)[::-1, :, :3] * k.flags.get('exposure', 1.)); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055); ims.append((c[..., ::-1] * 255).astype(np.uint8)); bpy.data.images.remove(r); os.remove(f'{d}/v{os.getpid()}.exr')
    cols = 2 if len(ims) > 1 else 1
    while len(ims) % cols: ims.append(np.zeros_like(ims[0]))
    cv2.imwrite(out, np.vstack([np.hstack(ims[i:i + cols]) for i in range(0, len(ims), cols)]))

def reflect(k, g, threads=4):
    """The map's reflection probe as a Unity latitude-longitude picture. Blurred by the importer, so 256 pixels are plenty."""
    import cv2; spot = {'Caves': ('ambience', 0), 'Mountains': ('snowfall', 2.6), 'Backrooms': ('spawn', .9)}.get(k.name, ('spawn', 2.2)); at = np.array(next(m['pos'] for m in k.marks if m['kind'] == spot[0]), float) + [0, 0, spot[1]]
    if spot[0] == 'snowfall':  # that mark is in the sky; stand on the snow below it
        import bpy; from mathutils.bvhtree import BVHTree; from mathutils import Vector; T = np.concatenate([c[0] for c in k.col]).astype(float); hit = BVHTree.FromPolygons([Vector(v) for v in T.reshape(-1, 3)], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(T))]).ray_cast(Vector((at[0], at[1], 60.)), Vector((0, 0, -1))); at[2] = hit[0].z + spot[1]
    a = preview(k, g, [], None, 512, 256, threads, pano=at); a = cv2.GaussianBlur(np.pad(a, ((0, 0), (16, 16), (0, 0)), 'wrap'), (0, 0), 1.6)[:, 16:-16]; W, H = 256, 128
    u, v = np.meshgrid((np.arange(W) + .5) / W, (np.arange(H) + .5) / H); lon, th = (.5 - u) * 2 * np.pi, v * np.pi; ux, uy, uz = np.cos(lon) * np.sin(th), np.cos(th), np.sin(lon) * np.sin(th); b = np.stack([-ux, -uz, uy], -1)  # Unity's directions, seen in Blender's axes
    yaw = np.arctan2(b[..., 0], b[..., 1]); px = ((yaw / (2 * np.pi) + .5) * 512 - .5).astype(np.float32); py = (np.arccos(np.clip(b[..., 2], -1, 1)) / np.pi * 256 - .5).astype(np.float32); q = cv2.remap(a, px, py, cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP); q = np.clip(q * .5, 0, 1); q = np.where(q <= .0031308, q * 12.92, 1.055 * q ** (1 / 2.4) - .055); out = f'{ASSETS}/Maps/{k.name}/T_{k.name}_Reflect.png'; cv2.imwrite(out, (q[..., ::-1] * 255 + .5).astype(np.uint8)); print(k.name, 'reflection', q.mean().round(3))

SURF = ['Default', 'Grass', 'Dirt', 'Bark', 'Wood', 'Leaves', 'Stone', 'Moss', 'Metal', 'Concrete', 'Plaster', 'Tile', 'Carpet', 'Fabric', 'Cardboard', 'Plastic', 'Glass', 'Snow', 'Ice', 'Water', 'Crystal', 'Rope', 'Rubber', 'Lava', 'Sand', 'Mud']
def unity(P): P = np.asarray(P, float); return np.stack([-P[..., 0], P[..., 2], -P[..., 1]], -1)
def shutters(k):
    """In the game a shutter closes each tunnel until the next map has loaded. The headless maps get a solid one."""
    from .kit import Kit; q = Kit('t', ['steel']); [q.box((m['pos'][0], m['pos'][1], m['pos'][2] + m['h'] / 2), (m['w'] + .5, .3, m['h'] + .4), 'steel', R=__import__('larpart.kit', fromlist=['rot']).rot(rz=m['yaw'])) for m in k.marks if m['kind'] == 'gate']
    if not q.col: return np.zeros((0, 3, 3), '<f4'), np.zeros(0, np.uint8)
    T = np.concatenate([c[0] for c in q.col]); return unity(T)[:, [0, 2, 1]].astype('<f4'), np.full(len(T), SURF.index('Metal'), np.uint8)
def collision(k):
    """Collision as Unity-space triangles. Mirroring flips winding, so two corners swap to keep faces outward."""
    import gzip; T = np.concatenate([c[0] for c in k.col]); S = np.concatenate([np.full(len(c[0]), SURF.index(c[1]), np.uint8) for c in k.col]); U = unity(T)[:, [0, 2, 1]].astype('<f4'); sh, sf = shutters(k); U = np.concatenate([U, sh]); S = np.r_[S, sf]; a = np.linalg.norm(np.cross(U[:, 1] - U[:, 0], U[:, 2] - U[:, 0]), axis=1); ok = a > 1e-7; U, S = U[ok], S[ok]; out = paths.PROJECT + '/Tools/HeadlessTests/Maps'; os.makedirs(out, exist_ok=True)
    with gzip.open(f'{out}/{k.name}.col.gz', 'wb') as f: f.write(np.int32(len(U)).tobytes() + U.tobytes() + S.tobytes())
    rows = [f"{m['kind']},{','.join(f'{v:.3f}' for v in unity(m['pos']))},{m.get('map', '') or m.get('item', '')}" for m in k.marks]; open(f'{out}/{k.name}.marks.csv', 'w').write('\n'.join(rows)); print(k.name, 'collision', len(U), 'tris')

def load(name):
    """Builds a map, or reuses the last build if none of the code it depends on has changed."""
    import hashlib, pickle, glob; m = importlib.import_module(f'larpart.maps.{name.lower()}'); here = os.path.dirname(__file__); dep = [f'{here}/{x}.py' for x in ('kit', 'props', 'nature', 'sdf', 'signs')] + sorted(glob.glob(f'{here}/maps/*.py') if name.lower() not in ('forest', 'lake', 'plaza') else [f'{here}/maps/{name.lower()}.py'] + [f'{here}/maps/{x}.py' for x in ('yard', 'arcade')] * (name.lower() == 'plaza')); h = hashlib.sha1(b''.join(open(f, 'rb').read() for f in dep)).hexdigest(); f = f'{WORK}/{name}/kit.pkl'
    if os.path.exists(f):
        try:
            hh, k = pickle.load(open(f, 'rb'))
            if hh == h: return m, k
        except Exception: pass
    k = m.build(); k.terrain = None; os.makedirs(os.path.dirname(f), exist_ok=True); pickle.dump((h, k), open(f, 'wb')); return m, k
if __name__ == '__main__':
    cmd, name = sys.argv[1], sys.argv[2]; m, k = load(name); d = f'{WORK}/{k.name}'; os.makedirs(d, exist_ok=True); gf = f'{d}/geo.npz'
    if cmd == 'geo': print('tris vis/col', k.tris()); np.savez(gf, **geometry(k)); collision(k)
    elif cmd == 'col': collision(k)
    else:
        g = dict(np.load(gf)); assert len(g['P']) == k.tris()[0], 'geometry is stale: run geo'
        if cmd == 'bake': bake(k, g, int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6]) if len(sys.argv) > 6 else None)
        if cmd == 'encode': encode(k)
        if cmd == 'reflect': reflect(k, g)
        if cmd == 'preview': c = m.CAMS; sel = sys.argv[3] if len(sys.argv) > 3 else ''; c = [c[int(i)] for i in sel.split(',')] if sel else c; preview(k, g, c, f'{d}/preview{sel.replace(",", "")}.png', *([int(x) for x in sys.argv[4:6]] if len(sys.argv) > 5 else []))
