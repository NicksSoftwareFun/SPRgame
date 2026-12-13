"""
sprkit: a small hard-surface modelling kit for headless Blender (bpy 5.x).

All modelling code works in RIFLE SPACE, the same axes Unity uses:
    +X = shooter's right, +Y = up, +Z = downrange (forward), metres.
`to_b` maps rifle space into Blender space (-X, -Z, Y), so the FBX exporter
(forward -Z, up Y, bake space transform) lands the asset in Unity with
+Z forward, +Y up and the bolt handle on the right.
"""
import math
import bpy
import bmesh
from mathutils import Vector, Matrix

IN = 0.0254
MM = 0.001


def to_b(p):
    x, y, z = p
    return Vector((-x, -z, y))


def V(x, y=0.0, z=0.0):
    return Vector((x, y, z))


# --------------------------------------------------------------------------- scene

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    _MATS.clear()


def _link(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


# --------------------------------------------------------------------------- materials
# Flat PBR values (metal/rough workflow); exported to FBX/GLB as Principled params.
MAT_SPECS = {
    'anodized_black':  dict(base=(0.028, 0.028, 0.030), metal=0.30, rough=0.50),
    'anodized_fde':    dict(base=(0.420, 0.335, 0.235), metal=0.45, rough=0.45),
    'cerakote_fde':    dict(base=(0.470, 0.385, 0.270), metal=0.0, rough=0.58),
    'cerakote_black':  dict(base=(0.035, 0.035, 0.037), metal=0.0, rough=0.55),
    'nitride_black':   dict(base=(0.055, 0.056, 0.060), metal=0.85, rough=0.38),
    'parkerized':      dict(base=(0.090, 0.092, 0.090), metal=0.60, rough=0.62),
    'stainless':       dict(base=(0.560, 0.560, 0.550), metal=1.0, rough=0.32),
    'stainless_matte': dict(base=(0.480, 0.480, 0.470), metal=1.0, rough=0.52),
    'steel_dark':      dict(base=(0.200, 0.200, 0.205), metal=1.0, rough=0.35),
    'polymer_black':   dict(base=(0.022, 0.022, 0.024), metal=0.0, rough=0.70),
    'polymer_fde':     dict(base=(0.400, 0.330, 0.240), metal=0.0, rough=0.72),
    'rubber_black':    dict(base=(0.018, 0.018, 0.018), metal=0.0, rough=0.92),
    'carbon_fiber':    dict(base=(0.025, 0.025, 0.027), metal=0.0, rough=0.30),
    'cordura_coyote':  dict(base=(0.230, 0.180, 0.120), metal=0.0, rough=0.95),
    'cordura_black':   dict(base=(0.030, 0.030, 0.032), metal=0.0, rough=0.95),
    'lens':            dict(base=(0.010, 0.014, 0.022), metal=0.0, rough=0.03, spec=1.0),
    'brass':           dict(base=(0.780, 0.570, 0.300), metal=1.0, rough=0.30),
    'paint_white':     dict(base=(0.800, 0.800, 0.780), metal=0.0, rough=0.50),
}
_MATS = {}


def mat(key):
    if key in _MATS and _MATS[key].name in bpy.data.materials:
        return _MATS[key]
    s = MAT_SPECS[key]
    m = bpy.data.materials.new('M_' + key)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*s['base'], 1.0)
    bsdf.inputs['Metallic'].default_value = s['metal']
    bsdf.inputs['Roughness'].default_value = s['rough']
    if 'spec' in s:
        bsdf.inputs['Specular IOR Level'].default_value = s['spec']
    m.diffuse_color = (*s['base'], 1.0)
    _MATS[key] = m
    return m


# --------------------------------------------------------------------------- mesh builders
# Each builder returns a list of rifle-space vertex positions + faces (index lists).

class Geo:
    def __init__(self):
        self.v = []
        self.f = []

    def add_v(self, p):
        self.v.append(Vector(p))
        return len(self.v) - 1

    def extend(self, other):
        o = len(self.v)
        self.v += other.v
        self.f += [[i + o for i in face] for face in other.f]
        return self


def _frame(axis):
    a = Vector(axis).normalized()
    helper = Vector((0, 1, 0)) if abs(a.y) < 0.9 else Vector((0, 0, 1))
    u = a.cross(helper).normalized()
    v = a.cross(u).normalized()
    return a, u, v


AXES = {'x': V(1, 0, 0), 'y': V(0, 1, 0), 'z': V(0, 0, 1)}


