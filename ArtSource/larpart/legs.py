"""A pair of plush legs that clips onto the ape. The ape itself knows nothing about them: they are worn, like a costume.

One leg is sculpted, standing straight under the round base, and mirrored. Same plush as the body, a sewn-on sole like
the belly patch, and three fat toes to go with the three fingers. Faces -Y, +X is the ape's left, metres.
"""
import sys, os, json, numpy as np, cv2
from . import paths, ape_shape as A
from .ape_shape import ss, noise3
from .sdf import Sculpt, rot
HIP, KNEE, ANKLE, BALL, TIP = (np.array(p, float) for p in ((.078, .010, .285), (.090, -.006, .166), (.094, .016, .054), (.098, -.066, .026), (.100, -.128, .024)))
TOES = [((.064, -.070, .029), (.056, -.100, .027), (.050, -.124, .025), .0265), ((.099, -.080, .029), (.101, -.112, .027), (.102, -.136, .025), .0255), ((.133, -.068, .028), (.144, -.094, .026), (.152, -.114, .024), .0235)]   # the big one is on the inside
OUT = paths.ASSETS + '/Cosmetics/Models'; TEX = paths.ASSETS + '/Textures'; WORK = paths.CACHE + '/legs'; BONES = ('Thigh', 'Knee', 'Shin', 'Foot', 'Toes')

def sculpt():
    s = Sculpt(); s.ell(HIP, (.070, .068, .066), .05).cone(HIP, KNEE, .066, .057, .04, bulge=.004).cone(KNEE, ANKLE + [0, 0, .014], .056, .047, .035, bulge=.004)
    s.ell((.097, -.026, .036), (.053, .076, .036), .032).ell((.095, .026, .038), (.045, .042, .038), .032)
    for a, b, c, r in TOES: s.limb(.015).chain([a, b, c], [r, r, r * .94], .008)
    s.base(); s.box((.10, -.03, -.034), (.25, .25, .0365), .004, .010, carve=True); return s

def mesh(tris=1500):
    from . import nature as N; V, T = N.shaped(sculpt(), np.array([-.02, -.19, -.012]), np.array([.21, .11, .375]), .0034, lambda V, n: V, tris, ('leg', 3)); return V, T

def weights(V):
    """Thigh, knee, shin, foot, toes. The knee turns half as far as the shin, so the cloth folds round it instead of collapsing."""
    d = (ANKLE - HIP) / np.linalg.norm(ANKLE - HIP); w = ss((V - KNEE) @ d, -.050, .050); foot = 1 - ss(V[:, 2] + .25 * (V[:, 1] - ANKLE[1]), .040, .082); toe = ss(-V[:, 1], .062, .094) * foot
    leg = np.stack([np.clip(1 - 2 * w, 0, 1), 1 - np.abs(1 - 2 * w), np.clip(2 * w - 1, 0, 1)], 1) * (1 - foot)[:, None]; return np.c_[leg, foot - toe, toe]

def layout(V, T):
    import xatlas; at = xatlas.Atlas(); at.add_mesh(V.astype(np.float32), T.astype(np.uint32)); co = xatlas.ChartOptions(); co.max_iterations = 3; co.normal_deviation_weight = 1.0; co.max_cost = 7.0; po = xatlas.PackOptions(); po.resolution = 1024; po.padding = 5; po.bilinear = True; po.create_image = False; at.generate(co, po); vm, ix, uv = at[0]; print('charts', at.chart_count); return vm, ix.astype(int), uv

