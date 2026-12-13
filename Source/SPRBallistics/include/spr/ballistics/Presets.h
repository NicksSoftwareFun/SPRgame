// Starting-point loads and rifles from docs/GEAR_CATALOG.md.
// Values are approximate and must be checked against manufacturer data before release.
#pragma once
#include <string>
#include <vector>

#include "spr/ballistics/Ballistics.h"

namespace spr::ballistics::presets {

struct Preset {
    std::string id;
    std::string name;
    Load load;
    Rifle rifle;
};

inline std::vector<Preset> All() {
    auto make = [](std::string id, std::string name, DragModel m, double bc, double gr, double dia,
                   double len, double mv, double sd, double moa, double sight, double twist) {
        Preset p;
        p.id = std::move(id);
        p.name = std::move(name);
        p.load.bullet = {m, bc, gr, dia, len};
        p.load.muzzleVelocityFps = mv;
        p.load.mvSdFps = sd;
        p.load.precisionMoa = moa;
        p.load.tempSensFpsPerF = 0.5;
        p.rifle.sightHeightIn = sight;
        p.rifle.twistInPerTurn = twist;
        p.rifle.zeroRangeM = 100;
        return p;
    };
    return {
        make("mk12-mk262", "Mk 12 SPR 18in / Mk 262 Mod 1 77gr", DragModel::G7, 0.19, 77, 0.224, 0.995,
             2750, 12, 1.0, 2.6, 7),
        make("mrgga-65cm-140", "Mk 24 MRGG-A 14.5in / 6.5 CM 140gr", DragModel::G7, 0.32, 140, 0.264, 1.37,
             2500, 10, 1.0, 2.6, 8),
        make("mrgga-762-m118lr", "Mk 24 MRGG-A 14.5in / M118LR 175gr", DragModel::G7, 0.243, 175, 0.308,
             1.24, 2450, 12, 1.2, 2.6, 10),
        make("hitpro-65cm-147", "Havak HIT Pro 24in / 6.5 CM 147gr ELD-M", DragModel::G7, 0.351, 147,
             0.264, 1.43, 2700, 8, 0.6, 2.0, 8),
        make("hitpro-6gt-109", "Havak HIT Pro 24in / 6mm GT 109gr", DragModel::G7, 0.30, 109, 0.243, 1.25,
             2950, 7, 0.5, 2.0, 7.5),
        make("hitpro-308-175", "Havak HIT Pro 24in / .308 175gr", DragModel::G7, 0.243, 175, 0.308, 1.24,
             2600, 10, 0.75, 2.0, 10),
    };
}

}  // namespace spr::ballistics::presets
