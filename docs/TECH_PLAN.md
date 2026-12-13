# Technical Plan

## 1. Engine: Unity 6.7 LTS with HDRP

**Decision (Dec 13 2026, Nick):** Unity **6000.7.0f1** (Unity 6.7 LTS, released Dec 2026, two years of
LTS support) with the **High Definition Render Pipeline (HDRP)**.

Why Unity: Nick already has it installed and it's easier to learn than Unreal. Why HDRP: it's the most
photoreal pipeline Unity has today, which matters for the Ready or Not visual target.

**Caveat:** Unity's 2026 render pipeline strategy says no new HDRP features are planned; HDRP gets
stability and bug fixes, and new work goes into URP. That's acceptable: HDRP's current feature set covers
this game. Gameplay code is kept pipeline-agnostic (only the greybox material helper and scene lighting
touch HDRP), so a later move to URP would mostly mean redoing materials, lighting and post-processing.

**Hardware for development:** Windows 10/11 PC, 8+ core CPU, 32-64 GB RAM, DXR-capable GPU
(RTX 3070/4070 class or better) for ray-traced effects, SSD with 100+ GB free.

## 2. Rendering target: "looks like Ready or Not" in HDRP

| Feature | What it does for this game |
| --- | --- |
| **Ray-traced GI, reflections, shadows and AO** (DXR) on high settings | Correct bounce light and reflections in rooms, alleys and stairwells: the dim, moody interiors |
| **Screen Space Global Illumination** + **Adaptive Probe Volumes** | GI on lower-end GPUs; baked-quality indirect light that still works with time of day |
| **Physically Based Sky**, physical light units (lux) and **physical camera exposure** | Real sun/sky values, consistent photoreal exposure from noon to night |
| **Volumetric fog** + local volumetric fog, **volumetric clouds** | Atmosphere, light shafts through windows, smoke, haze at distance |
| **Contact shadows**, high-res cascaded shadows, **area lights** | Grounded objects, soft interior lighting |
| **Lit shader with layered materials, decals, detail maps** | Grime, wet asphalt, painted metal, dusty glass, bullet impacts |
| **Mirage / heat shimmer** via Custom Pass or fullscreen Shader Graph | Reading wind through the scope |
| **Depth of field from parallax setting** | Out-of-focus image when parallax isn't set, as in a real scope |
| **DLSS 4 / FSR / TAA upscaling** | Performance at 1440p/4K |
| **VFX Graph** | Muzzle blast, suppressor flash, bipod dust signature, impact dust/sparks, vapor trace, rain |
| **Photogrammetry assets** (Asset Store / Fab / Quixel-style scans) | Grimy, scanned urban surfaces and debris |
| **Animation Rigging** + motion-matching style locomotion | Natural NPC movement; procedural hit and panic reactions |
| **Entities (ECS) / Entities Graphics** for distant crowds | Thousands of agents at low cost, promoted to full GameObjects when scoped |

Art direction notes: muted palette, high-contrast practical lighting, wet/grimy surfaces, believable clutter,
no glowing game-y UI. HUD-less by default; information comes from gear.

## 3. Architecture overview

Assemblies (Unity assembly definitions):

```
SPR.Ballistics      Pure C#, no UnityEngine dependency. Also compiled by the .NET test project in CI.
SPR.Game            Gameplay: player rig, rifle, optics, support gear, environment, scenario. Uses the Input System.
SPR.Game.Editor     Editor menus (e.g. SPR > Add Range Day To Open Scene).
SPR.Bootstrap.Editor  Installs HDRP / Input System on first open, without depending on them.
(later) SPR.AI, SPR.Scenario, SPR.UI
```

**How the ballistics core plugs in:** it was ported from the original C++ to C# (double precision) and lives
in `Assets/SPR/Ballistics`. A C# port beats a native plugin here: no per-platform DLL builds, debuggable in
the Unity editor, and the solver is cheap (one shot costs well under a millisecond). The same source files are
compiled by `Tests/Ballistics.Tests` (plain .NET) and checked against py-ballisticcalc reference trajectories
in GitHub Actions on every push.

### 3.1 Player rig

- The rifle is a transform pivoting on its support point (bipod feet now; bag, tripod and barricade later).
- The shooter's neck rides with the stock (shoulder in the rifle). The eye sits on a short arm from the neck, so
  turning the head moves the eye, which is what makes "getting behind the scope" a physical act.
- Free look turns the head. Holding RMB drags the rifle while the view stays put; once the eye is in the eye box,
  the cheek "welds" and head and rifle move together until RMB is released.
