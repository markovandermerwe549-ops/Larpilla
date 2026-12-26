"""Mirrors the half ape, builds the armature, LODs and blend shapes, and writes the FBX Unity imports."""
from . import paths
import sys, os, json, numpy as np, bpy
from scipy.spatial import cKDTree
from mathutils import Vector
from . import bl, ape, ape_shape as A
OUT = paths.ASSETS + '/CharacterModels'
CENTRE = ['Hips', 'Spine', 'Chest', 'Neck', 'Head']

def load():
    d = np.load(ape.CACHE + '/half_6200.npz'); m = np.load(ape.CACHE + '/uv.npz'); return d, m
def full(d, m, verts, tris, uv, W, D):
    """Welds a mirrored copy. Vertices on the centre line are shared."""
    n = len(verts); on = np.abs(verts[:, 0]) < 1e-6; ok = ~on[tris].all(1); tris, uv = tris[ok], uv[ok]; mp = np.arange(n) + n; mp[on] = np.where(on)[0]; keep = np.r_[np.ones(n, bool), ~on]; new = np.cumsum(keep) - 1; V = np.vstack([verts, verts * [-1, 1, 1]])[keep]; T = new[np.vstack([tris, mp[tris][:, ::-1]])]; U = np.vstack([uv, uv[:, ::-1]]); names = list(d['names']); K = {}
    for e, x in D.items(): K[e] = np.vstack([x, x * [-1, 1, 1]])[keep]
    bn = CENTRE + [k + s for s in ('_L', '_R') for k in names if k not in CENTRE]; ix = {k: i for i, k in enumerate(bn)}; WW = np.zeros((2 * n, len(bn)))
    for j, k in enumerate(names):
        if k in CENTRE: WW[:n, ix[k]] += W[:, j]; WW[n:, ix[k]] += W[:, j]
        else: WW[:n, ix[k + '_L']] += W[:, j]; WW[n:, ix[k + '_R']] += W[:, j]
    WW = WW[keep]; c = np.where((np.abs(V[:, 0]) < 1e-6))[0]
    for k in names:
        if k not in CENTRE: a = (WW[c, ix[k + '_L']] + WW[c, ix[k + '_R']]) / 2; WW[c, ix[k + '_L']] = WW[c, ix[k + '_R']] = a
    return V, T, U, WW, bn, K

def armature():
    c, l = ape.bones(); a = bpy.data.armatures.new('Skeleton'); o = bl.link(bpy.data.objects.new('LarpillaRig', a)); bl.active(o); bpy.ops.object.mode_set(mode='EDIT'); e = a.edit_bones
    r = e.new('Root'); r.head = (0, 0, 0); r.tail = (0, -.12, 0)
    def add(k, p, h, t):
        b = e.new(k); b.head = h; b.tail = t; b.parent = e[p] if p else r
        b.align_roll(Vector((0, -1, 0)) if abs((t - h)[1]) < .9 * np.linalg.norm(t - h) else Vector((0, 0, 1)))
    for k, (p, h, t) in c.items(): add(k, p, h, t)
    for s, x in (('_L', 1), ('_R', -1)):
        for k, (p, h, t) in l.items(): add(k + s, p if p in c else p + s, h * [x, 1, 1], t * [x, 1, 1])
    bpy.ops.object.mode_set(mode='OBJECT'); return o

def material():
    m = bl.mat('M_LarpillaApe', rough=.8); nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(ape.CACHE + '/T_Ape_Albedo.png'); t.image.alpha_mode = 'CHANNEL_PACKED'; mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; g = nt.nodes.new('ShaderNodeRGB'); g.name = 'FurColor'; g.outputs[0].default_value = tuple(2.6 * c for c in bl.srgb('#2f86e8')) + (1,)
    nt.links.new(t.outputs['Color'], mx.inputs[6]); nt.links.new(g.outputs[0], mx.inputs[7]); nt.links.new(t.outputs['Alpha'], mx.inputs[0]); nt.links.new(mx.outputs[2], b.inputs['Base Color'])
    n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(ape.CACHE + '/T_Ape_Normal.png'); n.image.colorspace_settings.name = 'Non-Color'; n.image.alpha_mode = 'CHANNEL_PACKED'; sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(n.outputs[0], sp.inputs[0]); nt.links.new(sp.outputs[2], b.inputs['Roughness']); cb = nt.nodes.new('ShaderNodeCombineColor'); nt.links.new(sp.outputs[0], cb.inputs[0]); nt.links.new(sp.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 1.0; nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(cb.outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], b.inputs['Normal']); return m