def lathe(profile, center=(0, 0, 0), axis='z', segs=48, rmod=None, phase=0.0, arc=None):
    """Revolve [(t, r), ...] around an axis through `center`.
    rmod(theta, t, r) -> r lets you add flutes, knurls, flats."""
    a = AXES[axis] if isinstance(axis, str) else Vector(axis)
    a, u, v = _frame(a)
    c = Vector(center)
    g = Geo()
    rings = []
    for (t, r) in profile:
        if r <= 1e-7:
            rings.append([g.add_v(c + a * t)])
            continue
        ring = []
        for i in range(segs):
            th = phase + 2 * math.pi * i / segs
            rr = rmod(th, t, r) if rmod else r
            ring.append(g.add_v(c + a * t + u * (rr * math.cos(th)) + v * (rr * math.sin(th))))
        rings.append(ring)
    for r0, r1 in zip(rings, rings[1:]):
        if len(r0) == 1 and len(r1) == 1:
            continue
        if len(r0) == 1:
            for i in range(segs):
                g.f.append([r0[0], r1[i], r1[(i + 1) % segs]])
        elif len(r1) == 1:
            for i in range(segs):
                g.f.append([r0[i], r1[0], r0[(i + 1) % segs]])
        else:
            for i in range(segs):
                j = (i + 1) % segs
                g.f.append([r0[i], r0[j], r1[j], r1[i]])
    if len(rings[0]) > 1:
        g.f.append(list(reversed(rings[0])))
    if len(rings[-1]) > 1:
        g.f.append(list(rings[-1]))
    return g


def tube(r_out, r_in, t0, t1, center=(0, 0, 0), axis='z', segs=48, **kw):
    """Hollow tube (closed solid) from t0 to t1."""
    prof = [(t0, r_in), (t0, r_out), (t1, r_out), (t1, r_in), (t0, r_in)]
    # a closed profile loop: revolve and drop the duplicate seam ring
    g = Geo()
    a = AXES[axis] if isinstance(axis, str) else Vector(axis)
    a, u, v = _frame(a)
    c = Vector(center)
    rings = []
    for (t, r) in prof[:-1]:
        ring = []
        for i in range(segs):
            th = 2 * math.pi * i / segs
            ring.append(g.add_v(c + a * t + u * (r * math.cos(th)) + v * (r * math.sin(th))))
        rings.append(ring)
    n = len(rings)
    for k in range(n):
        r0, r1 = rings[k], rings[(k + 1) % n]
        for i in range(segs):
            j = (i + 1) % segs
            g.f.append([r0[i], r0[j], r1[j], r1[i]])
    return g


def cyl(r, t0, t1, center=(0, 0, 0), axis='z', segs=32, **kw):
    return lathe([(t0, 0), (t0, r), (t1, r), (t1, 0)], center, axis, segs, **kw)


def prism(pts, plane='zy', d0=-0.01, d1=0.01):
    """Extrude a 2D polygon. plane 'zy': points are (z, y), extruded along x from d0 to d1.
    'xy': (x, y) along z. 'xz': (x, z) along y."""
    def P(a, b, d):
        if plane == 'zy':
            return (d, b, a)
        if plane == 'xy':
            return (a, b, d)
        if plane == 'xz':
            return (a, d, b)
        raise ValueError(plane)
    g = Geo()
    n = len(pts)
    lo = [g.add_v(P(a, b, d0)) for a, b in pts]
    hi = [g.add_v(P(a, b, d1)) for a, b in pts]
    g.f.append(list(reversed(lo)))
    g.f.append(list(hi))
    for i in range(n):
        j = (i + 1) % n
        g.f.append([lo[i], lo[j], hi[j], hi[i]])
    return g


def box(center, size):
    cx, cy, cz = center
    sx, sy, sz = size
    return prism([(cz - sz / 2, cy - sy / 2), (cz + sz / 2, cy - sy / 2),
                  (cz + sz / 2, cy + sy / 2), (cz - sz / 2, cy + sy / 2)],
                 'zy', cx - sx / 2, cx + sx / 2)


def loft(sections):
    """Skin a list of closed rings (each a list of rifle-space points, same count)."""
    g = Geo()
    rings = [[g.add_v(p) for p in s] for s in sections]
    n = len(sections[0])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            g.f.append([r0[i], r0[j], r1[j], r1[i]])
    g.f.append(list(reversed(rings[0])))
    g.f.append(list(rings[-1]))
    return g


def rounded_rect(w, h, r, n=4):
    """2D rounded rectangle centred on 0, CCW, as (a, b) pairs."""
    pts = []
    r = min(r, w / 2 - 1e-5, h / 2 - 1e-5)
    for cx, cy, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90),
                       (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def transform(g, mat4):
    g.v = [mat4 @ p for p in g.v]
    return g


def rot_about(g, pivot, axis, deg):
    piv = Vector(pivot)
    m = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(deg), 4, Vector(axis)) @ Matrix.Translation(-piv)
    return transform(g, m)


