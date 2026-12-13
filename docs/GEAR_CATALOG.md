# Gear Catalog (launch set)

All gear is data-driven (see TECH_PLAN.md section 5), so items can be added, retuned, or renamed without
code changes. Numbers marked "~" are approximate starting values and must be checked against manufacturer
data and a reference ballistic calculator before release.

> **Naming note:** real brand and product names are used here as the design reference. Shipping a game
> with them needs trademark/licensing review (some reticles, e.g. Horus designs, are separately licensed).
> The data layer keeps a display-name field so we can swap to fictional names if needed.

---

## 1. Launch rifles

### 1.1 Mk 12 SPR (Special Purpose Rifle), Mod 0 / Mod 1
- **Type:** semi-auto 5.56x45 precision rifle (AR-15 family)
- **Barrel:** ~18 in stainless match, 1:7 twist, free-floated
- **Role in game:** fast follow-ups, light recoil (easy to spot your own impacts), effective to ~600 m,
  wind-sensitive past that. Great teaching rifle.
- **Signature kit:** Mk 262 77 gr OTM ammunition; suppressor; bipod; a 2.5-10x or 3.5-10x class scope
- **Variants:** Mod 0 (period-correct, classic look) and Mod 1 (later rails/stock)

### 1.2 Mk 24 MRGG-A (Mid-Range Gas Gun, Assaulter), LMT
- **Type:** select-fire 7.62x51 / 6.5 Creedmoor gas gun, SOCOM's replacement for the Mk 17 SCAR-H
  (LMT contract Aug 2025, fielding from FY2026)
- **Barrel:** 14.5 in, quick-change barrel system: user can swap between 6.5 CM and 7.62 NATO in about a
  minute
- **Role in game:** compact, maneuverable, hard-hitting; the caliber swap is a gameplay system
  (change barrel = change ballistics and zero, re-confirm required). Shorter barrel means lower muzzle
  velocity than the bolt gun.
- **Signature kit:** LPVO or 4-20x class scope, suppressor, laser/illuminator

### 1.3 Seekins Precision Havak HIT Pro
- **Type:** bolt-action precision chassis rifle (PRS/NRL-style competition rifle)
- **Calibers (real):** 6mm GT, 6mm Creedmoor, 6.5 Creedmoor, 6.5 PRC, .260 Rem, .308 Win
  (also .223 Wylde in some listings)
- **Barrel:** 24 in, 416 stainless, M24 contour, 5R rifling, 5/8-24 thread
- **Chassis:** folding stock, tool-less length-of-pull and cheek adjustment, full-length Arca rail,
  M-LOK forend, barricade stop, AI-pattern magazines
- **Weight:** ~12 lb
- **Role in game:** the long-range competition rifle. Highest precision, longest reach, bolt cycling
  (F key) slows follow-ups. Caliber picked in loadout.

Future candidates: Mk 22 ASR (Barrett MRAD multi-caliber), Mk 1 MRGG-S (Geissele, 20 in, 6.5 CM/7.62),
M110A1 / CSASS, Accuracy International AT-X, an AR-10 based gas gun, a .22 LR trainer.

---

## 2. Scopes

| Scope | Class | Focal plane | Clicks | Notes / role |
| --- | --- | --- | --- | --- |
| Nightforce ATACR 4-20x50 F1 | Mid-range duty | FFP | 0.1 mil | SOCOM-contracted optic; versatile all-rounder |
| Nightforce ATACR 7-35x56 F1 | Long-range duty | FFP | 0.1 mil | Big glass, tight eye box at max power |
| Nightforce NX8 2.5-20x50 F1 | Compact precision | FFP | 0.1 mil | Lightweight, short; good for the MRGG-A |
| Nightforce NXS 2.5-10x32 | Classic SPR | SFP | 1/4 MOA or 0.1 mil | Era-appropriate for the Mk 12 |
| Leupold Mark 4 3.5-10x40 LR/T M3 | Classic SPR | SFP | 1 MOA BDC-style elevation | The Mk 12 Mod 0 look; bullet-drop turret teaches older techniques |
| Leupold Mark 5HD 5-25x56 | Long-range duty | FFP | 0.1 mil | Lighter than its peers, big zoom range |
| Schmidt & Bender PM II 5-25x56 | Long-range duty | FFP | 0.1 mil | Classic military precision optic |
| Vortex Razor HD Gen III 6-36x56 | PRS competition | FFP | 0.1 mil | Huge zoom, very popular on the PRS circuit |
| Zero Compromise ZC527 5-27x56 | PRS competition | FFP | 0.1 mil | Premium glass, generous eye box |
| Tangent Theta TT525P 5-25x56 | Premium tactical | FFP | 0.1 mil | Excellent turrets/tracking |
| Kahles K525i 5-25x56 | PRS competition | FFP | 0.1 mil | Left-side windage option |
| Vortex Razor HD Gen III 1-10x24 | LPVO | FFP | 0.1 mil | Close-to-mid; for the MRGG-A in urban stages |
| Nightforce ATACR 1-8x24 F1 | LPVO | FFP | 0.1 mil | Duty LPVO |
| Budget scope (fictional) | Entry | FFP | 0.1 mil | Imperfect tracking (e.g. 0.97 mil per mil), weak glass: a teaching item |