def paint(V, T, UV, vn, n=1024):
    """The same plush as ape_tex paints on the body. All of it is a function of the place on the leg, so seams stay invisible."""
    import bpy; from . import bl, ape_tex as X
    me = bl.mesh_obj('u', V, T, uvs={'UVMap': UV[T].reshape(-1, 2)}); me.data.normals_split_custom_set_from_vertices(vn.astype(np.float32).tolist()); me.data.calc_tangents(); L = len(me.data.loops); tg = np.empty(L * 3, np.float32); me.data.loops.foreach_get('tangent', tg); sg = np.empty(L, np.float32); me.data.loops.foreach_get('bitangent_sign', sg); lv = np.empty(L, np.int32); me.data.loops.foreach_get('vertex_index', lv); vt = np.zeros((len(V), 3)); np.add.at(vt, lv, tg.reshape(-1, 3)); vt /= np.linalg.norm(vt, axis=1, keepdims=True) + 1e-9; vs = np.zeros(len(V)); vs[lv] = sg; bpy.data.objects.remove(me)
    idx, bc = X.raster(UV.astype(float), T, n); k = idx >= 0; ti = T[idx[k]]; b = bc[k].astype(float); I = lambda a: (a[ti] * b[..., None]).sum(1); P, N0, Tn = I(V), I(vn), I(vt); N0 /= np.linalg.norm(N0, axis=1, keepdims=True); sgn = vs[ti[:, 0]]
    S = sculpt(); Ph = S.project(P, 2); far = np.linalg.norm(Ph - P, axis=1) > .012; Ph[far] = P[far]; Nh = S.grad(Ph, 9e-4); Nh[far] = N0[far]; a = 1.
    for r in (.008, .022, .055): a = a * np.clip(.25 + .75 * S(Ph + Nh * r) / r, 0, 1)
    ao = a ** .55; low = 1 - ss(Ph[:, 2], .045, .090); d = np.tile([0, .16, -1.], (len(Ph), 1)) * (1 - low)[:, None] + np.array([0, -1., -.12]) * low[:, None]; w = np.stack([noise3(Ph * 24 + j * 17) - .5 for j in range(3)], 1); d = d / np.linalg.norm(d, axis=1, keepdims=True) + w * .85; d -= (d * Nh).sum(1, keepdims=True) * Nh; F = d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-9)
    st = X.lic(Ph, F, 1250., .0008, 9); cl = X.lic(Ph, F, 340., .0022, 8); z = lambda q: np.clip((q - q.mean()) / (q.std() + 1e-9) * .22 + .5, 0, 1); strand = np.clip(.55 * z(st) + .45 * z(cl), 0, 1); big = noise3(Ph * 15); fine = noise3(Ph * 900) * .5 + noise3(Ph * 380) * .5; T3 = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    v = (.645 + .30 * (strand - .5)) * (.955 + .09 * big) * (.66 + .34 * ao); C = np.repeat(v[:, None], 3, 1); felt = (1 + .10 * (fine - .5) + .13 * (strand - .5) + .06 * (big - .5))[:, None]
    # the sole: pale plush, sewn on. Toe pads fall out of it by themselves, because toes are round underneath too
    down = -Nh[:, 2] + (noise3(Ph * 46) - .5) * .03; sole = ss(down, .50, .60); seam = np.exp(-((down - .52) / .07) ** 2) * (Ph[:, 2] < .05); pale = T3('#ddd6cb') * felt * (.70 + .30 * ao)[:, None]; C = C * (1 - sole[:, None]) + pale * sole[:, None]; C = C * (1 - .42 * seam[:, None]) + T3('#8d8478') * .42 * seam[:, None]
    tint = 1 - sole; h = np.zeros((n, n), np.float32); h[k] = (strand - .5) * .62 + tint * 1.2 - 1.2 * seam; mk = k.astype(np.uint8); Bn = np.cross(N0, Tn) * sgn[:, None]; Tn /= np.linalg.norm(Tn, axis=1, keepdims=True) + 1e-9; Bn /= np.linalg.norm(Bn, axis=1, keepdims=True) + 1e-9; nz = np.clip((Nh * N0).sum(1), .2, 1); nx, ny = np.clip((Nh * Tn).sum(1) / nz, -1.2, 1.2), np.clip((Nh * Bn).sum(1) / nz, -1.2, 1.2)
    er = cv2.erode(mk, np.ones((3, 3), np.uint8)); gx = cv2.Sobel(h, cv2.CV_32F, 1, 0, scale=1 / 8.) * er; gy = cv2.Sobel(h, cv2.CV_32F, 0, 1, scale=1 / 8.) * er; nx = nx - gx[k] * 2.6; ny = ny - gy[k] * 2.6; l = np.sqrt(nx * nx + ny * ny + 1); nx, ny = nx / l, ny / l
    def img(ch, fill):
        a = np.zeros((n, n, ch.shape[1]), np.float32); a[k] = ch; inv = (1 - mk).astype(np.uint8); _, lab = cv2.distanceTransformWithLabels(inv, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL); yy, xx = np.nonzero(k); lut = np.zeros((lab.max() + 1, 2), int); lut[lab[k]] = np.c_[yy, xx]; near = cv2.distanceTransform(inv, cv2.DIST_L2, 5) < 24; m = (~k) & near; s = lut[lab[m]]; a[m] = a[s[:, 0], s[:, 1]]; a[~k & ~near] = fill; return a[::-1]
    W8 = lambda a: np.clip(a * 255 + .5, 0, 255).astype(np.uint8); rough = .92 - .12 * sole; cv2.imwrite(TEX + '/T_ApeLegs_Albedo.png', W8(img(np.c_[np.clip(C, 0, 1), tint], (.4, .4, .4, 0))[..., [2, 1, 0, 3]])); cv2.imwrite(TEX + '/T_ApeLegs_Normal.png', W8(img(np.c_[nx * .5 + .5, ny * .5 + .5, rough, np.maximum(tint, sole)], (.5, .5, .9, 0))[..., [2, 1, 0, 3]]))

