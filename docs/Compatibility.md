# Compatibility and migration

## Validated installation

| Component | Version used for verification |
|---|---|
| KSP | 1.12.5.3190, Windows x64 game installation |
| MechJeb | 2.16.0.0, Dev #2128 |
| kOS / kOS.Safe | 1.6.0.1 |
| MechJeb source | `9be14a31e82eb9aab66785e6f4ea0c3f05e101c3` |

Validation runs outside KSP on macOS/Mono using copied installed managed DLLs. No game/Unity binaries are redistributed. Matching assembly version `2.16.0.0` alone does not establish a matching MechJeb API: development builds can differ under the same assembly version.

## Changes from v0.0.4

- `PSG` / `PVG` / `PSGASCENT` expose the installed PSG implementation. Scripts written for old PVG internals or another mod's MechJeb addon need their suffixes and units checked.
- `SMARTASS` / `SMARTACS` expose the native shared SmartASS module. Surface roll and direction-target fixed roll are separate settings.
- `ASCENT:ASCENTTYPE` is writable and reports `CLASSIC` or `PSG`. `PVG` is accepted on input and normalized to `PSG`. Native mode changes are refused during engaged ascent.
- Classic turn-profile values now bind to `MechJebModuleAscentClassicAutopilot`, where this MechJeb version stores them.
- Ascent uses its own staging rules and thrust limits. `ASCENT:AUTOWARP` refers to ascent, while `NODE:AUTOWARP` refers to maneuver execution.
- `DROPSOLIDSLEADTIME` / `SLDSLEAD` no longer exist natively. Reading or writing them throws a descriptive kOS error. Use `DROPSOLIDSTWRPCT` / `SLDSTWR`, a dimensionless fraction in 0…1. Do not copy seconds into this setting or multiply its value by 100.
- `INFO:TIMETOIMPACT` / `IMPACT` and `INFO:SUICIDEBURNCOUNTDOWN` / `SBC` return descriptive `Unavailable:` strings because the corresponding native predictions were removed. They must not be used as numeric landing inputs.
- Renamed native vessel/info members are mapped behind existing suffixes. The historical `ATMDESITYDRAG` spelling remains for script compatibility and reads the current drag force in kN. `DRAGCOEF` reads the current vessel drag coefficient.
- Wrapper initialization is lazy and independent. An unsupported optional wrapper does not prevent unrelated wrappers from initializing. Bound delegates resolve the current core instance rather than retaining the first vessel.
- Missing optional field/property bindings keep unrelated suffixes usable. Accessing a dependent suffix raises a descriptive error instead of returning a fabricated value. The suffix can still appear in `HASSUFFIX`; availability of a wrapper does not guarantee every optional member exists. Required members and type errors still fail explicitly.
- Ascent mode changes synchronize the native GUI PSG settings flag, including same-mode requests, while preserving active-ascent guards and ownership.
- Maneuver planning adds orbital/rendezvous operations and explicit timing; see [Maneuver planner](ManeuverPlanner.md). Time-reference availability is operation-specific.
- `STAGESTATS` exposes fuel-flow segment indices and live views of asynchronous simulation results; see [Stage statistics](StageStats.md). Segment indices are not inverse-stage numbers.
- `INFO:STAGEDELTAVVAC` / `SDV`, `STAGEDELTAVATM` / `SDVATM` and `STAGEDELTAVATMVAC` / `SDVSTR` now reject unavailable/stale snapshots with a kOS error. Poll `INFO:STAGEDVREADY` or `STAGESTATS:READY` first, and request a refresh after intentional staging. This replaces the old ambiguous zero behavior from [issue #15](https://github.com/belpyro/kOS.MechJeb2.Addon/issues/15); scripts need the readiness pattern in [Stage statistics](StageStats.md#readiness-after-staging-issue-15).

MechJeb also has its own native kOS integration in this development build. This project's entry point remains `ADDONS:MJ`; its suffixes and ownership rules are documented here. They are not interchangeable with another addon's namespace.

## Ownership and limitations

`ASCENT` and `PSG` use one shared addon user in the native ascent pool. Stop removes that user, preserving GUI users. An enabled autopilot may therefore remain enabled after an addon stop; inspect `OWNED` as well. If a GUI clears the pool, `OWNED` becomes false.

SmartASS uses the native module's shared attitude request. Its target and settings are shared with the GUI. Engagement guards detect native ascent/node execution before the next attitude tick and detect foreign attitude users. These guards do not coordinate independent kOS steering, SAS or unrelated flight-control mods.

`NODE:ENABLED = FALSE` calls the executor's shared native Abort and clears all executor users, including GUI users. This differs from ASCENT/PSG stopping. `NODE:STATE` exposes Dev #2128's six states (`INITIAL_WARP`, `ALIGNING`, `WARPING`, `LEAD`, `BURN`, `IDLE`); an idle/stopped executor does not prove a successful maneuver. See [Node executor](API.md#node-executor-addonsmjnode).

PSG settings require an editable native plan. Full stage/coast-plan editing, timed launch windows, rendezvous launches and live-flight trajectory quality are outside the current API. The installed native plan remains authoritative; `RESETPLAN()` can replace its custom choices.

Tests establish managed API compatibility, units, validation and controller arbitration. They do not establish flight feasibility, optimizer convergence, UI rendering or control performance in a running KSP session. See [Testing](Testing.md).
