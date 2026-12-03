# kOS.MechJeb2.Addon 0.0.5

This release adds native PSG ascent guidance, SmartASS control, expanded maneuver planning and fuel-flow statistics to the kOS MechJeb addon. It also introduces explicit stage-delta-v readiness to prevent unavailable or stale simulation results from being treated as an exhausted stage.

## Compatibility

- **KSP:** 1.12.5.
- **kOS / kOS.Safe:** 1.6.0.1. The CKAN dependency includes its epoch: `1:1.6.0.1`.
- **MechJeb:** 2.16.0.0 **Dev #2128** (`MechJeb2-dev` version `2.16.0.0-2128`). Other development builds and the stable MechJeb package are not validated targets.
- **License:** MIT. Author: belpyro.

For CKAN, enable the optional MechJeb development repository: `https://ksp.sarbian.com/ckan/MechJeb2-ci.tar.gz`. The addon retains the existing CKAN identifier **kOS-MechJeb2**. Dependencies are installed separately and are not bundled.

## New and updated APIs

- **PSG ascent:** `PSG`, `PVG` and `PSGASCENT` expose the installed native PSG autopilot, orbit targets, plan requests, optimizer settings and guidance telemetry. `PVG` is a naming alias; the old PVG implementation and its full stage editor are not included. Orbit altitudes use metres and public angle settings use degrees.
- **SmartASS:** `SMARTASS` and `SMARTACS` expose native targets, surface angles, advanced pointing, smoothing and steering state. The module is shared with the GUI. Engagement guards and stop handling preserve other native attitude users; independent kOS steering, SAS and other mods still require coordination.
- **Maneuver planning:** add `ECCENTRICITY`, `LONGITUDE`, `LAN`, `PLANE`, `KILLRELVEL`, `CHANGEINCLINATION` and `LAMBERT`. Nine `TIMED` variants accept explicit `X_FROM_NOW` delays. `OPERATIONIDS` provides stable native class identifiers. LONGITUDE/LAN preserve the selected target, and all returned nodes are validated before placement.
- **Stage statistics:** `STAGESTATS` / `SS` and `STAGEDELTAV(index)` expose native vacuum/atmosphere fuel-flow segments, snapshot times and vectors. Segment indices are not KSP inverse-stage numbers; read `KSPSTAGE` and the documented ordering.
- **Compatibility repairs:** update Classic ascent settings, ascent-specific staging/thrust rules, telemetry bindings, optional-member diagnostics and ascent GUI synchronization. `NODE:STATE` exposes the six states in the validated MechJeb build.

The release incorporates adapted contributions from PRs #10, #11, #16, #18 and #19, plus the independent timing changes from #14. The incompatible transfer/targeting PR chain is not included.

## Required migration for stage-delta-v scripts

The asynchronous-data race reported in [issue #15](https://github.com/belpyro/kOS.MechJeb2.Addon/issues/15) is guarded through a shared freshness monitor:

- `INFO:STAGEDVREADY` and `STAGESTATS:READY` report readiness.
- `INFO:REFRESHSTAGEDV()` and `STAGESTATS:REFRESH()` request newer snapshots.
- `INFO:STAGEDELTAVVAC` / `SDV`, `STAGEDELTAVATM` / `SDVATM` and `STAGEDELTAVATMVAC` / `SDVSTR` now raise a clear kOS error while their data is unavailable or invalidated. They no longer expose a misleading zero in that state.

**Existing staging scripts must add a readiness check.** After intentional staging, request a fresh result and wait before reading its value:

```ks
local mjStageInfo is addons:mj:info.
// After intentionally activating a stage:
mjStageInfo:refreshstagedv().
wait until mjStageInfo:stagedvready.
print "Fresh stage delta-v: " + mjStageInfo:stagedeltavvac.
```

A genuinely zero result from a fresh successful simulation remains valid, including a successfully completed empty run. Zero remains a native prediction, not proof of actual fuel exhaustion or engine flameout. The [bounded example](https://github.com/belpyro/kOS.MechJeb2.Addon/blob/v0.0.5/Examples/StageDeltaV.ks) adds a timeout and performs no staging by default.

Other migration points:

- `DROPSOLIDSLEADTIME` / `SLDSLEAD` report an unsupported-setting error. Use `DROPSOLIDSTWRPCT` / `SLDSTWR`, a fraction in 0..1, not seconds or a 0..100 percentage.
- Removed impact/suicide-burn predictions return descriptive `Unavailable:` strings and must not be used as numeric landing inputs.
- `ASCENT:ENABLED` operates on the selected ascent mode. Disabling ASCENT/PSG removes the addon's shared user; GUI users may keep ascent enabled.
- `NODE:ENABLED = FALSE` invokes shared native Abort and can stop GUI-started node execution. It does not have ASCENT's remove-only-the-addon-user semantics.

## Upgrade and installation

1. Install the exact dependencies listed above.
2. For a manual upgrade, remove the old `GameData/kOS.MechJeb2.Addon/kOS.MechJeb2.Addon.dll` if present.
3. Extract the release ZIP's **GameData** directory into the KSP directory. The plugin belongs at `GameData/kOS.MechJeb2.Addon/Plugins/kOS.MechJeb2.Addon.dll`. Keep one copy of the addon DLL.
4. Update affected scripts using the migration notes above. CKAN manages file replacement for CKAN installations.

Four assets accompany the release: the mod ZIP, its `.zip.sha256` checksum, resolved `.ckan` metadata and `kOS.MechJeb2.Addon.version`.

## Validation and remaining limits

Validation covers 659 managed regression checks, 230 installed-version API contracts, native editable-unit checks, kOS compilation with function/binding registries and builtin clobbering disabled, CKAN schemas, native install mapping and release-pipeline checks. Builds against the private installed DLLs and pinned public references produced identical plugin binaries. Release artifacts are built and verified by GitHub Actions.

**Live KSP/RP-1 flight tests, native staging on the issue's original craft, attitude actuation and optimizer convergence have not been performed.** The separate report of permanently zero delta-v on a particular first-stage configuration has not been independently reproduced or declared fixed. Issue #15 remains open pending live validation. CKAN indexing is performed by the external NetKAN service after publication.

See the versioned [API reference](https://github.com/belpyro/kOS.MechJeb2.Addon/blob/v0.0.5/docs/API.md), [stage-statistics guide](https://github.com/belpyro/kOS.MechJeb2.Addon/blob/v0.0.5/docs/StageStats.md) and [testing guide](https://github.com/belpyro/kOS.MechJeb2.Addon/blob/v0.0.5/docs/Testing.md) for the full contracts and prepared manual checks.