def skinned(name, V, T, U, W, bn, rig, mat, K=None, head=None):
    col = np.ones((len(T) * 3, 4)); h = W[:, bn.index('Head')] + W[:, bn.index('Neck')] if head is None else head; lid = sum(W[:, i] for i, k in enumerate(bn) if k.startswith('Lid')); col[:, 0] = np.clip(h + lid, 0, 1)[T].ravel() > .5; col[:, 1:3] = 0   # vertex red = head and throat, so the wearer can hide their own face
    o = bl.mesh_obj(name, V, T, uvs={'UVMap': U.reshape(-1, 2)}, colors=col, mat=mat)
    w4 = np.sort(W, 1)[:, -min(4, W.shape[1])][:, None]; W = np.where(W >= w4, W, 0); W[W < .01] = 0; W /= W.sum(1, keepdims=True)
    for j, k in enumerate(bn):
        g = o.vertex_groups.new(name=k)
        for i in np.nonzero(W[:, j])[0]: g.add([int(i)], float(W[i, j]), 'REPLACE')
    if K:
        o.shape_key_add(name='Basis')
        for k, dl in K.items(): s = o.shape_key_add(name=k, from_mix=False); s.data.foreach_set('co', (V + dl).astype(np.float32).ravel()); s.value = 0.0
    o.parent = rig; md = o.modifiers.new('Armature', 'ARMATURE'); md.object = rig; return o

