#include "spr/ballistics/Ballistics.h"

#include <algorithm>
#include <cmath>

#include "spr/ballistics/DragTables.h"

namespace spr::ballistics {

namespace {
constexpr double kPi = 3.14159265358979323846;
constexpr double kG = 9.80665;
constexpr double kRd = 287.058;   // dry air gas constant
constexpr double kRv = 461.495;   // water vapour gas constant
constexpr double kEarthOmega = 7.2921159e-5;

template <size_t N>
double Interp(const std::array<tables::CdPoint, N>& t, double mach) {
    if (mach <= t.front().mach) return t.front().cd;
    if (mach >= t.back().mach) return t.back().cd;
    auto it = std::upper_bound(t.begin(), t.end(), mach,
                               [](double m, const tables::CdPoint& p) { return m < p.mach; });
    const auto& hi = *it;
    const auto& lo = *(it - 1);
    const double f = (mach - lo.mach) / (hi.mach - lo.mach);
    return lo.cd + f * (hi.cd - lo.cd);
}

struct State {
    Vec3 p;
    Vec3 v;
};
}  // namespace

double Vec3::Length() const { return std::sqrt(x * x + y * y + z * z); }
Vec3 Cross(const Vec3& a, const Vec3& b) {
    return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x};
}

double DragCoefficient(DragModel model, double mach) {
    return model == DragModel::G1 ? Interp(tables::kG1, mach) : Interp(tables::kG7, mach);
}

// ---------------------------------------------------------------- atmosphere
Atmosphere Atmosphere::AtAltitude(double altitudeM, double temperatureC, double relativeHumidity) {
    Atmosphere a;
    a.temperatureC = temperatureC;
    a.powderTempC = temperatureC;
    a.relativeHumidity = relativeHumidity;
    a.stationPressurePa = 101325.0 * std::pow(1.0 - 2.25577e-5 * altitudeM, 5.25588);
    return a;
}

double Atmosphere::DensityKgM3() const {
    const double tk = temperatureC + 273.15;
    // Saturation vapour pressure (Buck 1981), Pa.
    const double es =
        611.21 * std::exp((18.678 - temperatureC / 234.5) * (temperatureC / (257.14 + temperatureC)));
    const double pv = std::clamp(relativeHumidity, 0.0, 1.0) * es;
    const double pd = stationPressurePa - pv;
    return pd / (kRd * tk) + pv / (kRv * tk);
}

double Atmosphere::SpeedOfSoundMps() const {
    return std::sqrt(1.4 * kRd * (temperatureC + 273.15));
}

WindField UniformWind(double speedMps, double fromClock) {
    const double theta = fromClock * 30.0 * kPi / 180.0;
    const Vec3 v{-speedMps * std::cos(theta), 0.0, -speedMps * std::sin(theta)};
    return [v](const Vec3&, double) { return v; };
}

// ---------------------------------------------------------------- randomness
ShotPerturbation ShotRng::Sample(const Load& load) {
    std::normal_distribution<double> unit(0.0, 1.0);
    ShotPerturbation p;
    p.mvDeltaFps = load.mvSdFps * unit(rng_);
    // Mean extreme spread of a 5-shot group from a circular normal is ~3.08 sigma (per axis).
    const double sigmaRad = (load.precisionMoa / 3.08) / 60.0 * kPi / 180.0;
    p.elevationRad = sigmaRad * unit(rng_);
    p.windageRad = sigmaRad * unit(rng_);
    return p;
}

int FiringSolution::ElevationClicks(double clickMil) const {
    return static_cast<int>(std::lround(elevationMil / clickMil));
}
int FiringSolution::WindageClicks(double clickMil) const {
    return static_cast<int>(std::lround(windageMil / clickMil));
}

// ---------------------------------------------------------------- solver
double Solver::MillerStability(const Load& load, const Rifle& rifle, const Atmosphere& atmo) {
    const auto& b = load.bullet;
    const double t = rifle.twistInPerTurn / b.diameterIn;  // calibers per turn
    const double l = b.lengthIn / b.diameterIn;            // length in calibers
    double sg = 30.0 * b.massGrains /
                (t * t * std::pow(b.diameterIn, 3) * l * (1.0 + l * l));
    sg *= std::cbrt(load.muzzleVelocityFps / 2800.0);
    const double tempF = units::CtoF(atmo.temperatureC);
    const double inHg = atmo.stationPressurePa / units::kInHgToPa;
    sg *= ((tempF + 460.0) / 519.0) * (29.92 / inHg);
    return sg;
}

