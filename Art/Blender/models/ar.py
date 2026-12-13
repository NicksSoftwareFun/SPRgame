"""
Parametric AR-pattern rifle (AR-15 for the Mk 12 SPR, AR-10 class for the LMT MRGG-A).

Rifle space: origin on the bore axis at the bolt face, +Z downrange, +Y up, +X right. Inches in the
tables below, converted to metres. Moving parts are separate objects with their origin on the pivot.
"""
import math
from sprkit import *


def S(pts, k=IN):
    return [(a * k, b * k) for a, b in pts]


def build_ar(c):
    """c: dict of dimensions (inches) and style flags. Returns the root empty."""
    R = root(c['name'])
    rail_top = c['rail_top']                  # bore centre to top of rail
    rail_base = rail_top - 0.37
    hw = c['upper_w'] / 2                      # upper half width
    s = c.get('s', 1.0)                        # AR-10 scale for lower parts

    # ------------------------------------------------------------------ upper receiver
    up_front, up_rear = c['upper_front'], c['upper_rear']
    upper = obj('upper', prism(S([(up_front, rail_base), (up_rear, rail_base), (up_rear, -0.30 * s),
                                  (up_rear + 0.2, -0.62 * s), (up_front - 0.15, -0.62 * s),
                                  (up_front, -0.50 * s)]), 'zy', -hw * IN, hw * IN),
                'anodized_black', bevel=0.0012, segs=2)
    # ejection port recess, right side
    port_z0, port_z1 = c['port'][0], c['port'][1]
    cut(upper, cutter(box((hw * IN, 0.05 * IN, (port_z0 + port_z1) / 2 * IN),
                          (0.22 * IN, 0.80 * IN * s, (port_z1 - port_z0) * IN))))
    pieces = [upper]
    # forward assist housing + plunger, right rear
    fa = Geo()
    fa.extend(box(((hw + 0.12) * IN, 0.28 * IN * s, (up_rear + 1.55) * IN), (0.30 * IN, 0.62 * IN * s, 1.5 * IN)))
    pieces.append(obj('fa_house', fa, 'anodized_black', bevel=0.002, segs=3))
    fab = lathe(S([(0, 0), (0, 0.24), (0.55, 0.24), (0.62, 0.20), (0.62, 0)]),
                center=((hw + 0.22) * IN, 0.30 * IN * s, (up_rear + 0.75) * IN), axis=V(0.25, 0.25, -1), segs=24)
    pieces.append(obj('fa_btn', fab, 'parkerized', bevel=0.0005))
    # brass deflector
    pieces.append(obj('deflector', prism(S([(port_z0 - 0.05, 0.05), (port_z0 - 0.75, 0.05), (port_z0 - 0.75, 0.62),
                                            (port_z0 - 0.25, 0.62)]), 'zy', hw * IN, (hw + 0.20) * IN),
                      'anodized_black', bevel=0.0015, segs=2))
    # barrel nut / receiver front ring (hidden mostly by the handguard)
    pieces.append(obj('nut', cyl(c['nut_r'] * IN, up_front * IN, (up_front + 0.8) * IN, segs=40), 'parkerized'))
    # top rail on the receiver
    pieces.append(picatinny(up_rear * IN + 0.002, up_front * IN, 0, rail_base * IN))
    if c.get('monolithic'):
        upper_part = None
    else:
        upper_part = part('UpperReceiver', pieces, parent=R)

    # ------------------------------------------------------------------ handguard
    hg0, hg1 = c['hg'][0], c['hg'][1]
    hgp = []
    half = rail_base       # top of the handguard body meets the rail base, centred on the bore
    if c['hg_style'] == 'quad':
        ch = 0.32
        sec = S([(half, half - ch), (half - ch, half), (-half + ch, half), (-half, half - ch),
                 (-half, -half + ch), (-half + ch, -half), (half - ch, -half), (half, -half + ch)])
        body = obj('hg', prism(sec, 'xy', hg0 * IN, hg1 * IN), 'anodized_black', bevel=0.001)
        cut(body, cutter(cyl(0.62 * IN, hg0 * IN - 0.01, hg1 * IN + 0.01, segs=40)))
        # cooling holes on the chamfers
        holes = Geo()
        for k in range(int((hg1 - hg0 - 1.0) / 0.8)):
            zc = hg0 + 0.9 + k * 0.8
            for ang in (45, 135, 225, 315):
                hc = cyl(0.13 * IN, 0.3 * IN, 1.3 * IN, axis='y', segs=16)
                move(hc, (0, 0, zc * IN))
                rot_about(hc, (0, 0, 0), (0, 0, 1), ang - 90)
                holes.extend(hc)
        cut(body, cutter(holes))
        hgp.append(body)
        for ang, up in ((0, (0, 1, 0)), (1, (1, 0, 0)), (2, (0, -1, 0)), (3, (-1, 0, 0))):
            hgp.append(picatinny(hg0 * IN + 0.003, hg1 * IN, up[0] * half * IN, up[1] * half * IN, up=up))
    else:  # M-LOK octagon (monolithic upper on the MRGG-A)
        w = c['hg_w'] / 2
        ch = 0.42
        sec = S([(w, half - ch), (w - ch, half), (-w + ch, half), (-w, half - ch),
                 (-w, -half - 0.15 + ch), (-w + ch, -half - 0.15), (w - ch, -half - 0.15), (w, -half - 0.15 + ch)])
        z0 = up_front if c.get('monolithic') else hg0
        body = obj('hg', prism(sec, 'xy', z0 * IN, hg1 * IN), 'anodized_black', bevel=0.0012)
        cut(body, cutter(cyl(0.68 * IN, z0 * IN + 0.02, hg1 * IN + 0.01, segs=40)))
        sl = Geo()
        sl.extend(mlok_cutters((hg0 + 0.4) * IN, (hg1 - 0.2) * IN, -0.15 * IN, w * IN))
        sl.extend(mirror_x(mlok_cutters((hg0 + 0.4) * IN, (hg1 - 0.2) * IN, -0.15 * IN, w * IN)))
        bot = mlok_cutters((hg0 + 0.4) * IN, (hg1 - 0.2) * IN, 0, (half + 0.15) * IN)
        rot_about(bot, (0, 0, 0), (0, 0, 1), -90)
        sl.extend(bot)
        mx, my = (w - ch / 2) * IN, (-half - 0.15 + ch / 2) * IN
        g = mlok_cutters((hg0 + 1.2) * IN, (hg1 - 1.0) * IN, 0, 0)
        rot_about(g, (0, 0, 0), (0, 0, 1), -45)
        move(g, (mx, my, 0))
        sl.extend(g)
        g = mlok_cutters((hg0 + 1.2) * IN, (hg1 - 1.0) * IN, 0, 0)
        rot_about(g, (0, 0, 0), (0, 0, 1), -45)
        move(g, (mx, my, 0))
        sl.extend(mirror_x(g))
        cut(body, cutter(sl))
        hgp.append(body)
        hgp.append(picatinny((up_rear if c.get('monolithic') else hg0) * IN + 0.002, hg1 * IN, 0, rail_base * IN))
    if c.get('monolithic'):
        upper_part = part('UpperReceiver', pieces + hgp, parent=R)
    else:
        part('Handguard', hgp, parent=R)

    # ------------------------------------------------------------------ barrel and muzzle device
    bl = c['barrel']
    prof = [(up_front - 1.2, 0), (up_front - 1.2, 0.50), (up_front + 0.2, 0.50), (up_front + 0.25, c['barrel_r0'])]
    prof += [(c['gas'], c['barrel_r0']), (c['gas'] + 0.01, c['barrel_r1']),
             (bl - c['thread_len'] - 0.02, c['barrel_r2']), (bl - c['thread_len'], 0.30), (bl, 0.29), (bl, 0)]
    barrel = obj('barrel', lathe(S(prof), segs=48), c['barrel_mat'], bevel=0.0006)
    bp = [barrel]
    # gas block (under handguard; visible on the LMT through the M-LOK slots)
    bp.append(obj('gasblock', box((0, 0.08 * IN, (c['gas'] - 0.4) * IN), (1.0 * IN, 1.15 * IN, 1.0 * IN)), 'parkerized', bevel=0.001))
    md0 = bl - c['thread_len']
    md1 = md0 + c['md_len']
    fh = obj('flashhider', lathe(S([(md0, 0), (md0, 0.38), (md0 + 0.15, c['md_r']), (md1 - 0.05, c['md_r']),
                                    (md1, c['md_r'] - 0.04), (md1, 0)]), segs=48), 'parkerized', bevel=0.0006)
    sl = Geo()
    for k in range(c.get('md_slots', 4)):
        g = box((0, 0, (md1 - 0.55) * IN), (0.12 * IN, 1.2 * IN, 1.15 * IN))
        rot_about(g, (0, 0, 0), (0, 0, 1), 45 + k * 180 / c.get('md_slots', 4))
        sl.extend(g)
    sl.extend(cyl(0.17 * IN, (md1 - 1.4) * IN, md1 * IN + 0.01, segs=24))
    cut(fh, cutter(sl))
    bp.append(fh)
    barrel_part = part('Barrel', bp, parent=upper_part if c.get('qc_barrel') else R)
    if c.get('qc_barrel'):
        # quick-change barrel retention bolts, right side of the receiver front
        qb = Geo()
        for zz in (up_front - 0.45, up_front - 0.95):
            qb.extend(lathe(S([(hw - 0.05, 0), (hw - 0.05, 0.17), (hw + 0.12, 0.17), (hw + 0.12, 0)]),
                            center=(0, -0.25 * IN, zz * IN), axis='x', segs=6))
        part('BarrelLockBolts', [obj('qcb', qb, 'steel_dark', bevel=0.0004, segs=1)], parent=upper_part)

    # ------------------------------------------------------------------ bolt carrier + charging handle + dust cover
    L = c['bcg_len']
    bc = obj('bcg', lathe(S([(-L, 0), (-L, 0.40), (-0.3, 0.40), (0.2, 0.30), (0.2, 0)]), segs=32),
             'nitride_black', bevel=0.0005)
    part('BoltCarrier', [bc], pivot=(0, 0, 0), parent=upper_part)

    ch_y = rail_base - 0.20
    chg = Geo()
    chg.extend(prism(S([(-0.30, up_rear - 0.62), (0.30, up_rear - 0.62), (0.30, up_rear - 0.05), (-0.30, up_rear - 0.05)]),
                     'xz', (ch_y - 0.12) * IN, (ch_y + 0.12) * IN))
    chg.extend(prism(S([(-0.95 * s, up_rear - 0.62), (0.95 * s, up_rear - 0.62), (0.80 * s, up_rear - 0.30),
                        (-0.80 * s, up_rear - 0.30)]), 'xz', (ch_y - 0.10) * IN, (ch_y + 0.10) * IN))
    part('ChargingHandle', [obj('ch', chg, 'anodized_black', bevel=0.0012, segs=2)],
         pivot=(0, ch_y * IN, up_rear * IN), parent=upper_part)

    dc = prism(S([(port_z0 + 0.05, -0.36 * s), (port_z1 - 0.05, -0.36 * s), (port_z1 - 0.05, 0.44 * s),
                  (port_z0 + 0.05, 0.44 * s)]), 'zy', hw * IN, (hw + 0.05) * IN)
    part('DustCover', [obj('dc', dc, 'parkerized', bevel=0.0005, segs=1)],
         pivot=(hw * IN, -0.36 * s * IN, 0), parent=upper_part)

    # ------------------------------------------------------------------ lower receiver
    lw = c['lower_w'] / 2
    mw0, mw1 = c['magwell'][0], c['magwell'][1]       # magwell rear z, front z
    mwb = c['magwell_bottom']
    low = [(up_front - 0.15, -0.62 * s), (up_rear, -0.62 * s), (up_rear, rail_base - 0.35),
           (up_rear - 0.75, rail_base - 0.35), (up_rear - 0.85, rail_base - 0.6), (up_rear - 0.85, -0.95 * s),
           (up_rear - 0.30, -1.45 * s), (up_rear + 0.6, -1.95 * s), (mw0 - 0.05, -1.95 * s),
           (mw0, mwb + 0.1), (mw1 + 0.05, mwb + 0.1), (mw1 + 0.1, -1.2 * s), (up_front - 0.15, -0.95 * s)]
    lower = obj('lower', prism(S(low), 'zy', -lw * IN, lw * IN), 'anodized_black', bevel=0.0012, segs=2)
    lp = [lower]
    # flared magwell
    lp.append(obj('magwell', prism(S([(mw0 - 0.1, mwb - 0.05), (mw1 + 0.15, mwb - 0.05), (mw1 + 0.1, mwb + 0.9),
                                      (mw0 - 0.05, mwb + 0.9)]), 'zy', -(lw + 0.09) * IN, (lw + 0.09) * IN),
                  'anodized_black', bevel=0.0015, segs=2))
    # takedown pin heads (both pins, right side)
    pins = Geo()
    for zz, yy in ((up_front - 0.35, -0.80 * s), (up_rear - 0.45, -0.25 * s)):
        pins.extend(cyl(0.16 * IN, 0, 0.06 * IN, center=(lw * IN, yy * IN, zz * IN), axis='x', segs=20))
    lp.append(obj('pins', pins, 'steel_dark', bevel=0.0003))
    # magazine catch button, right side, behind the magwell front
    lp.append(obj('magcatch', cyl(0.2 * IN, 0, 0.12 * IN, center=((lw + 0.09) * IN, -1.35 * s * IN, (mw0 + 0.25) * IN),
                                  axis='x', segs=20), 'parkerized', bevel=0.0004))
    # trigger guard and pistol grip keep human-hand sizes: offsets from the lower's floor yb
    yb = -1.95 * s
    tg_front, tg_rear = mw0 - 0.05, c['grip_front'] + 0.05
    tg = prism(S([(tg_front, yb), (tg_front, yb - 0.8), (tg_rear - 0.3, yb - 0.8), (tg_rear, yb - 0.4),
                  (tg_rear, yb), (tg_rear - 0.2, yb), (tg_rear - 0.2, yb - 0.35), (tg_rear - 0.42, yb - 0.65),
                  (tg_front + 0.15, yb - 0.65), (tg_front + 0.15, yb)]), 'zy', -0.22 * IN, 0.22 * IN)
    lp.append(obj('tguard', tg, 'polymer_black', bevel=0.0015, segs=2))
    g0 = c['grip_front']
    grip = prism(S([(g0, yb), (g0 - 1.45, yb), (g0 - 1.55, yb - 0.45), (g0 - 2.55, yb - 3.4),
                    (g0 - 2.40, yb - 3.7), (g0 - 1.45, yb - 3.6), (g0 - 1.10, yb - 2.65), (g0 - 0.85, yb - 2.3),
                    (g0 - 0.62, yb - 1.55), (g0 - 0.20, yb - 0.65)]), 'zy', -0.52 * IN, 0.52 * IN)
    lp.append(obj('grip', grip, c.get('grip_mat', 'polymer_black'), bevel=0.0075, segs=4, angle=30))
    # receiver extension (buffer tube) and castle nut
    te = c['tube_end']
    lp.append(obj('tube', lathe(S([(up_rear - 0.85, 0), (up_rear - 0.85, 0.62), (up_rear - 1.25, 0.62), (up_rear - 1.25, c['tube_r']),
                                   (te, c['tube_r']), (te, 0)]), segs=40, rmod=None), 'anodized_black', bevel=0.0008))
    lower_part = part('LowerReceiver', lp, parent=R)

    trig = prism(S([(mw0 - 0.6, yb + 0.1), (mw0 - 0.75, yb + 0.1), (mw0 - 0.80, yb - 0.25), (mw0 - 0.95, yb - 0.55),
                    (mw0 - 0.80, yb - 0.6), (mw0 - 0.65, yb - 0.3)]), 'zy', -0.08 * IN, 0.08 * IN)
    part('Trigger', [obj('trig', trig, 'steel_dark', bevel=0.0006)], pivot=(0, (yb + 0.4) * IN, (mw0 - 0.7) * IN), parent=lower_part)
    saf = Geo()
    saf.extend(cyl(0.22 * IN, 0, 0.05 * IN, center=(-lw * IN - 0.05 * IN, -1.25 * s * IN, (up_rear + 1.35) * IN), axis='x', segs=24))
    saf.extend(box((-(lw + 0.04) * IN, -1.25 * s * IN, (up_rear + 1.0) * IN), (0.06 * IN, 0.16 * IN, 0.75 * IN)))
    part('Safety', [obj('saf', saf, 'anodized_black', bevel=0.0004)],
         pivot=(-lw * IN, -1.25 * s * IN, (up_rear + 1.35) * IN), parent=lower_part)

    # ------------------------------------------------------------------ magazine (curved box loft)
    mz0, mz1 = mw0 + 0.12, mw1 - 0.05                     # mag body rear / front at the top
    mtop = c['mag_top']
    depth = mz1 - mz0
    mlen = c['mag_len']
    curve = c['mag_curve']                               # radius in inches, 0 = straight
    sections = []
    n = 14
    for k in range(n + 1):
        t = k / n
        dist = t * mlen
        if curve:
            ang = dist / curve
            cz = (mz0 + mz1) / 2 + curve * (1 - math.cos(ang))
            cy = mtop - curve * math.sin(ang)
        else:
            ang = 0
            cz, cy = (mz0 + mz1) / 2, mtop - dist
        widen = 0.04 if t > 0.92 else 0.0
        rr = rounded_rect(c['mag_w'] + widen * 2, depth + widen * 2, 0.12, 2)
        ring = []
        for a, b in rr:
            # a -> x, b -> along the fore-aft direction rotated by the curve angle
            ring.append(Vector((a * IN, (cy + b * math.sin(ang)) * IN, (cz + b * math.cos(ang)) * IN)))
        sections.append(ring)
    mg = loft(sections)
    mag_ob = obj('mag', mg, c.get('mag_mat', 'polymer_black'), bevel=0.0008, segs=1)
    part('Magazine', [mag_ob], pivot=(0, mtop * IN, (mz0 + mz1) / 2 * IN), parent=lower_part)

    # ------------------------------------------------------------------ stock
    c['stock'](R, c)

    # ------------------------------------------------------------------ sockets
    for nm, p in c['sockets'].items():
        empty('Socket_' + nm, (p[0] * IN, p[1] * IN, p[2] * IN), parent=R)
    return R


