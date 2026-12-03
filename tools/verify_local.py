#!/usr/bin/env python3
"""Compile and test in an external directory using a private installed KSP reference copy."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys


def write_json(destination, payload):
    destination.write_text(json.dumps(payload, indent=2) + "\n")


def digest(source_path):
    return hashlib.sha256(source_path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--ksp-root", type=Path, required=True)
    parser.add_argument("--work-dir", type=Path, required=True)
    parser.add_argument("--csc", type=Path, required=True, help="Roslyn csc.dll")
    parser.add_argument("--framework-refs", type=Path, required=True, help=".NET Framework 4.8 reference directory")
    parser.add_argument("--cecil", type=Path, required=True, help="Mono.Cecil.dll 0.11.x")
    parser.add_argument("--log-source", type=Path, required=True, help="KSPBuildTools 0.0.5 build/include/Log.cs")
    parser.add_argument("--registry-body-aliases", type=Path, help="Explicit body alias fixture for public-reference CI; installed checks normally read ModuleManager.ConfigCache")
    parser.add_argument("--mono", default=shutil.which("mono"))
    parser.add_argument("--dotnet", default=shutil.which("dotnet"))
    options = parser.parse_args()
    repository = Path(__file__).resolve().parents[1]
    game = options.ksp_root.resolve()
    workspace = options.work_dir.resolve()
    if workspace.is_relative_to(game) or workspace.is_relative_to(repository):
        parser.error("The work directory must be outside both the game and repository.")
    for dependency in (options.csc, options.cecil, options.log_source):
        if not dependency.is_file():
            parser.error("Missing dependency: " + str(dependency))
    if not options.mono or not options.dotnet:
        parser.error("Both Mono and dotnet are required.")
    managed = game / "KSP_x64_Data/Managed"
    if not managed.is_dir():
        managed = game / "KSP_Data/Managed"
    installed = [managed / "Assembly-CSharp.dll", *sorted(managed.glob("UnityEngine*.dll"))]
    installed += [game / "GameData/kOS/Plugins" / filename for filename in ("kOS.dll", "kOS.Safe.dll")]
    installed += [game / "GameData/MechJeb2/Plugins" / filename for filename in ("MechJeb2.dll", "MechJebLib.dll", "MechJebLibBindings.dll", "alglib.dll")]
    for source_path in installed:
        if not source_path.is_file():
            parser.error("Missing installed reference: " + str(source_path))
    references = workspace / "refs"
    builds = workspace / "build"
    references.mkdir(parents=True, exist_ok=True)
    builds.mkdir(parents=True, exist_ok=True)
    manifest = []
    for source_path in installed:
        target_path = references / source_path.name
        shutil.copy2(source_path, target_path)
        manifest.append({"source": str(source_path), "sha256": digest(source_path)})
    # The test-only dependency stays next to the executable; no package is copied to GameData.
    shutil.copy2(options.cecil, builds / "Mono.Cecil.dll")
    write_json(workspace / "installed-references.json", manifest)
    environment = dict(os.environ)
    environment["MONO_PATH"] = str(references) + os.pathsep + str(builds)
    records = []

    def execute_check(label, command):
        completed = subprocess.run([str(argument) for argument in command], cwd=repository,
                                   env=environment, capture_output=True, text=True)
        output_text = completed.stdout + completed.stderr
        (workspace / (label + ".log")).write_text(output_text)
        records.append({"check": label, "passed": completed.returncode == 0, "output": output_text})
        write_json(workspace / "validation.json", records)
        print(label + ": " + (output_text.strip() or ("PASS" if completed.returncode == 0 else "FAIL")), flush=True)
        if completed.returncode:
            raise RuntimeError("Verification failed: " + label)

    framework = [options.framework_refs / filename for filename in
                 ("mscorlib.dll", "System.dll", "System.Core.dll", "System.Xml.dll", "System.Web.Extensions.dll")]
    common = [options.dotnet, options.csc.resolve(), "-nologo", "-preferreduilang:en-US", "-noconfig", "-nostdlib+",
              "-langversion:latest", "-optimize+", "-warn:4", "-warnaserror+", "-deterministic+",
              "-pathmap:" + str(repository) + "=/_/src," + str(workspace) + "=/_/verification," + str(options.log_source.resolve().parent) + "=/_/build-dependencies"]
    common += ["-r:" + str(reference.resolve()) for reference in framework]
    common += ["-r:" + str(references / source_path.name) for source_path in installed]
    project = repository / "kOS.MechJeb2.Addon"
    sources = sorted(source_path for source_path in project.rglob("*.cs")
                     if not {"obj", "bin"}.intersection(source_path.relative_to(project).parts))
    version = json.loads((repository / "GameData/kOS.MechJeb2.Addon/kOS.MechJeb2.Addon.version").read_text())["VERSION"]
    components = ([int(component) for component in version.split(".")] if isinstance(version, str)
                  else [version.get(key, 0) for key in ("MAJOR", "MINOR", "PATCH", "BUILD")])
    components += [0] * (4 - len(components))
    if ".".join(str(component) for component in components[:3]) != (repository / "version.txt").read_text().strip():
        raise RuntimeError("Source .version does not match version.txt; run tools/package.py --sync-metadata.")
    version_source = workspace / "ProbeVersion.cs"
    assembly_version = ".".join(str(component) for component in components)
    version_source.write_text('[assembly: System.Reflection.AssemblyVersion("' + assembly_version + '")]\n'
                              '[assembly: System.Reflection.AssemblyFileVersion("' + assembly_version + '")]\n'
                              '[assembly: System.Reflection.AssemblyInformationalVersion("' + ".".join(str(component) for component in components[:3]) + '")]\n'
                              '[assembly: KSPAssembly("kOS.MechJeb2.Addon", ' + ", ".join(str(component) for component in components[:3]) + ')]\n')
    execute_check("plugin-compile", [*common, "-target:library", "-out:" + str(builds / "kOS.MechJeb2.Addon.dll"),
                                     *sources, options.log_source.resolve(), version_source])
    test_sources = [source_path for source_path in sources if source_path.name != "AssemblyInfo.cs"]
    suites = {"ManagedTests": ["ManagedTests.cs"], "SmartAssTests": ["ManagedTests.cs", "SmartAssTests.cs"],
              "IntegrationTests": ["ManagedTests.cs", "SmartAssTests.cs", "IntegrationTests.cs"],
              "PullRequestTests": ["ManagedTests.cs", "SmartAssTests.cs", "IntegrationTests.cs", "PullRequestTests.cs"],
              "Issue15Tests": ["ManagedTests.cs", "SmartAssTests.cs", "IntegrationTests.cs", "Issue15Tests.cs"],
              "InstalledApiTests": ["InstalledApiTests.cs"]}
    for suite, filenames in suites.items():
        executable = builds / (suite + ".exe")
        execute_check(suite + "-compile", [*common, "-target:exe", "-main:" + suite, "-out:" + str(executable),
                                           *test_sources, options.log_source.resolve(), version_source,
                                           *[repository / "Tests" / filename for filename in filenames]])
        arguments = [references / "MechJeb2.dll", repository / "Tests/InstalledApiContracts.json"] if suite == "InstalledApiTests" else []
        execute_check(suite, [options.mono, executable, *arguments])
    compiler_probe = builds / "ScriptCompilerTests.exe"
    execute_check("script-compiler-compile", [*common, "-r:" + str(options.cecil.resolve()), "-target:exe",
                                             "-out:" + str(compiler_probe), repository / "Tests/ScriptCompilerTests.cs"])
    registry_path = workspace / "installed-script-registry.json"
    alias_arguments = [options.registry_body_aliases.resolve()] if options.registry_body_aliases else []
    execute_check("script-registry", [options.mono, compiler_probe, "--inventory", game / "GameData", registry_path, *alias_arguments])
    execute_check("script-compiler", [options.mono, compiler_probe, registry_path, repository, workspace / "script-results.json"])
    for entry in manifest:
        if digest(Path(entry["source"])) != entry["sha256"]:
            raise RuntimeError("Installed reference changed during verification: " + entry["source"])
    print("PASS: all checks completed; installed references are unchanged. Output: " + str(workspace), flush=True)


if __name__ == "__main__":
    try:
        main()
    except (OSError, RuntimeError) as error:
        print(str(error), file=sys.stderr)
        sys.exit(1)
