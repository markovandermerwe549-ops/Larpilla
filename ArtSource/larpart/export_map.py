"""Writes one map's Unity assets: chunked FBX, collision, foliage, water, light volume and the layout JSON the scene builder reads."""
import sys, os, json, time, numpy as np
from . import bake as B, bl
from .blend import blends
# Where each map sits in the shared world, Blender metres. Tunnel mouths line up exactly with the Den's.
WORLD = {'Den': (0, 0, 0), 'Forest': (2.3, 81, 0), 'Caves': (-13.4, -.9, -7.4), 'City': (27, 26.8, 0), 'Mountains': (25, 15.2, 0), 'Backrooms': (-3.65, -12, 0), 'Playground': (-21, 20.2, 0), 'Grid': (0, 200, 0), 'Lake': (260, 0, 0), 'Plaza': (-220, 0, 0)}
CHUNK = {'Den': 11, 'Forest': 17, 'Grid': 13, 'Lake': 26, 'Plaza': 20}

def tiles(c, size, thin=300):
    """Which piece of the map a triangle belongs to: square tiles where there is something, and eight big wedges for the thin rest (far hills)."""
    cell = np.floor(c[:, :2] / size).astype(int); _, ix, n = np.unique(cell, axis=0, return_inverse=True, return_counts=True); far = n[ix.ravel()] < thin
    if far.any() and len(n) > 24: cell[far] = np.c_[np.full(far.sum(), 99), np.floor((np.arctan2(c[far, 1], c[far, 0]) / (2 * np.pi) % 1) * 8).astype(int)]
    return cell
def volume(k, threads):
    """Ambient cubes on a grid: six 2 mm triangles per probe, one facing each way, baked like foliage."""
    import bpy; d = f'{B.WORK}/{k.name}'; T = np.concatenate([c[0] for c in k.col]); lo, hi = T.min((0, 1)), T.max((0, 1)); st = np.array(k.flags.get('probe_step', (2.2, 2.2, 1.7))); lo = lo + .6; lo[2] = max(lo[2], k.flags.get('probe_floor', -99)) ; hi[2] = min(hi[2], k.flags.get('probe_top', 99)); n = np.maximum(2, np.ceil((hi - lo) / st).astype(int) + 1); G = np.stack(np.meshgrid(*[lo[i] + np.arange(n[i]) * st[i] for i in range(3)], indexing='ij'), -1).reshape(-1, 3); ax = np.array([[1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0], [0, 0, 1], [0, 0, -1]], float); u = np.array([[0, 1, 0], [0, 1, 0], [0, 0, 1], [0, 0, 1], [1, 0, 0], [1, 0, 0]], float); w = np.cross(ax, u); s = .004
    tri = np.stack([ax * .003 + u * s, ax * .003 - u * s * .5 + w * s * .87, ax * .003 - u * s * .5 - w * s * .87], 1); V = (G[:, None, None] + tri[None]).reshape(-1, 3); F = np.arange(len(V)).reshape(-1, 3); g = dict(np.load(f'{d}/geo.npz')); out = []
    for grp in (0, 1):
        if grp == 1 and not any(l['group'] == 1 for l in k.lights): out.append(np.zeros((len(G), 6, 3), np.float32)); continue
        bl.reset(); o = B.to_blender(k, g); m = bl.mat('m', rough=1.); nt = m.node_tree; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Alb'; nt.links.new(a.outputs[0], nt.nodes['Principled BSDF'].inputs['Base Color']); nt.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = 0; o.data.materials.append(m); fo, _ = B.foliage_obj(k); fo and fo.data.materials.append(m); B.lights(k, grp); B.sky(k, grp == 0); p = bl.mesh_obj('probe', V, F, smooth=False); p.data.materials.append(bl.mat('w', rough=1.)); ca = p.data.color_attributes.new('Lit', 'FLOAT_COLOR', 'POINT'); p.data.color_attributes.active_color = ca; s_ = bpy.context.scene; s_.render.engine = 'CYCLES'; s_.cycles.samples = 64; s_.cycles.max_bounces = 4; s_.cycles.diffuse_bounces = 3; s_.cycles.sample_clamp_indirect = 6; s_.render.threads_mode = 'FIXED'; s_.render.threads = threads; s_.render.bake.target = 'VERTEX_COLORS'; bl.active(p); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, target='VERTEX_COLORS'); px = np.empty(len(V) * 4, np.float32); p.data.color_attributes['Lit'].data.foreach_get('color', px); out.append(px.reshape(-1, 4)[:, :3].reshape(len(G), 6, 3, 3).mean(2))
    A, Bq = out; dark = A.sum((1, 2)) < 1e-3  # probes buried in walls borrow from their lit neighbours
    from scipy.spatial import cKDTree; ok = np.where(~dark)[0]
    if len(ok) and dark.any(): j = cKDTree(G[ok] / st).query(G[dark] / st)[1]; A[dark] = A[ok[j]]; Bq[dark] = Bq[ok[j]]
    np.savez(f'{d}/volume.npz', A=A, B=Bq, n=n, lo=lo, st=st); print(k.name, 'light volume', n.tolist(), len(G), 'probes,', int(dark.sum()), 'filled')

