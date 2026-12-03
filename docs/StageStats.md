# Stage statistics

`ADDONS:MJ:STAGESTATS` (alias `SS`) exposes MechJeb's latest completed vacuum and atmospheric fuel-flow simulations. Reads request an update; simulation work is asynchronous, so a request does not guarantee a fresh result in the same tick. This API does not activate engines, stages or flight controls.

| Suffix | Result |
|---|---|
| `STAGECOUNT` | Number of segment indices available in both result lists |
| `STAGEDELTAV(index)` | FuelStats pair for a zero-based fuel-flow segment index |
| `VACT`, `ATMOT` | Universal time of each simulation's input snapshot |
| `VACR`, `ATMOR` | Position vectors used as simulation inputs |
| `VACV`, `ATMOV` | Velocity vectors used as simulation inputs |
| `VACU`, `ATMOU` | Forward/up vectors used as simulation inputs |

`ADDONS:MJ:STAGEDELTAV(index)` is a shortcut to the same lookup. An index must be a finite non-negative integer within both result lists; otherwise the call raises a kOS error. `STAGECOUNT` can be zero while results are unavailable. Check timestamps and retry later when freshness matters.

Vector conversion matches MechJeb's `.xzy` swizzle followed by the current Planetarium world rotation. These are native simulation vectors in world axes; they do not apply kOS's ship-relative position origin. Position snapshots should not be treated as `SHIP:POSITION`.

## Fuel-flow segments and values

A pair exposes `STAGE` (the requested **segment index**), `VACUUM` / `VAC`, and `ATMOSPHERE` / `ATMO`. Each FuelStats value exposes the native type's public numeric fields and non-indexed numeric properties, using uppercase suffix names. The installed version includes:

| Group | Suffixes |
|---|---|
| Segment identity and duration | `KSPSTAGE`, `STARTTIME`, `DELTATIME`, `SPOOLUPTIME` |
| Performance | `DELTAV`, `ISP`, `THRUST`, `MINTHRUST`, `MAXTHRUST`, `MAXACCEL` |
| Mass | `STARTMASS`, `ENDMASS`, `STAGEDMASS`, `RESOURCEMASS`, `CONTROLLABLEMASS` |
| RCS | `MAXRCSDELTAV`, `MINRCSDELTAV`, `RCSISP`, `RCSDELTATIME`, `RCSTHRUST`, `RCSMASS`, `RCSSTARTTMR`, `RCSENDTMR`, `RCSULLAGETIME` |

Values pass through from MechJebLib without conversion. Delta-v is in m/s, Isp and durations are in seconds. Mass and thrust retain native simulation units; do not assume the same scaling as the `INFO` wrapper. Methods requiring parameters, such as native TWR calculations, and non-numeric data such as engine signatures are not exposed.

A KSP stage may produce multiple fuel-flow segments, including bookkeeping segments aligning atmospheric and vacuum results. **The lookup index is not a KSP inverse-stage number.** Read `KSPSTAGE` to identify a segment's native stage. Summing or grouping segments requires handling this distinction.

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

Tests use the installed MechJebLib FuelStats type and managed module fixtures to check field/property coverage, indexing, update requests, vector conversion and changed cores. Live simulation completion and in-game vector alignment have not been tested by this suite.
