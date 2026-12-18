# NO-RevokerECR: notes for Claude sessions

This repo is the EA-12 Revoker ECR mod for Nuclear Option. It is a BepInEx plugin that clones the FS-12 Revoker at game
start into a separate aircraft (jsonKey `EA12`, prefab hash `0x45413132`) with Seb's sensor, power, weight and weapon
changes. The vanilla FS-12 stays untouched. Public name: "EA-12 Revoker ECR". GitHub: `GeraldHofbauerWeb/NO-RevokerECR`
(MIT). It is listed in NOMNOM under the id `NO-RevokerECR`.

The full history (feasibility check, every version, what was verified in game) is in the NO-Tools Claude memory,
`revoker-ecr-mod.md`.

## People and commits

- Seb (Windows) specified the aircraft and tests it in game. Gerry owns the repo and approves releases.
- **Commits carry no Claude attribution:** no `Co-Authored-By: Claude …` and no `Claude-Session:` line. Every commit
  ends with `Co-Authored-By: Seb <seb.762.51@gmail.com>` instead. This overrides the default attribution reminder.
  The same applies to PR bodies and release notes.
- In anything public (README, commits, release texts, code comments), write "Seb", never "Sebi".
- Commit subjects so far use `type: …` prefixes (`fix:`, `docs:`, `chore:`).
- NOMNOM's `isAiAssisted` is a disclosure field and stays `True`. Do not flip it.

## Layout

