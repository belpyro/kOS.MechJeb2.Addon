# Stage statistics

`ADDONS:MJ:STAGESTATS` (alias `SS`) exposes MechJeb's latest completed vacuum and atmospheric fuel-flow simulations. Reads request an update; simulation work is asynchronous, so a request does not guarantee a fresh result in the same tick. This API does not activate engines, stages or flight controls.

| Suffix | Result |
|---|---|
| `READY` | Both snapshots pass the current vessel/stage freshness barrier; reading polls/requests native updates |
| `REFRESH()` | Reset the shared freshness barrier and request new snapshots; returns true before completion |
| `STAGECOUNT` | Number of segment indices available in both result lists |
| `STAGEDELTAV(index)` | FuelStats pair for a zero-based fuel-flow segment index |
| `VACT`, `ATMOT` | Universal time of each simulation's input snapshot |
| `VACR`, `ATMOR` | Position vectors used as simulation inputs |
| `VACV`, `ATMOV` | Velocity vectors used as simulation inputs |
| `VACU`, `ATMOU` | Forward/up vectors used as simulation inputs |

`ADDONS:MJ:STAGEDELTAV(index)` is a shortcut to the same lookup. An index must be a finite non-negative integer within both result lists; otherwise the call raises a kOS error. `STAGECOUNT` can be zero while results are unavailable. Check timestamps and retry later when freshness matters.

A zero segment count alone does not distinguish failure from a successfully completed empty run. `READY` can be true for the latter; there is then no valid segment index, while the guarded INFO current-stage delta-v is zero.

Vector conversion matches MechJeb's `.xzy` swizzle followed by the current Planetarium world rotation. These are native simulation vectors in world axes; they do not apply kOS's ship-relative position origin. Position snapshots should not be treated as `SHIP:POSITION`.

## Readiness after staging (issue #15)

The monitor shared with `INFO` starts a freshness barrier on first use and invalidates it when the authoritative active stage number, vessel identity or native rebuild flag changes, or universal time rewinds. It also invalidates data when the vessel's stage cache diverges from or resynchronizes with the active StageManager value, because MechJeb builds its simulation from that cache. `REFRESH()` and `INFO:REFRESHSTAGEDV()` explicitly reset the barrier. The stage cache must be synchronized, both result lists must be available, the native rebuild/failure flags must be clear, and both snapshot times must be finite, equal and strictly newer than the barrier. A late result from a pre-stage job, including a same-tick snapshot, is rejected.

This does not make the simulation synchronous. `READY` / `INFO:STAGEDVREADY` request updates without blocking KSP. They may stay false while a job is pending or failing. An already accepted same-stage snapshot can remain ready while the next periodic simulation runs; inspect `VACT` and `ATMOT` when you need an age limit, or explicitly refresh to require newer data.

The barrier is shared by INFO, STAGESTATS and scripts using the same active core. One reader's explicit refresh makes the other readers wait for newer data too.

The guarded INFO stage-delta-v suffixes raise a kOS error while not ready. They no longer turn an absent result into zero. Existing scripts that immediately read stage delta-v must add a readiness check. Raw FuelStats views and timestamps remain accessible for inspection and can still describe an older snapshot; adding readiness does not freeze those views.

After intentionally activating a stage, explicitly request a fresh result before testing its delta-v:

```ks
// Activates one stage. Run only where staging is intended.
local mjStageInfo is addons:mj:info.
stage.
mjStageInfo:refreshstagedv().
wait until mjStageInfo:stagedvready.
print "Fresh stage delta-v: " + mjStageInfo:stagedeltavvac.
```

[Examples/StageDeltaV.ks](../Examples/StageDeltaV.ks) adds a timeout and performs no staging by default. Passing true activates one stage and reports fresh delta-v; it never automatically activates a second stage. If another controller changes staging or a simulation fails between a readiness check and a numeric read, the getter rechecks and reports an error. Coordinate such changes with the script.

