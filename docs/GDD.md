# Game Design Document

Working title: **SPR** (placeholder)
Genre: realistic precision-rifle shooter, scenario-based, sometimes wave defense
Platform target: PC (Windows) first, mouse and keyboard first
Engine: Unity 6.7 LTS with HDRP (see [TECH_PLAN.md](TECH_PLAN.md))

---

## 1. Pitch

You are a precision rifleman holding a position. Your rifle is a real-world precision or SPR platform,
your kit is what a serious PRS, NRL Hunter, or team sniper match competitor actually carries, and every
shot is governed by real ballistics. You don't aim with a crosshair glued to the screen. You physically
get your head behind the glass, settle the rifle into the bag, read the wind, dial, and break the shot.

Around you, the world is alive. Civilians, police, teammates, and threats all react to your shots, your
misses, and where your rounds end up. The first scenario has you holding an urban building against waves
of infected, but the game is about the rifleman's craft, not about zombies. Zombies are one threat type in
a scenario system that will also support human threats, protective overwatch, and pure competition stages.

## 2. Design pillars

1. **The rifle is a physical object, not a cursor.** Rifle aim and head/camera are decoupled. You have to
   build a position and get proper eye relief and a full sight picture before the scope is any use.
2. **Real ballistics, real dope.** Drop, wind, spin drift, temperature, altitude, muzzle velocity spread,
   cold bore shift, and parallax are all modeled. Zero your rifle, build your DOPE card, and trust it.
3. **The gear matters and you can't carry everything.** Scopes, reticles, turret types, support gear,
   and ammo choices all change how a stage plays. Weight, bulk, and setup time are real constraints.
4. **Every shot has consequences.** Crowds, bystanders, teammates, and threats react to sound, impacts,
   misses, and over-penetration. Collateral is tracked and matters.
5. **Look and feel of a modern tactical shooter.** Photoreal, grimy, high-contrast lighting in the
   style of Ready or Not (see the rendering list in the tech plan).

## 3. Player rig and controls (the core mechanic)

The player is modeled as three linked parts:

- **Head (camera)**: where you're looking from and looking at. Driven by the mouse in free look.
- **Rifle**: a physical object resting on its supports (bipod, bag, tripod, barricade, or hands).
  Its bore axis is independent of the camera.
- **Body/position**: prone, kneeling, sitting, standing, or on a barricade. Defines where the head can
  move and what the rifle can rest on.

### 3.1 Default bindings

| Input | Action |
| --- | --- |
| Mouse move | Free look (head rotates; rifle stays where it is) |
| **Hold RMB + mouse** | Head position locks; mouse now moves the rifle. Drag the rifle into your line of sight, onto the target. Release RMB to free look again |
| LMB | Fire (only when the trigger finger is "in", see below) |
| **W** | Lean up / look over the scope. Used to see over the optic, and to look at turrets and attachments to manipulate them |
| **A / D** | Lean left / right to look around either side of the scope or barricade |
| **S** | Detach from the rifle. Pull your head back to take a wide view of the situation. Rifle stays settled on its support |
| Scroll wheel | Adjust whatever you're looking at (elevation turret, windage turret, parallax, magnification ring, illumination, bipod cant, rangefinder mode) |
| Look at item + LMB / E | Press buttons (rangefinder, illumination on/off, turret lock, zero stop) |
| Space (hold) | Breath control / respiratory pause. Reduces sway briefly; holding too long increases it |
| R | Reload / magazine change |
| F | Cycle bolt (bolt guns) / clear malfunction |
| Shift (hold) + mouse | Fine rifle adjust (lower sensitivity) while in RMB rifle drag |
| Q | Load into the rifle (apply forward pressure into bipod / squeeze rear bag), affects recoil recovery and spotting your own impact |
| Tab | Gear / kit menu, DOPE card, Kestrel-style ballistic computer |
| M | Position map: move to another firing position (costs time, may require packing gear) |
| C | Change body position (prone / kneeling / sitting / standing) |
| B | Binoculars / spotting scope / handheld rangefinder (if carried) |

