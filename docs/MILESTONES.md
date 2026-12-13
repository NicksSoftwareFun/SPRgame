# Milestones

## Milestone 0: Ballistics core (done)

- Point-mass solver (G1/G7 drag, RK4), atmosphere model, wind sampled along the path
- Spin drift, aerodynamic jump, Coriolis
- MV variance, temperature sensitivity, dispersion cone, seeded RNG
- Zero solver and dial/hold firing solutions (true mils and MOA, click counts)
- Tests against py-ballisticcalc reference trajectories: within 0.02 mil to 1,000 m
- DOPE table printer: `dotnet run --project Tests/Ballistics.Tests -- dope hitpro-65cm-147 --wind 10 --from 9`

Lives in `Assets/SPR/Ballistics` (C#). CI runs the tests without Unity.

## Milestone 1: "Range Day" prototype (first playable, in progress)

Goal: prove the core feel. Greybox art, one range.

Built (needs first run on Nick's PC):
- Unity 6.7 / HDRP project, packages installed automatically on first open
- Range map: three-deck shipping-container tower with 10 selectable shooting positions (bipod, table,
  barricade, tripod, firing port, roof), move time between positions, and exertion after climbing
- Steel from 100 to 1,100 yd in the open, in and on vehicles, and in a container shed, with distance boards,
  a berm, and wind flags. Steel flashes and swings when hit
- Sound at the speed of sound: report, steel ring and impact thud reach the shooter (and downrange listeners)
  after distance / c. Placeholder sounds are synthesised in code
- Gusting wind that swings direction; the flags show it
- Rifle on a bipod, scope with FFP mil tree reticle, 7-35x magnification, elevation/windage turrets
  (0.1 mil clicks, zero stop, re-indexing), parallax knob
- Ammo/rifle presets: HIT Pro 6.5 CM 147 (bolt gun), Mk 12 Mk 262, MRGG-A 6.5 CM, MRGG-A M118LR
- Control scheme: free look, RMB rifle drag with cheek weld, W/A/D leans, S off the rifle, look + scroll to dial
- Eye box: scope tunnels and shadows when your eye is out of position; parallax error moves the reticle
- Breathing sway and breath hold, recoil that springs back, loading the bipod, bolt cycling
- Real-time bullet flight, impact puffs, optional bullet trace
- Laser rangefinder
- Shot report: where the round hit relative to where the reticle was, plus what you had dialed

Next in this milestone, after Nick's first playtest:
- Tune feel (sensitivities, eye box size, sway, recoil)
- Rear bag, scope and rifle models from the Asset Store, sounds, muzzle VFX
- Parallax blur via depth of field, mirage
- Zero session flow and DOPE card screen

## Milestone 2: Gear and support depth

More rifles (MRGG-A barrel swap as a real action), 4-6 scopes, multiple reticles, tripod and barricade bag,
positions (kneeling, sitting, barricade), suppressors, Kestrel-style computer, DOPE card, competition stage
prototype (PRS-style, timed, props). Gear data moves to ScriptableObjects.

## Milestone 3: Living world

Urban block greybox, civilians with stimulus reactions, ECS crowds, spotter AI with calls, threat profile
system (infected as the first profile), wave director.

## Milestone 4: Scenario 1 "Holdout" vertical slice

Final-quality art for the building and block, night phase with thermal/NV, teammates in the building,
collateral tracking, debrief, full HDRP lighting pass toward the Ready or Not look.
