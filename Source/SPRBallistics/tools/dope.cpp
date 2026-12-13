// Prints a DOPE table for a preset load, for sanity-checking against other ballistic calculators.
//
// Usage: dope [preset] [--wind MPH] [--from CLOCK] [--temp F] [--alt FT] [--zero YD]
//             [--max YD] [--step YD] [--meters] [--no-spin]
// Example: dope hitpro-65cm-147 --wind 10 --from 9 --max 1000
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <string>

#include "spr/ballistics/Presets.h"

using namespace spr::ballistics;

int main(int argc, char** argv) {
    std::string id = "hitpro-65cm-147";
    double windMph = 10, fromClock = 9, tempF = 59, altFt = 0, zero = 100, maxR = 1000, step = 100;
    bool meters = false, spin = true;
    for (int i = 1; i < argc; ++i) {
        auto next = [&]() { return i + 1 < argc ? std::atof(argv[++i]) : 0.0; };
        if (!std::strcmp(argv[i], "--wind")) windMph = next();
        else if (!std::strcmp(argv[i], "--from")) fromClock = next();
        else if (!std::strcmp(argv[i], "--temp")) tempF = next();
        else if (!std::strcmp(argv[i], "--alt")) altFt = next();
        else if (!std::strcmp(argv[i], "--zero")) zero = next();
        else if (!std::strcmp(argv[i], "--max")) maxR = next();
        else if (!std::strcmp(argv[i], "--step")) step = next();
        else if (!std::strcmp(argv[i], "--meters")) meters = true;
        else if (!std::strcmp(argv[i], "--no-spin")) spin = false;
        else if (argv[i][0] != '-') id = argv[i];
    }

    const presets::Preset* preset = nullptr;
    auto all = presets::All();
    for (auto& p : all) if (p.id == id) preset = &p;
    if (!preset) {
        std::fprintf(stderr, "Unknown preset '%s'. Available:\n", id.c_str());
        for (auto& p : all) std::fprintf(stderr, "  %-18s %s\n", p.id.c_str(), p.name.c_str());
        return 1;
    }

    const double unitM = meters ? 1.0 : units::kYardToM;
    const char* unitName = meters ? "m" : "yd";
    Rifle rifle = preset->rifle;
    rifle.zeroRangeM = zero * unitM;

    ShotConditions cond;
    cond.atmosphere = Atmosphere::AtAltitude(altFt * 0.3048, units::FtoC(tempF), 0.5);
    cond.wind = UniformWind(windMph * units::kMphToMps, fromClock);
    cond.enableSpinDrift = spin;

    Solver solver;
    const double zeroAngle = solver.SolveZeroAngle(preset->load, rifle, cond.atmosphere);

    std::printf("%s\n", preset->name.c_str());
    std::printf("Zero %.0f %s | %.0f F | %.0f ft | wind %.0f mph from %.0f o'clock | Sg %.2f\n\n", zero,
                unitName, tempF, altFt, windMph, fromClock,
                Solver::MillerStability(preset->load, rifle, cond.atmosphere));
    std::printf("%6s  %8s %8s  %8s %8s  %6s  %6s  %7s\n", unitName, "Elev mil", "Elev MOA", "Wind mil",
                "Wind MOA", "TOF s", "fps", "ft-lb");
    for (double r = step; r <= maxR + 1e-9; r += step) {
        auto s = solver.Solve(preset->load, rifle, cond, zeroAngle, r * unitM);
        std::printf("%6.0f  %8.1f %8.1f  %8.1f %8.1f  %6.2f  %6.0f  %7.0f\n", r, s.elevationMil,
                    s.elevationMoa, s.windageMil, s.windageMoa, s.timeOfFlightS,
                    s.impactVelocityMps / units::kFpsToMps, s.impactEnergyJ * 0.737562);
    }
    return 0;
}