All bindings will be remappable. Controller support is a later goal; the scheme is mouse-centric by nature.

### 3.2 Head and rifle state machine

```
             RMB held                        RMB released
FREE LOOK ───────────────► RIFLE DRAG ──────────────────► FREE LOOK
   │  ▲                                                     
 W/A/D│  │release                                            
   ▼  │                                                      
 LEAN (over / left / right) ── look at dial + scroll = adjust
   │
   S
   ▼
 DETACHED (wide view; rifle stays on support; can use binoculars / LRF / map)
```

- In **Free Look**, the head pivots around a neck point within limits set by body position. Looking
  through the scope only works if the eye lands inside the scope's **eye box**.
- In **Rifle Drag**, the head freezes and mouse deltas rotate the rifle around its current pivot
  (bipod feet, bag contact point, tripod head, or barricade contact). Supports constrain how far and how
  smoothly the rifle can move. A bipod pivots and cants; a rear bag squeeze controls fine elevation;
  a tripod pans freely but has a stiffness and settle time.
- **Lean** offsets the head along a short path (up, left, right). The rifle stays put, so you can peek,
  then come back down onto the glass without losing your aim.
- **Detached** pulls the head back to a natural head-up view. Coming back requires re-acquiring the eye
  box. Rifle aim persists.

### 3.3 Eye box, eye relief, and sight picture

Real scopes only give a full image when the eye is at the right distance (eye relief) and centered
(exit pupil). We model that directly:

- Each scope has **eye relief** (e.g. 90 mm) and an **eye box tolerance** that shrinks as magnification
  goes up. At 25x the eye box is unforgiving; at 5x it's generous.
- If the eye is too far back or forward: the image tunnels down (black ring grows).
- If off-axis: **scope shadow** appears on one side (crescent of black), the classic visual cue.
- If off-axis and **parallax** isn't set to the target distance: the reticle shifts against the target.
  This creates real parallax error in the shot. Setting parallax correctly removes it.
- A **cheek weld** score is derived from eye position vs. ideal; shown subtly, never as a HUD number by
  default (an optional assist can show it).

### 3.4 Interacting with the optic and gear

The player looks at a component (gaze raycast from the head camera) and uses the scroll wheel or click:

- **Elevation / windage turrets**: one scroll notch = one click (0.1 mil or 1/4 MOA). Audible and tactile
  click feedback. Turret markings are readable on the model. Multi-turn turrets show the revolution
  indicator. Zero stop prevents dialing below zero. Locking turrets must be unlocked first.
- **Parallax / side focus**: scroll to focus, sight picture sharpens and parallax error goes away.
- **Magnification ring / throw lever**: scroll changes power. FFP reticles scale, SFP reticles don't
  (and SFP holds are only correct at the calibrated power).
- **Illumination**: click on/off, scroll brightness.
- **Bipod**: scroll to cant/level; look at legs to extend/retract.
- **Rangefinder**: click to range, scroll to change mode (first/last target, scan).
- **Kestrel-style ballistic computer** (if carried): input range, it outputs a dial solution.

Using the scroll wheel to dial usually requires **W** (look over the scope) so the turret is in view. That
costs you your sight picture, which is the intended trade-off: dialing is slower but more accurate than
holding with the reticle.

### 3.5 Shooting fundamentals modeled

- **Natural point of aim**: when you release RMB, the rifle settles to where the support wants it. If
  your position is built off-target, the rifle drifts back.
- **Sway**: driven by breathing, heart rate (stress, exertion), position, and support quality. A tripod
  plus rear bag on a barricade is very stable; standing unsupported is not.
- **Trigger**: light trigger break with slight disturbance proportional to stress and support quality.
- **Recoil**: a physical impulse on the rifle against its supports. Properly loaded bipod plus correct
  rear bag means the rifle tracks straight back and you can see your own impact ("spot your shot").
  Poorly managed recoil means the scope jumps and you lose the picture.
