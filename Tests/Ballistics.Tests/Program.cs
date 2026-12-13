// Dependency-free tests for SPR.Ballistics, plus a DOPE table printer.
//   dotnet run --project Tests/Ballistics.Tests              -> run tests
//   dotnet run --project Tests/Ballistics.Tests -- dope ID    -> print a DOPE table
using System;
using System.Collections.Generic;
using System.Globalization;

namespace SPR.Ballistics.Tests
{
    class RefCase
    {
        public string Id;
        public double[,] Rows;  // range m, drop mrad, windage mrad, TOF s
        public RefCase(string id, double[,] rows) { Id = id; Rows = rows; }
    }

    static class Program
    {
        static int _checks, _failures;

        static void Near(double actual, double expected, double tol, string what)
        {
            _checks++;
            if (!(Math.Abs(actual - expected) <= tol))
            {
                _failures++;
                Console.WriteLine($"FAIL {what}: got {actual:F5} expected {expected:F5} (tol {tol:F5})");
            }
        }

        static void Check(bool cond, string what)
        {
            _checks++;
            if (!cond) { _failures++; Console.WriteLine($"FAIL {what}"); }
        }

        static Preset Get(string id) => Presets.Get(id) ?? throw new Exception("missing preset " + id);

        static void TestAtmosphere()
        {
            var a = Atmosphere.Standard();
            Near(a.DensityKgM3(), 1.2250, 0.001, "ICAO sea-level density");
            Near(a.SpeedOfSoundMps(), 340.3, 0.2, "ICAO speed of sound");
            Near(Atmosphere.AtAltitude(1500, 15, 0).StationPressurePa, 84556, 50, "pressure at 1500 m");
            var humid = Atmosphere.Standard();
            humid.RelativeHumidity = 1.0;
            Check(humid.DensityKgM3() < a.DensityKgM3(), "humid air is less dense");
        }

        static void TestDragTables()
        {
            Near(Solver.DragCoefficient(DragModel.G7, 0.0), 0.1198, 1e-6, "G7 Cd at Mach 0");
            Near(Solver.DragCoefficient(DragModel.G1, 0.0), 0.2629, 1e-6, "G1 Cd at Mach 0");
            Check(Solver.DragCoefficient(DragModel.G7, 1.0) > Solver.DragCoefficient(DragModel.G7, 0.8), "transonic rise");
        }

        // Compare against an independent implementation (py-ballisticcalc), see generate_reference.py.
        static void TestAgainstReference()
        {
            var solver = new Solver();
            foreach (var rc in ReferenceData.Cases)
            {
                var p = Get(rc.Id);
                var cond = new ShotConditions
                {
                    Wind = Wind.Uniform(10 * Units.MphToMps, 9),
                    EnableSpinDrift = false,
                    EnableAeroJump = false,
                };
                double zero = solver.SolveZeroAngle(p.Load, p.Rifle, cond.Atmosphere);
                int n = rc.Rows.GetLength(0);
                var ranges = new List<double>();
                for (int i = 0; i < n; i++) ranges.Add(rc.Rows[i, 0]);
                var pts = solver.Fly(p.Load, p.Rifle, cond, zero, 0, ranges);
                Check(pts.Count == n, rc.Id + " sample count");
                for (int i = 0; i < Math.Min(n, pts.Count); i++)
                {
                    string tag = $"{rc.Id} @{rc.Rows[i, 0]}m";
                    Near(pts[i].DropMil, rc.Rows[i, 1], 0.02, tag + " drop mil");
                    Near(pts[i].WindageMil, rc.Rows[i, 2], 0.02, tag + " windage mil");
                    Near(pts[i].TimeS, rc.Rows[i, 3], 0.01 * rc.Rows[i, 3] + 0.002, tag + " time of flight");
                }
            }
        }

        static void TestZeroAndSolution()
        {
            var solver = new Solver();
            var p = Get("hitpro-65cm-147");
            var cond = new ShotConditions();
            double zero = solver.SolveZeroAngle(p.Load, p.Rifle, cond.Atmosphere);
            Near(solver.Fly(p.Load, p.Rifle, cond, zero, 0, new[] { 100.0 })[0].DropM, 0, 1e-4, "zero hits LOS at 100 m");

            var sol = solver.Solve(p.Load, p.Rifle, cond, zero, 800);
            Check(sol.ElevationMil > 5 && sol.ElevationMil < 9, "800 m elevation in a sane range");
            var check = solver.Fly(p.Load, p.Rifle, cond, zero + sol.ElevationMil / 1000.0, sol.WindageMil / 1000.0, new[] { 800.0 });
            Near(check[0].DropM, 0, 0.01, "dialed solution impacts within 1 cm vertically");
            Near(check[0].WindageM, 0, 0.01, "dialed solution impacts within 1 cm horizontally");
            Check(sol.ElevationClicks(0.1) == (int)Math.Round(sol.ElevationMil * 10, MidpointRounding.AwayFromZero), "click rounding");
        }