def pack_volume(k):
    """Unity order and axes. Blender (+x,-x,+y,-y,+z,-z) becomes Unity faces via (x,y,z) -> (-x, z, -y)."""
    d = f'{B.WORK}/{k.name}'; v = np.load(d + '/volume.npz'); ex = k.flags.get('exposure', 1.); n, lo, st = v['n'], v['lo'], v['st']; face = [1, 0, 4, 5, 3, 2]; f = lambda a: a.reshape(*n, 6, 3)[..., face, :][::-1, ::-1].transpose(0, 2, 1, 3, 4)  # -> [ux, uy, uz]
    hi = lo + (n - 1) * st; e = lambda a: np.clip(np.sqrt(np.clip(f(a) * ex / 6., 0, 1)) * 255 + .5, 0, 255).astype(np.uint8); W = np.array(WORLD[k.name], float); o = B.unity(np.array([hi[0], hi[1], lo[2]]) + W); un = [int(n[0]), int(n[2]), int(n[1])]; data = np.concatenate([e(v['A']), e(v['B'])], 4).reshape(-1).tobytes(); out = f'{B.ASSETS}/Maps/{k.name}'; head = np.array(un, '<i4').tobytes() + np.array([*o, st[0], st[2], st[1]], '<f4').tobytes(); open(f'{out}/{k.name}_LightVolume.bytes', 'wb').write(b'LVOL' + head + data)

def target(m, W):
    """Zip lines say where they end, in map space."""
    p = B.unity(np.array([float(v) for v in m['item'].split(',')]) + W).round(4).tolist() if m['kind'] == 'zipline' else [0., 0., 0.]; return dict(zip('xyz', p))
def fbx(objs, path):
    import bpy; bl.active(objs[0]); [o.select_set(True) for o in objs]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', add_leaf_bones=False)

def weld(P, attrs, tol=2e4):
    """Shares identical corners so Unity gets indexed meshes."""
    n = len(P); key = np.concatenate([np.round(P * tol)] + [np.round(a * 4096) for a in attrs], 1).astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); return first, inv.reshape(-1, 3)

def overgrown(k, T):
    """Leaves and blades that would poke through a floor."""
    bad = np.zeros(len(T), bool)
    for x, y, z, yaw, w, d, lo, hi in k.flags.get('clear', []): c, s = np.cos(np.radians(yaw)), np.sin(np.radians(yaw)); q = T - [x, y, z]; u, v = q[..., 0] * c + q[..., 1] * s, -q[..., 0] * s + q[..., 1] * c; bad |= ((np.abs(u) < w / 2) & (np.abs(v) < d / 2) & (q[..., 2] > lo) & (q[..., 2] < hi)).any(1)
    return bad
def sound(F):
    """Blender refuses triangles without area and the same triangle twice. Better to leave them out here than to lose count there."""
    ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); _, once = np.unique(np.sort(F, 1), axis=0, return_index=True); keep = np.zeros(len(F), bool); keep[once] = True; return F[ok & keep]

