// SPR.Ballistics: engine-independent point-mass (3-DOF) exterior ballistics.
//
// Frame: x = downrange along the line of sight, y = up (perpendicular to the LOS), z = right.
// All internal math is SI (m, s, kg, K, Pa) and double precision. No UnityEngine dependency,
// so this compiles in Unity and in the plain .NET test project (Tests/Ballistics.Tests).
using System;
using System.Collections.Generic;

namespace SPR.Ballistics
{
    public struct DVec3
    {
        public double X, Y, Z;
        public DVec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static DVec3 operator +(DVec3 a, DVec3 b) => new DVec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static DVec3 operator -(DVec3 a, DVec3 b) => new DVec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static DVec3 operator *(DVec3 a, double s) => new DVec3(a.X * s, a.Y * s, a.Z * s);
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
        public static DVec3 Cross(DVec3 a, DVec3 b) =>
            new DVec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }

    public static class Units
    {
        public const double GrainToKg = 6.479891e-5;
        public const double InchToM = 0.0254;
        public const double FpsToMps = 0.3048;
        public const double MphToMps = 0.44704;
        public const double YardToM = 0.9144;
        public const double InHgToPa = 3386.389;
        public const double BcLbIn2ToKgM2 = 703.0696;
        public const double JouleToFtLb = 0.737562;
        public static double FtoC(double f) => (f - 32.0) * 5.0 / 9.0;
        public static double CtoF(double c) => c * 9.0 / 5.0 + 32.0;
        /// <summary>True milliradians (1000 per radian), as used on mil scopes.</summary>
        public static double RadToMil(double r) => r * 1000.0;
        public static double RadToMoa(double r) => r * 180.0 / Math.PI * 60.0;
        public static double MilToRad(double m) => m / 1000.0;
    }

    public enum DragModel { G1, G7 }

    [Serializable]
    public class Bullet
    {
        public DragModel Model = DragModel.G7;
        public double Bc = 0.3;            // lb/in^2 for the chosen drag model
        public double MassGrains = 140;
        public double DiameterIn = 0.264;
        public double LengthIn = 1.37;     // for spin drift and stability
    }

    [Serializable]
    public class Load
    {
        public Bullet Bullet = new Bullet();
        public double MuzzleVelocityFps = 2700;  // at reference powder temperature
        public double MvRefTempF = 59;
        public double TempSensFpsPerF = 0.0;
        public double MvSdFps = 8;
        public double PrecisionMoa = 0.6;        // intrinsic 5-shot group size (rifle + ammo)
    }

    [Serializable]
    public class RifleSpec
    {
        public double SightHeightIn = 2.0;
        public double TwistInPerTurn = 8.0;
        public bool RightHandTwist = true;
        public double ZeroRangeM = 100;
        public RifleSpec Clone() => (RifleSpec)MemberwiseClone();
    }

    [Serializable]
    public class Atmosphere
    {
        public double TemperatureC = 15.0;
        public double StationPressurePa = 101325.0;  // absolute pressure at the shooter
        public double RelativeHumidity = 0.0;        // 0..1
        public double PowderTempC = 15.0;

        public static Atmosphere Standard() => new Atmosphere();

        public static Atmosphere AtAltitude(double altitudeM, double temperatureC, double relativeHumidity) =>
            new Atmosphere
            {
                TemperatureC = temperatureC,
                PowderTempC = temperatureC,
                RelativeHumidity = relativeHumidity,
                StationPressurePa = 101325.0 * Math.Pow(1.0 - 2.25577e-5 * altitudeM, 5.25588),
            };

        public double DensityKgM3()
        {
            double tk = TemperatureC + 273.15;
            // Saturation vapour pressure (Buck 1981), Pa.
            double es = 611.21 * Math.Exp((18.678 - TemperatureC / 234.5) * (TemperatureC / (257.14 + TemperatureC)));
            double pv = Math.Max(0.0, Math.Min(1.0, RelativeHumidity)) * es;
            double pd = StationPressurePa - pv;
            return pd / (287.058 * tk) + pv / (461.495 * tk);
        }

        public double SpeedOfSoundMps() => Math.Sqrt(1.4 * 287.058 * (TemperatureC + 273.15));
    }

    /// <summary>Air velocity (m/s, solver frame) at a position and time of flight.
    /// +Z blows toward the right, i.e. a wind "from 9 o'clock".</summary>
    public delegate DVec3 WindField(DVec3 position, double time);

