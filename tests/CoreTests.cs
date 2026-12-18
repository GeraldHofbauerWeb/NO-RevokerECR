using System;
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

namespace NORevokerECR.Tests
{
    // Seb (1.3.0): an ARAD-116 on each wingtip of the FS-12's icon, shape B2,
    // painted with the icon's own soft edge; Gerry: then the left half
    // mirrored onto the right, so the icon is exactly symmetric.
    public class IconMissileTests
    {
        private const double A = IconMissiles.AxisX;
        private const int Size = IconMissiles.IconSize;

        private static int Index(int x, int imageRow) => (IconMissiles.TextureRow(imageRow, Size) * Size + x) * 4;

        [Fact]
        public void KernelIsTheIconsSoftEdge()
        {
            double[] k = IconMissiles.Kernel();
            Assert.Equal(9, k.Length);
            Assert.Equal(1.0, k.Sum(), 12);
            for (int i = 0; i < 4; i++) Assert.Equal(k[i], k[8 - i], 15);
            // Sigma 1.09 px, the FS-12 outline's fitted blur.
            Assert.Equal(0.366009, k[4], 6);
            Assert.Equal(0.240283, k[3], 6);
            Assert.Equal(0.067986, k[2], 6);
            Assert.Equal(0.008290, k[1], 6);
            Assert.Equal(0.000436, k[0], 6);
        }

        [Fact]
        public void BlurSpreadsAPixelAndKeepsTheTotal()
        {
            var image = new double[Size * Size];
            image[100 * Size + 60] = 1;
            double[] blurred = IconMissiles.Blur(image, Size);
            double[] k = IconMissiles.Kernel();
            Assert.Equal(k[4] * k[4], blurred[100 * Size + 60], 12);
            Assert.Equal(k[3] * k[4], blurred[101 * Size + 60], 12);
            Assert.Equal(k[0] * k[0], blurred[104 * Size + 64], 12);
            Assert.Equal(0, blurred[105 * Size + 60]);
            Assert.Equal(1.0, blurred.Sum(), 12);

            for (int y = 50; y < 80; y++)
                for (int x = 50; x < 80; x++)
                    image[y * Size + x] = 1;
            blurred = IconMissiles.Blur(image, Size);
            Assert.Equal(1.0, blurred[65 * Size + 65], 12);
            Assert.InRange(blurred[65 * Size + 50], 0.4, 0.75);
        }

        [Fact]
        public void EveryPolygonIsConvex()
        {
            foreach (double[,] p in IconMissiles.LeftPolygons)
            {
                int n = p.GetLength(0), sign = 0;
                Assert.True(n >= 3);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, m = (i + 2) % n;
                    double cross = (p[j, 0] - p[i, 0]) * (p[m, 1] - p[j, 1]) - (p[j, 1] - p[i, 1]) * (p[m, 0] - p[j, 0]);
                    if (Math.Abs(cross) < 1e-9) continue;
                    int s = Math.Sign(cross);
                    if (sign == 0) sign = s;
                    Assert.Equal(sign, s);
                }
            }
        }

        // B2: B (1.5x as wide, 1.2x as long as the game model) moved 3.99 px
        // inboard, so the strakes reach 1 px into the wingtip's soft edge.
        [Fact]
        public void ShapeB2()
        {
            Assert.Equal(1.0, A + 3.802 - IconMissiles.WingtipEdge, 2);
            Assert.Equal(217.385, 2 * IconMissiles.MirrorAxis - A, 3);
            // Nose tip and tail end on the centre line.
            Assert.True(IconMissiles.Inside(A, IconMissiles.NoseY + 0.05));
            Assert.False(IconMissiles.Inside(A, IconMissiles.NoseY - 0.05));
            Assert.True(IconMissiles.Inside(A, IconMissiles.TailY - 0.05));
            Assert.False(IconMissiles.Inside(A, IconMissiles.TailY + 0.05));
            // Body with strakes 7.6 px wide, without them 6.27 px (behind the strakes).
            Assert.True(IconMissiles.Inside(A - 3.75, 180));
            Assert.False(IconMissiles.Inside(A - 3.85, 180));
            Assert.True(IconMissiles.Inside(A - 3.1, 201));
            Assert.False(IconMissiles.Inside(A - 3.2, 201));
            // Tail fins 12.3 px across, mid wings 9.9 px.
            Assert.True(IconMissiles.Inside(A - 6.1, 198));
            Assert.False(IconMissiles.Inside(A - 6.2, 198));
            Assert.True(IconMissiles.Inside(A - 4.9, 160));
            Assert.False(IconMissiles.Inside(A - 5.0, 160));
            Assert.False(IconMissiles.Inside(A - 4.9, 170));
            // The rail reaches 6.5 px into the wing; the join piece fills the
            // notch at the wingtip's forward horn.
            Assert.True(IconMissiles.Inside(IconMissiles.RailEnd - 0.05, 170));
            Assert.False(IconMissiles.Inside(IconMissiles.RailEnd + 0.05, 170));
            Assert.True(IconMissiles.Inside(42.5, 152));
            Assert.False(IconMissiles.Inside(42.7, 152));
            Assert.False(IconMissiles.Inside(42, 147.4));
            // The right missile.
            Assert.True(IconMissiles.Inside(217.385, 117));
            Assert.True(IconMissiles.Inside(2 * IconMissiles.MirrorAxis - IconMissiles.RailEnd + 0.05, 170));
            Assert.False(IconMissiles.Inside(127.48, 170));
        }

