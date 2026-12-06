using System.Collections.Generic;
using System.Linq;
using NORevokerECR.Core;
using Xunit;

namespace NORevokerECR.Tests
{
    public class FlareSplitTests
    {
        [Fact]
        public void TwoEqualEjectorsShareEvenly()
        {
            Assert.Equal(new[] { 43, 43 }, FlareSplit.Split(86, new[] { 30, 30 }));
        }

        [Fact]
        public void ProportionalAndExactSum()
        {
            int[] split = FlareSplit.Split(86, new[] { 10, 20, 30 });
            Assert.Equal(86, split.Sum());
            Assert.True(split[0] < split[1] && split[1] < split[2]);
        }

        [Fact]
        public void OddTotalGivesTheExtraToTheFirst()
        {
            Assert.Equal(new[] { 44, 43 }, FlareSplit.Split(87, new[] { 30, 30 }));
        }

        [Fact]
        public void EmptyEjectorsAreFilledEvenly()
        {
            Assert.Equal(new[] { 43, 43 }, FlareSplit.Split(86, new[] { 0, 0 }));
        }

        [Fact]
        public void SingleEjectorGetsAll()
        {
            Assert.Equal(new[] { 86 }, FlareSplit.Split(86, new[] { 60 }));
        }

        [Fact]
        public void NoEjectorsNoFlares()
        {
            Assert.Empty(FlareSplit.Split(86, new int[0]));
        }
    }

    public class WeaponTableTests
    {
        [Fact]
        public void FourStationsAsOnTheFs12()
        {
            Assert.Equal(new[] { "Internal Cannon", "Internal Weapon Bays", "Wing Pylons", "Wingtip Pylons" },
                WeaponTable.Stations.Select(s => s.Name));
        }

        [Fact]
        public void EveryDefaultIsOneOfItsOptions()
        {
            foreach (Station s in WeaponTable.Stations)
                Assert.Contains(s.Default, s.Options);
        }

        [Fact]
        public void NoStationListsAMountTwice()
        {
            foreach (Station s in WeaponTable.Stations)
                Assert.Equal(s.Options.Length, s.Options.Distinct().Count());
        }

        [Fact]
        public void InternalCopiesAreOfferedInTheBays()
        {
            Station bays = WeaponTable.Stations.Single(s => s.Name == "Internal Weapon Bays");
            foreach (InternalCopy c in WeaponTable.InternalCopies)
            {
                Assert.Contains(c.Key, bays.Options);
                Assert.StartsWith("EA12_", c.Key);
                Assert.NotEqual(c.Key, c.SourceKey);
            }
        }

        [Fact]
        public void DefaultsMatchSebsList()
        {
            Assert.Equal(new[] { "gun_20mm_internal_500", "AAM2_single_internal", "JammingPod1", "ARM1_single" },
                WeaponTable.Stations.Select(s => s.Default));
        }

        [Fact]
        public void CorrectedNamesAreUsed()
        {
            var all = new HashSet<string>(WeaponTable.AllKeys());
            Assert.Contains("bomb_glide1_double_inernal", all);   // the game's own spelling
            Assert.Contains("bomb_penetrator1_mount", all);
            Assert.DoesNotContain("AGM_heavy_double", all);
        }

        [Fact]
        public void WingPylonsFitWithoutScrolling()
        {
            Station wing = WeaponTable.Stations.Single(s => s.Name == "Wing Pylons");
            Assert.DoesNotContain("AGM_heavyx2", wing.Options);
            Assert.DoesNotContain("AAM1_single", wing.Options);
            Assert.Contains("AGM_heavy_triple", wing.Options);
            // 23 plus the game's "empty" entry fill the menu exactly.
            Assert.Equal(23, wing.Options.Length);
            Assert.Contains("AAM1_single", WeaponTable.Stations.Single(s => s.Name == "Wingtip Pylons").Options);
        }

        [Fact]
        public void LoadoutAdditionsOf110()
        {
            Station wing = WeaponTable.Stations.Single(s => s.Name == "Wing Pylons");
            Station tip = WeaponTable.Stations.Single(s => s.Name == "Wingtip Pylons");
            foreach (string added in new[] { "AShM1x2", "EA12_AShM3_double", "EA12_CruiseMissile1_single" })
                Assert.Contains(added, wing.Options);
            // Removed to make room (Seb, 2026-12-06); ARM1_single stays the wingtip default.
            foreach (string removed in new[] { "AShM2_single", "ARM1_single", "bomb_500_single" })
                Assert.DoesNotContain(removed, wing.Options);
            Assert.Contains("AShM3_single", tip.Options);
            Assert.Equal("ARM1_single", tip.Default);
        }

