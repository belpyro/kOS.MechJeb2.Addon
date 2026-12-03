# kOS.MechJeb2.Addon

Control MechJeb ascent guidance and SmartASS from kOS, and read MechJeb flight telemetry, info items and maneuver tools.

This revision targets **KSP 1.12.5**, **kOS 1.6.0.1** and **MechJeb 2.16.0.0 Dev #2128**. Earlier MechJeb versions use different APIs and have not been validated against these changes. The implementation uses the installed **PSG** ascent autopilot; `PVG` is an API naming alias for PSG, not a port of the old PVG autopilot.

## Installation

Install kOS and the matching MechJeb version first. Extract the package's `GameData` directory into the KSP directory, so the DLL is at `GameData/kOS.MechJeb2.Addon/Plugins/kOS.MechJeb2.Addon.dll`. Keep one copy of the addon DLL. The vessel must have a running MechJeb core and a kOS processor. Technology and avionics requirements still apply.

This documentation covers **0.0.5**, including PSG, SmartASS, expanded maneuver planning and stage statistics. The earlier [v0.0.4](https://github.com/belpyro/kOS.MechJeb2.Addon/releases/tag/v0.0.4) download does not provide these additions. Use a matching release asset, or a verified Actions build for an unpublished version; see [Build and release packages](docs/Release.md#build-and-verification).

For CKAN, enable the optional MechJeb development repository: `https://ksp.sarbian.com/ckan/MechJeb2-ci.tar.gz`. The package preserves the existing CKAN identifier `kOS-MechJeb2` and requires exactly `kOS` version `1:1.6.0.1` and `MechJeb2-dev` version `2.16.0.0-2128`. Dependencies are installed separately. For a manual upgrade, remove the old root-level addon DLL before extracting the new package.

## Quick start

```ks
local mjAddon is addons:mj.
if mjAddon:available {
    local mjPsg is mjAddon:psg.
    local mjAttitude is mjAddon:smartass.
    print "Ascent mode: " + mjPsg:ascenttype.
    print "PSG: " + mjPsg:status.
    print "SmartASS: " + mjAttitude:state.
} else {
    print "A running MechJeb core is required.".
}
```

This example reads status. [Examples/Status.ks](Examples/Status.ks) also guards PSG solution telemetry before reading it. [PsgAscent.ks](Examples/PsgAscent.ks) and [SmartAss.ks](Examples/SmartAss.ks) demonstrate configuration and explicit engagement options.

For stage delta-v, first poll `ADDONS:MJ:INFO:STAGEDVREADY`. After intentional staging, call `REFRESHSTAGEDV()` and wait for readiness; pending data raises a clear error instead of appearing as zero. See [Stage statistics](docs/StageStats.md#readiness-after-staging-issue-15) and [StageDeltaV.ks](Examples/StageDeltaV.ks).

## API

| `ADDONS:MJ` suffix | Purpose |
|---|---|
| `AVAILABLE` | Whether a running master MechJeb core is available |
| `CORE` | Core status |
| `VESSEL`, `VESSELINFO` | Vessel state |
| `INFO` | MechJeb info items |
| `ASCENT`, `ASCENTGUIDANCE` | Ascent mode selection, Classic profile and ascent-specific staging/thrust settings |
| `PSG`, `PVG`, `PSGASCENT` | PSG targets, optimizer controls, plan requests and guidance state |
| `SMARTASS`, `SMARTACS` | Shared native SmartASS targets, angles and steering state |
| `PLANNER`, `MANEUVERPLANNER` | Maneuver planning |
| `STAGESTATS`, `SS` | Native vacuum/atmosphere fuel-flow segment statistics |
| `STAGEDELTAV(index)` | Shortcut to a vacuum/atmosphere FuelStats pair |
| `NODE`, `NODEEXECUTOR` | Maneuver execution |
| `VERSION` | Addon assembly version |

- [PSG API and ascent workflow](docs/PSG.md)
- [SmartASS API and controller handoff](docs/SmartASS.md)
- [Maneuver operations and explicit timing](docs/ManeuverPlanner.md)
- [Stage statistics, segment indices and snapshot freshness](docs/StageStats.md)
- [Core, vessel, INFO, ascent and node reference](docs/API.md)
- [Compatibility changes and limitations](docs/Compatibility.md)
- [Testing and local verification](docs/Testing.md)
- [Build, GitHub Actions and CKAN packages](docs/Release.md)
- [Changelog](CHANGELOG.md)
- [Release Notes for 0.0.5](docs/ReleaseNotes.md)

Suffix names and enum input names are case-insensitive. Use stable English enum identifiers, not translated GUI labels. Altitudes are metres, angles are degrees, and durations are seconds unless stated otherwise.

## Controller behavior

`ASCENT` and `PSG` share the addon's ascent user. Disabling either removes that user; MechJeb GUI users can keep ascent active. Check `PSG:OWNED` separately from `PSG:ENABLED`.

SmartASS is the same module used by the MechJeb GUI. A SmartASS command changes its shared target. Engagement is refused while ascent, maneuver execution or another MechJeb attitude user is active. Its stop command preserves other attitude users. Coordinate separate kOS steering locks, SAS and other mods yourself.

Wrappers follow the active vessel's current master MechJeb core. Switching vessels does not stop a previously engaged SmartASS target on the old vessel. The addon releases its previous ascent user when it next engages ascent on another core.

## Validation status

The code is checked with the installed DLLs, managed controller fixtures and the installed kOS compiler with function/binding registries and builtin clobbering disabled. Compilation checks syntax and identifier safety; it does not prove that a flight trajectory will converge. See [Testing](docs/Testing.md) for what has and has not run in KSP.

## License

MIT. Author: belpyro. See [LICENSE](LICENSE).