**Simulated scope parameters:** magnification range, objective size, exit pupil, eye relief, eye box
size vs. power, field of view, focal plane, click value, clicks per revolution, total elevation travel,
zero stop yes/no, turret lock yes/no, revolution indicator, parallax range (min focus), illumination
levels, tracking error, glass quality (contrast, chromatic aberration, low-light performance), weight,
length, mount height.

## 3. Reticles

| Reticle | Found in | Style |
| --- | --- | --- |
| Mil-XT | Nightforce ATACR/NX8 | Christmas-tree mil grid, fine center |
| MIL-C | Nightforce | Classic mil hash, open center |
| Tremor 3 | Various (Horus licensed) | Dense tree, wind dots; licensed design |
| H59 | Various (Horus licensed) | Dense grid; licensed design |
| EBR-7D | Vortex Razor Gen III | Mil tree with floating center dot |
| PR2-MIL | Leupold Mark 5HD | Simple mil hash |
| SKMR4 | Kahles | Mil tree with wind marks |
| MPCT3 | Zero Compromise | Competition mil tree |
| Gen3XR | Tangent Theta | Mil hash, thin lines |
| P4L / P4FL | Schmidt & Bender | Duplex-plus-mil |
| Mil-dot (classic) | Older scopes | Dots at 1 mil |
| BDC (5.56) | LPVOs | Bullet drop compensating stadia (correct only for its matching load) |

Reticles are authored as vector data (line/dot definitions in mils), rendered at the reticle plane.
FFP scales with magnification, SFP doesn't. Illuminated portions flagged per element.

## 4. Turrets

- Click value: 0.1 mil, 0.05 mil (fine), 1/4 MOA, 1/8 MOA
- Clicks per revolution: 100 (10 mil), 120 (12 mil), 150 (15 mil)
- Zero stop: yes/no; settable during zeroing
- Locking: push/pull lock or button lock
- Revolution indicator: pop-up pin, numbered rows, or none (you can get lost a turn up)
- Capped windage vs exposed windage
- Custom elevation turret (BDC turret) laser-etched for a specific load (Leupold CDS-style concept)

## 5. Support gear

| Item | Type | Notes |
| --- | --- | --- |
| Harris S-BRM | Bipod | Classic, swivels with notched legs |
| Atlas BT10 | Bipod | Cant and pan, legs to several angles |
| MDT Ckye-Pod | Bipod | Tall, wide range, heavy; a PRS favorite |
| Accu-Tac (WB-4 / SR-5 style) | Bipod | Wide stance, prone stability |
| Wiebad Fortune Cookie | Barricade bag | The PRS standard for props |
| Wiebad Mini Pillow / Tac Pillow | Barricade bag | Smaller, faster |
| Game Changer-style bag | Multi-use bag | Rests on almost anything |
| Rear squeeze bag | Rear bag | Fine elevation control |
| Armageddon Gear pump bag | Rear bag | Adjustable height |
| Really Right Stuff SOAR / tripod | Tripod | Most stable elevated rest; slowest setup |
| Leofoto / generic Arca tripod | Tripod | Lighter, less stiff |
| Tripod saddle / Arca clamp | Interface | Required to use tripod |
| Anti-cant bubble level | Accessory | Shows cant; reduces cant errors |