- Leans (W/A/D) and detach (S) offset the head. The eye position in scope space drives the eye box, scope
  shadow, and parallax error each frame.

### 3.2 Scope rendering

Prototype approach (Milestone 1): **main-camera zoom with an eye-box mask**. When the eye is in the eye box, the
main camera narrows to the scope's true field of view along the optical axis, and an overlay draws the reticle
(FFP, in mils, scaled with magnification) and the black mask whose shape comes from the eye position (tunnel when
eye relief is wrong, crescent shadow when off-axis). Parallax error shifts the reticle against the image by
`eye offset x magnification x (1/target distance - 1/parallax setting)`.
Full rendering quality, no second camera. To evaluate next: a picture-in-picture second camera for LPVOs at low
power, where seeing around the scope matters.

### 3.3 Ballistics (SPR.Ballistics)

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
  precision as an angular dispersion cone. Planned: cold bore offset for the first shot, barrel heat shift.
- **Determinism:** seeded RNG per shot to make replays and debriefs exact.
- **Flight in world:** at the shot, the solver computes the path in the bore's own frame (5 m samples,
  with the wind and look angle at that moment); the round then advances along it in real time (time of flight
  matters; ~1 s to 800 m) with raycasts between samples for hits. Later: Hits resolve against physical materials for penetration
  (energy budget per material thickness), deflection, and ricochet, and wind zones sampled along the path.
- **Validation:** drop and windage match py-ballisticcalc (an independent solver) within 0.02 mil out to
  1,000 m for three loads; tests run in CI. Still to do: check against manufacturer tables and real DOPE.
- The same solver powers the in-game ballistic computer (Kestrel-style) and the spotter's wind/hold calls,
  with the "true" wind hidden from it.

### 3.4 NPCs and crowds

- **Near agents** (within ~150 m of the action or visible in scope): full GameObjects with NavMesh agents,
  a behaviour-tree or state-machine brain, cover/door/hiding-spot markers, and perception (hearing, sight)
  plus custom stimuli (supersonic crack, impact near me, panic contagion).
- **Far agents** (dense crowds, distant traffic): **Entities (ECS)** with lightweight state and GPU-instanced
  rendering, promoted to full agents when the player scopes them.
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
and scenarios become `ScriptableObject` assets (loaded via Addressables later). Designers add a scope by
filling in an asset and pointing at a model. The prototype still uses code presets (`Presets.cs`).

## 5. Project setup

- Repo root is the Unity project (`Assets/`, `Packages/`, `ProjectSettings/`). Unity's `.gitignore` is in place.
- **Git LFS** for binary art (`.gitattributes` already routes `.fbx`, `.psd`, `.tga`, `.exr`, `.hdr`, `.wav`).
  GitHub LFS has storage/bandwidth quotas, so large art may need a paid data pack later.
- Asset serialization: Force Text, so scenes and prefabs diff and merge.
- CI: the ballistics tests run on every push (no Unity license needed). Unity builds in CI come later.

## 6. Performance targets

- 60 fps at 1440p on an RTX 4070-class GPU with ray-traced effects and DLSS Quality.
- 120 fps option with SSGI / probe volumes instead of ray tracing.
- Scope view must hold the same frame rate as the main view.

## 7. Audio notes

- Unity audio with convolution-style reverb zones per environment (or FMOD/Wwise if it outgrows that).
- Gunshot = muzzle report + supersonic crack + impact sound + echoes, each with its own travel time.
  At 800 m, the target hears the crack before the report. NPCs use the same model to react realistically.
- Spotter voice lines and procedural number calls ("point four left").

## 8. Risks

| Risk | Mitigation |
| --- | --- |
| Scope rendering cost/quality | Prototype both approaches in Milestone 1 before committing |
| The decoupled control scheme is hard to learn | Range tutorial; assists; tune feel early with playtests |
| Ballistic accuracy | Engine-independent library with reference tests from day one |
| HDRP gets no new features | Pipeline-agnostic gameplay code; revisit URP if a needed feature never arrives |
| Crowd scale vs fidelity | ECS crowds with LOD; budget agent counts per scenario |
| Asset volume for photoreal look | Megascans/Fab, marketplace kits, outsourced weapon models |
| Trademark/licensing of real gear | Display-name abstraction; legal review before release |
| Repository size | Git LFS from the first engine commit |

## 9. Legal / content

- Real rifle and optic names need trademark review before commercial release. Some reticle designs
  are licensed IP. Plan: real names in internal builds, decide fictional vs licensed before any public demo.
- No assets, levels, or UI from Ready or Not or any other game; it's a visual quality benchmark only.