std::vector<TrajectoryPoint> Solver::Fly(const Load& load, const Rifle& rifle, const ShotConditions& cond,
                                         double boreElevationRad, double boreWindageRad,
                                         const std::vector<double>& sampleRangesM,
                                         const ShotPerturbation& perturb) const {
    std::vector<TrajectoryPoint> out;
    if (sampleRangesM.empty()) return out;

    const auto& atmo = cond.atmosphere;
    const double rho = atmo.DensityKgM3();
    const double sos = atmo.SpeedOfSoundMps();
    const double massKg = load.bullet.massGrains * units::kGrainToKg;
    const double bcKg = load.bullet.bc * units::kBcLbIn2ToKgM2;
    const double dragK = 0.5 * rho * (kPi / 4.0) / bcKg;  // a = dragK * Cd * |v| * v

    const double look = cond.lookAngleDeg * kPi / 180.0;
    const Vec3 gravity{-kG * std::sin(look), -kG * std::cos(look), 0.0};

    Vec3 omega{};
    if (cond.earth.enableCoriolis) {
        const double lat = cond.earth.latitudeDeg * kPi / 180.0;
        const double az = cond.earth.azimuthDeg * kPi / 180.0;
        omega = {kEarthOmega * std::cos(lat) * std::cos(az), kEarthOmega * std::sin(lat),
                 -kEarthOmega * std::cos(lat) * std::sin(az)};
    }

    const double powderTempF = units::CtoF(atmo.powderTempC);
    const double mvFps = load.muzzleVelocityFps +
                         load.tempSensFpsPerF * (powderTempF - load.mvRefTempF) + perturb.mvDeltaFps;
    const double mv = mvFps * units::kFpsToMps;

    Load effLoad = load;
    effLoad.muzzleVelocityFps = mvFps;
    const double sg = MillerStability(effLoad, rifle, atmo);
    const double twistSign = rifle.rightHandTwist ? 1.0 : -1.0;

    double elev = boreElevationRad + perturb.elevationRad;
    const double wind = boreWindageRad + perturb.windageRad;

    // Aerodynamic jump from crosswind at the muzzle (Litz): MOA per mph of crosswind.
    if (cond.enableAeroJump && cond.wind) {
        const double crossMph = cond.wind({0, 0, 0}, 0).z / units::kMphToMps;
        const double lCal = load.bullet.lengthIn / load.bullet.diameterIn;
        const double jumpMoaPerMph = 0.01 * sg - 0.0024 * lCal + 0.032;
        elev += twistSign * jumpMoaPerMph * crossMph / 60.0 * kPi / 180.0;
    }

    const double h = rifle.sightHeightIn * units::kInchToM;
    State s{{0, 0, 0},
            {mv * std::cos(elev) * std::cos(wind), mv * std::sin(elev), mv * std::cos(elev) * std::sin(wind)}};

    auto accel = [&](const State& st, double t) {
        Vec3 air = cond.wind ? cond.wind(st.p, t) : Vec3{};
        Vec3 vrel = st.v - air;
        const double speed = vrel.Length();
        const double cd = DragCoefficient(load.bullet.model, speed / sos);
        Vec3 a = vrel * (-dragK * cd * speed) + gravity;
        if (cond.earth.enableCoriolis) a = a - Cross(omega, st.v) * 2.0;
        return a;
    };

    const double dt = settings_.timeStepS;
    double t = 0;
    size_t next = 0;
    while (next < sampleRangesM.size() && t < settings_.maxTimeS) {
        // RK4 step.
        const State s0 = s;
        const Vec3 k1v = accel(s0, t), k1p = s0.v;
        const State s1{s0.p + k1p * (dt / 2), s0.v + k1v * (dt / 2)};
        const Vec3 k2v = accel(s1, t + dt / 2), k2p = s1.v;
        const State s2{s0.p + k2p * (dt / 2), s0.v + k2v * (dt / 2)};
        const Vec3 k3v = accel(s2, t + dt / 2), k3p = s2.v;
        const State s3{s0.p + k3p * dt, s0.v + k3v * dt};
        const Vec3 k4v = accel(s3, t + dt), k4p = s3.v;
        s.p = s0.p + (k1p + k2p * 2 + k3p * 2 + k4p) * (dt / 6);
        s.v = s0.v + (k1v + k2v * 2 + k3v * 2 + k4v) * (dt / 6);
        const double t0 = t;
        t += dt;

        while (next < sampleRangesM.size() && s.p.x >= sampleRangesM[next]) {
            const double r = sampleRangesM[next];
            const double f = (r - s0.p.x) / (s.p.x - s0.p.x);
            const Vec3 p = s0.p + (s.p - s0.p) * f;
            const Vec3 v = s0.v + (s.v - s0.v) * f;
            TrajectoryPoint tp;
            tp.rangeM = r;
            tp.timeS = t0 + dt * f;
            tp.velocityMps = v.Length();
            tp.mach = tp.velocityMps / sos;
            tp.energyJ = 0.5 * massKg * tp.velocityMps * tp.velocityMps;
            tp.dropM = p.y - h;
            tp.windageM = p.z;
            if (cond.enableSpinDrift) {
                const double driftIn = 1.25 * (sg + 1.2) * std::pow(tp.timeS, 1.83);
                tp.windageM += twistSign * driftIn * units::kInchToM;
            }
            if (r > 0) {
                const double dRad = std::atan(tp.dropM / r);
                const double wRad = std::atan(tp.windageM / r);
                tp.dropMil = units::RadToMil(dRad);
                tp.windageMil = units::RadToMil(wRad);
                tp.dropMoa = units::RadToMoa(dRad);
                tp.windageMoa = units::RadToMoa(wRad);
            }
            out.push_back(tp);
            ++next;
        }
        if (s.v.Length() < settings_.minVelocityMps) break;
    }
    return out;
}