        [Fact]
        public void TheRightMissileMirrorsTheLeft()
        {
            for (double y = 110.03; y < 210; y += 0.17)
                for (double x = 25.01; x < 55; x += 0.13)
                    Assert.Equal(IconMissiles.Inside(x, y), IconMissiles.Inside(2 * IconMissiles.MirrorAxis - x, y));
            double left = 0, right = 0;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (x < Size / 2) left += IconMissiles.Coverage(x, y);
                    else right += IconMissiles.Coverage(x, y);
                }
            // The same area; the sub-sample grids differ by a fraction of a
            // sample on the two sides, as in the research's reference.
            Assert.InRange(left, 790, 810);
            Assert.InRange(right / left, 0.99, 1.01);
        }

        [Fact]
        public void CoverageStaysOnTheMissiles()
        {
            Assert.Equal(1.0, IconMissiles.Coverage(37, 170));
            Assert.Equal(1.0, IconMissiles.Coverage(217, 170));
            Assert.InRange(IconMissiles.Coverage(37, 116), 0.01, 0.5);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    bool near = y >= IconMissiles.Y0 && y < IconMissiles.Y1 &&
                        ((x >= IconMissiles.X0 && x < IconMissiles.X1) || (x >= 208 && x <= 224));
                    if (!near) Assert.Equal(0.0, IconMissiles.Coverage(x, y));
                }
        }

        [Fact]
        public void PaintedAlphaIsTheHigherOne()
        {
            Assert.Equal(10, IconMissiles.PaintedAlpha(10, 0.02));
            Assert.Equal(255, IconMissiles.PaintedAlpha(0, 1.0));
            Assert.Equal(128, IconMissiles.PaintedAlpha(0, 127.5 / 255));
            Assert.Equal(200, IconMissiles.PaintedAlpha(200, 0.5));
            Assert.Equal(0, IconMissiles.PaintedAlpha(0, 0.4 / 255));
        }

        // On an empty icon the soft missiles reach the same pixels as on the
        // FS-12's (spec B2: left x 28..49, rows 114..204).
        [Fact]
        public void MissilesOnABlankIcon()
        {
            var rgba = new byte[Size * Size * 4];
            int painted = IconMissiles.PaintMissiles(rgba, out int whitened);
            Assert.Equal(Size * Size, whitened);
            Assert.Equal(2906, painted);
            int x0 = Size, y0 = Size, x1 = -1, y1 = -1;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size / 2; x++)
                {
                    int i = Index(x, y);
                    Assert.Equal(255, rgba[i]);
                    if (rgba[i + 3] == 0) continue;
                    x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x + 1); y1 = Math.Max(y1, y + 1);
                }
            Assert.Equal(new[] { 28, 114, 50, 205 }, new[] { x0, y0, x1, y1 });
            // Unity rows count from the bottom.
            Assert.Equal(255, rgba[Index(37, 170) + 3]);
            Assert.Equal(0, rgba[(170 * Size + 37) * 4 + 3]);
        }

        [Fact]
        public void PaintNeverLowersAlpha()
        {
            var random = new Random(12);
            var rgba = new byte[Size * Size * 4];
            random.NextBytes(rgba);
            byte[] before = (byte[])rgba.Clone();
            IconMissiles.PaintMissiles(rgba, out _);
            for (int i = 3; i < rgba.Length; i += 4) Assert.True(rgba[i] >= before[i]);
            Assert.Equal(255, rgba[Index(37, 170) + 3]);
        }

        [Fact]
        public void PaintedIconIsExactlySymmetric()
        {
            var random = new Random(7);
            var rgba = new byte[Size * Size * 4];
            random.NextBytes(rgba);
            byte[] missiles = (byte[])rgba.Clone();
            IconMissiles.PaintMissiles(missiles, out _);
            int changed = IconMissiles.Paint(rgba, Size, Size, out _, out int mirrored);
            Assert.True(mirrored > Size * Size / 4);
            Assert.True(changed > 0);
            for (int row = 0; row < Size; row++)
                for (int x = 0; x < Size; x++)
                    for (int c = 0; c < 4; c++)
                    {
                        // Equal to its own mirror image ...
                        Assert.Equal(rgba[(row * Size + Size - 1 - x) * 4 + c], rgba[(row * Size + x) * 4 + c]);
                        // ... and the left half is the painted one.
                        if (x < Size / 2) Assert.Equal(missiles[(row * Size + x) * 4 + c], rgba[(row * Size + x) * 4 + c]);
                    }
        }

        [Fact]
        public void MirrorCopiesColumnsAcrossTheCentre()
        {
            var rgba = new byte[Size * Size * 4];
            rgba[Index(10, 20) + 3] = 99;
            rgba[Index(250, 30) + 3] = 77;
            int changed = IconMissiles.MirrorLeftHalf(rgba, Size, Size);
            Assert.Equal(2, changed);
            Assert.Equal(99, rgba[Index(10, 20) + 3]);
            Assert.Equal(99, rgba[Index(245, 20) + 3]);
            Assert.Equal(0, rgba[Index(250, 30) + 3]);
            Assert.Equal(0, IconMissiles.MirrorLeftHalf(rgba, Size, Size));
        }

        [Fact]
        public void PaintRejectsOtherSizes()
        {
            Assert.Throws<ArgumentException>(() => IconMissiles.Paint(new byte[128 * 128 * 4], 128, 128, out _, out _));
            Assert.Throws<ArgumentException>(() => IconMissiles.Paint(new byte[Size * Size * 3], Size, Size, out _, out _));
        }
    }
}
