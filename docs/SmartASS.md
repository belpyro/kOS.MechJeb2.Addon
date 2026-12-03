# SmartASS attitude control

Access `ADDONS:MJ:SMARTASS` or `SMARTACS`. Both control the native SmartASS module shared with the MechJeb GUI. The addon does not create an independent SmartASS instance or per-script ownership token.

## Targets and state

| Suffix (aliases) | Access | Meaning |
|---|---|---|
| `TARGET` | R/W string | Set and engage a manual target; `"OFF"` stops SmartASS |
| `MODE` | R string | Native GUI family: `ORBITAL`, `SURFACE`, `TARGET`, `ADVANCED` or `AUTO` |
| `STATE` (`STATUS`) | R string | `AUTO` when another MechJeb controller owns attitude; `BLOCKED` when an enabled SmartASS request is suspended; otherwise the enabled target or `OFF` |
| `ENABLED` | R/W boolean | SmartASS has a non-OFF manual target and holds an attitude request; false stops it |
| `ACTIVE` | R boolean | Enabled, with no other detected MechJeb controller and no native control suspension |
| `OTHERUSERS` | R boolean | Ascent/node execution is enabled or a foreign native attitude user is present |
| `CONTROLSUSPENDED` | R boolean | Native `DeactivateControl` flag (for example avionics/control restrictions) |
| `TECHLOCKED` | R boolean | Native technology lock |
| `TARGETS`, `MODES`, `REFERENCES`, `DIRECTIONS` | R list of strings | Available native enum names; `TARGETS` omits `AUTO` |
| `ENGAGE()` | Function → boolean | Re-engage the currently selected manual target |
| `DISENGAGE()` (`OFF()`) | Function → boolean | Stop SmartASS while preserving other native attitude users |

`AUTO` is a read-only state, not a selectable manual target. `ENABLED = TRUE` requires an already selected manual target; after `OFF`, select a target explicitly. The native SmartASS logic module itself runs continuously, so its native module Enabled flag is not an indication of steering engagement.

Supported targets:

| Family | `TARGET` names |
|---|---|
| Orbital | `OFF`, `KILLROT`, `NODE`, `PROGRADE`, `RETROGRADE`, `NORMAL_PLUS`, `NORMAL_MINUS`, `RADIAL_PLUS`, `RADIAL_MINUS` |
| Surface | `SURFACE`, `SURFACE_PROGRADE`, `SURFACE_RETROGRADE`, `HORIZONTAL_PLUS`, `HORIZONTAL_MINUS`, `VERTICAL_PLUS` |
| Target | `RELATIVE_PLUS`, `RELATIVE_MINUS`, `TARGET_PLUS`, `TARGET_MINUS`, `PARALLEL_PLUS`, `PARALLEL_MINUS` |
| Advanced | `ADVANCED` |

Target-dependent modes require a valid native target/reference; `NODE` requires a maneuver node. Numeric enum values, combined names and translated GUI labels are rejected.

## Angles and settings

All angles below are degrees. A parameter change while SmartASS is engaged reapplies its current target without resetting PID; selecting a new target or explicitly calling `ENGAGE()` uses the native PID reset.

| Suffix (aliases) | Access | Meaning |
|---|---|---|
| `SETSURFACE(h, p, r)` (`SETANGLES`) | Function → boolean | Select `SURFACE`, set heading/pitch/roll and enable all three controlled axes |
| `SETSURFACEVELOCITY(y, p, r)` | Function → boolean | Select `SURFACE_PROGRADE`, set yaw/pitch/roll offsets and enable all three axes |
| `SETADVANCED(reference, direction)` | Function → boolean | Validate both enums/reference availability, then select and engage `ADVANCED` |
| `HEADING` (`SURFACEHEADING`) | R/W number | Surface heading, 0…360 |
| `PITCH` (`SURFACEPITCH`) | R/W number | Surface pitch, −90…90 |
| `SURFACEROLL` | R/W number | Surface roll, −180…180 |
| `VELOCITYYAW`, `VELOCITYPITCH`, `VELOCITYROLL` | R/W number | Surface-velocity offsets; yaw/roll −180…180, pitch −90…90 |
| `ROLL` (`FIXEDROLL`) | R/W number | Fixed roll for native direction targets, −180…180; separate from `SURFACEROLL` |
| `FORCEROLL`, `FORCEPITCH`, `FORCEYAW` | R/W boolean | Native axis flags; pitch/yaw axis selection applies to surface-angle modes |
| `SMOOTHCONTROL` | R/W boolean | Native smooth turning on surface-angle modes; native MechJeb resets it off for other target families |
| `DEGREESPERSECOND` (`SLEWRATE`) | R/W number | Smooth-turn rate, accepted range 0.001…1,000,000 degrees/second |
| `AUTODISABLE` | R/W boolean | Native automatic release when another controller takes attitude |
| `ADVANCEDREFERENCE` (`REFERENCE`) | R/W string | Saved advanced reference; takes effect immediately only when advanced steering is active |
| `ADVANCEDDIRECTION` (`DIRECTION`) | R/W string | Saved advanced direction; use names from `DIRECTIONS` |

Angles and rates must be finite. Combined commands validate all supplied values before changing angles or target. `SETADVANCED` also checks saved fixed-roll settings; surface commands check the saved slew rate when smooth turning is enabled.

## Handoff and stopping

Stop ascent/node execution before selecting a SmartASS target. If a GUI user keeps ascent engaged after `PSG:ENABLED = FALSE`, `OTHERUSERS` remains true and SmartASS engagement is still refused. Native technology locks and control suspension are also enforced.

Preparing settings while SmartASS is off does not engage it. Updating settings while it is active is refused if another MechJeb controller has since acquired attitude.

The native `Engage` call with target OFF clears *all* attitude users. This addon removes only the SmartASS user when others exist, then performs native OFF cleanup only when no foreign controller remains. Stopping SmartASS therefore does not abort PSG or node execution.

`ACTIVE` reports MechJeb's controller ownership and suspension, not measured pointing accuracy. Separate kOS steering locks, SAS and third-party steering outside MechJeb's user pool are not automatically arbitrated. The GUI and scripts share state; scripts can change the GUI target, and GUI changes affect the script's reads. On vessel changes, new commands follow the new master core; the old vessel's SmartASS target remains as configured.

[Examples/SmartAss.ks](../Examples/SmartAss.ks) reads status by default. Passing true enables a five-second surface-pointing demonstration and then stops it. Run the steering demonstration only on a vessel where that maneuver is appropriate.

Native behavior was checked against [the pinned SmartASS source](https://github.com/MuMech/MechJeb2/blob/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3/MechJeb2/MechJebModuleSmartASS.cs) and installed DLL contracts. See [Testing](Testing.md).