def prs_stock(R, c):
    """Fixed, adjustable precision stock (PRS-style) on a rifle-length receiver extension."""
    z0 = c['upper_rear'] - 1.3
    zb = c['butt_z']
    body = prism(S([(z0, 0.62), (zb + 0.9, 0.62), (zb + 0.9, -4.0), (zb + 1.6, -4.35), (zb + 3.2, -4.0),
                    (zb + 5.2, -2.6), (z0 - 1.5, -1.0), (z0, -0.75)]), 'zy', -0.65 * IN, 0.65 * IN)
    st = obj('stock', body, 'polymer_black', bevel=0.004, segs=3)
    cut(st, cutter(prism(S([(zb + 2.0, -1.0), (zb + 4.6, -1.0), (zb + 4.0, -2.4), (zb + 2.3, -3.1)]), 'zy', -1 * IN, 1 * IN)))
    knobs = Geo()
    knobs.extend(cyl(0.45 * IN, -0.85 * IN, 0.85 * IN, center=(0, -0.35 * IN, (zb + 1.6) * IN), axis='x', segs=32, rmod=ridges(24, 0.0008)))
    st2 = obj('knobs', knobs, 'polymer_black', bevel=0.0005)
    sp = part('Stock', [st, st2], parent=R)
    ck = prism(S([(z0 - 1.4, 0.62), (zb + 1.0, 0.62), (zb + 1.0, 1.35), (zb + 2.0, 1.48), (z0 - 2.4, 1.40), (z0 - 1.6, 1.0)]),
               'zy', -0.68 * IN, 0.68 * IN)
    part('CheekRiser', [obj('cheek', ck, 'polymer_black', bevel=0.006, segs=3)], pivot=(0, 0.62 * IN, (zb + 4) * IN), parent=sp)
    bp = prism(S([(zb + 0.9, 1.15), (zb, 1.05), (zb - 0.08, -1.5), (zb, -4.25), (zb + 0.9, -4.35)]), 'zy', -0.82 * IN, 0.82 * IN)
    part('ButtPad', [obj('butt', bp, 'rubber_black', bevel=0.005, segs=3)], pivot=(0, -1.5 * IN, (zb + 0.9) * IN), parent=sp)


