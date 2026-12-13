"""Studio preview renders (Cycles, CPU) for sprkit assets."""
import math
import bpy
from mathutils import Vector
from sprkit import descendants, _link


def _bbox(objs):
    lo = Vector((1e9, 1e9, 1e9))
    hi = -lo
    for o in objs:
        if o.type != 'MESH':
            continue
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w))
            hi = Vector(map(max, hi, w))
    return lo, hi


def studio(floor_z):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 96
    sc.cycles.use_denoising = True
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    sc.render.film_transparent = False
    w = bpy.data.worlds.new('studio')
    sc.world = w
    w.use_nodes = True
    nt = w.node_tree
    bg = nt.nodes['Background']
    grad = nt.nodes.new('ShaderNodeTexGradient')
    tc = nt.nodes.new('ShaderNodeTexCoord')
    sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    nt.links.new(tc.outputs['Generated'], sep.inputs[0])
    nt.links.new(sep.outputs['Z'], ramp.inputs[0])
    ramp.color_ramp.elements[0].position = 0.45
    ramp.color_ramp.elements[0].color = (0.05, 0.05, 0.055, 1)
    ramp.color_ramp.elements[1].position = 0.75
    ramp.color_ramp.elements[1].color = (0.32, 0.34, 0.37, 1)
    nt.links.new(ramp.outputs['Color'], bg.inputs['Color'])
    bg.inputs['Strength'].default_value = 0.6

    # floor
    me = bpy.data.meshes.new('floor')
    s = 30
    me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)])
    fl = _link(bpy.data.objects.new('_floor', me))
    fl.location.z = floor_z
    fm = bpy.data.materials.new('_floor')
    fm.use_nodes = True
    b = fm.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (0.18, 0.18, 0.19, 1)
    b.inputs['Roughness'].default_value = 0.6
    me.materials.append(fm)

    def area(name, loc, energy, size, color=(1, 1, 1)):
        l = bpy.data.lights.new(name, 'AREA')
        l.energy = energy
        l.size = size
        l.color = color
        o = _link(bpy.data.objects.new(name, l))
        o.location = loc
        d = Vector((0, 0, floor_z + 0.2)) - Vector(loc)
        o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        return o
    return area


def render_views(root_ob, out_prefix, views=('side', 'three_quarter'), res=(1600, 900), samples=96,
                 extra=None):
    bpy.context.view_layer.update()
    objs = descendants(root_ob) + (extra or [])
    lo, hi = _bbox(objs)
    c = (lo + hi) / 2
    size = hi - lo
    L = max(size.x, size.y, size.z)
    area = studio(lo.z)
    area('key', (c.x - L * 0.6, c.y + L * 0.3, c.z + L * 1.1), 45 * L * L, L * 0.9)
    area('fill', (c.x + L * 1.0, c.y - L * 0.6, c.z + L * 0.4), 12 * L * L, L * 1.2, (0.85, 0.9, 1.0))
    area('rim', (c.x + L * 0.2, c.y + L * 1.2, c.z + L * 0.6), 30 * L * L, L * 0.5, (1.0, 0.95, 0.9))
    sc = bpy.context.scene
    sc.cycles.samples = samples
    sc.render.resolution_x, sc.render.resolution_y = res
    cam_d = bpy.data.cameras.new('cam')
    cam = _link(bpy.data.objects.new('cam', cam_d))
    sc.camera = cam
    aspect = res[0] / res[1]
    outs = []
    for v in views:
        if v == 'side':          # shooter's right side (rifle +X is Blender -X)
            d = Vector((-1, 0, 0.0))
        elif v == 'left':
            d = Vector((1, 0, 0.0))
        elif v == 'three_quarter':
            d = Vector((-0.75, -0.55, 0.42))
        elif v == 'rear_quarter':
            d = Vector((-0.65, 0.65, 0.45))
        elif v == 'top':
            d = Vector((0, 0.001, 1))
        else:
            d = Vector(v)
        d.normalize()
        cam_d.lens = 85
        cam_d.sensor_width = 36
        # fit: half-extent projected roughly
        fov_h = 2 * math.atan(18 / 85)
        span = max(size.x if abs(d.x) < 0.9 else 0, size.y if abs(d.y) < 0.9 else 0) * 0.5
        span = max(span, size.z * 0.5 * aspect, L * 0.35)
        dist = span * 1.18 / math.tan(fov_h / 2)
        cam.location = c + d * dist
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = f'{out_prefix}_{v if isinstance(v, str) else "custom"}.png'
        bpy.ops.render.render(write_still=True)
        outs.append(sc.render.filepath)
    return outs
