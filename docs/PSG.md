# PSG ascent guidance

Access `ADDONS:MJ:PSG`, `PVG` or `PSGASCENT`. All three return the same wrapper for the installed PSG autopilot. The compatibility target is MechJeb 2.16.0.0 Dev #2128. The old PVG module and its full stage editor are not exposed by this API.

## Configure, review, engage

1. Configure the vehicle and its PSG stage/coast plan in MechJeb while on the ground.
2. Stop ascent before changing mode. Set `ADDONS:MJ:ASCENT:ASCENTTYPE` to `"PSG"` (or `"PVG"`). The getter returns `"PSG"`.
3. Set the orbit with `SETTARGET(periapsis, apoapsis, inclination)`. Both altitudes are metres above the reference body; inclination is degrees. Equal apsides request a circular orbit. **Zero apoapsis is not a circular-orbit sentinel.** Invalid combinations are rejected before writes.
4. Call `UPDATEPLAN()` to request fresh stage statistics and refresh the existing logical plan. A false result means the native plan update was not accepted; review the native plan and stage data. `RESETPLAN()` instead rebuilds the default plan and can replace manual stage/coast choices.
5. Review the plan and solution in MechJeb. Stop SmartASS and other steering owners before engaging ascent. Set `ENABLED` to true to add the addon's ascent user. This does not stage the vehicle or supply a launch countdown.
6. Monitor `STATUS`, `OPTIMIZERSTATE`, `LASTERROR` and `HASSOLUTION`. Read numeric guidance only when `HASSOLUTION` is true. Disabling releases the addon's user; GUI users may keep guidance engaged.

[Examples/PsgAscent.ks](../Examples/PsgAscent.ks) configures a circular target and only engages when passed an explicit true argument. Its target is an API example, not a validated flight profile for your rocket or launch site.

## Control and target suffixes

| Suffix (aliases) | Access | Meaning |
|---|---|---|
| `ENABLED` | R/W boolean | Native PSG engagement state; enabling selects PSG and adds the shared addon ascent user; disabling releases that user |
| `OWNED` | R boolean | The addon currently holds its ascent user on this core |
| `ASCENTTYPE` | R string | Current native ascent mode; use `ASCENT:ASCENTTYPE` to select a mode |
| `SETTARGET(pe, ap, inc)` | Function → boolean | Validated orbit target, metres/metres/degrees |
| `PERIAPSIS` (`DESIREDPERIAPSIS`) | R/W number | Periapsis altitude, metres; must not exceed apoapsis |
| `APOAPSIS` (`DESIREDAPOAPSIS`) | R/W number | Apoapsis altitude, metres; must not fall below periapsis |
| `INCLINATION` (`INC`) | R/W number | Desired inclination, −180…180 degrees |
| `LAN` | R/W number | Desired ascending-node longitude, 0…360 degrees |
| `FIXLAN` | R/W boolean | Enable the manual LAN constraint; setting this clears conflicting native target-plane/matched-LAN selections |
| `ARGUMENTOFPERIAPSIS` (`ARGP`) | R/W number | Argument of periapsis, −360…360 degrees; converted to native radians |
| `FIXARGUMENTOFPERIAPSIS` | R/W boolean | Enable the argument-of-periapsis constraint |
| `BURNOUTALTITUDE` | R/W number | Burnout altitude, metres |
| `FIXBURNOUTALTITUDE` | R/W boolean | Enable the burnout-altitude constraint |
| `FLIGHTPATHANGLE` (`FPA`) | R/W number | Burnout flight-path angle, −90…90 degrees; converted to native radians |

Use `SETTARGET` when changing both apsides would temporarily violate the ordering required by individual setters. Targets and optimizer settings are refused when native `PLANLOCKED` is true or ascent is engaged. Check `PLANLOCKED` even if `ENABLED` is false: the native simulator can lock a plan independently.

## Plan, optimizer and vehicle settings

