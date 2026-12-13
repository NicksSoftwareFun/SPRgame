# SPRBallistics

Engine-independent exterior ballistics for the game (Milestone 0). Plain C++17, no dependencies,
so it builds in CI without Unreal and drops into a UE module later.

## What it models
- Point-mass (3-DOF) trajectory, RK4 integration at 0.5 ms steps
- G1 and G7 standard drag functions with the bullet's ballistic coefficient
- Air density from temperature, station pressure, and humidity; speed of sound from temperature
- Wind as a field sampled along the flight path (so later levels can have different wind zones)
- Look angle (uphill/downhill), spin drift (Litz), aerodynamic jump from crosswind (Litz), optional Coriolis
- Muzzle velocity temperature sensitivity, shot-to-shot MV spread, rifle/ammo dispersion (seeded, repeatable)
- Zero solver and dial/hold firing solutions in true mils and MOA, with click counts

## Build and test
```
cmake -S Source/SPRBallistics -B build
cmake --build build
./build/ballistics_tests
./build/dope hitpro-65cm-147 --wind 10 --from 9 --max 1000
```
`dope` options: `--wind MPH --from CLOCK --temp F --alt FT --zero YD --max YD --step YD --meters --no-spin`.
Pass an unknown preset name to list the available presets.

## Validation
`tests/reference_data.inc` holds trajectories from py-ballisticcalc (an independent open-source solver),
regenerated with `tests/generate_reference.py`. Drop and windage match it within 0.02 mil out to
1,000 m for Mk 262, 6.5 CM 147 gr, and M118LR. Ammo numbers in `Presets.h` are starting values and need
checking against manufacturer data.
