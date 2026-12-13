// SPRBallistics: engine-independent point-mass (3-DOF) exterior ballistics.
//
// Frame: x = downrange along the line of sight, y = up (perpendicular to LOS), z = right.
// All internal math is SI (m, s, kg, K, Pa). Helpers convert from shooter units.
#pragma once

#include <cstdint>
#include <functional>
#include <optional>
#include <random>
#include <vector>

namespace spr::ballistics {

// ---------------------------------------------------------------- math
struct Vec3 {
    double x = 0, y = 0, z = 0;
    Vec3 operator+(const Vec3& o) const { return {x + o.x, y + o.y, z + o.z}; }
    Vec3 operator-(const Vec3& o) const { return {x - o.x, y - o.y, z - o.z}; }
    Vec3 operator*(double s) const { return {x * s, y * s, z * s}; }
    double Length() const;
};
Vec3 Cross(const Vec3& a, const Vec3& b);

// ---------------------------------------------------------------- units
namespace units {
constexpr double kGrainToKg = 6.479891e-5;
constexpr double kInchToM = 0.0254;
constexpr double kFpsToMps = 0.3048;
constexpr double kMphToMps = 0.44704;
constexpr double kYardToM = 0.9144;
constexpr double kInHgToPa = 3386.389;
constexpr double kBcLbIn2ToKgM2 = 703.0696;  // 1 lb/in^2 in kg/m^2
inline double FtoC(double f) { return (f - 32.0) * 5.0 / 9.0; }
inline double CtoF(double c) { return c * 9.0 / 5.0 + 32.0; }
// True milliradians and MOA from an angle in radians.
inline double RadToMil(double r) { return r * 1000.0; }
inline double RadToMoa(double r) { return r * 180.0 / 3.14159265358979323846 * 60.0; }
}  // namespace units

// ---------------------------------------------------------------- inputs
enum class DragModel { G1, G7 };

struct Bullet {
    DragModel model = DragModel::G7;
    double bc = 0.3;            // lb/in^2, for the chosen drag model
    double massGrains = 140;
    double diameterIn = 0.264;
    double lengthIn = 1.37;     // for spin drift / stability
};

struct Load {
    Bullet bullet;
    double muzzleVelocityFps = 2700;   // at reference powder temperature
    double mvRefTempF = 59;
    double tempSensFpsPerF = 0.0;      // MV change per degree F of powder temperature
    double mvSdFps = 8;                // shot-to-shot standard deviation
    double precisionMoa = 0.6;         // intrinsic 5-shot group size (rifle + ammo)
};

struct Rifle {
    double sightHeightIn = 2.0;        // bore centerline to scope centerline
    double twistInPerTurn = 8.0;       // e.g. 8 for 1:8
    bool rightHandTwist = true;
    double zeroRangeM = 100;
};

struct Atmosphere {
    double temperatureC = 15.0;
    double stationPressurePa = 101325.0;  // absolute pressure at the shooter, not sea-level corrected
    double relativeHumidity = 0.0;        // 0..1
    double powderTempC = 15.0;

    // ICAO standard sea level.
    static Atmosphere Standard() { return {}; }
    // Pressure from altitude using the standard lapse model.
    static Atmosphere AtAltitude(double altitudeM, double temperatureC, double relativeHumidity);

    double DensityKgM3() const;
    double SpeedOfSoundMps() const;
};

// Wind as a function of position (frame above) and time of flight. Returns air velocity, m/s.
// +z is blowing toward the right (i.e. a wind "from the left", 9 o'clock).
using WindField = std::function<Vec3(const Vec3& position, double time)>;
WindField UniformWind(double speedMps, double fromClock /* 3 = from right, 9 = from left, 12 = head */);

struct Earth {
    bool enableCoriolis = false;
    double latitudeDeg = 40.0;
    double azimuthDeg = 0.0;  // direction of fire, clockwise from true north
};

struct ShotConditions {
    Atmosphere atmosphere;
    WindField wind;                 // may be empty = no wind
    double lookAngleDeg = 0.0;      // + uphill
    Earth earth;
    bool enableSpinDrift = true;
    bool enableAeroJump = true;
};

// Per-shot random perturbation, sampled with ShotRng.
struct ShotPerturbation {
    double mvDeltaFps = 0;
    double elevationRad = 0;  // dispersion cone
    double windageRad = 0;
};

class ShotRng {
public:
    explicit ShotRng(uint64_t seed) : rng_(seed) {}
    ShotPerturbation Sample(const Load& load);
private:
    std::mt19937_64 rng_;
};

// ---------------------------------------------------------------- outputs
struct TrajectoryPoint {
    double rangeM = 0;
    double timeS = 0;
    double velocityMps = 0;
    double mach = 0;
    double energyJ = 0;
    double dropM = 0;         // vertical offset from line of sight (+ above), metres
    double windageM = 0;      // horizontal offset from line of sight (+ right), metres
    double dropMil = 0;       // offset as angle; to correct, dial the opposite sign
    double windageMil = 0;
    double dropMoa = 0;
    double windageMoa = 0;
};

struct FiringSolution {
    double rangeM = 0;
    double elevationMil = 0;  // dial/hold UP by this much (positive = up)
    double windageMil = 0;    // dial/hold RIGHT by this much (positive = right)
    double elevationMoa = 0;
    double windageMoa = 0;
    double timeOfFlightS = 0;
    double impactVelocityMps = 0;
    double impactEnergyJ = 0;
    int ElevationClicks(double clickMil) const;
    int WindageClicks(double clickMil) const;
};

// ---------------------------------------------------------------- solver
struct SolverSettings {
    double timeStepS = 0.0005;
    double maxTimeS = 6.0;
    double minVelocityMps = 100.0;
};

class Solver {
public:
    explicit Solver(SolverSettings s = {}) : settings_(s) {}

    // Bore elevation (radians, relative to the line of sight) that puts the bullet on the LOS at
    // rifle.zeroRangeM under the given zeroing conditions. No wind, no look angle.
    double SolveZeroAngle(const Load& load, const Rifle& rifle, const Atmosphere& zeroAtmo) const;

    // Fly one shot. boreElevationRad/boreWindageRad are relative to the LOS (include the zero angle
    // plus any dialed correction). Samples are taken at each range in sampleRangesM (ascending).
    std::vector<TrajectoryPoint> Fly(const Load& load, const Rifle& rifle, const ShotConditions& cond,
                                     double boreElevationRad, double boreWindageRad,
                                     const std::vector<double>& sampleRangesM,
                                     const ShotPerturbation& perturb = {}) const;

    // Firing solution for a target at rangeM, given a rifle zeroed with zeroAngleRad.
    FiringSolution Solve(const Load& load, const Rifle& rifle, const ShotConditions& cond,
                         double zeroAngleRad, double rangeM) const;

    // Miller stability factor (used for spin drift and aerodynamic jump).
    static double MillerStability(const Load& load, const Rifle& rifle, const Atmosphere& atmo);

private:
    SolverSettings settings_;
};

// Drag coefficient for the standard projectile at a Mach number (linear interpolation).
double DragCoefficient(DragModel model, double mach);

}  // namespace spr::ballistics
