// Starting-point loads and rifles from docs/GEAR_CATALOG.md.
// Values are approximate and must be checked against manufacturer data before release.
using System.Collections.Generic;

namespace SPR.Ballistics
{
    public class Preset
    {
        public string Id;
        public string Name;
        public Load Load;
        public RifleSpec Rifle;
        public bool BoltAction;
        public float RecoilDeg;  // muzzle rise impulse on a bipod, gameplay tuning value
    }

    public static class Presets
    {
        static Preset Make(string id, string name, double bc, double gr, double dia, double len, double mv,
                           double sd, double moa, double sight, double twist, bool bolt, float recoil) =>
            new Preset
            {
                Id = id,
                Name = name,
                BoltAction = bolt,
                RecoilDeg = recoil,
                Load = new Load
                {
                    Bullet = new Bullet { Model = DragModel.G7, Bc = bc, MassGrains = gr, DiameterIn = dia, LengthIn = len },
                    MuzzleVelocityFps = mv,
                    MvSdFps = sd,
                    PrecisionMoa = moa,
                    TempSensFpsPerF = 0.5,
                },
                Rifle = new RifleSpec { SightHeightIn = sight, TwistInPerTurn = twist, ZeroRangeM = 100 },
            };

        public static List<Preset> All() => new List<Preset>
        {
            Make("hitpro-65cm-147", "Havak HIT Pro 24in / 6.5 CM 147gr ELD-M", 0.351, 147, 0.264, 1.43, 2700, 8, 0.6, 2.0, 8, true, 0.9f),
            Make("mk12-mk262", "Mk 12 SPR 18in / Mk 262 Mod 1 77gr", 0.19, 77, 0.224, 0.995, 2750, 12, 1.0, 2.0, 7, false, 0.35f),
            Make("mrgga-65cm-140", "Mk 24 MRGG-A 14.5in / 6.5 CM 140gr", 0.32, 140, 0.264, 1.37, 2500, 10, 1.0, 2.0, 8, false, 1.0f),
            Make("mrgga-762-m118lr", "Mk 24 MRGG-A 14.5in / M118LR 175gr", 0.243, 175, 0.308, 1.24, 2450, 12, 1.2, 2.0, 10, false, 1.3f),
            Make("hitpro-6gt-109", "Havak HIT Pro 24in / 6mm GT 109gr", 0.30, 109, 0.243, 1.25, 2950, 7, 0.5, 2.0, 7.5, true, 0.6f),
            Make("hitpro-308-175", "Havak HIT Pro 24in / .308 175gr", 0.243, 175, 0.308, 1.24, 2600, 10, 0.75, 2.0, 10, true, 1.3f),
        };

        public static Preset Get(string id) => All().Find(p => p.Id == id);
    }
}
