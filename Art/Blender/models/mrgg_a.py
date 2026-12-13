"""LMT MRGG-A (SOCOM Mk 24): AR-10 class, monolithic upper, 14.5 in quick-change barrel, M-LOK rail."""
from ar import build_ar, sopmod_stock

CFG = dict(
    name='MRGG_A', rail_top=1.30, upper_w=1.12, s=1.15,
    upper_front=1.1, upper_rear=-7.0, port=(-3.6, -0.4), nut_r=0.75,
    hg=(1.1, 13.4), hg_style='mlok', hg_w=1.95, monolithic=True, qc_barrel=True,
    barrel=14.5, barrel_r0=0.45, gas=9.0, barrel_r1=0.40, barrel_r2=0.39, thread_len=0.6,
    md_len=2.4, md_r=0.53, md_slots=3, barrel_mat='nitride_black', bcg_len=7.6,
    lower_w=1.10, magwell=(-2.85, 0.45), magwell_bottom=-3.35, grip_front=-4.35,
    tube_r=0.575, tube_end=-15.0,
    mag_top=-0.65, mag_w=0.98, mag_len=7.0, mag_curve=60.0,
    stock=sopmod_stock, butt_z=-16.35,
    sockets=dict(
        OpticRail=(0, 1.30, -2.2), Muzzle=(0, 0, 16.3), SuppressorMount=(0, 0, 13.9),
        BipodMount=(0, -1.08, 10.5), Shoulder=(0, -1.4, -16.4), Grip=(0, -3.9, -5.6),
        Cheek=(0, 1.0, -12.0), EjectionPort=(0.56, 0.05, -2.0), RearBag=(0, -3.9, -15.0),
        MagWell=(0, -3.35, -1.2)),
)


def build():
    return build_ar(CFG)
