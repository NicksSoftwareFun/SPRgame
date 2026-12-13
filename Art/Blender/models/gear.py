"""Support gear: Harris S-BRM-style 6-9 in bipod, rear squeeze bag, carbon tripod with ball head and Arca clamp."""
import math
from sprkit import *


def _notched(pitch, depth, start=0.0):
    def f(th, t, r):
        k = ((t - start) / pitch) % 1.0
        return r - depth if 0.1 < k < 0.35 else r
    return f


def build_bipod():
    """Origin = top contact face of the rail clamp (sits on Socket_BipodMount). Legs deployed, 1.5 in extended."""
    R = root('Bipod_SBRM')
    I = IN
    # clamp/adapter on top (static)
    cl = Geo()
    cl.extend(box((0, -0.18 * I, 0), (1.05 * I, 0.36 * I, 1.5 * I)))
    cl.extend(cyl(0.22 * I, 0.52 * I, 0.82 * I, center=(0, -0.18 * I, 0.3 * I), axis='x', segs=20))
    clamp = part('Clamp', [obj('clamp', cl, 'anodized_black', bevel=0.0012)], parent=R)
    # swivel yoke: cant about Z
    yk = Geo()
    yk.extend(prism([(-1.15 * I, -0.36 * I), (1.15 * I, -0.36 * I), (1.25 * I, -1.05 * I), (0.7 * I, -1.35 * I),
                     (-0.7 * I, -1.35 * I), (-1.25 * I, -1.05 * I)], 'xy', -0.45 * I, 0.45 * I))
    yoke = obj('yoke', yk, 'parkerized', bevel=0.002, segs=2)
    knob = obj('tension', lathe([(0, 0), (0, 0.32 * I), (0.45 * I, 0.32 * I), (0.45 * I, 0)], center=(0, -0.8 * I, -0.45 * I),
                                axis=V(0, 0, -1), segs=24, rmod=ridges(14, 0.0008)), 'polymer_black', bevel=0.0006)
    swivel = part('Swivel', [yoke, knob], pivot=(0, -0.45 * I, 0), parent=clamp)
    for side, sx in (('L', -1), ('R', 1)):
        splay = math.radians(9)
        hinge = Vector((sx * 1.05 * I, -1.0 * I, 0))
        a = Vector((sx * math.sin(splay), -math.cos(splay), 0.0))
        lg = Geo()
        lg.extend(lathe([(0, 0), (0, 0.27 * I), (4.6 * I, 0.27 * I), (4.6 * I, 0)], center=hinge, axis=a, segs=6))
        lg.extend(cyl(0.2 * I, -0.25 * I, 0.25 * I, center=hinge, axis='z', segs=20))
        # coil spring along the outside of the leg
        sp = Geo()
        turns, sl = 18, 2.2 * I
        n = turns * 8
        u = Vector((sx, 0, 0)).cross(a).normalized()
        base = hinge + a * (0.6 * I) + Vector((sx * 0.33 * I, 0, 0))
        for k in range(n):
            t0 = k / n
            p = base + a * (sl * t0)
            sp.extend(box(p + u * 0.06 * I * math.sin(t0 * turns * 2 * math.pi) * 0.5, (0.07 * I, 0.07 * I, 0.07 * I)))
        leg = obj('leg', lg, 'anodized_black', bevel=0.0012, segs=2)
        spring = obj('spring', sp, 'steel_dark', smooth=False)
        leg_part = part('Leg_' + side, [leg, spring], pivot=tuple(hinge), parent=swivel)
        # extension (notched inner leg + foot), slides along the leg axis
        e0 = hinge + a * (3.2 * I)
        ex = Geo()
        ex.extend(lathe([(0, 0), (0, 0.19 * I), (3.8 * I, 0.19 * I), (3.8 * I, 0)], center=e0, axis=a, segs=24,
                        rmod=_notched(0.5 * I, 0.0012, 1.0 * I)))
        ext = obj('ext', ex, 'stainless', bevel=0.0003)
        foot = obj('foot', lathe([(0, 0), (0, 0.30 * I), (0.7 * I, 0.38 * I), (0.95 * I, 0.25 * I), (0.95 * I, 0)],
                                 center=e0 + a * (3.6 * I), axis=a, segs=28), 'rubber_black', bevel=0.0008)
        part('LegExt_' + side, [ext, foot], pivot=tuple(e0), parent=leg_part)
    empty('Socket_Top', (0, 0, 0), parent=R)
    return R


