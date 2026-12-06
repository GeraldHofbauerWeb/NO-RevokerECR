using System.Collections.Generic;

namespace NORevokerECR.Core
{
    // One hardpoint set of the aircraft: its name as the game shows it, the
    // weapon mounts it offers (game jsonKeys) and the one preselected.
    public sealed class Station
    {
        public string Name;
        public string Default;
        public string[] Options;
    }

    // A weapon mount the mod creates: a copy of SourceKey without radar
    // signature and drag, for carriage in the internal bays.
    public sealed class InternalCopy
    {
        public string Key;
        public string SourceKey;
    }

    // A weapon mount the mod builds from the game's own: the rack of RackKey,
    // with each of its rounds replaced by the missile MissileKey carries
    // (model, rail settings of the rack's round, WeaponInfo). The empty rack
    // keeps RackKey's radar signature and drag; each loaded round adds what
    // one round adds on RoundValuesKey.
    public sealed class SwappedMount
    {
        public string Key;
        public string RackKey;
        public string MissileKey;
        public string RoundValuesKey;
        // Where a new missile sits relative to the round it replaces, in
        // metres in that round's parent space. OutwardX moves it away from
        // the rack's centre line (rounds on the centre line stay there).
        public float OutwardX;
        public float Y;
        public float Z;
        // 0: one missile per round of the rack. 1: a single missile on the
        // rack's centre line (the mean x of its rounds); OutwardX then has no
        // effect. Other values are not supported.
        public int Rounds;
    }

    // RCS and drag of a mount follow the game's own rule: the empty rack has
    // emptyRCS/emptyDrag, and every loaded round adds
    // (RCS - emptyRCS) / ammo, which it takes away again at launch
    // (WeaponMount.GetRCSPerRound, MountedMissile.AttachToHardpoint).
    public static class MountMath
    {
        public static float PerRound(float loaded, float empty, int ammo)
        {
            return ammo > 0 ? (loaded - empty) / ammo : 0f;
        }

        public static float Loaded(float rackEmpty, float perRound, int rounds)
        {
            return rackEmpty + perRound * rounds;
        }

        public static float Outward(float x, float outward)
        {
            return x > 0f ? x + outward : x < 0f ? x - outward : x;
        }

        public static float Centre(params float[] xs)
        {
            if (xs.Length == 0) return 0f;
            float sum = 0f;
            foreach (float x in xs) sum += x;
            return sum / xs.Length;
        }
    }

    // The EA-12's weapon options (Seb, 2026-11-16). The four hardpoint sets
    // are the FS-12's; only what they offer changes. Every set keeps the
    // game's "empty" choice first, so that is not listed here.
    public static class WeaponTable
    {
        public static readonly InternalCopy[] InternalCopies =
        {
            new InternalCopy { Key = "EA12_AGM1_double_line_internal", SourceKey = "AGM1_double_line" },
            new InternalCopy { Key = "EA12_AGM_scanner1_double_line_internal", SourceKey = "AGM_scanner1_double_line" },
        };

        // Seb, 2026-12-06: offered on the Wing Pylons only. The offsets come
        // from the racks' geometry in the game files (0.34.6).
        public static readonly SwappedMount[] SwappedMounts =
        {
            // Tusko-B (HE) x2: the ARAD-116 double rack (two side rails turned
            // 90 degrees). The Tusko keeps the gap to the rail it has under
            // its own single pylon, so it sits 6.8 cm further out than the
            // ARAD and 1.6 cm further back. Per round it adds what it adds on
            // its own pylon: RCS 0.024, drag 0.04.
            new SwappedMount
            {
                Key = "EA12_AShM3_double", RackKey = "ARM1_double",
                MissileKey = "AShM3_single", RoundValuesKey = "AShM3_single",
                OutwardX = 0f, Y = -0.068f, Z = -0.016f,
            },
            // ALM-C450: the AShM-300 double rack, unchanged, with a single
            // ALM-C450 under the middle of it for balance (Seb, 2026-12-06).
            // The missile (0.74 m wide) fits under the 0.83 m rack beam; its
            // top lines up with the AShM-300's and its body is centred
            // lengthwise where the AShM-300's is. The game only has internal
            // ALM-C450 mounts (RCS and drag 0), so the round gets one
            // AShM-300 round's values (same in-flight RCS, 0.005).
            new SwappedMount
            {
                Key = "EA12_CruiseMissile1_single", RackKey = "AShM1x2",
                MissileKey = "CruiseMissile1_internalx2", RoundValuesKey = "AShM1x2",
                Rounds = 1, OutwardX = 0f, Y = 0.052f, Z = 0.238f,
            },
        };

        public static readonly Station[] Stations =
        {
            new Station
            {
                Name = "Internal Cannon",
                Default = "gun_20mm_internal_500",
                Options = new[] { "gun_20mm_internal_500" },
            },
            new Station
            {
                Name = "Internal Weapon Bays",
                Default = "AAM2_single_internal",
                Options = new[]
                {
                    "AAM1_single_internal", "AAM2_single_internal", "AAM3_double_internal", "AAM4_single_internal",
                    "AGM_heavy_internal",
                    "bomb_125_internalx2_line", "bomb_glide1_double_inernal", "bomb_250_internal", "bomb_250_glide_internal",
                    "EA12_AGM1_double_line_internal", "EA12_AGM_scanner1_double_line_internal",
                },
            },
            new Station
            {
                Name = "Wing Pylons",
                Default = "JammingPod1",
                Options = new[]
                {
                    // The list has to fit the loadout menu without scrolling:
                    // AGM_heavyx2 and AAM1_single went in 0.3.0 (Seb,
                    // 2026-11-17); AShM2_single, ARM1_single and
                    // bomb_500_single made room for the three AShM additions
                    // in 1.1.0 (Seb, 2026-12-06).
                    "JammingPod1",
                    "AAM1_double", "AAM1_triple",
                    "AAM2_single", "AAM2_double", "AAM2_triple",
                    "AAM4_single", "AAM4_double",
                    "AGM_heavy_triple",
                    "ARM1_double",
                    "AShM1x2", "AShM2_double", "AShM3_single", "EA12_AShM3_double", "EA12_CruiseMissile1_single",
                    "Rocket2_4Pod", "Rocket2_4Podx3",
                    "bomb_500_double", "bomb_500_glide_single", "bomb_penetrator1_mount",
                    "bomb_250_triple", "bomb_250_glide_double", "bomb_glide1_triple",
                },
            },
            new Station
            {
                Name = "Wingtip Pylons",
                Default = "ARM1_single",
                // AShM3_single (Tusko-B) added in 1.1.0 (Seb, 2026-12-06).
                Options = new[] { "ARM1_single", "AAM1_single", "AAM2_single", "AAM4_single", "AShM3_single" },
            },
        };

        public static IEnumerable<string> AllKeys()
        {
            foreach (Station s in Stations)
                foreach (string o in s.Options)
                    yield return o;
        }
    }
}