## 6. Suppressors

| Item | Fits | Effect |
| --- | --- | --- |
| KAC QDSS-NT4 | 5.56 (Mk 12) | Period-correct, quieter signature, slight POI shift |
| SureFire SOCOM-series | 5.56 / 7.62 | Duty can, quick-detach |
| Geissele Super Night Owl class / LMT-pattern duty can | 7.62 / 6.5 | For the gas guns |
| Thunder Beast Ultra series | Bolt guns | Light, competition use |

Gameplay: lower report (affects crowd reaction radius and threat detection), reduced flash, changes POI
and muzzle velocity a little (must be zeroed with it), adds weight/length, heats up (mirage off the can).

## 7. Optics accessories and electronics

| Item | Notes |
| --- | --- |
| Handheld laser rangefinder (Vectronix Terrapin / Sig KILO class) | Ranging with beam divergence: small or angled targets can return the background |
| Rangefinding binoculars (Leica Geovid / Sig Zulu6 class) | Spotting + ranging in one |
| Spotting scope (Swarovski STX / Vortex Razor HD class) | For spotters; reads mirage |
| Kestrel 5700 Elite-style weather meter with ballistic solver | Measures wind at your position only; gives firing solutions |
| Clip-on thermal (Trijicon Reap-IR / similar class) | Mounts in front of the day scope; night scenarios |
| Clip-on night vision (AN/PVS-30 class) | Same idea, image intensifier |
| IR laser / illuminator (PEQ-15 / NGAL class) | Marking for teammates; visible under NV |
| Scope cover / sunshade / killflash | Glint reduction (threats can spot you) |
| Data book / DOPE card / wrist coach | Your records |

## 8. Ammunition

| Load | Caliber | Bullet | G7 BC (~) | MV (~) | Notes |
| --- | --- | --- | --- | --- | --- |
| Mk 262 Mod 1 | 5.56x45 | 77 gr OTM | 0.19 | 2,750 fps (18 in) | The Mk 12's signature load |
| M855A1 | 5.56x45 | 62 gr EPR | 0.15 | 2,950 fps | Better barrier penetration, worse precision |
| 77 gr TMK match | 5.56x45 | 77 gr | 0.20 | 2,750 fps | Commercial match |
| M118LR | 7.62x51 | 175 gr OTM | 0.24 | ~2,450 fps (14.5 in) | Standard long-range 7.62 |
| Mk 316 Mod 0 | 7.62x51 | 175 gr OTM | 0.24 | ~2,450 fps (14.5 in) | Low-flash, tighter spec |
| M80A1 | 7.62x51 | 130 gr EPR | 0.16 | ~2,650 fps | General purpose, barrier |
| 140 gr ELD-M match | 6.5 CM | 140 gr | 0.32 | 2,700 (24 in) / ~2,500 (14.5 in) | Standard 6.5 load |
| 147 gr ELD-M match | 6.5 CM | 147 gr | 0.35 | 2,700 (24 in) | Higher BC, PRS staple |
| 147 gr ELD-M | 6.5 PRC | 147 gr | 0.35 | ~2,900 (24 in) | Magnum-adjacent reach |
| 109 gr match | 6mm GT | 109 gr | 0.30 | ~2,950 (24 in) | Low recoil, see your hits; PRS favorite |
| 108 gr ELD-M | 6mm CM | 108 gr | 0.27 | ~2,950 (24 in) | |
| 175 gr match | .308 Win | 175 gr | 0.24 | ~2,600 (24 in) | |
| Handloads | various | | | | Later: SD, ES, temperature sensitivity are tunable stats |

**Per-load stats:** bullet mass, diameter, length (for spin drift / stability), G1 and G7 BC (or a custom
drag curve), MV at reference temperature, MV standard deviation, temperature sensitivity (fps per °F),
intrinsic group size (MOA), terminal penetration class, tracer yes/no, price/availability per scenario.

## 9. Clothing and carry (later)

Pack (weight/slot budget), plate carrier (weight, protects vs. armed threats), shooting mat, gloves
(cold-weather dexterity), hearing protection with comms (spotter call clarity).
