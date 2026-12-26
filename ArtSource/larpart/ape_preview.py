from . import paths
import sys, numpy as np, bpy, math
from mathutils import Matrix, Vector, Quaternion
from . import bl, ape, ape_shape as A, ape_export as X
def aim(rig, bone, d):
    """Points a pose bone along a world direction."""
    pb = rig.pose.bones[bone]; bpy.context.view_layer.update(); m = pb.matrix.copy(); cur = (m.to_3x3() @ Vector((0, 1, 0))).normalized(); q = cur.rotation_difference(Vector(d).normalized()); loc = m.to_translation(); pb.matrix = Matrix.Translation(loc) @ q.to_matrix().to_4x4() @ Matrix.Translation(-loc) @ m; bpy.context.view_layer.update()
def spin(rig, bone, axis, deg): pb = rig.pose.bones[bone]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion(axis, math.radians(deg)); bpy.context.view_layer.update()
def curl(rig, s, amt, thumb=None):
    for f in ('Index', 'Middle', 'Ring', 'Thumb'):
        for i in (1, 2, 3):
            pb = rig.pose.bones[f'{f}{i}{s}']; bpy.context.view_layer.update(); m = pb.matrix; hn = Vector(A.HN * [1 if s == '_L' else -1, 1, 1]); hb = rig.pose.bones['Hand' + s]; q = (hb.matrix.to_3x3() @ hb.bone.matrix_local.to_3x3().inverted()); up = q @ hn; ax = (m.to_3x3() @ Vector((0, 1, 0))).cross(-up).normalized(); a = (amt if f != 'Thumb' else (amt * .6 if thumb is None else thumb)); loc = m.to_translation(); pb.matrix = Matrix.Translation(loc) @ Quaternion(ax, math.radians(a)).to_matrix().to_4x4() @ Matrix.Translation(-loc) @ m
    bpy.context.view_layer.update()
def blink(rig, u, l):
    for s in ('_L', '_R'):
        for b, a in (('LidUpper', u), ('LidLower', -l)): pb = rig.pose.bones[b + s]; m = pb.matrix.copy(); loc = m.to_translation(); pb.matrix = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(a), 4, 'X') @ Matrix.Translation(-loc) @ m
    bpy.context.view_layer.update()
POSES = {}
def pose(f): POSES[f.__name__] = f; return f
@pose
def rest(r, k): return ((.95, -2.15, .92), (0, 0, .46), 62)
@pose
def face(r, k): k('Smile', .7); return ((.20, -1.10, .78), (0, 0, .735), 74)
@pose
def shout(r, k): k('MouthOpen', 1); k('Surprised', .25); spin(r, 'Head', (1, 0, 0), -6); return ((-.28, -1.08, .70), (0, 0, .735), 74)
@pose
def angry(r, k): k('Angry', 1); k('Frown', .9); blink(r, 12, 14); return ((.0, -1.15, .76), (0, 0, .735), 74)
@pose
def run(r, k):
    k('Smile', 1); k('MouthOpen', .45); spin(r, 'Spine', (1, 0, 0), 22); spin(r, 'Chest', (1, 0, 0), 14); spin(r, 'Head', (1, 0, 0), -30)
    aim(r, 'UpperArm_L', (.42, -.62, -.62)); aim(r, 'Forearm_L', (.05, -.55, -.80)); aim(r, 'Hand_L', (.05, -.95, -.20)); aim(r, 'UpperArm_R', (-.62, .52, -.55)); aim(r, 'Forearm_R', (-.25, .55, -.75)); aim(r, 'Hand_R', (-.1, -.2, -.95)); spin(r, 'Hips', (1, 0, 0), 14); return ((1.75, -1.75, .85), (0, -.08, .42), 60)
@pose
def cheer(r, k):
    k('MouthOpen', .9); k('Smile', .6); aim(r, 'UpperArm_L', (.55, -.05, .80)); aim(r, 'Forearm_L', (.12, -.05, 1)); aim(r, 'Hand_L', (.05, -.05, 1)); aim(r, 'UpperArm_R', (-.55, -.05, .80)); aim(r, 'Forearm_R', (-.12, -.05, 1)); aim(r, 'Hand_R', (0, -.1, 1)); curl(r, '_R', 62); return ((.0, -2.6, .82), (0, 0, .80), 58)
@pose
def fist(r, k): curl(r, '_L', 66); return ((1.15, -.62, .50), (.62, -.02, .15), 78)
@pose
def lods(r, k): return ((.0, -3.1, .80), (0, 0, .50), 50)
if __name__ == '__main__':
    p = sys.argv[1]; res = int(sys.argv[2]) if len(sys.argv) > 2 else 440; spp = int(sys.argv[3]) if len(sys.argv) > 3 else 20; bl.reset(); rig, objs, info = X.assemble(p == 'lods')
    def key(n, v): [setattr(o.data.shape_keys.key_blocks[n], 'value', v) for o in objs if o.data.shape_keys and n in o.data.shape_keys.key_blocks]
    cam = POSES[p](rig, key)
    if p == 'lods': [setattr(o, 'location', ((i - 1) * 1.25, 0, 0)) for i, o in enumerate(objs[:3])]; objs[3].hide_render = True; bpy.context.scene.render.resolution_x = 900
    bl.world('#59636e', .75); bl.area((1.6, -2.2, 2.2), (0, 0, .6), 1.2, 75, '#ffe9cf'); bl.area((-2, -1.2, 1.2), (0, 0, .6), 1.5, 30, '#a9d0ff'); bl.area((0, 2, 1.8), (0, 0, .7), 1, 65); bl.camera(*cam); s = bpy.context.scene; s.render.threads_mode = 'FIXED'; s.render.threads = 2 if len(sys.argv) < 5 else int(sys.argv[4]); bl.render(paths.CACHE + f'/p_{p}.png', res if p != 'lods' else res * 2, res, spp)
