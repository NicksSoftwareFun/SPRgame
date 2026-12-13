# Technical Plan

## 1. Engine: Unreal Engine 5

**Recommendation:** Unreal Engine 5, latest stable release at project start (UE 5.8 is current as of
Dec 2026; we upgrade between milestones, never mid-milestone).

Why:
- Ready or Not, the visual target, is an Unreal game. Matching that look is most direct in UE5.
- Built-in, production-grade versions of everything the look needs (list below), plus MetaHumans and the
  Mass crowd framework for NPCs.
- C++ for the simulation core, Blueprints for content/designers.
- Royalty model (5% over $1M gross lifetime per product) is acceptable for an indie title. Verify current
  terms before release.

Alternatives considered: Unity 6 (HDRP) can get close but takes more custom work for this look; Godot is
not at this fidelity tier.

**Hardware needed for development:** Windows 10/11 PC, modern 8+ core CPU, 64 GB RAM recommended,
RTX 3070/4070-class GPU or better (hardware ray tracing), fast NVMe SSD with 200+ GB free.

## 2. Rendering target: "looks like Ready or Not"

Feature list (the "graphical buzzwords" and what each buys us):

| Feature | What it does for this game |
| --- | --- |
| **Lumen** global illumination and reflections (hardware ray tracing mode on high settings) | Realistic bounce light in rooms, alleys, and stairwells; key to the dim, moody interiors |
| **Nanite** virtualized geometry (incl. Nanite foliage) | Film-quality building facades, rubble, and props at any distance. Crucial for a sniper game where you see detail at 800 m through 25x glass |
| **Virtual Shadow Maps** | Crisp, stable shadows near and far |
| **MegaLights** (production-ready in 5.8) | Hundreds of shadow-casting dynamic lights: street lights, car headlights, flashlights, fires for the night waves |
| **Substrate** material framework | Layered physical materials: wet asphalt, dusty glass, painted metal, coated lenses |
| **Temporal Super Resolution (TSR)** plus DLSS / FSR / XeSS plugins | Performance at 1440p/4K |
| **Volumetric fog and clouds**, local fog volumes | Atmosphere, light shafts through windows, smoke |
| **Niagara** VFX | Muzzle blast, suppressor flash, dust signatures off the bipod, impact dust/sparks, rain, mirage heat shimmer, bullet trace (vapor trail) |
| **Chaos physics / destruction** | Glass that breaks correctly, props reacting to hits |
| **Physically based camera** (real exposure, filmic tonemapping, lens effects) | Consistent photoreal exposure; realistic scope image (vignette, chromatic aberration by glass quality) |
| **Photogrammetry / Quixel Megascans** (Fab) | Grimy, scanned urban surfaces and debris |
| **MetaHuman** + MetaHuman crowds via **Mass** | High-fidelity civilians and teammates, scalable to dense crowds |
| **Motion Matching** + Control Rig | Natural NPC locomotion; procedural reactions to hits/panic |
| **MetaSounds** + convolution reverb | Gunshot report that changes with environment (urban echo, suppressed vs not), supersonic crack, impact sounds arriving after the shot at range |

Art direction notes: muted palette, high-contrast practical lighting, wet/grimy surfaces, believable clutter,
no glowing game-y UI. HUD-less by default; information comes from gear.

## 3. Architecture overview

Modules (UE C++ modules / plugins):

```
SPRBallistics   (pure C++, no engine deps; unit-tested; also usable in a standalone CLI)
SPRCore         (gameplay framework glue, data assets, save game)
SPRPlayerRig    (head/rifle/body rig, state machine, input, eye box)
SPROptics       (scope rendering, reticles, turrets, parallax)
SPRWeapons      (rifles, firing, recoil, bolt/gas cycling, malfunctions, barrel heat)
SPRSupport      (bipod, bags, tripod, barricade contact solving)
SPREnvironment  (atmosphere, wind field, time of day, mirage)
SPRAI           (StateTree NPC brains, Mass crowds, stimuli, spotter AI)
SPRScenario     (wave director, objectives, scoring, collateral, debrief)
SPRUI           (DOPE card, Kestrel UI, debrief, menus)
```

### 3.1 Player rig

- Character has three transforms: **NeckPivot** (body position), **Eye** (camera), **Rifle**.
- Input routes through Enhanced Input with mapping contexts per state (FreeLook, RifleDrag, Lean, Detached).
- In RifleDrag, mouse deltas are converted to torque/target orientation for the rifle around the
  active **support pivot**, solved by SPRSupport. The rifle is kinematic-plus-spring (not fully physics
  simulated) for stability and determinism, with recoil applied as an impulse to that spring system.
- Eye box: each frame compute eye position in scope space → axial offset (eye relief error) and radial
  offset (off-axis). Feeds the scope shader (tunnel/shadow/blur) and the parallax error offset.

### 3.2 Scope rendering (highest technical risk)

The scope must show a magnified, correct image with a reticle, while the player's head can be off-axis.
Options, to be evaluated in Milestone 1:

1. **Main-camera zoom with lens mask** (used by many modern shooters): when the eye is in the eye box,
   the main view FOV narrows to the scope's FOV and the surrounding image is masked by the scope tube.
   Cheapest, full Lumen quality. Limits: can't show the unmagnified world around the scope at the same
   time (acceptable at high magnification since the eye is on the glass anyway).
