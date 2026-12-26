"""Blender helpers shared by every asset script."""
import bpy, numpy as np, os, math
from mathutils import Vector, Matrix

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.unit_settings.scale_length = 1.0

def link(o): bpy.context.scene.collection.objects.link(o); return o
def mesh_obj(name, v, f, uvs=None, colors=None, smooth=True, mat=None):
    """uvs: list of (loops,2) arrays keyed by layer name; faces may be an (n,3)/(n,4) array or a list of lists."""
    me = bpy.data.meshes.new(name); v = np.asarray(v, np.float32)
    if isinstance(f, np.ndarray) and f.ndim == 2:
        n, k = f.shape; me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(n * k); me.loops.foreach_set('vertex_index', f.ravel().astype(np.int32))
        me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * k, k, dtype=np.int32)); me.update(calc_edges=True); me.validate(clean_customdata=False)
    else: me.from_pydata(v.tolist(), [], [list(map(int, q)) for q in f]); me.update()
    for k, uv in (uvs or {}).items(): me.uv_layers.new(name=k).data.foreach_set('uv', np.asarray(uv, np.float32).ravel())
    if colors is not None:
        a = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); a.data.foreach_set('color', np.asarray(colors, np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.full(len(me.polygons), smooth)); o = bpy.data.objects.new(name, me)
    if mat: me.materials.append(mat)
    return link(o)

def coords(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3).astype(float)
def set_coords(o, v): o.data.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); o.data.update()
def tris(o):
    o.data.calc_loop_triangles(); n = len(o.data.loop_triangles); v = np.empty(n * 3, np.int32); l = np.empty(n * 3, np.int32); o.data.loop_triangles.foreach_get('vertices', v); o.data.loop_triangles.foreach_get('loops', l); return v.reshape(-1, 3), l.reshape(-1, 3)
def normals(o): a = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('normal', a); return a.reshape(-1, 3).astype(float)
def active(o):
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
def apply_mod(o, kind, **kw):
    m = o.modifiers.new('m', kind)
    for k, v in kw.items(): setattr(m, k, v)
    active(o); bpy.ops.object.modifier_apply(modifier=m.name); return o
def join(objs, name=None):
    active(objs[0]); [o.select_set(True) for o in objs]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active
    if name: o.name = name; o.data.name = name
    return o

def srgb(h):
    if isinstance(h, str): h = [int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in h)
def mat(name, color='#ffffff', rough=.8, metal=0., emit=None, strength=0., tex=None, normal=None, nstr=1., uv=None, sss=0., coat=0.):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes.get('Principled BSDF'); b.inputs['Base Color'].default_value = (*srgb(color), 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*srgb(emit), 1); b.inputs['Emission Strength'].default_value = strength
    if coat: b.inputs['Coat Weight'].default_value = coat
    if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Scale'].default_value = .02
    if tex: t = nt.nodes.new('ShaderNodeTexImage'); t.image = tex if not isinstance(tex, str) else bpy.data.images.load(tex); nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    if normal:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = normal if not isinstance(normal, str) else bpy.data.images.load(normal); t.image.colorspace_settings.name = 'Non-Color'; n = nt.nodes.new('ShaderNodeNormalMap'); n.inputs['Strength'].default_value = nstr; nt.links.new(t.outputs['Color'], n.inputs['Color']); nt.links.new(n.outputs['Normal'], b.inputs['Normal'])
    return m

def camera(loc, target, lens=50, ortho=None):
    c = bpy.data.objects.get('PreviewCam') or link(bpy.data.objects.new('PreviewCam', bpy.data.cameras.new('PreviewCam'))); c.location = loc; c.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = lens; c.data.clip_start = .01; c.data.clip_end = 600
    c.data.type = 'ORTHO' if ortho else 'PERSP'
    if ortho: c.data.ortho_scale = ortho
    bpy.context.scene.camera = c; return c
def area(loc, target, size, power, color='#ffffff'):
    l = bpy.data.lights.new('Area', 'AREA'); l.size = size; l.energy = power; l.color = srgb(color); o = link(bpy.data.objects.new('Area', l)); o.location = loc; o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); return o
def world(color='#30363f', strength=1.):
    w = bpy.data.worlds.new('W'); bpy.context.scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*srgb(color), 1); w.node_tree.nodes['Background'].inputs[1].default_value = strength; return w
def render(path, w=640, h=640, spp=48, view='AgX', denoise=True, transparent=False):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = spp; s.cycles.use_denoising = denoise; s.cycles.max_bounces = 5; s.render.resolution_x = w; s.render.resolution_y = h; s.render.resolution_percentage = 100; s.view_settings.view_transform = view; s.render.film_transparent = transparent
    s.render.image_settings.file_format = 'PNG'; s.render.filepath = path; bpy.ops.render.render(write_still=True)
