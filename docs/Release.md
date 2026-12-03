# Build, CI and release packages

`version.txt` is the release version source. `release.json` declares the stable CKAN identifier `kOS-MechJeb2`, GitHub repository, mod folder, dependencies and allowed archive files. The assembly, KSP-AVC update file, embedded CKAN metadata, external `.ckan` and release tag must agree.

## Build and verification

Run `python3 tools/package.py --sync-metadata` after changing version/dependency declarations. This updates source metadata without building or publishing.

Run `python3 tools/ci.py check` with Python 3.12, .NET SDK 8.0.405, Mono and the pinned packages in `requirements-ci.txt`. It downloads checksum-pinned public dependencies, builds with stripped KSP 1.12.5 API references, runs managed guidance/API/script checks, validates CKAN schemas, verifies native CKAN install mapping and tests release boundaries. Downloaded kOS and MechJeb DLL hashes match the versions used for installed-runtime testing.

Cloud script checks use function/binding registries from those pinned DLLs and the explicit body alias fixture in `Tests/BodyAliases.json`, exported from the validated installation's effective body config. Local installed-runtime verification still reads its actual `ModuleManager.ConfigCache`; see [Testing](Testing.md). Neither cloud nor local managed tests execute live flight controls.

`python3 tools/ci.py prepare` only prepares cached dependencies and project references. The Rider project can use those references or explicit `ReferenceRoot` / `LogSource` properties. Builds have no automatic GameData copy/delete target. `KSPRoot` no longer causes deployment.

KSPBuildTools **0.0.5** supplies the compiled `Log.cs` helper. The current workflow invokes Roslyn through `tools/verify_local.py`; it does not use the KSPBuildTools SDK or its deployment targets.

To try an unreleased build, open a successful **CI and Release** run for the desired main commit and download its `release-assets` Actions artifact. Unpack that artifact first, then extract the versioned mod ZIP inside it into KSP. The artifact also contains checksums, metadata and verification reports. Its source candidate version does not mean a public GitHub release or CKAN entry exists.

## Archive and CKAN

The ZIP contains the addon DLL under `GameData/kOS.MechJeb2.Addon/Plugins/`, its `.version`, MIT license, dependency notices, documentation and examples. An embedded `kOS-MechJeb2.ckan` sits at the ZIP root and is excluded from installation. Its dependencies allow the existing GitHub NetKAN seed to read this release's requirements without changing older releases.

Required CKAN modules:

| Identifier | Required indexed version |
|---|---|
| `kOS` | `1:1.6.0.1` (CKAN epoch included; game assembly version 1.6.0.1) |
| `MechJeb2-dev` | `2.16.0.0-2128` |

Enable the optional MechJeb development repository in CKAN: `https://ksp.sarbian.com/ckan/MechJeb2-ci.tar.gz`. The stable MechJeb module does not satisfy this release's requirement. Dependencies are installed separately; their DLLs and KSP/Unity reference assemblies are not bundled.

The local NetKAN seed discovers the latest stable `.version` file through the standard KSP-AVC provider. Its `DOWNLOAD` points directly to the versioned ZIP. The already indexed GitHub seed can also read the embedded dependencies from that ZIP.

Four public assets are prepared: the ZIP, its `.zip.sha256` checksum, a fully resolved `.ckan` and `kOS.MechJeb2.Addon.version`. Metadata URLs point to the matching versioned GitHub release. CI reports and the member hash manifest stay in the Actions artifact and are not release assets.

When upgrading a manual installation, remove the old `GameData/kOS.MechJeb2.Addon/kOS.MechJeb2.Addon.dll` before extracting the new package. Keep only the new `Plugins/kOS.MechJeb2.Addon.dll`. CKAN manages file replacement for CKAN installations.

## Publishing

`.github/workflows/ci.yml` runs checks on branch pushes, pull requests and manual dispatches. Only a matching `v<version.txt>` tag push in `belpyro/kOS.MechJeb2.Addon` can enter the publish job after a successful build. Pull requests and manual dispatches cannot publish. Third-party actions use pinned commit hashes; the build job has read-only repository access.

Publishing verifies downloaded build artifacts, creates/updates a draft release, uploads the four assets, verifies GitHub's SHA-256 digests and sizes, then makes the release public. A retry verifies an already published release rather than replacing its assets. A published asset mismatch fails the job.

The setup stage does not create a release tag. Review and merge useful pull requests before the separately authorized publication step. CKAN indexing is performed by the external NetKAN service after publication; packaging/schema validation does not assert that a new release is already indexed.

Before tagging, select the next patch version from the latest public release, align `version.txt`, source metadata, changelog and documentation, and require successful CI for that exact commit. Write the reviewed English notes in [ReleaseNotes.md](ReleaseNotes.md), with the exact first-line header `# kOS.MechJeb2.Addon <version>`. CI rejects missing, empty or mismatched notes. The notes are included in the mod ZIP and passed directly to GitHub from the tagged source; the publisher verifies the remote body before making a draft public. Retrying an already published release verifies its notes and assets without replacing them.