        static void TestEffects()
        {
            var solver = new Solver();
            var p = Get("hitpro-65cm-147");
            var calm = new ShotConditions();
            double zero = solver.SolveZeroAngle(p.Load, p.Rifle, calm.Atmosphere);
            var baseSol = solver.Solve(p.Load, p.Rifle, calm, zero, 1000);
            Check(baseSol.WindageMil < 0, "right-hand twist spin drift needs left windage correction");

            var noSpin = new ShotConditions { EnableSpinDrift = false };
            Near(solver.Solve(p.Load, p.Rifle, noSpin, zero, 1000).WindageMil, 0, 1e-3, "no drift, no wind");

            var cold = new ShotConditions { Atmosphere = new Atmosphere { TemperatureC = -10, PowderTempC = -10 } };
            Check(solver.Solve(p.Load, p.Rifle, cold, zero, 1000).ElevationMil > baseSol.ElevationMil, "cold needs more elevation");

            var high = new ShotConditions { Atmosphere = Atmosphere.AtAltitude(2000, 15, 0) };
            Check(solver.Solve(p.Load, p.Rifle, high, zero, 1000).ElevationMil < baseSol.ElevationMil, "altitude needs less elevation");

            var uphill = new ShotConditions { LookAngleDeg = 20 };
            Check(solver.Solve(p.Load, p.Rifle, uphill, zero, 600).ElevationMil < solver.Solve(p.Load, p.Rifle, calm, zero, 600).ElevationMil,
                  "angled shot needs less elevation (rifleman's rule)");

            var left = new ShotConditions { EnableSpinDrift = false, Wind = Wind.Uniform(4.47, 9) };
            var right = new ShotConditions { EnableSpinDrift = false, Wind = Wind.Uniform(4.47, 3) };
            var l = solver.Solve(p.Load, p.Rifle, left, zero, 600);
            var r = solver.Solve(p.Load, p.Rifle, right, zero, 600);
            Check(l.WindageMil < 0 && r.WindageMil > 0, "hold into the wind");
            Near(l.WindageMil, -r.WindageMil, 1e-3, "wind is symmetric without spin drift");
            Check(l.ElevationMil < r.ElevationMil, "aero jump: wind from left lifts a right-twist bullet");

            var north = new ShotConditions { Earth = new Earth { EnableCoriolis = true, LatitudeDeg = 45 } };
            var cor = solver.Solve(p.Load, p.Rifle, north, zero, 1000);
            Check(cor.WindageMil < baseSol.WindageMil, "northern-hemisphere Coriolis deflects right");
            Check(Math.Abs(cor.WindageMil - baseSol.WindageMil) < 0.15, "Coriolis is small at 1000 m");
        }

        static void TestRandomness()
        {
            var p = Get("mk12-mk262");
            var a = new ShotRng(42).Sample(p.Load);
            var b = new ShotRng(42).Sample(p.Load);
            Check(a.MvDeltaFps == b.MvDeltaFps && a.ElevationRad == b.ElevationRad, "seeded shots repeat");
            var rng = new ShotRng(7);
            double sum = 0, sum2 = 0;
            const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                double d = rng.Sample(p.Load).MvDeltaFps;
                sum += d;
                sum2 += d * d;
            }
            Near(Math.Sqrt(sum2 / n - (sum / n) * (sum / n)), p.Load.MvSdFps, 0.3, "MV standard deviation");
        }

        static int Dope(string[] args)
        {
            string id = args.Length > 1 ? args[1] : "hitpro-65cm-147";
            double windMph = 10, clock = 9, tempF = 59, altFt = 0, zeroYd = 100, maxYd = 1000, stepYd = 100;
            for (int i = 2; i + 1 < args.Length; i += 2)
            {
                double v = double.Parse(args[i + 1], CultureInfo.InvariantCulture);
                switch (args[i])
                {
                    case "--wind": windMph = v; break;
                    case "--from": clock = v; break;
                    case "--temp": tempF = v; break;
                    case "--alt": altFt = v; break;
                    case "--zero": zeroYd = v; break;
                    case "--max": maxYd = v; break;
                    case "--step": stepYd = v; break;
                }
            }
            var p = Presets.Get(id);
            if (p == null)
            {
                Console.WriteLine("Unknown preset. Available:");
                foreach (var x in Presets.All()) Console.WriteLine($"  {x.Id,-18} {x.Name}");
                return 1;
            }
            var rifle = p.Rifle.Clone();
            rifle.ZeroRangeM = zeroYd * Units.YardToM;
            var cond = new ShotConditions
            {
                Atmosphere = Atmosphere.AtAltitude(altFt * 0.3048, Units.FtoC(tempF), 0.5),
                Wind = Wind.Uniform(windMph * Units.MphToMps, clock),
            };
            var solver = new Solver();
            double zero = solver.SolveZeroAngle(p.Load, rifle, cond.Atmosphere);
            Console.WriteLine(p.Name);
            Console.WriteLine($"Zero {zeroYd} yd | {tempF} F | {altFt} ft | wind {windMph} mph from {clock} o'clock\n");
            Console.WriteLine($"{"yd",6}  {"Elev mil",8} {"Elev MOA",8}  {"Wind mil",8} {"Wind MOA",8}  {"TOF s",6}  {"fps",6}  {"ft-lb",7}");
            for (double r = stepYd; r <= maxYd + 1e-9; r += stepYd)
            {
                var s = solver.Solve(p.Load, rifle, cond, zero, r * Units.YardToM);
                Console.WriteLine($"{r,6:F0}  {s.ElevationMil,8:F1} {s.ElevationMoa,8:F1}  {s.WindageMil,8:F1} {s.WindageMoa,8:F1}  " +
                                  $"{s.TimeOfFlightS,6:F2}  {s.ImpactVelocityMps / Units.FpsToMps,6:F0}  {s.ImpactEnergyJ * Units.JouleToFtLb,7:F0}");
            }
            return 0;
        }

        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "dope") return Dope(args);
            TestAtmosphere();
            TestDragTables();
            TestAgainstReference();
            TestZeroAndSolution();
            TestEffects();
            TestRandomness();
            Console.WriteLine($"{_checks} checks, {_failures} failures");
            return _failures == 0 ? 0 : 1;
        }
    }
}
