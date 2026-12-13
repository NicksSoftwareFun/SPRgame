"""Riflescopes and one-piece cantilever mounts.

Scope space: origin on the optical axis directly under the elevation turret, +Z toward the objective,
+Y up, +X right (windage turret side). Millimetres in the tables.
Mount space: origin at the centre of the clamp base on the rail top; Socket_ScopeAxis is the ring centre.
"""
import math
from sprkit import *

M = MM


def _ridged(n, depth):
    return ridges(n, depth * M, 0.6)


def build_scope(c):
    R = root(c['name'])
    tr = c['tube'] / 2
    zr = -(c['eyepiece'] + c['rear_tube'] + c['housing'] / 2)       # rear end
    zf = c['housing'] / 2 + c['front_tube'] + c['transition'] + c['bell']
    hh = c['housing'] / 2
    er = c['eye_od'] / 2
    orr = c['obj_od'] / 2
    ep = c['eyepiece']
    # ---------------------------------------------------------------- body profile (static)
    prof = [(zr + 14, 0), (zr + 14, er - 1.0), (zr + ep * 0.42, er - 0.5),            # under the diopter ring
            (zr + ep * 0.47, tr + 7.5), (zr + ep * 0.80, tr + 7.5),                      # under the power ring
            (zr + ep, tr + 1.0), (zr + ep + 6, tr), (hh + c['front_tube'], tr),
            (hh + c['front_tube'] + c['transition'], orr - 0.5), (zf - 2, orr), (zf, orr - 1.2), (zf, 0)]
    body = obj('body', lathe([(a * M, b * M) for a, b in prof], segs=64), 'anodized_black', bevel=0.0006)
    # objective recess
    cut(body, cutter(cyl((orr - 3.5) * M, (zf - 7) * M, (zf + 1) * M, segs=64)))
    bp = [body]
    bp.append(obj('obj_lens', cyl((orr - 3.4) * M, (zf - 7.2) * M, (zf - 6.6) * M, segs=64), 'lens'))
    # turret saddle
    sad = prism(rounded_rect((tr + 7) * 2 * M, (tr * 2 + 10) * M, 6 * M, 4), 'xy', -hh * M, hh * M)
    move(sad, (0, 3 * M, 0))
    bp.append(obj('saddle', sad, 'anodized_black', bevel=0.0015, segs=3))
    top = tr + 8
    # turret collars (static) and index lines
    bp.append(obj('el_collar', cyl((c['el_d'] / 2 - 1.5) * M, top * M, (top + 4) * M, axis='y', segs=48), 'anodized_black', bevel=0.0005))
    bp.append(obj('wn_collar', cyl((c['wn_d'] / 2 - 1.5) * M, (tr + 7) * M, (tr + 11) * M, axis='x', segs=48), 'anodized_black', bevel=0.0005))
    bp.append(obj('px_collar', cyl((c['px_d'] / 2 - 2) * M, -(tr + 11) * M, -(tr + 7) * M, axis='x', segs=48), 'anodized_black', bevel=0.0005))
    bp.append(obj('el_index', box((0, (top + 2) * M, -(c['el_d'] / 2 - 1.2) * M), (1.0 * M, 4.2 * M, 0.6 * M)), 'paint_white'))
    # rear lens (inside the diopter ring) is owned by the diopter part; add the turret reference sockets
    body_part = part('Body', bp, parent=R)

    # ---------------------------------------------------------------- moving parts
    eh = c['el_h']
    el = Geo()
    el.extend(lathe([(0, 0), (0, c['el_d'] / 2 * M), ((eh - 3) * M, c['el_d'] / 2 * M), (eh * M, (c['el_d'] / 2 - 2.5) * M), (eh * M, 0)],
                    center=(0, (top + 4) * M, 0), axis='y', segs=64, rmod=_ridged(c.get('el_ridges', 36), 0.7)))
    elo = obj('el', el, 'anodized_black', bevel=0.0005)
    dots = Geo()
    for k in range(10):   # numbered-mark stand-ins around the skirt (every 1 mil)
        a = 2 * math.pi * k / 10
        rr = c['el_d'] / 2 * M
        dots.extend(box((rr * math.sin(a), (top + 6) * M, -rr * math.cos(a)), (0.6 * M, 2.5 * M, 0.6 * M)))
    elm = obj('el_marks', dots, 'paint_white')
    part('Turret_Elevation', [elo, elm], pivot=(0, top * M, 0), parent=body_part)

    wh = c['wn_h']
    wn = lathe([(0, 0), (0, c['wn_d'] / 2 * M), ((wh - 3) * M, c['wn_d'] / 2 * M), (wh * M, (c['wn_d'] / 2 - 2.5) * M), (wh * M, 0)],
               center=((tr + 11) * M, 0, 0), axis='x', segs=56, rmod=_ridged(c.get('wn_ridges', 30), 0.7))
    part('Turret_Windage', [obj('wn', wn, 'anodized_black', bevel=0.0005)], pivot=((tr + 7) * M, 0, 0), parent=body_part)

    ph = c['px_h']
    px = Geo()
    px.extend(lathe([(0, 0), (0, c['px_d'] / 2 * M), ((ph - 3) * M, c['px_d'] / 2 * M), (ph * M, (c['px_d'] / 2 - 3) * M), (ph * M, 0)],
                    center=(-(tr + 11) * M, 0, 0), axis=V(-1, 0, 0), segs=64, rmod=_ridged(c.get('px_ridges', 40), 0.6)))
    if c.get('illum'):
        px.extend(cyl(9 * M, 0, 5 * M, center=(-(tr + 11 + ph) * M, 0, 0), axis=V(-1, 0, 0), segs=32))
    part('Knob_Parallax', [obj('px', px, 'anodized_black', bevel=0.0005)], pivot=(-(tr + 7) * M, 0, 0), parent=body_part)

    # power (magnification) ring with throw lever
    z0, z1 = zr + ep * 0.47, zr + ep * 0.80
    pr = Geo()
    pr.extend(lathe([(z0 * M, (tr + 7.4) * M), (z0 * M, (tr + 10) * M), (z1 * M, (tr + 10) * M), (z1 * M, (tr + 7.4) * M)],
                    segs=64, rmod=_ridged(48, 0.6)))
    pr2 = obj('pr', pr, 'anodized_black', bevel=0.0004)
    lever = box((0, (tr + 15) * M, (z0 + z1) / 2 * M), (5 * M, 10 * M, 10 * M))
    rot_about(lever, (0, 0, 0), (0, 0, 1), -35)
    lv = obj('lever', lever, 'anodized_black', bevel=0.001)
    part('Ring_Magnification', [pr2, lv], pivot=(0, 0, (z0 + z1) / 2 * M), parent=body_part)

    # diopter (focus) ring at the very rear, carries the ocular lens
    dz0, dz1 = zr, zr + ep * 0.40
    dg = Geo()
    dg.extend(lathe([(dz0 * M, (er - 4) * M), (dz0 * M, (er - 0.6) * M), ((dz0 + 1.5) * M, er * M), (dz1 * M, er * M),
                     (dz1 * M, (er - 1.5) * M), ((dz0 + 4) * M, (er - 4) * M)], segs=64, rmod=_ridged(60, 0.4)))
    dio = obj('dio', tube(er * M, (er - 4) * M, dz0 * M, dz1 * M, segs=64), 'anodized_black', bevel=0.0004)
    ol = obj('oc_lens', cyl((er - 3.8) * M, (dz0 + 3.5) * M, (dz0 + 4.0) * M, segs=64), 'lens')
    plug = obj('oc_back', cyl((er - 3.9) * M, (dz0 + 4.0) * M, (dz1 - 0.5) * M, segs=48), 'anodized_black')
    part('Ring_Diopter', [dio, ol, plug], pivot=(0, 0, dz0 * M), parent=body_part)

    for nm, p in dict(MountCenter=(0, 0, 0), Eyepiece=(0, 0, zr + 3.5), Objective=(0, 0, zf - 7)).items():
        empty('Socket_' + nm, tuple(v * M for v in p), parent=R)
    return R


