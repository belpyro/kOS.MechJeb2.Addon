# Wrapper API reference

For the complete specialized APIs, see [PSG](PSG.md), [SmartASS](SmartASS.md), [Maneuver planner](ManeuverPlanner.md) and [Stage statistics](StageStats.md). The addon-level suffixes and aliases are listed in [README](../README.md#api).

Check `ADDONS:MJ:AVAILABLE` before obtaining wrappers. They require a current master MechJeb core and can raise a kOS error if the core is missing or a required native member is unavailable. The remaining examples assume that prerequisite; examples which configure guidance, plan nodes or execute burns change game state.

## Core wrapper (`ADDONS:MJ:CORE`)

The core wrapper now only exposes core status, since all functional wrappers are available directly on the addon.

| Suffix    | Type    | Description                                   |
|-----------|---------|-----------------------------------------------|
| `RUNNING` | Boolean | Native running flag on the current master core; use addon AVAILABLE to test for a missing core |

```ks
local mjCoreAddon is addons:mj.
if mjCoreAddon:available {
    local mjCore is mjCoreAddon:core.
    print "MechJeb running: " + mjCore:running.
} else {
    print "MechJeb core is not available.".
}
```

---

### Vessel state wrapper (`ADDONS:MJ:VESSEL` / `ADDONS:MJ:VESSELINFO`)

This wrapper exposes real-time vessel state (numbers mostly taken from MechJeb's internal `VesselState`).
All suffix names are case-insensitive in kOS; here they are shown in UPPERCASE as they are registered.

#### Time & gravity

| Suffix  | Alias | Description                                 |
|---------|-------|---------------------------------------------|
| `TIME`  | `T`   | Universal time in seconds                   |
| `LOCALG`| `G`   | Local gravitational acceleration (m/s²)     |

#### Velocities

| Suffix                   | Alias     | Description                                                   |
|--------------------------|-----------|---------------------------------------------------------------|
| `SPEEDORBITAL`           | `ORBVEL`  | Orbital speed relative to the reference body (m/s)           |
| `SPEEDSURFACE`           | `SURFVEL` | Surface speed relative to the rotating body (m/s)            |
| `SPEEDVERTICAL`          | `VERTVEL` | Vertical component of surface velocity (m/s)                 |
| `SPEEDSURFACEHORIZONTAL` | `SURFHVEL`| Horizontal component of surface velocity (m/s)               |
| `SPEEDORBITHORIZONTAL`   | `ORBHVEL` | Horizontal component of orbital velocity (m/s)               |

#### Attitude

| Suffix          | Alias   | Description                                     |
|-----------------|---------|-------------------------------------------------|
| `VESSELHEADING` | `HDG`   | Vessel heading in degrees (0 = North)          |
| `VESSELPITCH`   | `PITCH` | Vessel pitch in degrees (0 = horizon, + up)    |
| `VESSELROLL`    | `ROLL`  | Vessel roll in degrees                         |

#### Altitudes

| Suffix              | Alias    | Description                                             |
|---------------------|----------|---------------------------------------------------------|
| `ALTITUDEASL`       | `ALTASL` | Altitude above sea level (m)                           |
| `ALTITUDETRUE`      | `ALTTRUE`| True altitude above terrain (m)                        |
| `SURFACEALTITUDEASL`| `SURFALT`| Surface altitude above sea level under the vessel (m)  |

#### Orbit

| Suffix                     | Alias   | Description                                  |
|----------------------------|---------|----------------------------------------------|
| `ORBITAPA`                 | `APA`   | Apoapsis altitude above sea level (m)        |
| `ORBITPEA`                 | `PEA`   | Periapsis altitude above sea level (m)       |
| `ORBITPERIOD`              | `ORBITPER` | Orbital period (s)                        |
| `ORBITTIMETOAP`            | `TTOAP` | Time to apoapsis (s)                         |
| `ORBITTIMETOPE`            | `TTOPE` | Time to periapsis (s)                        |
| `ORBITLAN`                 | `LAN`   | Longitude of ascending node (deg)            |
| `ORBITARGUMENTOFPERIAPSIS` | `ARGPE` | Argument of periapsis (deg)                  |
| `ORBITINCLINATION`         | `INCL`  | Orbital inclination (deg)                    |
| `ORBITECCENTRICITY`        | `ECC`   | Orbital eccentricity                         |
| `ORBITSEMIAXIS`            | `SMA`   | Orbital semi-major axis (m)                  |

#### Surface position

| Suffix              | Alias    | Description                                         |
|---------------------|----------|-----------------------------------------------------|
| `CELESTIALLONGITUDE`| `CESTLON`| Celestial-frame longitude from native Planetarium axes (degrees), distinct from body-fixed LONGITUDE |
| `LATITUDE`          | `LAT`    | Vessel latitude (deg)                               |
| `LONGITUDE`         | `LON`    | Vessel longitude (deg)                              |

#### Aero angles

| Suffix              | Alias    | Description                                                              |
|---------------------|----------|--------------------------------------------------------------------------|
| `AOA`               | _(none)_ | Angle of attack relative to airflow (deg)                                |
| `AOS`               | _(none)_ | Angle of sideslip relative to airflow (deg)                              |
| `DISPLACEMENTANGLE` | `DISPANG`| Angle between surface velocity and the vessel's nose, ignoring roll (0…180 degrees) |

#### Aero / speed / drag

| Suffix         | Alias | Description                                          |
|----------------|-------|------------------------------------------------------|
| `MACH`         | `MACH`| Mach number (speed relative to speed of sound)      |
| `SPEEDOFSOUND` | `SOS` | Local speed of sound (m/s)                          |
| `DRAGCOEF`     | `CD`  | Effective drag coefficient                          |

#### Atmosphere / pressure

| Suffix                   | Alias  | Description                                              |
|--------------------------|--------|----------------------------------------------------------|
| `ATMOSPHERICDENSITYGRAMS`| `RHO`  | Atmospheric density (g/m³)                               |
| `MAXDYNAMICPRESSURE`     | `QMAX` | Maximum dynamic pressure experienced this flight (Pa)    |
| `DYNAMICPRESSURE`        | `Q`    | Current dynamic pressure (Pa)                            |

#### Intake air

| Suffix              | Alias       | Description                                                  |
|---------------------|-------------|--------------------------------------------------------------|
| `INTAKEAIR`         | `INTAKE`    | Current intake air supply (kg/s) |
| `INTAKEAIRALLINTAKES`| `INTAKEALL`| Supply if all intakes were open (kg/s) |
| `INTAKEAIRNEEDED`   | `INTAKENEED`| Engine intake air demand at current throttle (kg/s) |
| `INTAKEAIRATMAX`    | `INTAKEMAX` | Engine intake air demand at maximum throttle (kg/s) |

#### Misc orbital / aerothermal

| Suffix                        | Alias    | Description                                                             |
|-------------------------------|----------|-------------------------------------------------------------------------|
| `ANGLETOPROGRADE`            | `ANGPRO` | Angle between vessel forward and velocity prograde vector (deg)        |
| `FREEMOLECULARAEROTHERMALFLUX`| `FMFLUX`| Estimated free molecular aerothermal flux (W/m²)                        |

#### Net forces

| Suffix     | Alias | Description                         |
|------------|-------|-------------------------------------|
| `PUREDRAG` | `DRAG`| Pure drag acceleration magnitude (m/s²)       |
| `PURELIFT` | `LIFT`| Pure lift acceleration magnitude (m/s²)       |

#### Example

```ks
set mjVessel to addons:mj:vessel.

print "Surface speed: " + mjVessel:SPEEDSURFACE.
print "Altitude ASL:  " + mjVessel:ALTITUDEASL.
print "Q:             " + mjVessel:DYNAMICPRESSURE.
print "Mach:          " + mjVessel:MACH.
print "AoA:           " + mjVessel:AOA.
```
---

### Info items wrapper (`ADDONS:MJ:INFO`)

This wrapper exposes MechJeb “Info Items” (methods marked with `ValueInfoItem`) as kOS suffixes.
All suffix names are case-insensitive in kOS; here they are shown in UPPERCASE as they are registered.

Numeric results are raw method values, not the GUI's automatically prefixed display text. String results can contain units, localized text or `N/A`; use them for display, not numeric comparisons or persistent identifiers. In particular, formatted target information is not a numeric target-controller API. Units below were checked against the pinned [MechJeb Info Items source](https://github.com/MuMech/MechJeb2/blob/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3/MechJeb2/MechJebModuleInfoItems.cs).

#### Maneuver / node

| Suffix | Alias | Type | Description |
| ---------------------------- | ----------- | --- | ------------------------------------- |
| `NEXTMANEUVERNODEBURNTIME` | `BURN` | String | Burn time for next maneuver node |
| `TIMETOMANEUVERNODE` | `NODEETA` | String | Time to next maneuver node |
| `NEXTMANEUVERNODEDELTAV` | `NODEDV` | String | ΔV of the next maneuver node |

#### TWR / thrust / acceleration

| Suffix | Alias | Type | Description |
| ----------------- | ---------- | --- | --------------------------------------- |
| `SURFACETWR` | `STWR` | Number | Surface TWR |
| `LOCALTWR` | `LTWR` | Number | Local TWR |
| `THROTTLETWR` | `TTWR` | Number | TWR at current throttle |
| `CURRENTACC` | `ACC` | Number | Current thrust acceleration (m/s²) |
| `CURRENTTHRUST` | `THRUST` | Number | Current thrust (N) |
| `MAXTHRUST` | `MAXTH` | Number | Maximum available thrust (N) |
| `MINTHRUST` | `MINTH` | Number | Minimum engine thrust (N) |
| `MAXACC` | `MAXACC` | Number | Maximum thrust acceleration (m/s²) |
| `MINACC` | `MINACC` | Number | Minimum thrust acceleration (m/s²) |
| `ACCELERATION` | `A` | Number | Vessel g-force (g), not acceleration in m/s² |

#### Atmosphere / pressure / drag

| Suffix | Alias | Type | Description |
| ------------------ | --------- | --- | ------------------------------------- |
| `ATMPRESSUREKPA` | `P_KPA` | Number | Atmospheric pressure (kPa) |
| `ATMPRESSURE` | `P` | Number | Atmospheric pressure (atm) |
| `ATMDESITYDRAG` | `DRAG` | Number | Current vessel drag force, kN |
| `DRAGCOEF` | `CD` | Number | Aerodynamic drag coefficient |

#### Coordinates / position

| Suffix | Alias | Type | Description |
| -------------------- | --------- | --- | --------------------------------- |
| `COORDINATESTRING` | `COORD` | String | Formatted latitude/longitude |

#### Orbit basics

| Suffix | Alias | Type | Description |
| -------------------------- | ------------ | --- | ---------------------------------------- |
| `MEANANOMALY` | `MA` | Number | Mean anomaly (degrees) |
| `CURRENTORBITSUMMARY` | `ORBSUM` | String | Current orbit summary |
| `TARGETORBITSUMMARY` | `TORBSUM` | String | Target orbit summary |
| `CURRENTORBITSUMMARYINC` | `ORBSUMINC` | String | Orbit summary incl. inclination |
| `TARGETORBITSUMMARYINC` | `TORBSUMINC` | String | Target orbit summary incl. incl. |
| `ORBITALENERGY` | `ENERGY` | Number | Specific orbital energy (J/kg) |
| `POTENTIALENERGY` | `POT` | Number | Specific potential energy (J/kg) |
| `KINETICENERGY` | `KIN` | Number | Specific kinetic energy (J/kg) |
| `TIMETOIMPACT` | `IMPACT` | String | Removed in Dev #2128; returns an `Unavailable:` string |
| `SUICIDEBURNCOUNTDOWN` | `SBC` | String | Removed in Dev #2128; returns an `Unavailable:` string |
| `TIMETOSOITRANSITION` | `SOIETA` | String | Time to SOI transition |
| `SURFACEGRAVITY` | `g` | Number | Surface gravity (m/s²) |
| `ESCAPEVELOCITY` | `VESC` | Number | Escape velocity (m/s) |
| `CIRCULARORBITSPEED` | `VCIRC` | Number | Circular orbit velocity (m/s) |

#### RCS

| Suffix | Alias | Type | Description |
| --------------------- | ---------- | --- | ---------------------------------- |
| `RCSTHRUST` | `RCSF` | Number | RCS thrust (N) |
| `RCSTRANSLATIONEFF` | `RCSEFF` | String | RCS translation efficiency |
| `RCSDELTAVVAC` | `RCSDV` | Number | RCS delta-v in vacuum (m/s) |

#### Angular velocity

| Suffix | Alias | Type | Description |
| ------------------- | ---------- | --- | --------------------- |
| `ANGULARVELOCITY` | `ANGVEL` | String | Formatted angular velocity (degrees/s), not a vector |

#### Vessel basics

| Suffix | Alias | Type | Description |
| ------------------- | ---------- | --- | -------------------------------------- |
| `VESSELNAME` | `NAME` | String | Vessel name |
| `VESSELTYPE` | `TYPE` | String | Vessel type |
| `VESSELMASS` | `MASS` | Number | Total vessel mass (tonnes) |
| `MAXVESSELMASS` | `MASSMAX` | String | Formatted facility mass limit (editor info item) |
| `DRYMASS` | `DRYM` | Number | Dry mass (tonnes) |
| `LFO_MASS` | `LFO` | Number | LiquidFuel and Oxidizer mass (tonnes) |
| `MONOPROP_MASS` | `MP` | Number | MonoPropellant mass (tonnes) |
| `ELECTRICCHARGE` | `EC` | Number | ElectricCharge resource amount (resource units) |
| `PARTCOUNT` | `PC` | Integer | Part count |
| `MAXPARTCOUNT` | `PCMAX` | String | Formatted facility part limit (editor info item) |
| `PARTCOUNTANDMAX` | `PCM` | String | Part count with max info |
| `STRUTCOUNT` | `STRUTS` | Integer | Strut count |
| `FUELLINESCOUNT` | `LINES` | Integer | Fuel lines count |
| `VESSELCOST` | `COST` | Number | Vessel cost |
| `CREWCOUNT` | `CREW` | Integer | Crew count |
| `CREWCAPACITY` | `CAP` | Integer | Crew capacity |

#### Target distance / relative motion

| Suffix | Alias | Type | Description |
| ------------------------------ | --------- | --- | --------------------------------------- |
| `TARGETDISTANCE` | `TDIST` | String | Distance to target |
| `HEADINGTOTARGET` | `THDG` | String | Heading to target |
| `TARGETRELV` | `TRELV` | String | Relative velocity to target |
| `TARGETTTCLOSEAPP` | `TCA` | String | Time to closest approach |
| `TARGETCLOSEAPPDIST` | `CADIST` | String | Closest approach distance |
| `TARGETCLOSEAPPRELV` | `CAREL` | String | Relative velocity at closest approach |

#### Target sphere of influence / capture

| Suffix | Alias | Type | Description |
| --- | --- | --- | --- |
| `PERIAPSISINTARGETSOI` | `TPERI` | String | Formatted periapsis of a future patch in the target body's sphere of influence |
| `TARGETCAPTUREDV` | `TCAPDV` | String | Formatted delta-v for capture by the target body |

#### Target orbital elements and equatorial nodes

| Suffix | Alias | Type | Description |
| --- | --- | --- | --- |
| `TARGETAPOAPSIS` | `TAPA` | String | Formatted target apoapsis altitude |
| `TARGETPERIAPSIS` | `TPEA` | String | Formatted target periapsis altitude |
| `TARGETINCLINATION` | `TINCL` | String | Formatted target inclination |
| `TARGETORBITPERIOD` | `TORBITPER` | String | Formatted target orbital period |
| `TARGETORBITSPEED` | `TORBVEL` | String | Formatted target orbital speed |
| `TARGETORBITTIMETOAP` | `TTTOAP` | String | Formatted target time to apoapsis |
| `TARGETORBITTIMETOPE` | `TTTOPE` | String | Formatted target time to periapsis |
| `TARGETLAN` | `TLAN` | String | Formatted target longitude of ascending node |
| `TARGETLDN` | `TLDN` | String | Formatted target longitude of descending node |
| `TARGETTIMETOASCENDINGNODE` | `TTAN` | String | Formatted target time to its equatorial ascending node |
| `TARGETTIMETODESCENDINGNODE` | `TTDN` | String | Formatted target time to its equatorial descending node |
| `TARGETAOP` | `TAOP` | String | Formatted target argument of periapsis |
| `TARGETECCENTRICITY` | `TECC` | String | Formatted target eccentricity |
| `TARGETSMA` | `TSMA` | String | Formatted target semi-major axis |
| `TARGETMEANANOMALY` | `TMA` | String | Formatted target mean anomaly |
| `TARGETTRUELONGITUDE` | `TTLON` | String | Formatted target true longitude |

#### Relative orbital geometry

| Suffix | Alias | Type | Description |
| --- | --- | --- | --- |
| `SYNODICPERIOD` | `SYNOD` | String | Formatted synodic period with the target |
| `PHASEANGLE` | `PHASE` | String | Formatted phase angle |
| `TARGETPLANETPHASEANGLE` | `TPHASE` | String | Formatted target planet phase angle |
| `RELATIVEINCLINATIONTOTARGET` | `RINCL` | String | Formatted relative inclination to the target |
| `TIMETOASCENDINGNODEWITHTARGET` | `TTANWT` | String | Formatted time to an ascending node relative to the target orbit |
| `TIMETODESCENDINGNODEWITHTARGET` | `TTDNWT` | String | Formatted time to a descending node relative to the target orbit |
| `TIMETOEQUATORIALASCENDINGNODE` | `TTEAN` | String | Formatted vessel time to its equatorial ascending node |
| `TIMETOEQUATORIALDESCENDINGNODE` | `TTEDN` | String | Formatted vessel time to its equatorial descending node |

#### Biomes

| Suffix | Alias | Type | Description |
| ------------------- | ------------ | --- | ----------------------- |
| `CURRENTRAWBIOME` | `RAWBIOME` | String | Raw biome identifier |
| `CURRENTBIOME` | `BIOME` | String | Display biome name |

#### Stage ΔV / burn time

These are native current-stage/total Info Items. For indexed fuel-flow segment data and freshness timestamps, use [STAGESTATS](StageStats.md); its lookup index is not a KSP inverse-stage number.

`STAGEDELTAVVAC`, `STAGEDELTAVATM` and `STAGEDELTAVATMVAC` now validate the shared freshness barrier before reading the native current-segment data. They raise a descriptive kOS error while statistics are unavailable or invalidated instead of returning a misleading zero. This also applies to their aliases. Other total delta-v and burn-time Info Items retain native behavior.

| Suffix | Alias | Type | Description |
| --------------------- | ---------- | --- | -------------------------------------------- |
| `STAGEDVREADY` | — | Boolean | Poll/request both simulations; true when snapshots pass the shared vessel/stage freshness barrier |
| `REFRESHSTAGEDV()` | — | Function → Boolean | Reset that barrier and request new snapshots; true acknowledges the request, not completion |
| `STAGEDELTAVVAC` | `SDV` | Number | Native stage delta-v in vacuum (m/s) |
| `STAGEDELTAVATM` | `SDVATM` | Number | Native stage delta-v at atmospheric conditions (m/s) |
| `STAGEDELTAVATMVAC` | `SDVSTR` | String | Combined/Formatted stage ΔV atm/vac |
| `STAGETIMEFULL` | `TBURNF` | Number | Stage time at full throttle (seconds) |
| `STAGETIMECURRENT` | `TBURNC` | Number | Stage time at current throttle (seconds) |
| `STAGETIMEHOVER` | `THOVER` | Number | Native hover time estimate (seconds) |
| `TOTALDVVAC` | `TDV` | Number | Total vessel delta-v in vacuum (m/s) |
| `TOTALDVATM` | `TDVATM` | Number | Total vessel delta-v at atmospheric conditions (m/s) |
| `TOTALDVATMVAC` | `TDVSTR` | String | Combined/Formatted total ΔV atm/vac |

#### Example

```ks
set info to addons:mj:info.

print "Surface TWR:    " + info:SURFACETWR.
print "Total DV (vac): " + info:TOTALDVVAC.
if info:stagedvready {
    print "Stage DV (vac): " + info:stagedeltavvac.
} else {
    print "Stage delta-v is pending.".
}
print "Target dist:    " + info:TARGETDISTANCE.
print "Biome:          " + info:CURRENTBIOME.
```

---


### Ascent autopilot wrapper (`ADDONS:MJ:ASCENT`)

This wrapper selects the native ascent mode, controls the shared ascent user and exposes Classic turn-profile settings together with ascent-specific staging/thrust rules. Use [PSG](PSG.md) for PSG targets, optimizer controls and telemetry.
All suffix names are case-insensitive in kOS; here they are shown in UPPERCASE as they are registered.

`ASCENT:ENABLED` operates on the currently selected ascent mode; it does not select Classic automatically. `PSG:ENABLED = TRUE` selects PSG before engaging. Both share the addon's ascent user. Disabling either removes that user while GUI users can keep ascent engaged.

#### Getting the wrapper

```ks
set mj  to addons:mj.
set asc to mj:ascent.
```

---

#### Basic control

| Suffix       | Alias    | Type   | R/W | Description                                      |
|--------------|----------|--------|-----|--------------------------------------------------|
| `ENABLED`    | –        | bool   | R/W | Read native state; enable adds the addon user, disable removes only that user.        |
| `ASCENTTYPE` | `ASCTYPE`| string | R/W | Ascent mode: `CLASSIC` or `PSG`; accepts `PVG` as an alias. Changes require inactive ascent.     |

---

#### Target orbit (classic)

| Suffix               | Alias   | Type   | R/W | Description                              |
|----------------------|---------|--------|-----|------------------------------------------|
| `DESIREDALTITUDE`    | `DSRALT`| number | R/W | Desired orbit altitude (m).             |
| `DESIREDINCLINATION` | `INC`   | number | R/W | Desired orbital inclination (degrees).  |

---

#### Turn profile (gravity turn)

| Suffix               | Alias      | Type   | R/W | Description                                       |
|----------------------|------------|--------|-----|---------------------------------------------------|
| `TURNSTARTALTITUDE`  | `STARTALT` | number | R/W | Altitude to start gravity turn (m).              |
| `TURNSTARTVELOCITY`  | `STARTV`   | number | R/W | Velocity to start gravity turn (m/s).            |
| `TURNENDALTITUDE`    | `ENDALT`   | number | R/W | Altitude to finish gravity turn (m).             |
| `TURNENDANGLE`       | `ENDANG`   | number | R/W | Pitch angle at end of gravity turn (degrees).    |
| `TURNSHAPEEXPONENT`  | `TSHAPEEXP`| number | R/W | Turn shape exponent (0–1, clamped).              |
| `AUTOPATH`           | –          | bool   | R/W | Automatically compute turn profile (AutoPath).   |

---

#### Roll profile

| Suffix          | Alias     | Type   | R/W | Description                                      |
|-----------------|-----------|--------|-----|--------------------------------------------------|
| `FORCEROLL`     | `FROLL`   | bool   | R/W | Force roll during ascent.                        |
| `VERTICALROLL`  | `VROLL`   | number | R/W | Roll angle during vertical ascent (degrees).     |
| `TURNROLL`      | `TROLL`   | number | R/W | Roll angle during gravity turn (degrees).        |
| `ROLLALTITUDE`  | `ROLLALT` | number | R/W | Altitude where roll is applied (m).              |

---

#### Corrective steering

| Suffix                  | Alias        | Type   | R/W | Description                               |
|-------------------------|--------------|--------|-----|-------------------------------------------|
| `CORRECTIVESTEERING`    | `CSTEER`     | bool   | R/W | Enable classic corrective steering.       |
| `CORRECTIVESTEERINGGAIN`| `CSTEERGAIN` | number | R/W | Corrective steering gain (multiplier).    |

---

#### AoA & dynamic pressure limits

| Suffix                     | Alias      | Type   | R/W | Description                                             |
|----------------------------|------------|--------|-----|---------------------------------------------------------|
| `LIMITAOA`                 | `LIMAOA`   | bool   | R/W | Enable angle-of-attack limit.                          |
| `MAXAOA`                   | –          | number | R/W | Maximum allowed AoA (degrees).                         |
| `AOALIMITFADEOUTPRESSURE`  | `AOAFADEQ` | number | R/W | Dynamic pressure where the AoA limit fades out (Pa).                |
| `LIMITQA`                  | `LIMQA`    | number | R/W | Dynamic pressure limit (Pa).                            |
| `LIMITQAENABLED`           | `LIMQAEN`  | bool   | R/W | Enable dynamic pressure limit (Q).                     |
| `LIMITTOPREVENTOVERHEATS`  | `LIMOVHT`  | bool   | R/W | Limit thrust to prevent engine overheating.            |

---

#### Circularization & QoL

| Suffix                | Alias     | Type | R/W | Description                                   |
|-----------------------|-----------|------|-----|-----------------------------------------------|
| `SKIPCIRCULARIZATION` | `SKIPCIRC`| bool | R/W | Skip circularization burn at apoapsis.        |

---

#### Autostage (ascent-specific toggle)

| Suffix      | Alias | Type | R/W | Description                                |
|-------------|-------|------|-----|--------------------------------------------|
| `AUTOSTAGE` | –     | bool | R/W | Enable MechJeb autostaging for ascent.     |

---

#### Autostage settings (ascent-specific staging rules)

| Suffix                   | Alias        | Type   | R/W | Description                                         |
|--------------------------|--------------|--------|-----|-----------------------------------------------------|
| `AUTOSTAGELIMIT`         | `ASTGLIM`    | int    | R/W | Stop autostaging at or below this KSP inverse-stage number; not a count of stage activations. |
| `AUTOSTAGEPREDELAY`      | `ASTGPRE`    | number | R/W | Delay before staging (seconds).                    |
| `AUTOSTAGEPOSTDELAY`     | `ASTGPOST`   | number | R/W | Delay after staging (seconds).                     |
| `CLAMPAUTOSTAGETHRUSTPCT`| `CLAMPTHRUST`| number | R/W | Fraction of available thrust required to release launch clamps (0–1, clamped; 0.99 means 99%). |

---

#### Fairing jettison conditions

| Suffix                     | Alias     | Type   | R/W | Description                                       |
|----------------------------|-----------|--------|-----|---------------------------------------------------|
| `FAIRINGMAXDYNAMICPRESSURE`| `FMAXQ`   | number | R/W | Maximum dynamic pressure for fairing jettison (Pa).    |
| `FAIRINGMINALTITUDE`       | `FMINALT` | number | R/W | Minimum altitude for fairing jettison (m).        |
| `FAIRINGMAXAEROTHERMALFLUX`| `FMAXFLUX`| number | R/W | Maximum aerothermal flux for fairing jettison (W/m²).    |

---

#### Hot staging & solids

| Suffix               | Alias      | Type   | R/W | Description                                      |
|----------------------|------------|--------|-----|--------------------------------------------------|
| `HOTSTAGING`         | `HOTSTAGE` | bool   | R/W | Enable hot staging.                              |
| `HOTSTAGINGLEADTIME` | `HOTLEAD`  | number | R/W | Hot staging lead time (seconds).                 |
| `DROPSOLIDS`         | `DRPSLD`   | bool   | R/W | Enable dropping of solid boosters.               |
| `DROPSOLIDSTWRPCT` | `SLDSTWR` | number | R/W | Dimensionless booster TWR threshold (native fraction, not seconds). |

`DROPSOLIDSLEADTIME` / `SLDSLEAD` are retained only to report an explicit unsupported-operation error: Dev #2128 removed the old seconds setting.

Fairing thresholds use metres, pascals and W/m². Their native enable flags are configured in MechJeb's GUI and are not exposed here; changing a threshold does not enable its corresponding rule. `DROPSOLIDSTWRPCT` accepts 0…1 and compares a booster stack's TWR with the whole rocket's TWR.

---

#### Autodeploy (antennas & panels)

| Suffix                  | Alias      | Type | R/W | Description                                      |
|-------------------------|------------|------|-----|--------------------------------------------------|
| `AUTODEPLOYANTENNAS`    | `AUTODANT` | bool | R/W | Automatically deploy antennas after launch.      |
| `AUTODEPLOYSOLARPANELS` | `AUTODSOL` | bool | R/W | Automatically deploy solar panels after launch.  |

---

#### Ascent auto-warp

| Suffix    | Alias  | Type | R/W | Description                                          |
|-----------|--------|------|-----|------------------------------------------------------|
| `AUTOWARP`| `AWARP`| bool | R/W | Enable automatic time warp for ascent.   |

---

#### Example: configuring a Classic ascent

These settings are an API illustration; run on the ground with ascent stopped and tune them for the vehicle and launch site before enabling guidance. The example changes settings and does not engage guidance.

```ks
set mj  to addons:mj.
set asc to mj:ascent.

set asc:ascenttype to "CLASSIC".

// Basic target orbit
set asc:desiredaltitude    to 250000.
set asc:desiredinclination to 51.6.

// Turn profile
set asc:turnstartaltitude  to 1500.
set asc:turnendaltitude    to 70000.
set asc:turnendangle       to 0.
set asc:turnshapeexponent  to 0.4.

// Roll profile
set asc:forceroll    to true.
set asc:verticalroll to 0.
set asc:turnroll     to 0.

// Safety limits
set asc:limitaoa                to true.
set asc:maxaoa                  to 5.
set asc:limitqaenabled          to true.
set asc:limitqa                 to 45000.
set asc:limittopreventoverheats to true.

// Autostage & fairings
set asc:autostage                 to true.
set asc:autostagelimit            to 5.
set asc:autostagepredelay         to 0.5.
set asc:autostagepostdelay        to 0.5.
set asc:fairingmaxdynamicpressure to 25000.
set asc:fairingminaltitude        to 30000.

// QoL features
set asc:autodeployantennas    to true.
set asc:autodeploysolarpanels to true.
set asc:skipcircularization   to false.
set asc:autowarp              to true.

// Review the profile in the MechJeb GUI before engaging guidance.
```

---

### Maneuver planner (`ADDONS:MJ:PLANNER`)

This wrapper creates maneuver nodes through native MechJeb operations. See [Maneuver planner](ManeuverPlanner.md) for all orbital/rendezvous and explicit timing suffixes, operation-specific time references and error behavior.

#### Getting the wrapper

```ks
set mj      to addons:mj.
set planner to mj:planner.
```

---

#### Utility suffixes

| Suffix       | Type | Description                                   |
|--------------|------|-----------------------------------------------|
| `OPERATIONS` | List | Native operation display names (can be localized) |
| `OPERATIONIDS` | List | Stable native operation class identifiers |

---

#### Basic operations

| Suffix        | Parameters                   | Description               |
|---------------|------------------------------|---------------------------|
| `CHANGEPE`    | altitude (m), timeRef        | Change periapsis          |
| `CHANGEAP`    | altitude (m), timeRef        | Change apoapsis           |
| `CIRCULARIZE` | timeRef                      | Circularize orbit         |
| `ELLIPTICIZE` | peA (m), apA (m), timeRef    | Set both apsides          |
| `SEMIMAJOR`   | sma (m), timeRef             | Change semi-major axis    |

---

#### TimeRef values

Only the references listed for each operation in [Maneuver planner](ManeuverPlanner.md#timing) are accepted. `X_FROM_NOW` retains the native GUI lead time; the nine `TIMED` suffixes take an explicit final delay in seconds. `ALTITUDE` uses the operation's GUI timing-altitude setting.

---

#### Example: Raise and circularize orbit

Run the first call to plan the orbit-raising burn. Review and execute that burn separately before running the second snippet; calling both immediately would plan against the same current orbit.

```ks
local mjRaisePlanner is addons:mj:planner.
local mjRaisePlanned is mjRaisePlanner:changeap(200000, "PERIAPSIS").
print "Orbit-raising node placed: " + mjRaisePlanned.
```

After the orbit-raising burn is complete:

```ks
local mjCircularPlanner is addons:mj:planner.
local mjCircularPlanned is mjCircularPlanner:circularize("APOAPSIS").
print "Circularization node placed: " + mjCircularPlanned.
```

---

### Node executor (`ADDONS:MJ:NODE`)

This wrapper controls MechJeb's maneuver node executor for automatic execution of planned maneuvers.

#### Getting the wrapper

```ks
set mj   to addons:mj.
set mjNode to mj:node.
```

---

#### Suffixes

| Suffix     | Alias  | Type | R/W | Description                                |
|------------|--------|------|-----|--------------------------------------------|
| `ENABLED`  | –      | bool | R/W | True calls native ExecuteOneNode with the addon user; false calls shared native Abort |
| `STATE` | – | string | R | Native state: INITIAL_WARP, ALIGNING, WARPING, LEAD, BURN or IDLE |
| `AUTOWARP` | `WARP` | bool | R/W | Enable automatic time warp to maneuver node|

The executor is shared with the MechJeb GUI. Disabling it calls native `Abort()`, clears its users and can stop a GUI-started node execution. It does not have ASCENT's remove-only-the-addon-user stop behavior. `IDLE` or `ENABLED = FALSE` can indicate completion, cancellation or failure; neither proves a successful burn. The state names above match [the pinned executor source](https://github.com/MuMech/MechJeb2/blob/9be14a31e82eb9aab66785e6f4ea0c3f05e101c3/MechJeb2/MechJebModuleNodeExecutor.cs); the old WARPALIGN name is not used by Dev #2128.

---

#### Example: Execute a maneuver node

This changes vessel controls and can warp/burn. A stopped executor does not by itself prove maneuver success.

```ks
local mjExecuteAddon is addons:mj.
if mjExecuteAddon:available and hasnode {
    local mjNodeExecutor is mjExecuteAddon:node.
    set mjNodeExecutor:autowarp to true.
    set mjNodeExecutor:enabled to true.
    wait until not mjNodeExecutor:enabled.
    print "Executor stopped; inspect the orbit and remaining nodes.".
} else {
    print "A running MechJeb core and a maneuver node are required.".
}
```
