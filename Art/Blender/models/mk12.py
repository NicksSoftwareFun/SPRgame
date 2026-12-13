"""Mk 12 SPR (Mod 1 style): 18 in stainless barrel, KAC free-float quad rail, PRS-style stock, 30 rd mag."""
from ar import build_ar, prs_stock

CFG = dict(
    name='MK12_SPR', rail_top=1.215, upper_w=1.0, s=1.0,
    upper_front=1.0, upper_rear=-6.1, port=(-3.0, -0.35), nut_r=0.66,
    hg=(1.05, 12.0), hg_style='quad',
    barrel=18.0, barrel_r0=0.41, gas=11.3, barrel_r1=0.375, barrel_r2=0.36, thread_len=0.6,
    md_len=2.2, md_r=0.47, md_slots=4, barrel_mat='stainless_matte', bcg_len=6.5,
    lower_w=0.95, magwell=(-2.55, 0.45), magwell_bottom=-3.0, grip_front=-3.95,
    tube_r=0.585, tube_end=-15.5,
    mag_top=-0.55, mag_w=0.87, mag_len=7.2, mag_curve=30.0,
    stock=prs_stock, butt_z=-16.9,
    sockets=dict(
        OpticRail=(0, 1.215, -1.6), Muzzle=(0, 0, 19.6), SuppressorMount=(0, 0, 17.4),
        BipodMount=(0, -1.215, 10.0), Shoulder=(0, -1.6, -16.98), Grip=(0, -3.6, -5.2),
        Cheek=(0, 1.45, -12.5), EjectionPort=(0.5, 0.05, -1.7), RearBag=(0, -4.35, -15.3),
        MagWell=(0, -3.0, -1.05)),
)


def build():
    return build_ar(CFG)