    public static class Wind
    {
        /// <param name="fromClock">3 = from the right, 9 = from the left, 12 = headwind.</param>
        public static WindField Uniform(double speedMps, double fromClock)
        {
            double theta = fromClock * 30.0 * Math.PI / 180.0;
            var v = new DVec3(-speedMps * Math.Cos(theta), 0.0, -speedMps * Math.Sin(theta));
            return (p, t) => v;
        }

        public static WindField Constant(DVec3 v) => (p, t) => v;
    }

    [Serializable]
    public class Earth
    {
        public bool EnableCoriolis = false;
        public double LatitudeDeg = 40.0;
        public double AzimuthDeg = 0.0;  // direction of fire, clockwise from true north
    }

    public class ShotConditions
    {
        public Atmosphere Atmosphere = Atmosphere.Standard();
        public WindField Wind;               // null = no wind
        public double LookAngleDeg = 0.0;    // + uphill
        public Earth Earth = new Earth();
        public bool EnableSpinDrift = true;
        public bool EnableAeroJump = true;
    }

    public struct ShotPerturbation
    {
        public double MvDeltaFps;
        public double ElevationRad;
        public double WindageRad;
    }

    /// <summary>Deterministic per-shot randomness (SplitMix64 + Box-Muller), identical on every platform.</summary>
    public class ShotRng
    {
        ulong _state;
        public ShotRng(ulong seed) { _state = seed; }

        ulong Next()
        {
            ulong z = (_state += 0x9E3779B97F4A7C15UL);
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        double Uniform01() => ((Next() >> 11) + 0.5) * (1.0 / 9007199254740992.0);

        public double Gaussian() =>
            Math.Sqrt(-2.0 * Math.Log(Uniform01())) * Math.Cos(2.0 * Math.PI * Uniform01());

        public ShotPerturbation Sample(Load load)
        {
            // Mean extreme spread of a 5-shot group from a circular normal is ~3.08 sigma (per axis).
            double sigmaRad = (load.PrecisionMoa / 3.08) / 60.0 * Math.PI / 180.0;
            return new ShotPerturbation
            {
                MvDeltaFps = load.MvSdFps * Gaussian(),
                ElevationRad = sigmaRad * Gaussian(),
                WindageRad = sigmaRad * Gaussian(),
            };
        }
    }

    public struct TrajectoryPoint
    {
        public double RangeM, TimeS, VelocityMps, Mach, EnergyJ;
        public double DropM;     // vertical offset from the line of sight (+ above), metres
        public double WindageM;  // horizontal offset from the line of sight (+ right), metres
        public double DropMil, WindageMil, DropMoa, WindageMoa;
    }

    public struct FiringSolution
    {
        public double RangeM;
        public double ElevationMil;  // dial/hold UP (+)
        public double WindageMil;    // dial/hold RIGHT (+)
        public double ElevationMoa, WindageMoa;
        public double TimeOfFlightS, ImpactVelocityMps, ImpactEnergyJ;
        public int ElevationClicks(double clickMil) => (int)Math.Round(ElevationMil / clickMil, MidpointRounding.AwayFromZero);
        public int WindageClicks(double clickMil) => (int)Math.Round(WindageMil / clickMil, MidpointRounding.AwayFromZero);
    }

    public class Solver
    {
        const double G = 9.80665;
        const double EarthOmega = 7.2921159e-5;

        public double TimeStepS = 0.0005;
        public double MaxTimeS = 6.0;
        public double MinVelocityMps = 100.0;

        public static double DragCoefficient(DragModel model, double mach)
        {
            double[] m = model == DragModel.G1 ? DragTables.G1Mach : DragTables.G7Mach;
            double[] c = model == DragModel.G1 ? DragTables.G1Cd : DragTables.G7Cd;
            if (mach <= m[0]) return c[0];
            if (mach >= m[m.Length - 1]) return c[c.Length - 1];
            int hi = Array.BinarySearch(m, mach);
            if (hi >= 0) return c[hi];
            hi = ~hi;
            int lo = hi - 1;
            double f = (mach - m[lo]) / (m[hi] - m[lo]);
            return c[lo] + f * (c[hi] - c[lo]);
        }

