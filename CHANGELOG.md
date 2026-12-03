# Changelog

## 0.1.0

- Target KSP 1.12.5, kOS 1.6.0.1 and MechJeb 2.16.0.0 Dev #2128.
- Add PSG ascent controls and telemetry through `PSG`, `PVG` and `PSGASCENT`.
- Add SmartASS targets, surface angles, advanced pointing, smoothing and state through `SMARTASS` and `SMARTACS`.
- Protect native MechJeb attitude users during SmartASS handoff and stopping.
- Repair Classic ascent settings, ascent-specific staging/thrust limits and renamed telemetry bindings.
- Replace obsolete solid-booster lead-time access with an explicit unsupported error; expose the native TWR fraction separately.
- Add English API documentation, kOS examples, managed integration checks and installed-registry script compilation.
- Add verified GitHub Actions build/release jobs, deterministic packaging and CKAN metadata with exact validated dependencies.
- Install the DLL under `GameData/kOS.MechJeb2.Addon/Plugins/`; remove a previous manually installed root-level DLL before upgrading manually.

Live KSP flight, native attitude actuation and optimizer convergence have not been tested by the automated suite.
