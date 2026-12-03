# Changelog

## 0.0.5

- Address issue #15's stale/absent stage-delta-v race with shared `INFO:STAGEDVREADY` / `STAGESTATS:READY` and explicit refresh functions. Guarded INFO stage values reject unavailable data instead of reporting a false zero; existing staging scripts need a readiness check. Add delayed-publication regression tests and a timeout example. Vehicle-specific native calculation failures still require separate live validation.
- Target KSP 1.12.5, kOS 1.6.0.1 and MechJeb 2.16.0.0 Dev #2128.
- Add PSG ascent controls and telemetry through `PSG`, `PVG` and `PSGASCENT`.
- Add SmartASS targets, surface angles, advanced pointing, smoothing and state through `SMARTASS` and `SMARTACS`.
- Integrate adapted orbital/rendezvous operations, fuel-flow stage statistics, optional-member diagnostics and ascent GUI synchronization from PRs #10, #11, #16, #18 and #19.
- Adapt explicit X_FROM_NOW timing from PR #14 without its incompatible transfer dependency; add nine TIMED suffixes and stable native operation identifiers.
- Preserve the selected target when planning LONGITUDE/LAN and validate all native node results before placement.
- Protect native MechJeb attitude users during SmartASS handoff and stopping.
- Repair Classic ascent settings, ascent-specific staging/thrust limits and renamed telemetry bindings.
- Replace obsolete solid-booster lead-time access with an explicit unsupported error; expose the native TWR fraction separately.
- Add English API documentation, kOS examples, managed integration checks and installed-registry script compilation.
- Add verified GitHub Actions build/release jobs, deterministic packaging and CKAN metadata with exact validated dependencies.
- Install the DLL under `GameData/kOS.MechJeb2.Addon/Plugins/`; remove a previous manually installed root-level DLL before upgrading manually.

Live KSP flight, native attitude actuation and optimizer convergence have not been tested by the automated suite.
