# SPR Game (working title)

A realistic, scenario-based precision rifle defense shooter. You hold a position with a real-world
precision rifle and competition gear, read the wind, range your targets, dial your turrets, and make
hits while the world around you reacts to every shot.

**Engine:** Unity 6.7 LTS (6000.7.0f1), HDRP. **Status:** Milestone 1, "Range Day" greybox prototype.

## Run the Range Day prototype

1. Clone this repo (GitHub Desktop is the easiest way).
2. In Unity Hub: **Add > Add project from disk**, pick the repo folder, and open it with **6000.7.0f1**.
3. The first open installs HDRP and the Input System automatically (watch the Console). If Unity asks to
   enable the new Input System backend and restart, click **Yes**.
4. Open **Window > Rendering > HDRP Wizard** and click **Fix All**.
5. **File > New Scene**, pick **Basic Outdoors (HDRP)**, and save it (e.g. `Assets/Scenes/RangeDay.unity`).
6. Menu **SPR > Add Range Day To Open Scene**, save, and press **Play**. Click in the Game view to capture the mouse.

### Controls

| Input | Action |
| --- | --- |
| Mouse | Look around (your head moves, the rifle stays put) |
| Hold right mouse | Move the rifle. Bring the scope in front of your eye; once you're behind the glass, head and rifle move together |
| W / A / D | Look over the scope / lean left / lean right |
| S (hold) | Come off the rifle for a wide view |
| Look at a turret, the parallax knob or the magnification ring + scroll | Adjust it |
| Z while looking at a turret | Set zero (re-index the cap to 0) |
| Left mouse | Fire |
| F | Cycle the bolt (HIT Pro) |
| Space (hold) | Breath hold. Steadier for about 5 seconds, then worse |
| Q (hold) | Load into the bipod (less muzzle jump, easier to spot your hit) |
| Shift (hold) | Fine movement |
| B | Laser rangefinder (where you're looking) |
| 1 / 2 / 3 / 4 | HIT Pro 6.5 CM / Mk 12 / MRGG-A 6.5 CM / MRGG-A 7.62 |
| T | Bullet trace on/off |
| G | Debug readout (true wind, eye box) |
| H | Hide help |
| Esc | Release the mouse |

## Documents

| Doc | What it covers |
| --- | --- |
| [docs/GDD.md](docs/GDD.md) | Game design: pillars, the decoupled head/rifle control scheme, shooting positions and support gear, ballistics and zeroing, NPCs and crowds, spotters and teammates, game modes, first scenario |
| [docs/GEAR_CATALOG.md](docs/GEAR_CATALOG.md) | Launch rifles (Mk 12 SPR, Mk 24 MRGG-A, Seekins Havak HIT Pro), scopes, reticles, turrets, support gear, suppressors, rangefinders, ammunition |
| [docs/TECH_PLAN.md](docs/TECH_PLAN.md) | Unity 6.7 + HDRP, the rendering feature list for a Ready or Not level of fidelity, architecture, ballistics solver, risks |
| [docs/MILESTONES.md](docs/MILESTONES.md) | Roadmap and what's built so far |

## Ballistics core

`Assets/SPR/Ballistics` is plain C# with no Unity dependency. Tests and a DOPE table printer run with the .NET 8 SDK:

```
dotnet run --project Tests/Ballistics.Tests
dotnet run --project Tests/Ballistics.Tests -- dope hitpro-65cm-147 --wind 10 --from 9 --max 1000
```
