using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mirage;
using NORevokerECR.Core;
using UnityEngine;

namespace NORevokerECR.Game
{
    // Shows at every start that building the EA-12 leaves the game's own
    // aircraft and weapons alone. Everything the EA-12 is copied from or reads
    // values from (FS-12, Ifrit, Darkreach, the source weapon mounts and
    // their racks and rounds) is written down before the build and compared
    // after it.
    internal static class VanillaCheck
    {
        private static readonly string[] AircraftKeys = { EcrSpec.OriginalKey, EcrSpec.RadarDonorKey, EcrSpec.OpticsDonorKey };

        internal static string Take()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (string key in AircraftKeys) Aircraft(sb, key);
                foreach (string key in SourceMounts()) Mount(sb, key);
                return sb.ToString();
            }
            catch (Exception e)
            {
                Plugin.Fail("vanilla check", e);
                return null;
            }
        }

        internal static void Verify(string before)
        {
            if (before == null) return;
            string after = Take();
            if (after == null) return;
            string[] was = Lines(before), now = Lines(after);
            if (before == after)
            {
                Plugin.Log.LogInfo($"Vanilla check passed: FS-12, KR-67, SFB-81 and the source weapon mounts are unchanged " +
                    $"after building the EA-12 ({was.Length} entries compared)");
                return;
            }
            foreach (string line in was.Except(now)) Plugin.Log.LogError("Vanilla check, before: " + line);
            foreach (string line in now.Except(was)) Plugin.Log.LogError("Vanilla check, after:  " + line);
            Plugin.Log.LogError("Vanilla check FAILED: building the EA-12 changed the game's own aircraft or weapons. Please report this.");
        }

        private static void Aircraft(StringBuilder sb, string key)
        {
            AircraftDefinition def = Builder.Aircraft(key);
            if (def == null)
            {
                sb.AppendLine(key + ": missing");
                return;
            }
            string k = key + " ";
            sb.AppendLine(k + $"definition {def.name} \"{def.unitName}\" code={def.code} value={F(def.value)} mass={F(def.mass)} " +
                $"index={((INetworkDefinition)def).LookupIndex}");
            sb.AppendLine(k + "description " + def.description);
            Sprite icon = def.mapIcon;
            sb.AppendLine(k + (icon != null
                ? $"mapIcon {icon.name} texture={(icon.texture != null ? icon.texture.name : "none")} rect={icon.rect}"
                : "mapIcon none"));

            AircraftParameters p = def.aircraftParameters;
            if (p != null)
            {
                sb.AppendLine(k + $"parameters {p.name} \"{p.aircraftName}\" rank={p.rankRequired} standardLoadouts={p.StandardLoadouts?.Length}");
                sb.AppendLine(k + $"default loadout: {Loadouts.Keys(p.DefaultPlayerLoadout)}");
            }

            GameObject root = def.unitPrefab;
            if (root == null)
            {
                sb.AppendLine(k + "prefab missing");
                return;
            }
            NetworkIdentity identity = root.GetComponent<NetworkIdentity>();
            Aircraft aircraft = root.GetComponent<Aircraft>();
            sb.AppendLine(k + $"prefab {root.name} hash=0x{(identity != null ? identity.PrefabHash : 0):X8} " +
                $"definition={(aircraft != null && ((Unit)aircraft).definition != null ? ((Unit)aircraft).definition.jsonKey : "none")}");

            foreach (Countermeasure c in root.GetComponentsInChildren<Countermeasure>(true))
                sb.AppendLine(k + $"{c.GetType().Name} @ {Inspector.PathOf(root, c.transform)}: ammo={c.ammo}" +
                    (c is RadarJammer ? ", " + Reflect.Describe(c, "capacitance") : ""));
            foreach (TargetDetector d in root.GetComponentsInChildren<TargetDetector>(true))
            {
                string radar = d is Radar r
                    ? $", maxRange={F(r.RadarParameters.maxRange)} maxSignal={F(r.RadarParameters.maxSignal)} minSignal={F(r.RadarParameters.minSignal)} " +
                      $"clutter={F(r.RadarParameters.clutterFactor)} doppler={F(r.RadarParameters.dopplerFactor)}, " + Reflect.Describe(r, Builder.RadarFields)
                    : "";
                sb.AppendLine(k + $"{d.GetType().Name} @ {Inspector.PathOf(root, d.transform)}: {Reflect.Describe(d, Builder.OpticFields)}{radar}");
            }
            foreach (PowerSupply s in root.GetComponentsInChildren<PowerSupply>(true))
                sb.AppendLine(k + $"PowerSupply @ {Inspector.PathOf(root, s.transform)}: {Reflect.Describe(s, "maxCharge")}");
            foreach (LaserDesignator l in root.GetComponentsInChildren<LaserDesignator>(true))
                sb.AppendLine(k + $"LaserDesignator @ {Inspector.PathOf(root, l.transform)}: {Reflect.Describe(l, "maxTargets", "range")}");
            foreach (UnitPart part in root.GetComponentsInChildren<UnitPart>(true))
                sb.AppendLine(k + $"part {Inspector.PathOf(root, part.transform)}: mass={F(part.mass)}");

            WeaponManager wm = root.GetComponentInChildren<WeaponManager>(true);
            if (wm != null && wm.hardpointSets != null)
            {
                foreach (HardpointSet set in wm.hardpointSets)
                    sb.AppendLine(k + $"set \"{set.name}\" ({set.hardpoints?.Count} hardpoints): {Keys(set.weaponOptions)}");
            }
        }

        private static IEnumerable<string> SourceMounts()
        {
            return WeaponTable.InternalCopies.Select(c => c.SourceKey)
                .Concat(WeaponTable.SwappedMounts.SelectMany(s => new[] { s.RackKey, s.MissileKey, s.RoundValuesKey }))
                .Distinct();
        }

        private static void Mount(StringBuilder sb, string key)
        {
            if (!Encyclopedia.WeaponLookup.TryGetValue(key, out WeaponMount m) || m == null)
            {
                sb.AppendLine(key + ": missing");
                return;
            }
            sb.AppendLine($"{key}: {m.name} \"{m.mountName}\" ammo={m.ammo} mass={F(m.mass)} emptyMass={F(m.emptyMass)} " +
                $"RCS={F(m.RCS)} emptyRCS={F(m.emptyRCS)} drag={F(m.drag)} emptyDrag={F(m.emptyDrag)} " +
                $"info={(m.info != null ? m.info.weaponName : "none")} prefab={(m.prefab != null ? m.prefab.name : "none")}");
            if (m.prefab == null) return;
            foreach (MountedMissile r in m.prefab.GetComponentsInChildren<MountedMissile>(true))
            {
                Vector3 p = r.transform.localPosition;
                sb.AppendLine($"{key} round @ {Inspector.PathOf(m.prefab, r.transform)}: info={(r.info != null ? r.info.weaponName : "none")} " +
                    $"at ({F(p.x)}, {F(p.y)}, {F(p.z)}), " + Reflect.Describe(r, Builder.RailFields));
            }
        }

        private static string Keys(IEnumerable<WeaponMount> mounts)
        {
            return mounts == null ? "none" : string.Join(", ", mounts.Select(m => m == null ? "-" : m.jsonKey));
        }

        private static string F(float value) => Reflect.Format(value);

        private static string[] Lines(string text) =>
            text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
    }
}
