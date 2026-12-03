# Testing and local verification

## What the automated checks establish

The verification target is the installed KSP 1.12.5 / kOS 1.6.0.1 / MechJeb Dev #2128 combination. Tests compile production sources with .NET Framework 4.8 references and the installed managed DLLs. They do not execute Unity flight controls or install the resulting assembly into KSP.

| Suite | Coverage |
|---|---|
| `ManagedTests.cs` | Ascent ownership, vessel changes, PSG target validation, radians/degrees conversion, plan requests and repaired Classic/telemetry bindings |
| `SmartAssTests.cs` | Native target coverage, axis settings, input validation, saved settings, foreign-controller arbitration, OFF isolation and vessel changes |
| `IntegrationTests.cs` | PSG/SmartASS handoff through the installed kOS CPU argument stack and suffix invocation machinery, argument order/count, shared GUI users and changed cores |
| `PullRequestTests.cs` | Planner dispatch/timing, four-argument suffixes, node/longitude error paths; native FuelStats fields, indexing, freshness, vectors and changed cores; optional-member failures and ascent GUI synchronization |
| `Issue15Tests.cs` | Delayed stage-snapshot publication through installed kOS suffix stacks, same-tick stage changes, stale zero/positive rejection, shared readiness/refresh, partial/failed results, valid zero and vessel/core/time changes |
| `InstalledApiTests.cs` + `InstalledApiContracts.json` | Actual installed MechJeb field/property/method delegates, exact typed methods, native target enum coverage and real editable-unit conversions |
| `ScriptCompilerTests.cs` | All repository `.ks` files and all `ks`/`kerboscript` Markdown examples compiled by installed `kOS.Safe` with function and binding registries supplied and `AllowClobberBuiltins = false` |

Script validation inventories function attributes and binding registration IL from installed GameData assemblies. It reads the installed vessel shortcut list and effective body aliases from `ModuleManager.ConfigCache`. The optional AGX range is conservatively reserved even if AGX is disabled. An unrecognized dynamic binding registration fails the inventory rather than silently dropping names.

The script harness also audits declarations/parameters/functions/loop variables against both registries and lexical reserved words. Negative controls cover mixed-case function/binding collisions, local declarations hiding writable controls, reserved names and forbidden script-level `CLOBBERBUILTINS` directives. A positive control compiles supported system-control assignments and locks as intentional control operations.

The compiler does not resolve every runtime suffix or prove a feasible flight. Suffix calls and behavior are covered separately by managed integration tests. Registry reports list the installed assemblies and SHA-256 values used for name checks.

## Run the verification tool

Requirements: Python 3.9+, Mono, .NET SDK with Roslyn, .NET Framework 4.8 reference assemblies, Mono.Cecil 0.11.x, a private KSP installation and the **KSPBuildTools 0.0.5** `build/include/Log.cs` source from the repository's existing NuGet dependency. The tool does not download packages. Provide paths for your machine:

```sh
python3 tools/verify_local.py \
  --ksp-root "$KSP_ROOT" \
  --work-dir "$VERIFICATION_DIR" \
  --csc "$ROSLYN_CSC" \
  --framework-refs "$NET48_REFS" \
  --cecil "$CECIL_DLL" \
  --log-source "$KSPBUILD_LOG_CS"
```

Set `KSP_ROOT` to the game directory, `VERIFICATION_DIR` to an external output directory, `ROSLYN_CSC` to the SDK's `Roslyn/bincore/csc.dll`, `NET48_REFS` to the Framework reference directory, and the remaining variables to the dependency files. `--mono` and `--dotnet` can override executable discovery. All options are visible with `python3 tools/verify_local.py --help`.

The output directory must be outside the repository and game. The tool copies only the required private references there, compiles with warnings treated as errors, runs the suites and writes `validation.json`, `script-results.json`, an installed registry inventory and per-check logs. Its final hash check verifies that installed references did not change during the run. Keep these private game DLL copies out of Git and release packages.

The project no longer contains automatic deployment targets. This verification tool invokes Roslyn directly, builds the full release assembly identity from `version.txt` and matching source metadata, and keeps outputs outside the game/repository. Release packaging and public-reference CI are handled by `tools/ci.py`; see [Release](Release.md).

## Manual KSP checks

Copy the addon from a build containing the new API to a separate test installation, then copy scripts to its kOS archive. These checks are prepared for manual validation; **they have not been executed in a running KSP session as part of this verification**.

1. On a parked vessel with MechJeb and kOS, run `Examples/Status.ks` or `Tests/GuidanceStatusTest.ks`. Verify that core/PSG/SmartASS status reads agree with the GUI. These scripts do not change targets, plans or controls. TestRunner menu option 9 selects the guidance status check.
2. Review a vehicle's PSG stage/coast plan in the GUI. Run `Examples/PsgAscent.ks` with its default false parameter. Verify the orbit target uses metres and degrees and that ascent is not engaged. Verify `UPDATEPLAN()` respects the native plan and stage data. `RESETPLAN()` should be checked only when replacing manual stage/coast choices is intended.
3. Where a surface-pointing maneuver is appropriate, release competing kOS steering locks and coordinate SAS/other steering mods. Run `Examples/SmartAss.ks` with true. Check the target angles and final OFF state in the GUI. Also check a valid maneuver-node target and an advanced target reference.
4. Check handoff with PSG or native node execution active: SmartASS engagement should be refused and SmartASS OFF must preserve the other controller. Release all ascent GUI users before expecting SmartASS to engage. Verify technology/avionics locks remain enforced.
5. For a vehicle-specific ascent, explicitly engage PSG and monitor solution status, stage behavior and achieved orbit in KSP. Record flight results separately from compiler/API checks. Optimizer convergence and trajectory quality depend on the vehicle and native plan.
6. Switch vessels and verify new commands use the new master core. A SmartASS target previously engaged on the old vessel remains there. Verify the shared GUI state and ascent user ownership described in [Compatibility](Compatibility.md).
7. On an orbiting test vessel, verify the [planner](ManeuverPlanner.md) operations and accepted time references against the native GUI. Check explicit X_FROM_NOW delays, LONGITUDE/LAN target preservation and an error case with no valid target. Plan circularization only after the preceding orbit-raising burn has completed; these are separate planning calls, not an automatically sequenced transfer.
8. Read [stage statistics](StageStats.md), compare vacuum/atmosphere segments and timestamps with the GUI, and check a stage that produces multiple segments. Confirm native KSP stage numbers differ from lookup indices and that retained views follow a switched vessel or reject a now-missing segment. Compare simulation vectors in the documented axes and origin.
9. Verify all six native node states listed in [API](API.md#node-executor-addonsmjnode). Check completion and abort separately: setting `NODE:ENABLED` false invokes shared native Abort and can stop GUI-started node execution. Confirm the final orbit instead of treating an idle executor as successful execution.
10. Reproduce issue #15 on its RP-1 craft with the readiness pattern in [Stage statistics](StageStats.md#readiness-after-staging-issue-15). Verify that pending/stale data cannot trigger another stage, and that fresh genuine zero remains readable. Test a stalled/failed simulation and the timeout path in `Examples/StageDeltaV.ks`. The managed regression does not replace this live craft check.

The legacy Ascent, Planner and Node suites in `Tests/` change autopilot settings, engage controls or create/remove maneuver nodes. TestRunner option 8 runs those suites too. Use a disposable test vessel/save for them. Compilation of these scripts is recorded separately from execution; no successful live-flight result is implied by compiler success.