- **Cant**: a canted rifle moves the point of impact. Bubble levels are a gear item.

## 4. Support gear and positions

| Support | Gameplay effect |
| --- | --- |
| None (offhand) | Max sway; fastest to deploy |
| Bipod | Pivot point, cant, loading; needs a flat surface |
| Rear bag | Fine elevation control by squeeze; reduces sway |
| Shooting bag / barricade bag | Lets the rifle rest on irregular surfaces (window sills, rooftops, car hoods, barricades) |
| Tripod + saddle / Arca clamp | Elevated stable platform, pan freely, setup time cost |
| Barricade / prop | Scenario objects with contact points; stable but constrained angles |

Positions (prone, kneeling, sitting, standing, rooftop, window) define head height and what supports are
valid. Moving between positions takes real time proportional to what you're carrying and whether you have
to pack up a tripod.

## 5. Ballistics and zeroing

Full design is in the tech plan. Gameplay-facing summary:

- Every round is simulated as a projectile in flight (no hitscan), with drag from a G7/G1 model and the
  round's ballistic coefficient, gravity, wind along the path, and air density.
- **Environmental inputs**: temperature, pressure / altitude, humidity, wind (speed, direction, gusts,
  variation by distance and terrain), light (mirage visibility).
- **Rifle/ammo inputs**: muzzle velocity and its spread (SD), temperature sensitivity of the powder,
  barrel twist (spin drift), sight height, zero range, intrinsic rifle/ammo precision (MOA cone),
  cold bore and barrel heating shift.
- **Scope inputs**: click value, tracking accuracy (cheap scopes can be slightly off), reticle subtensions.
- **Reading wind**: flags, vegetation, dust, smoke, rain, mirage through the scope. The spotter can call it.
- **Zeroing**: a short zero session can happen before any scenario. Shoot groups, dial to center, set zero
  stop. Zero persists per rifle/scope/ammo combination. Swapping ammo without re-zeroing shifts impact.
- **DOPE card**: auto-recorded as you shoot confirmed distances, or entered manually. Viewable in Tab.
- **Terminal ballistics**: energy at impact, penetration through materials (glass, drywall, car doors,
  brick), deflection, over-penetration, ricochet off steel. This feeds collateral risk.

Assist options (off by default for "realistic" difficulty): drop indicator, wind arrow, impact marker,
auto parallax.

## 6. World, NPCs, and crowds

The world reacts to the player. NPC types:

- **Civilians**: idle, commute, shop, flee. React to gunshots based on what they can hear and see:
  suppressed vs unsuppressed report, the supersonic crack passing near them, impacts near them, people
  falling. States: unaware → alert → panic (flee, hide, freeze, film on phone) → recovered.
- **Bystanders in danger**: civilians who must be protected, often between you and threats.
- **Police / first responders**: arrive over time, establish cordons, may misidentify the player if the
  player is reckless.
- **Threats**: type depends on scenario. In scenario one, infected. Later: armed hostiles, vehicles.
- **Teammates**: defenders inside the building, a spotter beside you, or a partner shooter.

Crowd behavior is driven by shared stimuli (gunshot sound events, impact events, threat proximity, panic
contagion between nearby civilians). Large crowds use a lightweight simulation for distant agents and full
AI for agents near the action (see tech plan).

## 7. Spotters and teammates