def move(g, d):
    return transform(g, Matrix.Translation(Vector(d)))


def mirror_x(g):
    g.v = [Vector((-p.x, p.y, p.z)) for p in g.v]
    g.f = [list(reversed(f)) for f in g.f]
    return g


# --------------------------------------------------------------------------- objects

def obj(name, g, material, pivot=(0, 0, 0), bevel=0.0, segs=2, angle=35, smooth=True):
    """Create a Blender object from rifle-space geometry. The object origin sits at `pivot`."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    piv = Vector(pivot)
    bv = [bm.verts.new(to_b(p) - to_b(piv)) for p in g.v]
    for f in g.f:
        try:
            bm.faces.new([bv[i] for i in f])
        except ValueError:
            pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob = _link(bpy.data.objects.new(name, me))
    ob.location = to_b(piv)
    me.materials.append(mat(material) if isinstance(material, str) else material)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    if bevel > 0:
        m = ob.modifiers.new('bevel', 'BEVEL')
        m.width = bevel
        m.segments = segs
        m.limit_method = 'ANGLE'
        m.angle_limit = math.radians(angle)
        m.miter_outer = 'MITER_ARC'
        m.use_clamp_overlap = True
    return ob


def _select_only(objs, active):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active


def apply_mods(ob):
    _select_only([ob], ob)
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def cut(target, *cutters, op='DIFFERENCE'):
    """Boolean `cutters` (objects) from target and delete them."""
    for c in cutters:
        m = target.modifiers.new('bool', 'BOOLEAN')
        m.operation = op
        m.solver = 'EXACT'
        m.object = c
        # keep booleans ahead of bevels
        while target.modifiers.find(m.name) > 0:
            _select_only([target], target)
            bpy.ops.object.modifier_move_up(modifier=m.name)
        _select_only([target], target)
        bpy.ops.object.modifier_apply(modifier=m.name)
        bpy.data.objects.remove(c, do_unlink=True)
    return target


def cutter(g):
    ob = obj('_cutter', g, 'polymer_black', smooth=False)
    ob.display_type = 'WIRE'
    return ob


def part(name, pieces, pivot=(0, 0, 0), parent=None, sharp_deg=40):
    """Join piece objects into one part whose origin is `pivot` (rifle space)."""
    for p in pieces:
        apply_mods(p)
    _select_only(pieces, pieces[0])
    if len(pieces) > 1:
        bpy.ops.object.join()
    ob = pieces[0]
    _select_only([ob], ob)
    bpy.ops.object.material_slot_remove_unused()
    ob.name = name
    ob.data.name = name
    # bake the object transform, then move the origin to the pivot (world = rifle space mapped)
    ob.data.transform(ob.matrix_world)
    ob.matrix_world = Matrix.Identity(4)
    world_piv = to_b(Vector(pivot))
    ob.data.transform(Matrix.Translation(-world_piv))
    ob.location = world_piv
    bpy.context.view_layer.update()
    _finish_normals(ob, sharp_deg)
    if parent is not None:
        set_parent(ob, parent)
    return ob


def _finish_normals(ob, sharp_deg):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=2e-6)
    lim = math.radians(sharp_deg)
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = e.calc_face_angle(0) < lim
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(ob.data)
    bm.free()
    m = ob.modifiers.new('wn', 'WEIGHTED_NORMAL')
    m.keep_sharp = True
    m.weight = 50
    apply_mods(ob)


def empty(name, pos, parent=None, size=0.02):
    e = _link(bpy.data.objects.new(name, None))
    e.empty_display_type = 'ARROWS'
    e.empty_display_size = size
    e.location = to_b(Vector(pos))
    if parent is not None:
        set_parent(e, parent)
    return e


def set_parent(child, parent):
    bpy.context.view_layer.update()
    mw = child.matrix_world.copy()
    child.parent = parent
    child.matrix_parent_inverse = Matrix.Identity(4)
    child.matrix_world = mw


def root(name):
    return empty(name, (0, 0, 0), size=0.1)


def descendants(ob):
    out = [ob]
    for c in ob.children:
        out += descendants(c)
    return out


# --------------------------------------------------------------------------- common parts

def picatinny(z0, z1, x, y_base, slots=True, name='rail', material='anodized_black', up=(0, 1, 0)):
    """MIL-STD-1913 rail along z, base at y_base, top 0.37 in above it (for y-up rails).
    Returns an object (rail along z, cross-section in x-y)."""
    w = 0.835 * IN   # top width across the dovetail flats
    hb = 0.12 * IN   # base pad height
    h = 0.37 * IN
    sec = [(-0.75 * IN / 2, 0), (0.75 * IN / 2, 0), (0.75 * IN / 2, hb),
           (w / 2, hb + 0.07 * IN), (w / 2, h - 0.09 * IN), (0.62 * IN / 2, h),
           (-0.62 * IN / 2, h), (-w / 2, h - 0.09 * IN), (-w / 2, hb + 0.07 * IN), (-0.75 * IN / 2, hb)]
    sec = [(a, b) for a, b in sec]
    g = prism(sec, 'xy', z0, z1)
    _orient(g, x, y_base, up)
    ob = obj(name, g, material, bevel=0.0004, segs=1)
    if slots:
        pitch = 0.394 * IN
        sw = 0.206 * IN
        n = int((z1 - z0 - 0.15 * IN) // pitch)
        start = z0 + (z1 - z0 - (n - 1) * pitch) / 2
        cg = Geo()
        for i in range(n):
            zc = start + i * pitch
            cg.extend(box((0, hb + 0.06 * IN + 0.2 * IN, zc), (w * 1.4, 0.4 * IN, sw)))
        _orient(cg, x, y_base, up)
        cut(ob, cutter(cg))
    return ob


def _orient(g, x, y, up):
    """Rail built with its base at the origin pointing +y: turn it to `up` (in the x-y plane), then place it."""
    ang = math.degrees(math.atan2(-up[0], up[1]))
    if abs(ang) > 1e-6:
        rot_about(g, (0, 0, 0), (0, 0, 1), ang)
    move(g, (x, y, 0))


def arca_rail(z0, z1, y_top, width=38 * MM, height=10 * MM, name='arca', material='anodized_black'):
    """Arca-Swiss dovetail hanging under a forend: top face at y_top."""
    w = width
    sec = [(-w / 2 + 4 * MM, y_top), (w / 2 - 4 * MM, y_top), (w / 2 - 4 * MM, y_top - 2 * MM),
           (w / 2, y_top - 4.5 * MM), (w / 2 - 2.5 * MM, y_top - height),
           (-w / 2 + 2.5 * MM, y_top - height), (-w / 2, y_top - 4.5 * MM), (-w / 2 + 4 * MM, y_top - 2 * MM)]
    return obj(name, prism(sec, 'xy', z0, z1), material, bevel=0.0005, segs=1)


def mlok_cutters(z0, z1, center_y, x_face, depth=8 * MM, angle_deg=0.0, pitch=40 * MM, slot_len=32 * MM,
                 slot_w=7 * MM, axis_center=(0.0, 0.0)):
    """Slots on a face. angle_deg rotates the face around the z axis through axis_center
    (0 = right side face at x = x_face)."""
    g = Geo()
    n = int((z1 - z0) // pitch)
    start = z0 + (z1 - z0 - (n - 1) * pitch) / 2
    for i in range(n):
        zc = start + i * pitch
        prof = rounded_rect(slot_len, slot_w, slot_w / 2, 4)
        s = prism([(a + zc, b + center_y) for a, b in prof], 'zy', x_face - depth / 2, x_face + depth / 2)
        g.extend(s)
    if angle_deg:
        rot_about(g, (axis_center[0], axis_center[1], 0), (0, 0, 1), angle_deg)
    return g


def knurl(n=40, depth=0.0006):
    return lambda th, t, r: r - (depth if (int(th / (2 * math.pi) * n * 2 + 0.5) % 2) else 0)


def ridges(n=30, depth=0.0008, sharp=0.5):
    def f(th, t, r):
        s = math.cos(th * n)
        return r - depth * (0.5 - 0.5 * max(-1, min(1, s / sharp)))
    return f


# --------------------------------------------------------------------------- export

def export(root_ob, path_noext, fbx=True, glb=True):
    objs = descendants(root_ob)
    _select_only(objs, root_ob)
    if fbx:
        bpy.ops.export_scene.fbx(
            filepath=path_noext + '.fbx', use_selection=True,
            object_types={'EMPTY', 'MESH'}, apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
            bake_space_transform=True, use_mesh_modifiers=True, mesh_smooth_type='OFF',
            use_tspace=False, add_leaf_bones=False, path_mode='STRIP')
    if glb:
        bpy.ops.export_scene.gltf(
            filepath=path_noext + '.glb', export_format='GLB', use_selection=True,
            export_apply=True, export_yup=True)


def stats(root_ob):
    tris = 0
    for o in descendants(root_ob):
        if o.type == 'MESH':
            tris += sum(len(p.vertices) - 2 for p in o.data.polygons)
    return tris