def build_rear_bag():
    """Squeeze bag. Origin = bottom centre on the ground; Socket_StockRest is the channel floor."""
    R = root('RearBag_Squeeze')
    I = IN
    prof = [(-3.0, 0), (3.0, 0), (3.15, 1.6), (3.0, 3.4), (2.6, 5.0), (1.6, 5.4), (1.05, 4.6), (0.75, 3.6),
            (-0.75, 3.6), (-1.05, 4.6), (-1.6, 5.4), (-2.6, 5.0), (-3.0, 3.4), (-3.15, 1.6)]
    g = Geo()
    zs = [-3.5, -3.0, -1.5, 0.0, 1.5, 3.0, 3.5]
    rings = []
    for z in zs:
        s = 0.9 if abs(z) > 3.2 else 1.0
        ring = [g.add_v((x * s * I, y * (0.97 if abs(z) > 3.2 else 1.0) * I, z * I)) for x, y in prof]
        rings.append(ring)
    n = len(prof)
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            g.f.append([r0[i], r0[j], r1[j], r1[i]])
    g.f.append(list(reversed(rings[0])))
    g.f.append(list(rings[-1]))
    bag = obj('bag', g, 'cordura_coyote', smooth=True)
    ss = bag.modifiers.new('ss', 'SUBSURF')
    ss.levels = ss.render_levels = 2
    tex = bpy.data.textures.new('wrinkle', 'CLOUDS')
    tex.noise_scale = 0.05
    dm = bag.modifiers.new('wr', 'DISPLACE')
    dm.texture = tex
    dm.strength = 0.004
    # carry strap on the rear face
    strap = obj('strap', prism([(-0.5 * I, 3.6 * I), (0.5 * I, 3.6 * I), (0.5 * I, 1.2 * I), (-0.5 * I, 1.2 * I)], 'xy',
                               -3.75 * I, -3.45 * I), 'cordura_black', bevel=0.001)
    part('RearBag', [bag, strap], parent=R, sharp_deg=60)
    empty('Socket_StockRest', (0, 3.6 * I, 0), parent=R)
    return R


