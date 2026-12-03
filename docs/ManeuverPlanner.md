# Maneuver planner

Use `ADDONS:MJ:PLANNER` (alias `MANEUVERPLANNER`) with a running master MechJeb core on the active vessel. These suffixes call native MechJeb Dev #2128 operations and **create maneuver nodes**; they do not execute burns. `ADDONS:MJ:NODE` controls execution separately. Existing nodes are preserved.

`OPERATIONS` lists native display names, which can be localized. `OPERATIONIDS` lists stable native class names such as `OperationEccentricity`. A listed native operation does not imply a corresponding addon suffix. Use English time-reference identifiers; names are case-insensitive and numeric enum strings are rejected.

## Operations

Calls return true when at least one node was placed. An empty native result returns false. A reported native solver error raises a kOS error. All returned node times and delta-v components are checked before the first node is placed. Native orbital feasibility and target requirements still apply.

| Suffix | Arguments, in order | Purpose |
|---|---|---|
| `CHANGEPE` | altitude, timeRef | Set periapsis altitude in metres |
| `CHANGEAP` | altitude, timeRef | Set apoapsis altitude in metres |
| `CIRCULARIZE` | timeRef | Circularize |
| `ELLIPTICIZE` | periapsisAltitude, apoapsisAltitude, timeRef | Set both altitudes in metres |
| `SEMIMAJOR` | semiMajorAxis, timeRef | Set semi-major axis in metres from the body's centre |
| `ECCENTRICITY` | eccentricity, timeRef | Set dimensionless eccentricity |
| `LONGITUDE` | longitudeDegrees, timeRef | Shift node longitude using native OperationLongitude |
| `LAN` | longitudeDegrees, timeRef | Change longitude of ascending node |
| `PLANE` | timeRef | Match the target's orbital plane |
| `KILLRELVEL` | timeRef | Match velocity with the target |
| `CHANGEINCLINATION` | inclinationDegrees, timeRef | Change orbital inclination |
| `LAMBERT` | interceptIntervalSeconds, timeRef | Intercept a target in the same sphere of influence |

`LONGITUDE` and `LAN` accept finite angles from -360 to 360 degrees. They temporarily set the native `LongitudeOverride`, restore it even after a solver error, and leave the target controller's longitude and selected target unchanged. MechJeb can report a low-inclination warning for LAN. Native warnings are not a guarantee of trajectory quality.

## Timing

Each operation accepts its own time references, from the pinned Dev #2128 implementation:

| Operation | Supported timeRef values |
|---|---|
| `CHANGEPE`, `SEMIMAJOR`, `ECCENTRICITY`, `CIRCULARIZE` | `APOAPSIS`, `PERIAPSIS`, `X_FROM_NOW`, `ALTITUDE` |
| `CHANGEAP` | The preceding set plus `EQ_ASCENDING`, `EQ_DESCENDING` |
| `ELLIPTICIZE` | `APOAPSIS`, `X_FROM_NOW`, `ALTITUDE` |
| `LONGITUDE` | `APOAPSIS`, `PERIAPSIS` |
| `LAN` | `APOAPSIS`, `PERIAPSIS`, `X_FROM_NOW` |
| `PLANE` | `REL_ASCENDING`, `REL_DESCENDING`, `REL_NEAREST_AD`, `REL_HIGHEST_AD` |
| `KILLRELVEL` | `CLOSEST_APPROACH`, `X_FROM_NOW` |
| `CHANGEINCLINATION` | `EQ_ASCENDING`, `EQ_DESCENDING`, `EQ_NEAREST_AD`, `EQ_HIGHEST_AD`, `APOAPSIS`, `PERIAPSIS`, `X_FROM_NOW`, `ALTITUDE` |
| `LAMBERT` | `X_FROM_NOW` |

`EQ_*` references use equatorial nodes; `REL_*` references use the target's orbit. `ALTITUDE` uses the operation's altitude value already configured in MechJeb's GUI; this addon has no separate timing-altitude argument.

Existing `X_FROM_NOW` calls retain the operation's native GUI lead time. For an explicit delay, use a `TIMED` variant with **all existing arguments followed by seconds**:

`CHANGEPETIMED`, `CHANGEAPTIMED`, `CIRCULARIZETIMED`, `ELLIPTICIZETIMED`, `SEMIMAJORTIMED`, `ECCENTRICITYTIMED`, `KILLRELVELTIMED`, `CHANGEINCLINATIONTIMED`, `LAMBERTTIMED`.

Every timed call requires `"X_FROM_NOW"` and a finite non-negative delay. Calls update the native operation's shared timing settings; scripts and the GUI are not isolated. There is no `LONGITUDETIMED` or `LANTIMED` in this revision.

```ks
// Creates one planned maneuver; does not execute its burn.
local mjPlan is addons:mj:planner.
local mjPlanned is mjPlan:ellipticizetimed(150000, 250000, "X_FROM_NOW", 60).
print "Nodes placed: " + mjPlanned.
```

Transfer, course-correction, moon-return and resonant-orbit suffixes from the unmerged transfer PR chain are not included. Native names in `OPERATIONIDS` are informational.

Managed tests cover dispatch, argument order (including the four-argument ellipticize call), native units, timing restrictions, error paths, complete node-result validation and changed cores. Installed-DLL contracts check reflected members. Native trajectory calculations and live node placement require KSP validation.