2. **Picture-in-picture scene capture** into a render target on the ocular lens. Shows the outside world
   and the magnified view at once (most realistic), but it's a second full render. Expensive with Lumen;
   needs reduced settings for the capture.
3. **Hybrid**: PiP at low magnification (LPVOs, where seeing around the scope matters), main-camera zoom
   at high magnification.

Reticle rendered as an analytic shader from vector data (crisp at any zoom), placed in FFP or SFP space.
Parallax error = reticle offset proportional to (eye radial offset) × (1 − target distance / parallax
setting distance), approximated.

### 3.3 Ballistics (SPRBallistics)

- **Model:** point-mass trajectory (3-DOF) with standard drag functions (G1, G7, and custom Cd vs Mach
  tables), integrated with RK4 at a fixed sub-step (e.g. 1 ms), plus empirical corrections:
  - spin drift (Litz formula from stability factor, twist, bullet length)
  - aerodynamic jump from crosswind
  - Coriolis and Eötvös (optional, small at our ranges, but cheap)
- **Atmosphere:** air density from temperature, station pressure, humidity; speed of sound from temperature.
- **Wind field:** 3D vector field sampled along the trajectory, authored per level (prevailing wind,
  street channeling zones, gust noise over time). The flight samples it each step so a round crossing
  three wind zones gets three different pushes.
- **Variance:** muzzle velocity from Normal(MV, SD) adjusted by powder temp sensitivity; intrinsic
  precision as an angular dispersion cone; cold bore offset for first shot; barrel heat shift.
- **Determinism:** seeded RNG per shot to make replays and debriefs exact.
- **Flight in world:** the solver advances real projectiles each tick (time of flight matters; ~1 s to
  800 m). Line traces between sub-steps for hits. Hits resolve against physical materials for penetration
  (energy budget per material thickness), deflection, and ricochet.
- **Validation:** the library is tested against published reference trajectories (manufacturer ballistic
  tables and established calculators) to within agreed tolerances (e.g. drop within 0.1 mil to 1000 m).
- The same solver powers the in-game ballistic computer (Kestrel-style) and the spotter's wind/hold calls,
  with the "true" wind hidden from it.

### 3.4 NPCs and crowds

- **Near agents** (within ~150 m of the action or visible in scope): full Character with StateTree brain,
  Smart Objects (cover, doors, hiding spots), perception via AI Perception (hearing, sight) plus custom
  stimuli (supersonic crack, impact near me, panic contagion).
- **Far agents** (dense crowds, distant traffic): **Mass Entity** with lightweight state, LOD'd
  representation, promoted to full agents when the player scopes them.
- **Stimulus events** are global: `GunshotEvent{position, suppressed, caliber}`, `ImpactEvent{...}`,
  `CasualtyEvent{...}`. Reaction radius and type depend on loudness, line of sight, and NPC temperament.
- **Threat profiles** (infected, armed hostile, etc.) are data assets: speed, vulnerability zones, use of
  cover, group behavior, what attracts them (noise, light).

### 3.5 Scenario framework

- Scenario = level + data asset: objectives, wave definitions, spawn zones, allowed gear constraints,
  time of day, weather, spotter config, scoring rules.
- Wave director spawns from definitions with some adaptivity (pressure targets).
- Debrief records every shot with its full solution vs truth for the error breakdown.

## 4. Data-driven content

All rifles, barrels, scopes, reticles, turrets, supports, suppressors, ammo, electronics, threat profiles,
and scenarios are `UPrimaryDataAsset` types, loaded via the Asset Manager. Designers can add a scope by
filling in a data asset and pointing at a mesh.

## 5. Project setup

- Repo: this one. **Git LFS** for binary assets (`*.uasset`, `*.umap`, textures, audio). GitHub LFS has
  storage/bandwidth quotas, so large art may need a paid LFS data pack or Perforce later.
- `.gitignore` for UE (Binaries, Intermediate, Saved, DerivedDataCache).
- Coding standard: Epic's C++ standard.
- CI later: build the ballistics library and its tests on every PR (that part doesn't need the engine).

## 6. Performance targets

- 60 fps at 1440p on an RTX 4070-class GPU with Lumen HWRT, TSR/DLSS Quality.
- 120 fps option with Lumen software / Lumen Lite and reduced settings.
- Scope view must hold the same frame rate as the main view.

## 7. Audio notes

- Gunshot = muzzle report + supersonic crack + impact sound + echoes, each with its own travel time.
  At 800 m, the target hears the crack before the report. NPCs use the same model to react realistically.
- Spotter voice lines and procedural number calls ("point four left").

## 8. Risks

| Risk | Mitigation |
| --- | --- |
| Scope rendering cost/quality | Prototype both approaches in Milestone 1 before committing |
| The decoupled control scheme is hard to learn | Range tutorial; assists; tune feel early with playtests |
| Ballistic accuracy | Engine-independent library with reference tests from day one |
| Crowd scale vs fidelity | Mass LOD scheme; budget agent counts per scenario |
| Asset volume for photoreal look | Megascans/Fab, marketplace kits, outsourced weapon models |
| Trademark/licensing of real gear | Display-name abstraction; legal review before release |
| Repository size | Git LFS from the first engine commit |

## 9. Legal / content

- Real rifle and optic names need trademark review before commercial release. Some reticle designs
  are licensed IP. Plan: real names in internal builds, decide fictional vs licensed before any public demo.
- No assets, levels, or UI from Ready or Not or any other game; it's a visual quality benchmark only.