def build_mount(c):
    """One-piece cantilever mount. c: name, tube (mm), height (in, rail top to axis), spacing (mm)."""
    R = root(c['name'])
    H = c['height'] * IN
    tr = c['tube'] / 2 * M
    sp = c['spacing'] * M / 2
    L = c.get('base_len', 3.6 * IN)
    ring_w = 15 * M
    wall = 4.5 * M
    pieces = []
    # rail clamp base: sits on the rail top, wraps the dovetail
    base = prism([(-0.55 * IN, -0.20 * IN), (0.55 * IN, -0.20 * IN), (0.55 * IN, 0.22 * IN), (-0.55 * IN, 0.22 * IN)],
                 'xy', -L / 2, L / 2)
    pieces.append(obj('base', base, 'anodized_black', bevel=0.0012, segs=2))
    for zc in (-sp, sp):
        # stalk from base to ring
        st = prism([(-0.40 * IN, 0.2 * IN), (0.40 * IN, 0.2 * IN), (0.42 * IN, H - tr * 0.6), (-0.42 * IN, H - tr * 0.6)],
                   'xy', zc - ring_w / 2, zc + ring_w / 2)
        pieces.append(obj('stalk', st, 'anodized_black', bevel=0.0012, segs=2))
        ring = tube(tr + wall, tr, zc - ring_w / 2, zc + ring_w / 2, center=(0, H, 0), segs=56)
        pieces.append(obj('ring', ring, 'anodized_black', bevel=0.0008, segs=2))
        # cap screws (4 per ring, two each side)
        sc = Geo()
        for sx in (-1, 1):
            for dz in (-3.8, 3.8):
                sc.extend(cyl(2.6 * M, 0, 3.0 * M, center=(sx * (tr + wall - 0.5 * M), H, zc + dz * M), axis=V(sx, 0, 0), segs=12))
        pieces.append(obj('screws', sc, 'steel_dark'))
    # cross-bolt nuts on the right side of the clamp
    nuts = Geo()
    for zc in (-0.9 * IN, 0.9 * IN):
        nuts.extend(lathe([(0, 0), (0, 0.24 * IN), (0.18 * IN, 0.24 * IN), (0.18 * IN, 0)], center=(0.55 * IN, 0, zc), axis='x', segs=6))
    pieces.append(obj('nuts', nuts, 'steel_dark', bevel=0.0004, segs=1))
    part('Mount', pieces, parent=R)
    empty('Socket_ScopeAxis', (0, H, 0), parent=R)
    return R