- **Spotter** (optional per scenario): sits beside you with a spotting scope or binoculars.
  - Calls range, wind holds, target descriptions using real spotter talk ("Target, red car, left side,
    four-two-five meters, wind hold point-four left").
  - Calls impacts: "Hit", "Miss, low left, point-three".
  - Can be **armed or unarmed**. An armed spotter can provide near security against threats closing on
    your position; an unarmed one needs protecting.
  - Skill level affects call accuracy.
- **Teammates**: e.g. defenders inside the building, a partner shooter on a team stage. Can request
  overwatch on a sector. Friendly fire is possible and punished.
- Future: voice/radio wheel to issue short commands (watch sector, call wind, cease fire).

## 8. Game modes

1. **Scenarios** (campaign spine): story-light situations with objectives. Some are wave defense, some are
   one-shot opportunities, some are protective overwatch.
2. **Match stages**: competition-style stages inspired by the formats Nick named:
   - *Hunter-style* (inspired by NRL Hunter): carry everything you'll use, unknown distances, must range,
     time-limited, cold bore first shot counts, rugged positions.
   - *PRS-style*: props and barricades, timed, multiple positions, known or semi-known distances.
   - *Team sniper*: two-person team stages, shooter/spotter role swaps, communication-heavy.
   In-game names will be original, not the real match names.
3. **Range / Zero**: free practice, zeroing, and DOPE building. Also the first prototype.

## 9. Loadout and gear constraints

- Kit has a **weight budget** and **slot budget** (rifle, optic, support gear, ammo, electronics,
  clothing/pack). Heavier kit means slower movement between positions and higher heart rate on arrival.
- Each scenario/stage states constraints, e.g. "Hunter-style: everything must be carried from the start
  point", "Building defense: you may stage gear in the building".
- Ammo is finite and chosen in advance by type and quantity. Mixing loads costs zero confidence.
- Electronics (rangefinder, Kestrel, thermal clip-on) use batteries.
- Gear list and launch catalog: [GEAR_CATALOG.md](GEAR_CATALOG.md).

## 10. Scenario 1: Urban building defense

**Working name:** *Holdout*

- **Setting**: a mid-size city block at dusk going into night. A six-story building (clinic or apartment
  block) with survivors and a few armed defenders inside. The player is on the roof and upper-floor
  windows with overwatch on three streets and a plaza.
- **Threat**: infected arriving in waves from multiple approaches, mixed in with fleeing civilians. The
  core tension is target identification at distance and in crowds, not volume of fire.
- **Distances**: 40 m to roughly 600 m, with a few long lanes down avenues.
- **Wind**: channeling between buildings, different at the street than at the roof line. Flags, trash,
  and smoke give cues.
- **Day/night**: night waves introduce clip-on thermal or night vision (gear choice), muzzle flash, and
  street-light-only visibility.
- **Spotter**: one, unarmed at first; armed variant on higher difficulty.
- **Objectives**: keep the building's ground entrances from being breached; escort survivors across the
  plaza to a vehicle; protect a responder unit when it arrives.
- **Consequences**: civilian hits, over-penetration through windows and cars, and panicked crowds
  blocking the defenders are all tracked in the debrief.
- **Resupply**: limited ammo and battery resupply between waves; repositioning between roof and windows.
- **Escalation**: wave composition changes (fast movers, ones that use cover, dense crowds at the end).

**Not a zombie game:** infected are a threat profile (behavior, speed, vulnerability rules) plugged into the
general scenario system. The same building and city block can be reused for human-threat scenarios.

## 11. Difficulty and assists

| Setting | Realistic | Standard | Assisted |
| --- | --- | --- | --- |
| Impact marker | Off (spot it yourself) | Brief | Always |
| Wind | Read cues | Spotter always accurate | Wind arrow |
| Parallax | Manual | Manual | Auto |
| Eye box | Full | Wider | Very wide |
| Ballistic computer | Must carry | Free | Free with hold overlay |

## 12. Debrief and progression

- Per-shot log: range, solution used, true solution, wind at time of shot, result, error breakdown
  (wind call, ranging, parallax, cant, flinch). This is how players actually learn.
- Progression is unlocking gear, scenarios, and stages. No stat upgrades to the shooter.

## 13. Open questions for Nick

1. Single-player only, or do you want co-op (spotter/shooter with a friend) on the roadmap?
2. How story-heavy should scenarios be?
3. Should the player ever move freely (walk around), or always hop between defined firing positions?
4. Legal posture on real brand names (see tech plan section 9): placeholder names in the prototype
   and pursue licenses later, or plan for fictional brands from the start?