def both(V, T, U, W):
    """Left leg and its mirror image, one mesh. U is per corner."""
    n = len(V); return np.vstack([V, V * [-1, 1, 1]]), np.vstack([T, T[:, ::-1] + n]), np.concatenate([U, U[:, ::-1]]), np.block([[W, np.zeros_like(W)], [np.zeros_like(W), W]])

def armature():
    import bpy; from mathutils import Vector; from . import bl
    a = bpy.data.armatures.new('Legs'); o = bl.link(bpy.data.objects.new('LegRig', a)); bl.active(o); bpy.ops.object.mode_set(mode='EDIT'); e = a.edit_bones; r = e.new('Root'); r.head = (0, 0, 0); r.tail = (0, -.12, 0)
    for s, x in (('_L', 1), ('_R', -1)):
        up = r
        for name, h, t in zip(BONES, (HIP, KNEE, KNEE, ANKLE, BALL), (KNEE, KNEE + (ANKLE - KNEE) * .35, ANKLE, BALL, TIP)): b = e.new(name + s); b.head = h * [x, 1, 1]; b.tail = t * [x, 1, 1]; b.parent = up; b.align_roll(Vector((0, -1, 0)) if name in ('Thigh', 'Knee', 'Shin') else Vector((0, 0, 1))); up = b
    bpy.ops.object.mode_set(mode='OBJECT'); return o

def build(paint_too=True):
    import bpy; from . import bl, ape_export as X, nature as N; os.makedirs(WORK, exist_ok=True); bl.reset(); V, T = mesh(); vm, T2, UV = layout(V, T); vn = N.smooth_normals(V, T)[vm]
    if paint_too: paint(V[vm], T2, UV, vn)
    W = weights(V); U = UV[T2]; np.savez(WORK + '/leg.npz', V=V, T=T, U=U, W=W); names = [b + s for s in ('_L', '_R') for b in BONES]; bl.reset(); rig = armature(); mat = bl.mat('M_ApeLegs'); objs = []
    for i, share in enumerate((1., .34)):
        v, t, u, w = V, T, U, W
        if share < 1:
            o = bl.mesh_obj('d', V, T, uvs={'UVMap': U.reshape(-1, 2)}); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = share; q = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); q.calc_loop_triangles(); v = np.array([p.co for p in q.vertices]); t = np.array([p.vertices[:] for p in q.loop_triangles]); lp = np.array([p.loops[:] for p in q.loop_triangles]); uv = q.uv_layers[0].data; u = np.array([[uv[a].uv[:] for a in r] for r in lp]); w = weights(v); bpy.data.objects.remove(o)
        a, b, c, d = both(v, t, u, w); s = X.skinned(f'Legs_LOD{i}', a, b, c, d, names, rig, mat, head=np.zeros(len(a))); nn = N.smooth_normals(a, b); s.data.normals_split_custom_set_from_vertices(nn.astype(np.float32).tolist()); objs.append(s); print(s.name, len(b), 'tris')
    bl.active(rig); [o.select_set(True) for o in objs]; bpy.ops.export_scene.fbx(filepath=f'{OUT}/legs_skin.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=False)
if __name__ == '__main__': build(sys.argv[1:] != ['shape'])