        /// <summary>Miller stability factor (used for spin drift and aerodynamic jump).</summary>
        public static double MillerStability(Load load, RifleSpec rifle, Atmosphere atmo, double mvFps)
        {
            var b = load.Bullet;
            double t = rifle.TwistInPerTurn / b.DiameterIn;  // calibers per turn
            double l = b.LengthIn / b.DiameterIn;            // length in calibers
            double sg = 30.0 * b.MassGrains / (t * t * Math.Pow(b.DiameterIn, 3) * l * (1.0 + l * l));
            sg *= Math.Pow(mvFps / 2800.0, 1.0 / 3.0);
            double tempF = Units.CtoF(atmo.TemperatureC);
            double inHg = atmo.StationPressurePa / Units.InHgToPa;
            return sg * ((tempF + 460.0) / 519.0) * (29.92 / inHg);
        }

        public static double MillerStability(Load load, RifleSpec rifle, Atmosphere atmo) =>
            MillerStability(load, rifle, atmo, load.MuzzleVelocityFps);

        /// <summary>Fly one shot. Bore angles are relative to the line of sight (zero angle plus any dialed
        /// correction). Samples are taken at each range in sampleRangesM (ascending).</summary>
        public List<TrajectoryPoint> Fly(Load load, RifleSpec rifle, ShotConditions cond,
                                         double boreElevationRad, double boreWindageRad,
                                         IList<double> sampleRangesM, ShotPerturbation perturb = default)
        {
            var output = new List<TrajectoryPoint>(sampleRangesM.Count);
            if (sampleRangesM.Count == 0) return output;

            var atmo = cond.Atmosphere;
            double rho = atmo.DensityKgM3();
            double sos = atmo.SpeedOfSoundMps();
            double massKg = load.Bullet.MassGrains * Units.GrainToKg;
            double bcKg = load.Bullet.Bc * Units.BcLbIn2ToKgM2;
            double dragK = 0.5 * rho * (Math.PI / 4.0) / bcKg;  // a = dragK * Cd * |v| * v

            double look = cond.LookAngleDeg * Math.PI / 180.0;
            var gravity = new DVec3(-G * Math.Sin(look), -G * Math.Cos(look), 0.0);

            var omega = new DVec3();
            if (cond.Earth.EnableCoriolis)
            {
                double lat = cond.Earth.LatitudeDeg * Math.PI / 180.0;
                double az = cond.Earth.AzimuthDeg * Math.PI / 180.0;
                omega = new DVec3(EarthOmega * Math.Cos(lat) * Math.Cos(az), EarthOmega * Math.Sin(lat),
                                  -EarthOmega * Math.Cos(lat) * Math.Sin(az));
            }

            double mvFps = load.MuzzleVelocityFps
                           + load.TempSensFpsPerF * (Units.CtoF(atmo.PowderTempC) - load.MvRefTempF)
                           + perturb.MvDeltaFps;
            double mv = mvFps * Units.FpsToMps;
            double sg = MillerStability(load, rifle, atmo, mvFps);
            double twistSign = rifle.RightHandTwist ? 1.0 : -1.0;

            double elev = boreElevationRad + perturb.ElevationRad;
            double windAngle = boreWindageRad + perturb.WindageRad;

            // Aerodynamic jump from crosswind at the muzzle (Litz): MOA per mph of crosswind.
            if (cond.EnableAeroJump && cond.Wind != null)
            {
                double crossMph = cond.Wind(new DVec3(), 0).Z / Units.MphToMps;
                double lCal = load.Bullet.LengthIn / load.Bullet.DiameterIn;
                double jumpMoaPerMph = 0.01 * sg - 0.0024 * lCal + 0.032;
                elev += twistSign * jumpMoaPerMph * crossMph / 60.0 * Math.PI / 180.0;
            }

            double h = rifle.SightHeightIn * Units.InchToM;
            var p = new DVec3();
            var v = new DVec3(mv * Math.Cos(elev) * Math.Cos(windAngle), mv * Math.Sin(elev),
                              mv * Math.Cos(elev) * Math.Sin(windAngle));

            DVec3 Accel(DVec3 pos, DVec3 vel, double time)
            {
                DVec3 air = cond.Wind != null ? cond.Wind(pos, time) : new DVec3();
                DVec3 vrel = vel - air;
                double speed = vrel.Length;
                double cd = DragCoefficient(load.Bullet.Model, speed / sos);
                DVec3 a = vrel * (-dragK * cd * speed) + gravity;
                if (cond.Earth.EnableCoriolis) a = a - DVec3.Cross(omega, vel) * 2.0;
                return a;
            }

            double dt = TimeStepS;
            double t = 0;
            int next = 0;
            while (next < sampleRangesM.Count && t < MaxTimeS)
            {
                DVec3 p0 = p, v0 = v;
                DVec3 k1v = Accel(p0, v0, t), k1p = v0;
                DVec3 k2v = Accel(p0 + k1p * (dt / 2), v0 + k1v * (dt / 2), t + dt / 2), k2p = v0 + k1v * (dt / 2);
                DVec3 k3v = Accel(p0 + k2p * (dt / 2), v0 + k2v * (dt / 2), t + dt / 2), k3p = v0 + k2v * (dt / 2);
                DVec3 k4v = Accel(p0 + k3p * dt, v0 + k3v * dt, t + dt), k4p = v0 + k3v * dt;
                p = p0 + (k1p + k2p * 2 + k3p * 2 + k4p) * (dt / 6);
                v = v0 + (k1v + k2v * 2 + k3v * 2 + k4v) * (dt / 6);
                double t0 = t;
                t += dt;

                while (next < sampleRangesM.Count && p.X >= sampleRangesM[next])
                {
                    double r = sampleRangesM[next];
                    double f = (r - p0.X) / (p.X - p0.X);
                    DVec3 ps = p0 + (p - p0) * f;
                    DVec3 vs = v0 + (v - v0) * f;
                    var tp = new TrajectoryPoint
                    {
                        RangeM = r,
                        TimeS = t0 + dt * f,
                        VelocityMps = vs.Length,
                    };
                    tp.Mach = tp.VelocityMps / sos;
                    tp.EnergyJ = 0.5 * massKg * tp.VelocityMps * tp.VelocityMps;
                    tp.DropM = ps.Y - h;
                    tp.WindageM = ps.Z;
                    if (cond.EnableSpinDrift)
                    {
                        double driftIn = 1.25 * (sg + 1.2) * Math.Pow(tp.TimeS, 1.83);  // Litz
                        tp.WindageM += twistSign * driftIn * Units.InchToM;
                    }
                    if (r > 0)
                    {
                        double dRad = Math.Atan(tp.DropM / r);
                        double wRad = Math.Atan(tp.WindageM / r);
                        tp.DropMil = Units.RadToMil(dRad);
                        tp.WindageMil = Units.RadToMil(wRad);
                        tp.DropMoa = Units.RadToMoa(dRad);
                        tp.WindageMoa = Units.RadToMoa(wRad);
                    }
                    output.Add(tp);
                    next++;
                }
                if (v.Length < MinVelocityMps) break;
            }
            return output;
        }