SCOPES = {
    # name: tube, eyepiece, rear_tube, housing, front_tube, transition, bell, eye_od, obj_od, turret sizes (mm)
    'ATACR_7-35x56': dict(name='ATACR_7-35x56', tube=34, eyepiece=85, rear_tube=70, housing=56, front_tube=90,
                          transition=30, bell=75, eye_od=46, obj_od=66, el_d=38, el_h=26, wn_d=36, wn_h=20,
                          px_d=44, px_h=18, illum=True),
    'NX8_2.5-20x50': dict(name='NX8_2.5-20x50', tube=34, eyepiece=75, rear_tube=55, housing=52, front_tube=70,
                          transition=25, bell=56, eye_od=44, obj_od=58, el_d=33, el_h=20, wn_d=33, wn_h=16,
                          px_d=38, px_h=15, illum=True),
    'Mark4_3.5-10x40': dict(name='Mark4_3.5-10x40', tube=30, eyepiece=80, rear_tube=55, housing=50, front_tube=75,
                            transition=30, bell=43, eye_od=41, obj_od=48, el_d=31, el_h=27, wn_d=31, wn_h=24,
                            px_d=32, px_h=14, el_ridges=24, wn_ridges=24),
}

MOUNTS = {
    'Mount_30mm_1.50in': dict(name='Mount_30mm_1.50in', tube=30, height=1.50, spacing=104),
    'Mount_34mm_1.50in': dict(name='Mount_34mm_1.50in', tube=34, height=1.50, spacing=104),
    'Mount_34mm_1.35in': dict(name='Mount_34mm_1.35in', tube=34, height=1.35, spacing=104),
}
