"""
Build every asset, export FBX (Unity) + GLB, and render previews.

    python -m venv ...; pip install bpy==5.3.1   (or run inside Blender: blender -b -P build_all.py)
    python Art/Blender/build_all.py [--no-render] [--only NAME ...] [--samples N]

Outputs
    Assets/SPR/Art/Models/<Group>/<Name>.fbx   Unity import (1 unit = 1 m, +Z forward, +Y up)
    Art/Exports/<Name>.glb                      glTF copy (web viewers, glTFast)
    docs/art/previews/<Name>_*.png              Cycles studio renders
"""
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'models')]
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))

import bpy  # noqa: E402
from sprkit import reset, export, stats, descendants  # noqa: E402
import sprkit as K  # noqa: E402
import render  # noqa: E402
import mk12, mrgg_a, hitpro, optics, gear  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
RENDER = '--no-render' not in args
SAMPLES = int(args[args.index('--samples') + 1]) if '--samples' in args else 128
ONLY = set(args[args.index('--only') + 1:]) if '--only' in args else None

OUT_FBX = os.path.join(REPO, 'Assets', 'SPR', 'Art', 'Models')
OUT_GLB = os.path.join(REPO, 'Art', 'Exports')
OUT_PNG = os.path.join(REPO, 'docs', 'art', 'previews')

ASSETS = [
    ('Rifles', 'MK12_SPR', mk12.build),
    ('Rifles', 'MRGG_A', mrgg_a.build),
    ('Rifles', 'HIT_PRO', hitpro.build),
] + [('Optics', n, (lambda c=c: optics.build_scope(c))) for n, c in optics.SCOPES.items()] \
  + [('Optics', n, (lambda c=c: optics.build_mount(c))) for n, c in optics.MOUNTS.items()] + [
    ('Support', 'Bipod_SBRM', gear.build_bipod),
    ('Support', 'RearBag_Squeeze', gear.build_rear_bag),
    ('Support', 'Tripod_Carbon', gear.build_tripod),
]

# Display loadouts: rifle, mount, scope (rendered only)
LOADOUTS = [
    ('Loadout_MK12', mk12.build, 'Mount_30mm_1.50in', 'Mark4_3.5-10x40', True, False),
    ('Loadout_MRGG_A', mrgg_a.build, 'Mount_34mm_1.50in', 'NX8_2.5-20x50', False, False),
    ('Loadout_HIT_PRO', hitpro.build, 'Mount_34mm_1.35in', 'ATACR_7-35x56', True, True),
]


def sock(root, name):
    for o in descendants(root):
        if o.name.startswith('Socket_' + name):
            return o.matrix_world.translation.copy()
    raise KeyError(name)


def place(root, at_world, socket=None):
    bpy.context.view_layer.update()
    off = (sock(root, socket) - root.matrix_world.translation) if socket else root.matrix_world.translation * 0
    root.location = at_world - off
    bpy.context.view_layer.update()


def assemble(rifle_fn, mount_name, scope_name, bipod, bag):
    rifle = rifle_fn()
    bpy.context.view_layer.update()
    mount = optics.build_mount(optics.MOUNTS[mount_name])
    place(mount, sock(rifle, 'OpticRail'))
    scope = optics.build_scope(optics.SCOPES[scope_name])
    place(scope, sock(mount, 'ScopeAxis'), 'MountCenter')
    extra = descendants(mount) + descendants(scope)
    if bipod:
        bp = gear.build_bipod()
        place(bp, sock(rifle, 'BipodMount'), 'Top')
        extra += descendants(bp)
        # stand the rifle on the bipod feet
        lo, hi = render._bbox(descendants(bp))
        for r in (rifle, mount, scope, bp):
            r.location.z -= lo.z
        bpy.context.view_layer.update()
    if bag:
        b = gear.build_rear_bag()
        rb = sock(rifle, 'RearBag')
        b.location = (rb.x, rb.y, 0)
        extra += descendants(b)
    return rifle, extra


def main():
    for d in (OUT_PNG, OUT_GLB):
        os.makedirs(d, exist_ok=True)
    report = []
    for group, name, fn in ASSETS:
        if ONLY and name not in ONLY:
            continue
        t = time.time()
        reset()
        root = fn()
        os.makedirs(os.path.join(OUT_FBX, group), exist_ok=True)
        export(root, os.path.join(OUT_FBX, group, name), glb=False)
        export(root, os.path.join(OUT_GLB, name), fbx=False)
        tris = stats(root)
        parts = [o.name for o in descendants(root)[1:]]
        if RENDER:
            views = ('side', 'three_quarter', 'rear_quarter') if group == 'Rifles' else ('three_quarter', 'rear_quarter')
            render.render_views(root, os.path.join(OUT_PNG, name), views=views, samples=SAMPLES)
        report.append((name, tris, parts))
        print(f'[build] {name}: {tris} tris, {time.time() - t:.1f}s', flush=True)
    for name, rfn, mname, sname, bipod, bag in LOADOUTS:
        if not RENDER or (ONLY and name not in ONLY):
            continue
        reset()
        rifle, extra = assemble(rfn, mname, sname, bipod, bag)
        render.render_views(rifle, os.path.join(OUT_PNG, name), views=('side', 'three_quarter'), samples=SAMPLES, extra=extra)
        print(f'[render] {name}', flush=True)
    with open(os.path.join(OUT_GLB, 'manifest.txt'), 'w') as f:
        for name, tris, parts in report:
            f.write(f'{name}\t{tris} tris\n')
            for p in parts:
                f.write(f'    {p}\n')


main()