double Solver::SolveZeroAngle(const Load& load, const Rifle& rifle, const Atmosphere& zeroAtmo) const {
    ShotConditions cond;
    cond.atmosphere = zeroAtmo;
    cond.enableSpinDrift = false;
    cond.enableAeroJump = false;
    const double r = rifle.zeroRangeM;
    // Initial guess: line up bore with the point where the LOS is at r.
    double angle = std::atan(rifle.sightHeightIn * units::kInchToM / r);
    for (int i = 0; i < 20; ++i) {
        auto pts = Fly(load, rifle, cond, angle, 0.0, {r});
        if (pts.empty()) break;
        const double err = pts[0].dropM;  // + means above LOS
        angle -= std::atan(err / r);
        if (std::abs(err) < 1e-6) break;
    }
    return angle;
}

FiringSolution Solver::Solve(const Load& load, const Rifle& rifle, const ShotConditions& cond,
                             double zeroAngleRad, double rangeM) const {
    FiringSolution sol;
    sol.rangeM = rangeM;
    double elev = 0, wind = 0;  // dialed corrections, radians
    // Iterate: dial the observed miss, re-fly, refine.
    for (int i = 0; i < 4; ++i) {
        auto pts = Fly(load, rifle, cond, zeroAngleRad + elev, wind, {rangeM});
        if (pts.empty()) return sol;
        const auto& p = pts[0];
        elev -= std::atan(p.dropM / rangeM);
        wind -= std::atan(p.windageM / rangeM);
        sol.timeOfFlightS = p.timeS;
        sol.impactVelocityMps = p.velocityMps;
        sol.impactEnergyJ = p.energyJ;
        if (std::abs(p.dropM) < 1e-4 && std::abs(p.windageM) < 1e-4) break;
    }
    sol.elevationMil = units::RadToMil(elev);
    sol.windageMil = units::RadToMil(wind);
    sol.elevationMoa = units::RadToMoa(elev);
    sol.windageMoa = units::RadToMoa(wind);
    return sol;
}

}  // namespace spr::ballistics
