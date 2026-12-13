# Milestones

## Milestone 0: Ballistics core (engine-independent)

Goal: a tested, standalone C++ ballistics library that everything else builds on.

- Point-mass solver (G1/G7 drag, RK4), atmosphere model, wind sampled along path
- Spin drift, aerodynamic jump, Coriolis
- MV variance, temperature sensitivity, dispersion cone, seeded RNG
- Zero solver (find bore angle for a given zero range and sight height)
- Firing-solution API: given range + conditions → elevation/windage in mils and MOA
- Unit tests against reference trajectories for Mk 262, M118LR, 6.5 CM 140 ELD-M, 6mm GT
- Small CLI that prints a DOPE table (useful sanity check for Nick, who can compare to his own calculator)

Can be built and tested in CI without Unreal installed.

## Milestone 1: "Range Day" prototype (first playable)

Goal: prove the core feel. One rifle, one scope, one range.

- UE5 project scaffold, Git LFS, module layout from the tech plan
- Outdoor range map: prone position on a firing line, steel targets from 100 m to 1,000 m, wind flags
- Rifle: Seekins Havak HIT Pro in 6.5 CM (or Mk 12; Nick to pick)
- Scope: one FFP mil scope (ATACR 7-35 class) with Mil-XT-style reticle, dialable elevation/windage
  turrets, parallax, magnification
- Player rig: free look, RMB rifle drag, W/A/D lean, S detach, eye box and scope shadow, gaze + scroll
  dialing
- Support: bipod + rear bag
- Ballistics from Milestone 0, real projectiles in flight, steel ring and impact dust
- Handheld rangefinder
- Zeroing at 100 m
- Debrief readout per shot (solution used vs truth)
- Both scope rendering approaches prototyped, one chosen

## Milestone 2: Gear and support depth

More rifles (Mk 12, MRGG-A with barrel swap), 4–6 scopes, multiple reticles, tripod and barricade bag,
positions (kneeling, sitting, barricade), suppressors, Kestrel-style computer, DOPE card, competition
stage prototype (PRS-style, timed, props).

## Milestone 3: Living world

Urban block greybox, civilians with stimulus reactions, Mass crowds, spotter AI with calls, threat
profile system (infected as first profile), wave director.

## Milestone 4: Scenario 1 "Holdout" vertical slice

Final-quality art for the building and block, night phase with thermal/NV, teammates in the building,
collateral tracking, debrief, full Ready-or-Not-level lighting pass.