        /// <summary>Bore elevation (radians, relative to the LOS) that puts the bullet on the LOS at
        /// rifle.ZeroRangeM under the given conditions. No wind, no look angle.</summary>
        public double SolveZeroAngle(Load load, RifleSpec rifle, Atmosphere zeroAtmo)
        {
            var cond = new ShotConditions { Atmosphere = zeroAtmo, EnableSpinDrift = false, EnableAeroJump = false };
            double r = rifle.ZeroRangeM;
            double angle = Math.Atan(rifle.SightHeightIn * Units.InchToM / r);
            var ranges = new[] { r };
            for (int i = 0; i < 20; i++)
            {
                var pts = Fly(load, rifle, cond, angle, 0.0, ranges);
                if (pts.Count == 0) break;
                double err = pts[0].DropM;
                angle -= Math.Atan(err / r);
                if (Math.Abs(err) < 1e-6) break;
            }
            return angle;
        }

        /// <summary>Dial/hold solution for a target at rangeM, for a rifle zeroed with zeroAngleRad.</summary>
        public FiringSolution Solve(Load load, RifleSpec rifle, ShotConditions cond, double zeroAngleRad, double rangeM)
        {
            var sol = new FiringSolution { RangeM = rangeM };
            double elev = 0, wind = 0;
            var ranges = new[] { rangeM };
            for (int i = 0; i < 4; i++)
            {
                var pts = Fly(load, rifle, cond, zeroAngleRad + elev, wind, ranges);
                if (pts.Count == 0) return sol;
                var p = pts[0];
                elev -= Math.Atan(p.DropM / rangeM);
                wind -= Math.Atan(p.WindageM / rangeM);
                sol.TimeOfFlightS = p.TimeS;
                sol.ImpactVelocityMps = p.VelocityMps;
                sol.ImpactEnergyJ = p.EnergyJ;
                if (Math.Abs(p.DropM) < 1e-4 && Math.Abs(p.WindageM) < 1e-4) break;
            }
            sol.ElevationMil = Units.RadToMil(elev);
            sol.WindageMil = Units.RadToMil(wind);
            sol.ElevationMoa = Units.RadToMoa(elev);
            sol.WindageMoa = Units.RadToMoa(wind);
            return sol;
        }
    }
}