Zero is accepted when returned by a valid fresh native snapshot, including a successfully completed empty simulation. The native failure flag distinguishes that case from a failed simulation which cleared its lists. It remains a native prediction, not proof of actual fuel exhaustion or engine flameout. This fix addresses the asynchronous missing/stale-result race; it does not claim to repair every vehicle-specific zero-delta-v calculation reported in the issue's comments.

## Fuel-flow segments and values

A pair exposes `STAGE` (the requested **segment index**), `VACUUM` / `VAC`, and `ATMOSPHERE` / `ATMO`. Each FuelStats value exposes the native type's public numeric fields and non-indexed numeric properties, using uppercase suffix names. The installed version includes:

| Group | Suffixes |
|---|---|
| Segment identity and duration | `KSPSTAGE`, `STARTTIME`, `DELTATIME`, `SPOOLUPTIME` |
| Performance | `DELTAV`, `ISP`, `THRUST`, `MINTHRUST`, `MAXTHRUST`, `MAXACCEL` |
| Mass | `STARTMASS`, `ENDMASS`, `STAGEDMASS`, `RESOURCEMASS`, `CONTROLLABLEMASS` |
| RCS | `MAXRCSDELTAV`, `MINRCSDELTAV`, `RCSISP`, `RCSDELTATIME`, `RCSTHRUST`, `RCSMASS`, `RCSSTARTTMR`, `RCSENDTMR`, `RCSULLAGETIME` |

Values pass through from MechJebLib without conversion. In Dev #2128, delta-v is in m/s, Isp and durations are in seconds, mass is in tonnes and thrust is in kN. `MAXACCEL`, `RCSSTARTTMR` and `RCSENDTMR` are in m/s²; the two TMR fields are thrust-to-mass ratios, not dimensionless TWR. `STARTTIME` is elapsed simulation time, whereas `VACT` and `ATMOT` are universal times. Unlike FuelStats thrust, `INFO:CURRENTTHRUST`, `INFO:MAXTHRUST`, `INFO:MINTHRUST` and `INFO:RCSTHRUST` use newtons.

Methods requiring parameters, such as native TWR calculations, and non-numeric data such as engine signatures are not exposed. The native units follow the pinned [simulation builder](https://github.com/MuMech/MechJeb2/blob/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3/MechJebLibBindings/FuelFlowSimulation/SimVesselBuilder.cs) and [fuel-flow simulation](https://github.com/MuMech/MechJeb2/blob/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3/MechJebLib/FuelFlowSimulation/FuelFlowSimulation.cs).

A KSP stage may produce multiple fuel-flow segments, including bookkeeping segments aligning atmospheric and vacuum results. **The lookup index is not a KSP inverse-stage number.** Read `KSPSTAGE` to identify a segment's native stage. Summing or grouping segments requires handling this distinction.

Index zero is not a request for the current stage. MechJeb reverses generated segments before publishing its lists; use `KSPSTAGE` and `STARTTIME` to interpret their order.

Pairs and FuelStats objects are live views. Retaining one does not freeze a simulation snapshot: later reads use the current master core and the same segment index. After vessel or stage-plan changes, that index can refer to different data or become invalid. Copy individual numeric values if a script needs a stable record.

```ks
local mjStats is addons:mj:stagestats.
local mjSegmentCount is mjStats:stagecount.
print "Common segments: " + mjSegmentCount.
if mjSegmentCount > 0 {
    local mjSegment is mjStats:stagedeltav(0).
    print "KSP stage: " + mjSegment:vac:kspstage.
    print "Vacuum delta-v: " + mjSegment:vac:deltav.
    print "Atmosphere delta-v: " + mjSegment:atmo:deltav.
    print "Vacuum snapshot UT: " + mjStats:vact.
}
```

Tests use the installed MechJebLib FuelStats type and managed module fixtures to check field/property coverage, indexing, update requests, vector conversion and changed cores. `Issue15Tests` also checks delayed publication, stale zero/positive values, same-tick staging, shared refresh, failed/partial results and clock rewind. Live RP-1 staging and in-game vector alignment have not been tested by this suite.