def collar_patch(d, m, n=1024):
    """The biggest square of plain fur inside one UV island, as (u, v, half size). The wearer's own view borrows it to close the neck."""
    import cv2; src, T, UV = m['src'], m['t'], m['uv']; tag = d['tag'][src][T[:, 0]]; par = np.arange(len(UV))
    def find(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for t in T: a = find(t[0]); par[find(t[1])] = a; par[find(t[2])] = a
    img = np.zeros((n, n), np.int32); [cv2.fillPoly(img, [np.round(np.c_[UV[t, 0] * n, UV[t, 1] * n]).astype(np.int32)], int(find(t[0]) + 1)) for t, g in zip(T, tag) if g == 0]
    fur = cv2.resize(cv2.imread(ape.CACHE + '/T_Ape_Albedo.png', -1), (n, n), interpolation=cv2.INTER_AREA)[::-1, :, 3] > 250; best = (0,)
    for k in np.unique(img)[1:]:
        e = cv2.distanceTransform(np.pad(((img == k) & fur).astype(np.uint8), 1), cv2.DIST_C, 3)[1:-1, 1:-1]; y, x = np.unravel_index(e.argmax(), e.shape)
        if e.max() > best[0]: best = (float(e.max()), (x + .5) / n, (y + .5) / n)
    return dict(u=round(best[1], 4), v=round(best[2], 4), half=round(best[0] / n * .94, 4))

def lod(d, m, ratio, parts=True):
    """Reduces the UV-mapped half mesh; weights and shapes are resampled from LOD0."""
    src, T, UV = m['src'], m['t'], m['uv']; V = d['closed']; T0 = src[T]; tag = d['tag']; ok = np.ones(len(T0), bool) if parts else tag[T0[:, 0]] != 2
    if not parts: ok &= tag[T0[:, 0]] != 1
    T0, U0 = T0[ok], UV[T][ok]; o = bl.mesh_obj('lod', V, T0, uvs={'UVMap': U0.reshape(-1, 2)}); bl.active(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.delete_loose(); bpy.ops.object.mode_set(mode='OBJECT'); bl.apply_mod(o, 'DECIMATE', ratio=ratio)
    v = bl.coords(o); t, l = bl.tris(o); u = np.empty(len(o.data.loops) * 2, np.float32); o.data.uv_layers[0].data.foreach_get('uv', u); u = u.reshape(-1, 2)[l]; e = np.sort(np.vstack([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]), 1); uq, c = np.unique(e, axis=0, return_counts=True); bd = np.unique(uq[c == 1]); bd = bd[v[bd, 0] < .012]; v[bd, 0] = 0; bpy.data.objects.remove(o)
    tr = cKDTree(V); dd, ii = tr.query(v, k=4); w = 1 / (dd + 1e-5) ** 2; w /= w.sum(1, keepdims=True); near = tag[ii[:, 0]]; W = (d['W'][ii] * w[..., None]).sum(1); rigid = near > 0; W[rigid] = d['W'][ii[rigid, 0]]; return v, t, u, W, {k: (d['D_' + k][ii] * w[..., None]).sum(1) for k in ape.EXPR}

def eyes(rig):
    """Two eyeballs with the iris facing the viewer; UV is a front projection so one texture serves both."""
    V, F, U, W = [], [], [], []; nu, nv = 28, 16; n = 0; R = A.EYE_R
    for s in (1, -1):
        th = np.linspace(0, np.pi * .80, nv + 1); P = [[0, -1, 0]] + [[np.sin(a) * np.cos(b), -np.cos(a), np.sin(a) * np.sin(b)] for a in th[1:] for b in np.linspace(0, 2 * np.pi, nu, endpoint=False)]; P = np.array(P); uv = np.array([[.5, .5]] + [[.5 + .5 * a / th[-1] * np.cos(b), .5 + .5 * a / th[-1] * np.sin(b)] for a in th[1:] for b in np.linspace(0, 2 * np.pi, nu, endpoint=False)])
        f = [[0, 1 + k, 1 + (k + 1) % nu] for k in range(nu)] + [q for i in range(nv - 1) for k in range(nu) for q in ([1 + i * nu + k, 1 + (i + 1) * nu + k, 1 + (i + 1) * nu + (k + 1) % nu], [1 + i * nu + k, 1 + (i + 1) * nu + (k + 1) % nu, 1 + i * nu + (k + 1) % nu])]; f = np.array(f); fn = np.cross(P[f[:, 1]] - P[f[:, 0]], P[f[:, 2]] - P[f[:, 0]]); fl = (fn * P[f].mean(1)).sum(1) < 0; f[fl] = f[fl][:, ::-1]
        V.append(P * R + A.EYE * [s, 1, 1]); F.append(f + n); U.append(uv[f]); W.append(np.full(len(P), 0 if s > 0 else 1)); n += len(P)
    W = np.concatenate(W); return np.vstack(V), np.vstack(F), np.vstack(U), np.eye(2)[W], ['Eye_L', 'Eye_R']
def iris_texture(path, n=512):
    """A big glossy black pupil with a thin warm rim. Alpha marks the coloured part."""
    import cv2; y, x = np.mgrid[0:n, 0:n] / n * 2 - 1; r = np.hypot(x, y) * .80 * 180; ir, pu = 41.5, 33.; H = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); s = lambda e0, e1: np.clip((r - e0) / (e1 - e0), 0, 1)[..., None]
    c = np.ones((n, n, 3)) * H('#f5f3ee') * (1 - .16 * np.clip((r - 58) / 60, 0, 1))[..., None]; t = np.clip((r - pu) / (ir - pu), 0, 1); low = np.clip(-y * 1.6, 0, 1)   # light gathers in the lower half of the iris
    irc = H('#0d0807') * (1 - t[..., None]) + H('#5b3420') * (t * (.35 + .65 * low))[..., None]; irc = irc * (1 - .7 * np.clip((t - .72) / .28, 0, 1))[..., None]; c = irc * (1 - s(ir - .9, ir + .9)) + c * s(ir - .9, ir + .9); c = H('#060507') * (1 - s(pu - 5, pu + 2)) + c * s(pu - 5, pu + 2)
    g = np.where(r < ir, 1., 0.); cv2.imwrite(path, np.dstack([np.clip(c[..., ::-1], 0, 1) * 255, g * 255]).astype(np.uint8)[::-1])

def assemble(lods=True):
    d, m = load(); rig = armature(); mt = material(); src, T, UV = m['src'], m['t'], m['uv']; T0 = src[T]; D = {k: d['D_' + k] for k in ape.EXPR}; r = full(d, m, d['closed'], T0, UV[T], d['W'], D); objs = [skinned('Ape_LOD0', r[0], r[1], r[2], r[3], r[4], rig, mt, r[5])]; info = {'LOD0': len(r[1])}
    if lods:
        for i, (q, p) in enumerate(((.42, True), (.15, False)), 1): v, t, u, W, K = lod(d, m, q, p); r2 = full(d, m, v, t, u, W, {k: K[k] for k in (['MouthOpen', 'Smile'] if i == 1 else [])}); objs.append(skinned(f'Ape_LOD{i}', r2[0], r2[1], r2[2], r2[3], r2[4], rig, mt, r2[5] or None)); info[f'LOD{i}'] = len(r2[1])
    em = bl.mat('M_LarpillaEye', rough=.04, coat=1.0); iris_texture(ape.CACHE + '/T_Ape_Eye.png'); nt = em.node_tree; ti = nt.nodes.new('ShaderNodeTexImage'); ti.image = bpy.data.images.load(ape.CACHE + '/T_Ape_Eye.png'); ti.image.alpha_mode = 'CHANNEL_PACKED'; nt.links.new(ti.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color']); ev, ef, eu, ew, en = eyes(rig); eo = skinned('Ape_Eyes', ev, ef, eu, np.c_[ew, np.zeros(len(ew))], en + ['Head'], rig, em, head=np.ones(len(ev))); info['Eyes'] = len(ef); return rig, objs + [eo], info

if __name__ == '__main__':
    bl.reset(); rig, objs, info = assemble(); print(info); os.makedirs(OUT, exist_ok=True); bl.active(rig); [o.select_set(True) for o in objs]
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/Larpilla_Ape.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', use_armature_deform_only=False)
    patch = collar_patch(*load()); json.dump(patch, open(f'{OUT}/Larpilla_Ape.json', 'w')); print('collar', patch)
    import shutil; tx = paths.ASSETS + '/Textures'; [shutil.copy(f'{ape.CACHE}/{k}.png', tx) for k in ('T_Ape_Albedo', 'T_Ape_Normal', 'T_Ape_Eye')]; print(os.path.getsize(f'{OUT}/Larpilla_Ape.fbx') // 1024, 'KB')
