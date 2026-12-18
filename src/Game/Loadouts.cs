using System.Collections.Generic;
using System.Linq;
using NuclearOption.SavedMission;

namespace NORevokerECR.Game
{
    // Since game 0.35 a loadout is a list of Loadout.Mount, one per hardpoint
    // set: empty, a weapon mount, or a cargo mount with the units it carries.
    // For the log and the vanilla check: the mount's jsonKey, "-" for empty,
    // a cargo mount with its units in brackets.
    internal static class Loadouts
    {
        internal static string Key(Loadout.Mount mount)
        {
            switch (mount.MountType)
            {
                case MountType.Empty:
                    return "-";
                case MountType.Cargo:
                    return $"{Name(mount.WeaponMount)}[{string.Join("+", mount.CargoLoad?.CarriedUnits ?? new List<string>())}]";
                default:
                    return Name(mount.WeaponMount);
            }
        }

        internal static string Keys(Loadout loadout)
        {
            return loadout == null ? "none" : string.Join(", ", loadout.mounts.Select(Key));
        }

        private static string Name(WeaponMount mount) => mount != null ? mount.jsonKey : "?";
    }
}