| Path | What it is |
|---|---|
| `src/Core/` | No game or Unity dependency, so it is unit-tested: `EcrSpec` (all EA-12 values, Seb's spec), `WeaponTable` (options per set, the mod's own mounts, `MountMath` for RCS/drag), `FlareSplit`, `VersionTag`, `IconMissiles` (the icon's ARAD-116 shape B2, soft edge and left-right mirror) |
| `src/Game/` | Game-dependent code: `Registry` (the hooks), `Builder` (the clone and the mod's mounts), `VanillaCheck`, `Inspector` (debug dump), `Loadouts` (loadout text), `VersionTagPatch`, `Reflect`, `IconPainter` (GPU copy of the FS-12's icon, painted with `IconMissiles`, as the EA-12's `mapIcon`) |
| `src/Plugin.cs` | Entry point. Applies the patches and logs the hooked methods at start ("Hooks: …") |
| `tests/` | xUnit tests for `src/Core`, plus source guards such as `PluginHasNoProcessFilter` |
| `scripts/` | Build, packaging and local install (see below) |
| `lib/refs/`, `build/`, `dist/` | Generated, not in git |

The mod makes two kinds of weapon mounts. Internal copies (`InternalCopy`) are a game mount with RCS and drag set to 0
for the bays. Swapped mounts (`SwappedMount`, since 1.1.0) are a game rack whose rounds are replaced by another missile:
one per round, or with `Rounds = 1` a single missile on the rack's centre line (the ALM-C450). The rounds keep the
rack's rail settings, and mass, RCS and drag follow the game's per-round rule. The rack and round geometry can be read
offline from the game files with UnityPy (`resources.assets`, Unity 2022.3.62f2 up to game 0.34.6, Unity 6000.3.28
since 0.35, with a typetree generator loaded from `Managed/`), so offsets do not need a game start.

Loadouts (game 0.35, mod 1.2.0): a `Loadout` is `Loadout.mounts`, one `Loadout.Mount` per hardpoint set. `Mount` is a
read-only struct (empty, a weapon mount, or a cargo mount with its units); build it with `Loadout.Mount.FromWeaponMountSafe`
and replace list entries instead of changing them. `mounts` is built once from the serialized data and then always
returns the same list. The hangar default is `AircraftParameters.DefaultPlayerLoadout` (0.34.6: `loadouts[1]`; the
empty `loadouts[0]`, which the game never read, is gone). `Loadouts` writes them for the log and the vanilla check.

The plugin hooks exactly four methods: `Application.version` (getter), `Encyclopedia.AfterLoad`, `Hangar.Awake` and
`FactionHQ.OnMissionLoad`. Every hook catches its own exceptions and reports them once through `Plugin.Fail`, so a
problem in the mod never breaks the game's code path. Adding a hook needs a good reason.

## Build and install

All scripts run from anywhere and use a .NET 8 SDK container when no local `dotnet` exists. The game path defaults to
`/mnt/games/SteamLibrary/steamapps/common/Nuclear Option` (override with `GAME=`).

1. `scripts/make-refs.sh`: makes `lib/refs/` (reference-only assemblies from the installed game, plus `GAME_BUILD` and
   `GAME_VERSION`). Needed before the first build and after every game update. Never commit `lib/refs/`.
2. `scripts/build.sh`: builds, runs the tests and packs `dist/NO-RevokerECR-<version>.zip` (just the DLL at the root,
   the layout NOMM expects).
3. `scripts/bundle-nomm.sh`: packs `dist/NO-RevokerECR-<version>-NOMM.zip` (folder with DLL and `meta.json`, plus a
   German `LIESMICH.txt`) for players who get a build before NOMNOM has it. Deliberately no `.nommpack`: importing one
   disables every mod not in the pack.
4. `scripts/install-local.sh`: installs into Gerry's game the way NOMM would. It replaces the copy wherever NOMM keeps
   it, including `BepInEx/disabledPlugins/`, so it never switches the mod on by itself.

The version lives only in `src/NORevokerECR.csproj` (`<Version>`).

## Checking a change in game

- `DebugDump = true` in the BepInEx config writes the sensors, radar, countermeasures, capacitor, laser, part masses
  and weapon options of the FS-12, Ifrit, Darkreach and the finished EA-12 to the BepInEx log, and the painted icon to
  `BepInEx/NO-RevokerECR-icon.png`.
- The icon (1.3.0) is painted on each client from the FS-12's sprite (whole 256 x 256 `sprite.rect`, not the tight
  `textureRect`), with a mip chain. A dedicated server has no graphics and keeps the FS-12's icon. No game art is in
  the repo; check the shape offline against the research's reference PNGs, not by committing them.
- `VanillaCheck` snapshots the donor aircraft and mounts before the build and compares them afterwards. The log must
  say "Vanilla check passed". Anything else means the clone leaked into a vanilla definition.
- Verify any claim about game mechanics in the decompiled game code before passing it to Seb or Gerry. A subagent's
  wrong claim about the jammer pod once made Seb spec a capacitor rule the game does not have (0.4.0).
- Values for the testers are given in nautical miles, as they see them in game.

## Multiplayer and the dedicated server

- The mod appends `_NO-RevokerECR-v<version>` to the game version. The lobby list and the server list only show games
  with exactly the same version, so every player and the server need the same build.
- Blueprinter also appends its own tag. Players need the same Blueprinter state as the host or server. The io-main
  server has no Blueprinter.
- There is no `[BepInProcess]` filter, on purpose: with one, the plugin did not load in `NuclearOptionServer` (the 1.0.1
  fix). A test guards against it coming back.
- The server copy is deployed by NO-Commander's `deploy/amp/install.sh`, which takes the newest NOMM zip from `dist/`.
  Server restarts only happen with 0 players and go through the NO-Commander session or Gerry.

## Releases

Releases are outward-facing and need Gerry's explicit OK.

1. Bump `<Version>`, run `scripts/build.sh` (and `scripts/bundle-nomm.sh` if testers need a bundle).
2. Commit (Seb trailer), tag `vX.Y.Z`, push.
3. Create a GitHub release with exactly one asset: `dist/NO-RevokerECR-X.Y.Z.zip`.
4. NOMNOM adds it by itself (`autoUpdateArtifacts`), keeping `gameVersion` and dependencies. Its "hourly" job really
   runs every 5 to 10 hours, so testers who need it sooner get the NOMM bundle directly.
5. A `gameVersion` change goes through NOMNOM's "Update gameVersion" issue template. The mod icon is changed through
   its "Update Mod Image URL" form (hash as plain hex, no `sha256:` prefix).

## CI

`.github/workflows/test.yml` runs `dotnet test` on `ubuntu-latest` and reports to pipepush (project `no-revokerecr`).
It stays on GitHub-hosted runners because a public repo must not run fork PRs on a self-hosted machine.