def export(k):
    import bpy; d = f'{B.WORK}/{k.name}'; g = dict(np.load(d + '/geo.npz')); W = np.array(WORLD[k.name], float); out = f'{B.ASSETS}/Maps/{k.name}'; os.makedirs(out, exist_ok=True); bl.reset(); ex = k.flags.get('exposure', 1.); C = CHUNK.get(k.name, 16.); mats = {n: bl.mat(f'M_{k.name}_{n}') for n in ('World', 'Foliage', 'Water', 'Collision')}; objs = []; c = g['P'].mean(1); cell = tiles(c, C); vis = 0; U2, L2, BW = blends(k, g); soft = BW.max() > 0   # indoor maps have nothing to blend and carry no extra channels
    doubled = 0
    for key in np.unique(cell, axis=0):
        f = (cell == key).all(1); P = g['P'][f].reshape(-1, 3); N = g['N'][f].reshape(-1, 3); uv = g['UV'][f].reshape(-1, 2); lu = g['LU'][f].reshape(-1, 2); L = np.repeat(g['L'][f], 3); E = np.repeat(g['E'][f], 3); G = np.repeat(g['G'][f], 3); t = np.sqrt(np.clip(g['C'][f].reshape(-1, 4)[:, :3] / 2, 0, 1)); more = [U2[f].reshape(-1, 2), np.c_[np.repeat(L2[f], 3), BW[f].reshape(-1)]] if soft else []; first, F = weld(P, [N, uv, lu, np.c_[L, E], t] + more); n_all = len(F); F = sound(F); doubled += n_all - len(F); V = P[first] + W; o = bl.mesh_obj(f'World_{key[0]}_{key[1]}', V, F, uvs={'UVMap': uv[first][F].reshape(-1, 2), 'Lightmap': lu[first][F].reshape(-1, 2), 'Layer': np.c_[L, E][first][F].reshape(-1, 2), **{n_: q_[first][F].reshape(-1, 2) for n_, q_ in zip(('Second', 'Blend'), more)}}, colors=np.c_[t, (G > 0) * 1.][first][F].reshape(-1, 4), mat=mats['World']); assert len(o.data.polygons) == len(F), 'faces were dropped'; o.data.normals_split_custom_set_from_vertices(N[first].astype(np.float32).tolist()); objs.append(o); vis += len(F)
    if doubled: print(k.name, doubled, 'doubled or empty triangles left out')
    ft = 0
    if getattr(k, 'fol', None):
        a = k.fol.arrays(); l0 = np.load(d + '/fol0.npy'); l1 = np.load(d + '/fol1.npy') if os.path.exists(d + '/fol1.npy') else np.zeros_like(l0); col = np.sqrt(np.clip(a['C'] * l0 * ex / 4, 0, 1)); rat = np.clip(l1.mean(1) / (l0.mean(1) + .02), 0, 3); a['F'] = a['F'][~overgrown(k, a['V'][a['F']])]; fc = a['V'][a['F']].mean(1); fcell = np.floor(fc[:, :2] / C).astype(int); r = np.random.default_rng(1)
        for key in np.unique(fcell, axis=0): F0 = a['F'][(fcell == key).all(1)]; u, ix = np.unique(F0, return_inverse=True); F = ix.reshape(-1, 3); o = bl.mesh_obj(f'Foliage_{key[0]}_{key[1]}', a['V'][u] + W, F, uvs={'UVMap': np.c_[a['H'][u], rat[u]][F].reshape(-1, 2)}, colors=np.c_[col[u], a['W'][u]][F].reshape(-1, 4), mat=mats['Foliage']); objs.append(o); ft += len(F)
    for nm, V, F, uv, *dd in k.flags.get('water', []):
        V, F, uv = np.asarray(V, float), np.asarray(F), np.asarray(uv, float); e = np.sort(np.vstack([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1); q, cnt = np.unique(e, axis=0, return_counts=True); rim = np.zeros(len(V)); rim[np.unique(q[cnt == 1])] = 1; rim = 1 - np.asarray(dd[0]) if dd else rim; o = bl.mesh_obj('Water_' + nm, V + W, F, uvs={'UVMap': uv[F].reshape(-1, 2)}, colors=np.c_[np.ones(len(V)), 1 - rim, np.ones((len(V), 2))][F].reshape(-1, 4), mat=mats['Water']); objs.append(o)
    fbx(objs, f'{out}/{k.name}.fbx'); [bpy.data.objects.remove(o) for o in objs]; cols = {}; ct = 0
    for T, sf, tag in k.col: cols.setdefault(sf, []).append(T)
    objs = []
    for sf, T in cols.items():
        T = np.concatenate(T); cc = np.floor(T.mean(1)[:, :2] / 24).astype(int)
        for key in np.unique(cc, axis=0): P = T[(cc == key).all(1)].reshape(-1, 3); first, F = weld(P, []); F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; o = bl.mesh_obj(f'COL_{sf}_{key[0]}_{key[1]}', P[first] + W, F, mat=mats['Collision']); objs.append(o); ct += len(F)
    fbx(objs, f'{out}/{k.name}_Collision.fbx'); marks = []
    for m in k.marks:
        if m['kind'] in ('way', 'hold'): continue   # only the tests need these
        q = {a: (float(b) if isinstance(b, (int, float, np.floating)) else b) for a, b in m.items() if a not in ('pos', 'yaw', 'kind', 'at')}; marks.append(dict(kind=m['kind'], position=dict(zip('xyz', B.unity(np.array(m['pos']) + W).round(4).tolist())), yaw=round((m['yaw'] + 180) % 360, 2), map=str(q.get('map', '')), item=str(q.get('item', '') or q.get('clip', '')), width=float(q.get('w', 0)), height=float(q.get('h', 0)), radius=float(q.get('r', 0)), depth=float(q.get('depth', 0)), length=float(q.get('length', 0)), index=int(q.get('index', q.get('n', 0))), target=target(m, W)))
    fl = k.flags; hx = lambda c: dict(zip('rgba', [*bl.srgb(c), 1.])); s = fl.get('sky', ('#000000', 0.)); sun = np.array(fl['fog_sun'][1] if fl.get('fog_sun') else (0, 0, -1), float); sun /= np.linalg.norm(sun); T = np.concatenate([c[0] for c in k.col]); lay = dict(name=k.name, origin=dict(zip('xyz', B.unity(W).tolist())), boundsMin=dict(zip('xyz', np.minimum(B.unity(T.min((0, 1)) + W), B.unity(T.max((0, 1)) + W)).tolist())), boundsMax=dict(zip('xyz', np.maximum(B.unity(T.min((0, 1)) + W), B.unity(T.max((0, 1)) + W)).tolist())), atlas=fl.get('atlas', ''), fog=hx(fl.get('fog', ('#000000', 0))[0]), fogDensity=fl.get('fog', ('', 0))[1], fogSun=hx(fl['fog_sun'][0] if fl.get('fog_sun') else fl.get('fog', ('#000000', 0))[0]), sun=dict(zip('xyz', (-B.unity(sun)).tolist())), skyTop=hx(fl.get('sky_top', '#000000')), skyLow=hx(fl.get('sky_low', '#000000')), skyStrength=float(s[1] * ex), outdoors=bool(fl.get('sky_top')), pulse=fl.get('pulse', 'none'), marks=marks); json.dump(lay, open(f'{out}/{k.name}_Layout.json', 'w'), indent=1); print(f'{k.name}: {vis} world tris, {ft} leaf tris, {ct} collision tris, {len(marks)} marks, fbx {os.path.getsize(f"{out}/{k.name}.fbx") // 1024} KB')

if __name__ == '__main__':
    cmd, name = sys.argv[1], sys.argv[2]; m, k = B.load(name)
    if cmd == 'volume': volume(k, int(sys.argv[3]) if len(sys.argv) > 3 else 4)
    if cmd == 'pack': pack_volume(k); export(k)