def build_tripod(height_ext=(0.38, 0.34), splay_deg=22.0):
    """Carbon tripod + ball head + Arca clamp. Origin on the ground under the apex. Leg_1 points downrange."""
    R = root('Tripod_Carbon')
    sec_len = (0.48, 0.46, 0.44)
    rads = (0.018, 0.016, 0.014)
    s = math.radians(splay_deg)
    L = sec_len[0] + height_ext[0] + height_ext[1] + 0.03
    apex_y = L * math.cos(s) + 0.02
    hr = 0.036
    ap = Geo()
    ap.extend(cyl(0.045, apex_y - 0.005, apex_y + 0.03, axis='y', segs=48))
    for i in range(3):
        phi = math.radians(120 * i)
        d = Vector((math.sin(phi), 0, math.cos(phi)))
        ap.extend(box(Vector((0, apex_y - 0.005, 0)) + d * hr, (0.03, 0.03, 0.03)))
        rot_about(ap, (0, 0, 0), (0, 1, 0), 0)
    apex = part('Apex', [obj('apex', ap, 'anodized_black', bevel=0.0015)], parent=R)
    for i in range(3):
        phi = math.radians(120 * i)
        d = Vector((math.sin(phi), 0, math.cos(phi)))
        a = (Vector((0, -math.cos(s), 0)) + d * math.sin(s)).normalized()
        h = Vector((0, apex_y - 0.005, 0)) + d * (hr + 0.012)
        up = obj('upper', tube(rads[0], rads[0] - 0.002, 0, sec_len[0], center=h, axis=a, segs=32), 'carbon_fiber')
        lock = obj('lock', lathe([(sec_len[0] - 0.045, 0), (sec_len[0] - 0.045, rads[0] + 0.004),
                                  (sec_len[0], rads[0] + 0.004), (sec_len[0], 0)], center=h, axis=a, segs=32,
                                 rmod=ridges(24, 0.0006)), 'rubber_black', bevel=0.0008)
        knuckle = obj('knuckle', box(h + a * 0.01, (0.03, 0.035, 0.03)), 'anodized_black', bevel=0.002)
        leg = part(f'Leg_{i + 1}', [up, lock, knuckle], pivot=tuple(h), parent=apex)
        p1 = h + a * (sec_len[0] - 0.05)
        mid = obj('mid', tube(rads[1], rads[1] - 0.002, 0, height_ext[0] + 0.05, center=p1, axis=a, segs=32), 'carbon_fiber')
        lock2 = obj('lock2', lathe([(height_ext[0] + 0.005, 0), (height_ext[0] + 0.005, rads[1] + 0.004),
                                    (height_ext[0] + 0.05, rads[1] + 0.004), (height_ext[0] + 0.05, 0)], center=p1, axis=a,
                                   segs=32, rmod=ridges(24, 0.0006)), 'rubber_black', bevel=0.0008)
        midp = part(f'Leg_{i + 1}_Mid', [mid, lock2], pivot=tuple(p1), parent=leg)
        p2 = p1 + a * height_ext[0]
        low = obj('low', tube(rads[2], rads[2] - 0.002, 0, height_ext[1] + 0.05, center=p2, axis=a, segs=32), 'carbon_fiber')
        foot = obj('foot', lathe([(0, 0), (0, rads[2] + 0.004), (0.03, rads[2] + 0.002), (0.045, 0.008), (0.05, 0)],
                                 center=p2 + a * (height_ext[1] + 0.05), axis=a, segs=24), 'rubber_black', bevel=0.001)
        part(f'Leg_{i + 1}_Low', [low, foot], pivot=tuple(p2), parent=midp)
    # ball head: pan base (rotates about Y), ball + stem + clamp tilt as one
    top = apex_y + 0.03
    pan = obj('pan', lathe([(0, 0), (0, 0.032), (0.012, 0.034), (0.045, 0.030), (0.06, 0.022), (0.06, 0)],
                           center=(0, top, 0), axis='y', segs=48), 'anodized_black', bevel=0.0008)
    panp = part('Head_Pan', [pan], pivot=(0, top, 0), parent=apex)
    bc = top + 0.075
    ball = obj('ball', lathe([(-0.025, 0)] + [(0.025 * -math.cos(math.pi * k / 12), 0.025 * math.sin(math.pi * k / 12)) for k in range(1, 12)] + [(0.025, 0)],
                             center=(0, bc, 0), axis='y', segs=32), 'stainless')
    stem = obj('stem', cyl(0.011, 0.0, 0.045, center=(0, bc, 0), axis='y', segs=24), 'anodized_black')
    # Arca clamp: 60 mm jaws, knob on the right
    cy = bc + 0.045
    jaws = prism([(-0.035, cy), (0.035, cy), (0.035, cy + 0.012), (0.03, cy + 0.020), (0.02, cy + 0.022), (0.023, cy + 0.016),
                  (-0.023, cy + 0.016), (-0.02, cy + 0.022), (-0.03, cy + 0.020), (-0.035, cy + 0.012)], 'xy', -0.03, 0.03)
    jw = obj('jaws', jaws, 'anodized_black', bevel=0.0008)
    kn = obj('knob', lathe([(0, 0), (0, 0.012), (0.024, 0.013), (0.026, 0)], center=(0.035, cy + 0.008, 0), axis='x', segs=28,
                           rmod=ridges(12, 0.0012)), 'anodized_black', bevel=0.0006)
    part('Head_Tilt', [ball, stem, jw, kn], pivot=(0, bc, 0), parent=panp)
    empty('Socket_Clamp', (0, cy + 0.016, 0), parent=R)
    return R