        [Fact]
        public void SwappedMountsOnlyOnTheWingPylons()
        {
            foreach (SwappedMount m in WeaponTable.SwappedMounts)
            {
                Assert.StartsWith("EA12_", m.Key);
                foreach (Station s in WeaponTable.Stations)
                {
                    if (s.Name == "Wing Pylons") Assert.Contains(m.Key, s.Options);
                    else Assert.DoesNotContain(m.Key, s.Options);
                }
            }
            Assert.Equal(new[] { "EA12_AShM3_double", "EA12_CruiseMissile1_single" }, WeaponTable.SwappedMounts.Select(m => m.Key));
        }

        [Fact]
        public void SwappedMountsUseTheAgreedRacksAndMissiles()
        {
            SwappedMount tusko = WeaponTable.SwappedMounts.Single(m => m.Key == "EA12_AShM3_double");
            Assert.Equal(("ARM1_double", "AShM3_single", "AShM3_single"), (tusko.RackKey, tusko.MissileKey, tusko.RoundValuesKey));
            Assert.Equal(0, tusko.Rounds);
            // One ALM-C450 per pylon on the unchanged double rack (Seb, 2026-12-06).
            SwappedMount alm = WeaponTable.SwappedMounts.Single(m => m.Key == "EA12_CruiseMissile1_single");
            Assert.Equal(("AShM1x2", "CruiseMissile1_internalx2", "AShM1x2"), (alm.RackKey, alm.MissileKey, alm.RoundValuesKey));
            Assert.Equal(1, alm.Rounds);
        }

        [Fact]
        public void SwappedMountRoundsAreSupported()
        {
            foreach (SwappedMount m in WeaponTable.SwappedMounts)
                Assert.Contains(m.Rounds, new[] { 0, 1 });
        }

        [Fact]
        public void EveryOwnKeyIsUnique()
        {
            string[] own = WeaponTable.InternalCopies.Select(c => c.Key).Concat(WeaponTable.SwappedMounts.Select(m => m.Key)).ToArray();
            Assert.Equal(own.Length, own.Distinct().Count());
        }

