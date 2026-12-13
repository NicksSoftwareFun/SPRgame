// Dependency-free tests for SPRBallistics. Exit code 0 = all passed.
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <string>
#include <vector>

#include "spr/ballistics/Presets.h"

using namespace spr::ballistics;

static int g_failures = 0;
static int g_checks = 0;
#define CHECK_NEAR(actual, expected, tol, what)                                                   \
    do {                                                                                          \
        ++g_checks;                                                                               \
        const double a_ = (actual), e_ = (expected);                                              \
        if (!(std::fabs(a_ - e_) <= (tol))) {                                                     \
            ++g_failures;                                                                         \
            std::printf("FAIL %s:%d %s: got %.5f expected %.5f (tol %.5f)\n", __FILE__, __LINE__, \
                        std::string(what).c_str(), a_, e_, (double)(tol));                        \
        }                                                                                         \
    } while (0)
#define CHECK(cond, what)                                                                  \
    do {                                                                                   \
        ++g_checks;                                                                        \
        if (!(cond)) {                                                                     \
            ++g_failures;                                                                  \
            std::printf("FAIL %s:%d %s\n", __FILE__, __LINE__, std::string(what).c_str()); \
        }                                                                                  \
    } while (0)

static presets::Preset Get(const std::string& id) {
    for (auto& p : presets::All())
        if (p.id == id) return p;
    std::printf("missing preset %s\n", id.c_str());
    std::exit(2);
}

struct RefRow { double r, dropMil, windMil, tof; };
struct RefCase { const char* id; std::vector<RefRow> rows; };
static const std::vector<RefCase> kReference = {
#include "reference_data.inc"
};

static void TestAtmosphere() {
    auto a = Atmosphere::Standard();
    CHECK_NEAR(a.DensityKgM3(), 1.2250, 0.001, "ICAO sea-level density");
    CHECK_NEAR(a.SpeedOfSoundMps(), 340.3, 0.2, "ICAO speed of sound");
    auto hi = Atmosphere::AtAltitude(1500, 15, 0);
    CHECK_NEAR(hi.stationPressurePa, 84556, 50, "pressure at 1500 m");
    auto humid = a;
    humid.relativeHumidity = 1.0;
    CHECK(humid.DensityKgM3() < a.DensityKgM3(), "humid air is less dense");
}

static void TestDragTables() {
    CHECK_NEAR(DragCoefficient(DragModel::G7, 0.0), 0.1198, 1e-6, "G7 Cd at Mach 0");
    CHECK_NEAR(DragCoefficient(DragModel::G1, 0.0), 0.2629, 1e-6, "G1 Cd at Mach 0");
    CHECK(DragCoefficient(DragModel::G7, 1.0) > DragCoefficient(DragModel::G7, 0.8), "transonic rise");
}

// Compare against an independent implementation (py-ballisticcalc), see generate_reference.py.
static void TestAgainstReference() {
    Solver solver;
    for (const auto& rc : kReference) {
        auto p = Get(rc.id);
        ShotConditions cond;
        cond.atmosphere = Atmosphere::Standard();
        cond.wind = UniformWind(10 * units::kMphToMps, 9);
        cond.enableSpinDrift = false;
        cond.enableAeroJump = false;
        const double zero = solver.SolveZeroAngle(p.load, p.rifle, cond.atmosphere);
        std::vector<double> ranges;
        for (auto& r : rc.rows) ranges.push_back(r.r);
        auto pts = solver.Fly(p.load, p.rifle, cond, zero, 0, ranges);
        CHECK(pts.size() == rc.rows.size(), std::string(rc.id) + " sample count");
        for (size_t i = 0; i < pts.size() && i < rc.rows.size(); ++i) {
            const auto& ref = rc.rows[i];
            const std::string tag = std::string(rc.id) + " @" + std::to_string((int)ref.r) + "m";
            CHECK_NEAR(pts[i].dropMil, ref.dropMil, 0.02, tag + " drop mil");
            CHECK_NEAR(pts[i].windageMil, ref.windMil, 0.02, tag + " windage mil");
            CHECK_NEAR(pts[i].timeS, ref.tof, 0.01 * ref.tof + 0.002, tag + " time of flight");
        }
    }
}