def sopmod_stock(R, c):
    """Collapsible carbine stock riding on the receiver extension (slides along Z)."""
    zb = c['butt_z']
    L = 6.6
    zf = zb + L
    body = prism(S([(zf, 0.75), (zb + 0.6, 0.9), (zb + 0.6, -3.7), (zb + 1.6, -3.9), (zf - 2.6, -1.2), (zf, -0.85)]),
                 'zy', -0.68 * IN, 0.68 * IN)
    st = obj('stock', body, c.get('stock_mat', 'polymer_black'), bevel=0.004, segs=3)
    cut(st, cutter(prism(S([(zb + 1.6, -1.2), (zf - 2.9, -1.15), (zb + 2.2, -3.0)]), 'zy', -1 * IN, 1 * IN)))
    # side battery tubes (SOPMOD look)
    tubes = Geo()
    for sx in (-1, 1):
        tubes.extend(lathe(S([(zb + 0.6, 0), (zb + 0.6, 0.48), (zf - 1.6, 0.48), (zf - 0.9, 0)]),
                           center=(sx * 0.55 * IN, 0.05 * IN, 0), segs=24))
    st2 = obj('tubes', tubes, c.get('stock_mat', 'polymer_black'), bevel=0.001)
    pad = prism(S([(zb + 0.6, 0.95), (zb, 0.9), (zb - 0.05, -1.4), (zb, -3.85), (zb + 0.6, -3.95)]), 'zy', -0.78 * IN, 0.78 * IN)
    st3 = obj('pad', pad, 'rubber_black', bevel=0.004, segs=3)
    lever = obj('lever', box((0, -1.05 * IN, (zf - 1.4) * IN), (0.35 * IN, 0.3 * IN, 1.6 * IN)), 'polymer_black', bevel=0.002)
    part('Stock', [st, st2, st3, lever], pivot=(0, 0, zf * IN), parent=R)