        [Fact]
        public void NothingNuclear()
        {
            foreach (string key in WeaponTable.AllKeys())
            {
                foreach (string marker in new[] { "nuclear", "Nuke", "20kt", "Genie" })
                    Assert.DoesNotContain(marker, key, System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    // Vanilla values read from the game files (0.34.6): loaded, empty, ammo.
    public class MountMathTests
    {
        private const float Precision = 1e-6f;

        [Fact]
        public void PerRoundIsTheGamesFormula()
        {
            // ARM1_double: RCS 0.01 / 0.002, drag 0.2 / 0.02, 2 rounds.
            Assert.Equal(0.004f, MountMath.PerRound(0.01f, 0.002f, 2), Precision);
            Assert.Equal(0.09f, MountMath.PerRound(0.2f, 0.02f, 2), Precision);
            Assert.Equal(0f, MountMath.PerRound(0.2f, 0.02f, 0));
        }

        [Fact]
        public void TuskoDoubleOnTheAradRack()
        {
            // Rack ARM1_double empty: RCS 0.002, drag 0.02. Per round from
            // AShM3_single (RCS 0.025 / 0.001, drag 0.05 / 0.01, 1 round).
            Assert.Equal(0.050f, MountMath.Loaded(0.002f, MountMath.PerRound(0.025f, 0.001f, 1), 2), Precision);
            Assert.Equal(0.10f, MountMath.Loaded(0.02f, MountMath.PerRound(0.05f, 0.01f, 1), 2), Precision);
        }

        [Fact]
        public void AlmSingleCarriesOneAShM300Round()
        {
            // Rack and per-round values both from AShM1x2 (RCS 0.0055 / 0.002,
            // drag 0.35 / 0.02, mass 1230 / 30, 2 rounds), one ALM-C450
            // (900 kg): the empty rack plus one AShM-300 round's RCS and drag.
            Assert.Equal(0.00375f, MountMath.Loaded(0.002f, MountMath.PerRound(0.0055f, 0.002f, 2), 1), Precision);
            Assert.Equal(0.185f, MountMath.Loaded(0.02f, MountMath.PerRound(0.35f, 0.02f, 2), 1), Precision);
            Assert.Equal(930f, MountMath.Loaded(30f, 900f, 1), Precision);
        }

        [Fact]
        public void CentreIsTheMeanOfTheRounds()
        {
            Assert.Equal(0f, MountMath.Centre(-0.361f, 0.361f), Precision);
            Assert.Equal(0.1f, MountMath.Centre(0f, 0.2f), Precision);
            Assert.Equal(0f, MountMath.Centre());
        }

        [Fact]
        public void EmptyRackAfterBothLaunchesIsTheRackAlone()
        {
            float perRound = MountMath.PerRound(0.025f, 0.001f, 1);
            float loaded = MountMath.Loaded(0.002f, perRound, 2);
            Assert.Equal(0.002f, loaded - 2 * perRound, Precision);
        }

        [Fact]
        public void OutwardMovesAwayFromTheCentreLine()
        {
            Assert.Equal(0.400f, MountMath.Outward(0.361f, 0.039f), Precision);
            Assert.Equal(-0.400f, MountMath.Outward(-0.361f, 0.039f), Precision);
            Assert.Equal(0f, MountMath.Outward(0f, 0.039f));
        }
    }

    public class SpecTests
    {
        [Fact]
        public void PrefabHashSpellsEA12()
        {
            Assert.Equal("EA12", string.Concat(new[] { 24, 16, 8, 0 }.Select(s => (char)((EcrSpec.PrefabHash >> s) & 0xFF))));
        }

        [Fact]
        public void CapacitorIsAFixed750()
        {
            Assert.Equal(750f, EcrSpec.CapacitorKJ);
            // Pods no longer add anything, so there is no per-pod value at all.
            Assert.Null(typeof(EcrSpec).GetField("PodCapacitorKJ"));
        }

        [Fact]
        public void DescriptionIsSebsText()
        {
            Assert.StartsWith("Electronic combat and reconnaissance variant of the FS-12 Revoker.", EcrSpec.Description);
            Assert.Contains("at the cost of increased weight", EcrSpec.Description);
            Assert.EndsWith("reduced internal weapon bay volume. Not nuclear-capable.", EcrSpec.Description);
        }

        [Fact]
        public void WeightAndOpticsAfterTheFirstTest()
        {
            // 1520 kg since 1.1.0 (Seb, 2026-12-06), before that 2020 kg.
            Assert.Equal(1520f, EcrSpec.ExtraEmptyMassKg);
            Assert.Equal(10200f, 8680f + EcrSpec.ExtraEmptyMassKg);   // FS-12 empty weight 8680 kg (dump)
            Assert.Equal(16000f, EcrSpec.OpticalRangeM);
            // 4096 m battlefield grid on the tested map: 16 km = 4 squares, 12 km = 3
            Assert.Equal(4, (int)System.Math.Ceiling(EcrSpec.OpticalRangeM / 4096f));
        }

        [Fact]
        public void KeysDifferFromTheOriginal()
        {
            Assert.NotEqual(EcrSpec.OriginalKey, EcrSpec.JsonKey);
            Assert.Equal("EA-12", EcrSpec.ShortName);
            Assert.StartsWith(EcrSpec.ShortName + " ", EcrSpec.FullName);
        }
    }
}

namespace NORevokerECR.Tests
{
    public class ServerTests
    {
        // A process filter on "NuclearOption.exe" kept the plugin out of the
        // dedicated server (NuclearOptionServer), so the server reported a
        // version without the EA-12 tag and players with the mod could not
        // see it in the server list.
        [Fact]
        public void PluginHasNoProcessFilter()
        {
            var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "src", "Plugin.cs")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            string plugin = System.IO.File.ReadAllText(System.IO.Path.Combine(dir.FullName, "src", "Plugin.cs"));
            Assert.DoesNotContain("[BepInProcess(", plugin);
        }
    }

    public class VersionTagTests
    {
        [Fact]
        public void AppendsTheModVersion()
        {
            Assert.Equal("0.34.6_NO-RevokerECR-v0.2.0", VersionTag.Append("0.34.6", "0.2.0"));
        }

        [Fact]
        public void DoesNotAppendTwice()
        {
            string once = VersionTag.Append("0.34.6", "0.2.0");
            Assert.Equal(once, VersionTag.Append(once, "0.2.0"));
        }

        [Fact]
        public void KeepsWhatOtherModsAddedBefore()
        {
            Assert.Equal("0.34.6_other-v1_NO-RevokerECR-v0.2.0", VersionTag.Append("0.34.6_other-v1", "0.2.0"));
        }

        [Fact]
        public void NullGameVersionStillTagged()
        {
            Assert.Equal("_NO-RevokerECR-v0.2.0", VersionTag.Append(null, "0.2.0"));
        }
    }
}