static void TestZeroAndSolution() {
    Solver solver;
    auto p = Get("hitpro-65cm-147");
    ShotConditions cond;
    const double zero = solver.SolveZeroAngle(p.load, p.rifle, cond.atmosphere);
    auto pts = solver.Fly(p.load, p.rifle, cond, zero, 0, {100});
    CHECK_NEAR(pts[0].dropM, 0.0, 1e-4, "zero hits the line of sight at 100 m");

    auto sol = solver.Solve(p.load, p.rifle, cond, zero, 800);
    CHECK(sol.elevationMil > 5 && sol.elevationMil < 9, "800 m elevation in a sane range");
    auto check = solver.Fly(p.load, p.rifle, cond, zero + sol.elevationMil / 1000.0,
                            sol.windageMil / 1000.0, {800});
    CHECK_NEAR(check[0].dropM, 0.0, 0.01, "dialed solution impacts within 1 cm vertically");
    CHECK_NEAR(check[0].windageM, 0.0, 0.01, "dialed solution impacts within 1 cm horizontally");
    CHECK(sol.ElevationClicks(0.1) == (int)std::lround(sol.elevationMil * 10), "click rounding");
}

static void TestEffects() {
    Solver solver;
    auto p = Get("hitpro-65cm-147");
    ShotConditions calm;
    const double zero = solver.SolveZeroAngle(p.load, p.rifle, calm.atmosphere);
    auto base = solver.Solve(p.load, p.rifle, calm, zero, 1000);

    CHECK(base.windageMil < 0, "right-hand twist spin drift needs left windage correction");
    ShotConditions noSpin = calm;
    noSpin.enableSpinDrift = false;
    CHECK_NEAR(solver.Solve(p.load, p.rifle, noSpin, zero, 1000).windageMil, 0.0, 1e-3, "no drift, no wind");

    ShotConditions cold = calm;
    cold.atmosphere.temperatureC = -10;
    cold.atmosphere.powderTempC = -10;
    CHECK(solver.Solve(p.load, p.rifle, cold, zero, 1000).elevationMil > base.elevationMil,
          "cold, dense air and slow powder need more elevation");

    ShotConditions high = calm;
    high.atmosphere = Atmosphere::AtAltitude(2000, 15, 0);
    CHECK(solver.Solve(p.load, p.rifle, high, zero, 1000).elevationMil < base.elevationMil,
          "thin air at altitude needs less elevation");

    ShotConditions uphill = calm;
    uphill.lookAngleDeg = 20;
    CHECK(solver.Solve(p.load, p.rifle, uphill, zero, 600).elevationMil <
              solver.Solve(p.load, p.rifle, calm, zero, 600).elevationMil,
          "angled shot needs less elevation (rifleman's rule)");

    ShotConditions leftWind = noSpin, rightWind = noSpin;
    leftWind.wind = UniformWind(4.47, 9);
    rightWind.wind = UniformWind(4.47, 3);
    auto l = solver.Solve(p.load, p.rifle, leftWind, zero, 600);
    auto r = solver.Solve(p.load, p.rifle, rightWind, zero, 600);
    CHECK(l.windageMil < 0 && r.windageMil > 0, "hold into the wind");
    CHECK_NEAR(l.windageMil, -r.windageMil, 1e-3, "wind is symmetric without spin drift");
    CHECK(l.elevationMil < r.elevationMil, "aero jump: wind from left lifts a right-twist bullet");

    ShotConditions north = calm;
    north.earth.enableCoriolis = true;
    north.earth.latitudeDeg = 45;
    auto cor = solver.Solve(p.load, p.rifle, north, zero, 1000);
    CHECK(cor.windageMil < base.windageMil, "northern-hemisphere Coriolis deflects right");
    CHECK(std::fabs(cor.windageMil - base.windageMil) < 0.15, "Coriolis is small at 1000 m");
}

static void TestRandomness() {
    auto p = Get("mk12-mk262");
    ShotRng a(42), b(42);
    auto pa = a.Sample(p.load), pb = b.Sample(p.load);
    CHECK(pa.mvDeltaFps == pb.mvDeltaFps && pa.elevationRad == pb.elevationRad, "seeded shots repeat");
    ShotRng rng(7);
    double sum = 0, sum2 = 0;
    const int n = 20000;
    for (int i = 0; i < n; ++i) {
        const double d = rng.Sample(p.load).mvDeltaFps;
        sum += d;
        sum2 += d * d;
    }
    CHECK_NEAR(std::sqrt(sum2 / n - (sum / n) * (sum / n)), p.load.mvSdFps, 0.3, "MV standard deviation");
}

int main() {
    TestAtmosphere();
    TestDragTables();
    TestAgainstReference();
    TestZeroAndSolution();
    TestEffects();
    TestRandomness();
    std::printf("%d checks, %d failures\n", g_checks, g_failures);
    return g_failures == 0 ? 0 : 1;
}