| Suffix (aliases) | Access | Meaning / units |
|---|---|---|
| `PLANLOCKED` | R boolean | Native plan edit lock |
| `UPDATEPLAN()` | Function → boolean | Request stage stats and update the existing logical plan |
| `RESETPLAN()` | Function → boolean | Request stage stats and rebuild the default plan |
| `PITCHSTARTHEIGHT` | R/W number | Native pitch-program start height, metres |
| `PITCHRATE` | R/W number | Native pitch-program rate, degrees/second |
| `MINCOAST`, `MAXCOAST` | R/W number | Coast bounds, seconds; minimum must not exceed maximum |
| `MINDELTAV` | R/W number | Minimum native plan delta-v threshold, m/s |
| `OPTIMIZERPAUSETIME` | R/W number | Native optimizer pause interval, seconds |
| `PRESTAGETIME` | R/W number | Native pre-stage time, seconds |
| `ULLAGELEADTIME` | R/W number | Native ullage lead time, seconds |
| `LIMITQALPHA` | R/W number | Native PSG Q-alpha limit; same numeric convention as the installed MechJeb field |
| `DRAGCOEFFICIENT` (`CD`) | R/W number | Drag coefficient, dimensionless |
| `REFERENCEAREA` (`AREF`) | R/W number | Drag reference area, m² |
| `AUTOAERO` | R/W boolean | Native automatic aerodynamic parameters |
| `AUTOSTAGE`, `AUTOWARP` | R/W boolean | Ascent-specific staging and auto-warp settings |
| `DRAWTRAJECTORY` | R/W boolean | Native trajectory display flag |

Numbers must be finite and within the wrapper's accepted range. Aerodynamic/optimizer settings are native controls, not a guarantee of a feasible trajectory. `AUTOAERO` may let the simulator replace aerodynamic values. Shared ascent staging/thrust rules are exposed through `ASCENT`; they are distinct from the node executor's settings.

Accepted numeric bounds are inclusive:

| Suffixes | Range |
|---|---|
| `PERIAPSIS`, `APOAPSIS`, `BURNOUTALTITUDE` | 0…1e12 metres; apsides must also be ordered |
| `PITCHSTARTHEIGHT` | 0…1e9 metres |
| `PITCHRATE` | 0…180 degrees/second |
| `MINCOAST`, `MAXCOAST` | 0…1e9 seconds; minimum must not exceed maximum |
| `MINDELTAV` | 0…1e9 m/s |
| `OPTIMIZERPAUSETIME`, `PRESTAGETIME`, `ULLAGELEADTIME` | 0…1e6 seconds |
| `LIMITQALPHA` | 0…10000 in the native field's numeric convention |
| `DRAGCOEFFICIENT` | 0…1e6 |
| `REFERENCEAREA` | 0…1e12 m² |

Angle ranges are listed in the target table above. Accepted bounds validate inputs; they do not prescribe useful vehicle settings.

## Telemetry

| Suffix | Type | Meaning |
|---|---|---|
| `STATE` | String | Native PSG autopilot state |
| `STATUS` | String | Native guidance status, possibly localized |
| `OPTIMIZERSTATE` | String | Native simulator state |
| `LASTERROR` | String | Native last failure message; empty if none |
| `HASSOLUTION` | Boolean | Native guidance solution is available |
| `ISCOASTING`, `ISTERMINAL`, `ISFINISHED` | Boolean | Native phase/state flags |
| `TGO`, `CURRENTPHASETGO` | Number | Time-to-go values, seconds; require `HASSOLUTION` |
| `VGO` | Number | Velocity-to-go, m/s; requires `HASSOLUTION` |
| `PITCH`, `HEADING` | Number | Native guidance angles, degrees; require `HASSOLUTION` |

Human-readable status/error strings are for display. Do not persist them as keys or use translated text to select modes. Full stage-plan editing, timed launch windows, rendezvous and target-plane launch automation remain native GUI workflows.

The implementation was checked against [the pinned MechJeb source](https://github.com/MuMech/MechJeb2/tree/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3) and the installed DLLs. See [Testing](Testing.md) for validation limits.
