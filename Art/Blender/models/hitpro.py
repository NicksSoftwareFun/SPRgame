"""Seekins Precision Havak HIT Pro: 24 in M24-contour barrel, aluminium chassis with full-length Arca rail,
M-LOK forend, folding stock, AI-pattern 10 rd magazine, 20 MOA action rail.
OAL 43.5 in, folded 34.5 in (manufacturer)."""
import math
from sprkit import *

FDE = 'anodized_fde'


def S(pts):
    return [(a * IN, b * IN) for a, b in pts]


def build():
    R = root('HIT_PRO')

    # ------------------------------------------------------------------ action + barrel (one static part)
    a_rear, a_front = -7.6, 1.35
    act = obj('action', lathe(S([(a_rear, 0), (a_rear, 0.62), (a_rear + 0.08, 0.68), (a_front - 0.08, 0.68),
                                 (a_front, 0.62), (a_front, 0)]), segs=48,
                              rmod=lambda th, t, r: min(r, 0.60 * IN / max(1e-6, abs(math.cos(th)))) if r > 0.6 * IN else r),
              'nitride_black', bevel=0.0008)
    # ejection port + loading port (right side, from the top)
    port = box((0.55 * IN, 0.40 * IN, -1.75 * IN), (0.6 * IN, 0.75 * IN, 3.1 * IN))
    cut(act, cutter(port))
    ap = [act]
    # 20 MOA picatinny: base on the action flat, tilted nose-down
    rail = picatinny(-7.3 * IN, 2.9 * IN, 0, 0.60 * IN, name='rail20')
    ang = math.degrees(20 / 60 * math.pi / 180) * 1.0
    rail.rotation_euler.x = 0  # tilt applied in Blender space below
    rail.data.transform(Matrix.Translation(-to_b((0, 0.60 * IN, 2.9 * IN))))
    rail.data.transform(Matrix.Rotation(math.radians(-ang), 4, 'X'))
    rail.data.transform(Matrix.Translation(to_b((0, 0.60 * IN, 2.9 * IN))))
    ap.append(rail)
    # rail screws
    scr = Geo()
    for zz in (-6.2, -3.9, 0.4, 1.0):
        scr.extend(cyl(0.11 * IN, 0.95 * IN, 0.99 * IN, center=(0, 0, zz * IN), axis='y', segs=12))
    # barrel: M24 contour, 24 in from the bolt face, 5/8-24 thread protector
    prof = [(a_front - 0.2, 0), (a_front - 0.2, 0.62), (a_front + 0.35, 0.62), (a_front + 0.38, 0.60), (4.5, 0.60),
            (23.97, 0.455), (24.0, 0.43), (24.0, 0)]
    ap.append(obj('barrel', lathe(S(prof), segs=56), 'nitride_black', bevel=0.0005))
    ap.append(obj('tprot', lathe(S([(24.0, 0), (24.0, 0.42), (24.55, 0.42), (24.6, 0.38), (24.6, 0)]), segs=48,
                                 rmod=ridges(36, 0.0005)), 'steel_dark', bevel=0.0004))
    action = part('Action', ap, parent=R)

    # ------------------------------------------------------------------ bolt (rotates about the bore axis, then slides back)
    bg = Geo()
    bg.extend(lathe(S([(-7.5, 0), (-7.5, 0.35), (0.0, 0.35), (0.0, 0)]), segs=32,
                    rmod=lambda th, t, r: r - (0.0012 if int(th / (2 * math.pi) * 3) % 3 == 0 else 0)))
    bolt_body = obj('boltbody', bg, 'stainless', bevel=0.0004)
    shroud = obj('shroud', lathe(S([(-8.55, 0), (-8.55, 0.30), (-8.4, 0.44), (-7.55, 0.44), (-7.55, 0)]), segs=40),
                 'nitride_black', bevel=0.0008)
    # handle: swept back and down to the right, tactical knob
    h0 = Vector((0.30 * IN, 0.0, -6.55 * IN))
    h1 = Vector((1.85 * IN, -0.55 * IN, -7.05 * IN))
    d = (h1 - h0)
    arm = obj('arm', lathe(S([(0, 0), (0, 0.17), (d.length / IN, 0.15), (d.length / IN, 0)]), center=h0, axis=d, segs=20),
              'stainless', bevel=0.0004)
    kd = Vector((0.55, -0.45, -0.25)).normalized()
    knob = obj('knob', lathe(S([(0, 0), (0, 0.30), (0.05, 0.45), (0.95, 0.45), (1.0, 0.38), (1.0, 0)]),
                             center=h1 - kd * 0.12 * IN, axis=kd, segs=32, rmod=ridges(16, 0.0009, 0.8)),
               'anodized_black', bevel=0.0006)
    bolt = part('Bolt', [bolt_body, shroud, arm, knob], pivot=(0, 0, 0), parent=action)

    # ------------------------------------------------------------------ chassis (centre section + forend)
    mw0, mw1 = -4.55, -0.85            # magwell rear / front
    cen = prism(S([(1.45, -0.05), (-9.0, -0.05), (-9.0, -1.30), (mw0 - 0.1, -1.30), (mw0 - 0.1, -2.15), (mw0, -2.40),
                   (mw1 + 0.2, -2.40), (mw1 + 0.45, -2.0), (0.4, -1.95), (1.45, -1.35)]), 'zy', -0.92 * IN, 0.92 * IN)
    chs = obj('center', cen, FDE, bevel=0.0018, segs=2)
    # action inlet and magazine well
    cut(chs, cutter(lathe(S([(-7.7, 0), (-7.7, 0.70), (1.5, 0.70), (1.5, 0)]), segs=40)),
        cutter(box((0, -1.6 * IN, (mw0 + mw1) / 2 * IN), (1.0 * IN, 2.4 * IN, (mw1 - mw0 - 0.2) * IN))))
    cp = [chs]
    # forend: octagonal tube with M-LOK on the sides and lower 45s
    f0, f1 = 1.45, 14.6
    w, top, bot, ch = 1.0, 0.70, -1.35, 0.38
    sec = S([(w, top - ch), (w - ch, top), (-w + ch, top), (-w, top - ch), (-w, bot + ch), (-w + ch, bot), (w - ch, bot), (w, bot + ch)])
    fe = obj('forend', prism(sec, 'xy', f0 * IN, f1 * IN), FDE, bevel=0.0015)
    sl = Geo()
    sl.extend(mlok_cutters((f0 + 0.5) * IN, (f1 - 0.2) * IN, -0.33 * IN, w * IN))
    sl.extend(mirror_x(mlok_cutters((f0 + 0.5) * IN, (f1 - 0.2) * IN, -0.33 * IN, w * IN)))
    g = mlok_cutters((f0 + 1.5) * IN, (f1 - 1.2) * IN, 0, 0)
    rot_about(g, (0, 0, 0), (0, 0, 1), -45)
    move(g, ((w - ch / 2) * IN, (bot + ch / 2) * IN, 0))
    sl.extend(g)
    sl.extend(mirror_x(Geo().extend(g)))
    # top lightening windows
    for k in range(5):
        zc = f0 + 2.2 + k * 2.3
        sl.extend(prism(S([(zc - 0.8, -0.35), (zc + 0.8, -0.35), (zc + 0.8, 0.35), (zc - 0.8, 0.35)]), 'xz',
                        top * IN - 0.01, top * IN + 0.01))
    sl.extend(lathe(S([(f0 - 0.1, 0), (f0 - 0.1, 0.80), (f1 + 0.1, 0.80), (f1 + 0.1, 0)]), segs=40))
    cut(fe, cutter(sl))
    cp.append(fe)
    cp.append(arca_rail(1.0 * IN, 14.4 * IN, bot * IN))
    # barricade stop under the front of the magwell
    cp.append(obj('bstop', prism(S([(0.3, -1.95), (1.1, -1.35), (1.1, -2.35), (0.6, -2.5)]), 'zy', -0.55 * IN, 0.55 * IN),
                  'anodized_black', bevel=0.0015))
    # trigger guard
    tg = prism(S([(mw0 - 0.1, -1.30), (mw0 - 0.1, -2.35), (-7.9, -2.35), (-8.6, -1.30), (-8.25, -1.30), (-7.75, -2.12),
                  (mw0 - 0.35, -2.12), (mw0 - 0.35, -1.30)]), 'zy', -0.25 * IN, 0.25 * IN)
    cp.append(obj('tguard', tg, FDE, bevel=0.0015))
    # hinge block (right-folding)
    cp.append(obj('hinge', box((0, -0.45 * IN, -9.45 * IN), (1.84 * IN, 1.7 * IN, 0.9 * IN)), 'anodized_black', bevel=0.002))
    cp.append(obj('hpin', cyl(0.2 * IN, -1.25 * IN, 0.45 * IN, center=(0.95 * IN, 0, -9.9 * IN), axis='y', segs=24),
                  'steel_dark', bevel=0.0004))
    # grip (more vertical than an AR grip)
    grip = prism(S([(-7.4, -1.30), (-8.95, -1.30), (-9.45, -2.2), (-10.1, -5.25), (-9.9, -5.6), (-8.85, -5.55),
                    (-8.7, -4.5), (-8.45, -4.05), (-8.3, -3.2), (-7.85, -2.25)]), 'zy', -0.55 * IN, 0.55 * IN)
    cp.append(obj('grip', grip, 'polymer_black', bevel=0.0075, segs=4, angle=30))
    chassis = part('Chassis', cp, parent=R)

    trig = prism(S([(-5.55, -1.20), (-5.75, -1.20), (-5.85, -1.6), (-6.0, -1.95), (-5.85, -2.0), (-5.65, -1.6)]),
                 'zy', -0.09 * IN, 0.09 * IN)
    part('Trigger', [obj('trig', trig, 'steel_dark', bevel=0.0006)], pivot=(0, -0.95 * IN, -5.7 * IN), parent=chassis)
    ml = prism(S([(mw1 + 0.25, -2.0), (mw1 + 0.55, -2.0), (mw1 + 0.6, -2.55), (mw1 + 0.3, -2.6)]), 'zy', -0.3 * IN, 0.3 * IN)
    part('MagRelease', [obj('ml', ml, 'anodized_black', bevel=0.0008)], pivot=(0, -2.0 * IN, (mw1 + 0.4) * IN), parent=chassis)

    # ------------------------------------------------------------------ AI-pattern magazine (straight steel box)
    mz0, mz1, mt = mw0 + 0.15, mw1 - 0.15, -0.45
    body = prism(S([(mz0, mt), (mz1 - 0.6, mt), (mz1, mt - 0.35), (mz1, mt - 3.55), (mz0, mt - 3.55)]), 'zy',
                 -0.47 * IN, 0.47 * IN)
    mg = obj('mag', body, 'parkerized', bevel=0.0008)
    fp = obj('floor', box((0, (mt - 3.62) * IN, (mz0 + mz1) / 2 * IN), (1.02 * IN, 0.16 * IN, (mz1 - mz0 + 0.12) * IN)),
             'polymer_black', bevel=0.0012)
    part('Magazine', [mg, fp], pivot=(0, mt * IN, (mz0 + mz1) / 2 * IN), parent=chassis)

    # ------------------------------------------------------------------ folding stock: hinge on the right
    zh, zb = -9.9, -18.3
    outer = S([(zh, 0.40), (zb, 0.40), (zb, -4.6), (zb + 2.8, -4.6), (zb + 5.2, -3.0), (zh, -1.25)])
    st = obj('stock', prism(outer, 'zy', -0.70 * IN, 0.70 * IN), FDE, bevel=0.002, segs=2)
    cut(st, cutter(prism(S([(zh - 1.0, -0.25), (zb + 1.0, -0.25), (zb + 1.0, -3.7), (zb + 2.6, -3.7), (zb + 5.0, -2.3),
                            (zh - 1.3, -1.1)]), 'zy', -1 * IN, 1 * IN)))
    sp = [st]
    # bag rider wedge under the stock
    sp.append(obj('rider', prism(S([(zb + 0.2, -4.6), (zb + 2.7, -4.6), (zb + 2.4, -4.95), (zb + 0.2, -4.95)]), 'zy',
                                 -0.55 * IN, 0.55 * IN), 'anodized_black', bevel=0.0015))
    # LOP / cheek adjustment knobs
    kn = Geo()
    kn.extend(cyl(0.38 * IN, 0.70 * IN, 0.95 * IN, center=(0, 0.1 * IN, (zb + 2.5) * IN), axis='x', segs=24, rmod=ridges(18, 0.0006)))
    kn.extend(cyl(0.38 * IN, 0.70 * IN, 0.95 * IN, center=(0, -2.0 * IN, (zb + 0.5) * IN), axis='x', segs=24, rmod=ridges(18, 0.0006)))
    sp.append(obj('knobs', kn, 'anodized_black', bevel=0.0005))
    stock = part('Stock', sp, pivot=(0.95 * IN, 0, zh * IN), parent=chassis)
    ck = prism(S([(zh - 1.6, 0.40), (zb + 0.6, 0.40), (zb + 0.6, 1.10), (zb + 1.4, 1.25), (zh - 2.6, 1.25), (zh - 1.8, 0.85)]),
               'zy', -0.72 * IN, 0.72 * IN)
    part('CheekRiser', [obj('cheek', ck, FDE, bevel=0.004, segs=3)], pivot=(0, 0.40 * IN, (zb + 4) * IN), parent=stock)
    bp = prism(S([(zb, 1.05), (zb - 0.7, 1.0), (zb - 0.78, -1.8), (zb - 0.7, -4.75), (zb, -4.8)]), 'zy', -0.8 * IN, 0.8 * IN)
    part('ButtPad', [obj('butt', bp, 'rubber_black', bevel=0.005, segs=3)], pivot=(0, -1.8 * IN, zb * IN), parent=stock)

    socks = dict(OpticRail=(0, 0.98, -2.6), Muzzle=(0, 0, 24.6), SuppressorMount=(0, 0, 24.0),
                 BipodMount=(0, -1.35, 12.0), Shoulder=(0, -1.8, -19.08), Grip=(0, -3.6, -9.0), Cheek=(0, 1.25, -14.5),
                 EjectionPort=(0.6, 0.3, -1.5), RearBag=(0, -4.95, -16.9), MagWell=(0, -2.4, -2.7),
                 BoltHandle=(1.85, -0.55, -7.05))
    for nm, p in socks.items():
        empty('Socket_' + nm, (p[0] * IN, p[1] * IN, p[2] * IN), parent=R)
    return R
