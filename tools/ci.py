#!/usr/bin/env python3
"""Build with public KSP references, test, verify packages, and publish tagged releases."""

import argparse
import ast
import builtins
import hashlib
import json
import keyword
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.request
import zipfile
from pathlib import Path

if __package__:
    from . import package as packager
else:
    import package as packager

ROOT = Path(__file__).resolve().parents[1]


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))

def execute(arguments, environment=None, capture=False, timeout=180):
    return subprocess.run([str(argument) for argument in arguments], cwd=ROOT, env=environment,
                          check=True, text=True, capture_output=capture, timeout=timeout)

def check_identifiers():
    reserved = {name.casefold() for name in dir(builtins)} | {name.casefold() for name in keyword.kwlist}
    checked = 0
    for path in sorted(ROOT.rglob("*.py")):
        if any(part in (".git", ".venv", ".ci-cache", "dist", "__pycache__") for part in path.relative_to(ROOT).parts):
            continue
        tree = ast.parse(path.read_text(encoding="utf-8"), filename=str(path), feature_version=(3, 12))
        checked += 1
        for node in ast.walk(tree):
            identifier = None
            if isinstance(node, (ast.FunctionDef, ast.AsyncFunctionDef, ast.ClassDef)):
                identifier = node.name
                if identifier.startswith("__") and identifier.endswith("__"):
                    continue
            elif isinstance(node, ast.arg):
                identifier = node.arg
            elif isinstance(node, ast.Name) and isinstance(node.ctx, (ast.Store, ast.Param)):
                identifier = node.id
            elif isinstance(node, ast.alias):
                identifier = node.asname or node.name.split(".")[0]
            elif isinstance(node, ast.ExceptHandler):
                identifier = node.name
            if identifier and identifier.casefold() in reserved:
                raise ValueError(f"Reserved script identifier: {path}:{node.lineno}: {identifier}")
    print(f"Validated Python 3.12 syntax and case-insensitive identifiers in {checked} scripts.")

def prepare_dependencies(configuration, selected=None):
    cache = ROOT / ".ci-cache"
    cache.mkdir(exist_ok=True)
    paths = {}
    for dependency in configuration["downloads"]:
        name = dependency["name"]
        if selected is not None and name not in selected:
            continue
        expected = dependency["sha256"]
        if not re.fullmatch(r"[a-f0-9]{64}", expected) or not dependency["url"].startswith("https://"):
            raise ValueError("Dependencies require an HTTPS URL and SHA-256 pin")
        payload_path = cache / (expected + ".download")
        if not payload_path.is_file() or hashlib.sha256(payload_path.read_bytes()).hexdigest() != expected:
            request = urllib.request.Request(dependency["url"], headers={"User-Agent": "KSP-Mod-CI"})
            with urllib.request.urlopen(request, timeout=90) as response:
                payload = response.read()
            if hashlib.sha256(payload).hexdigest() != expected:
                raise ValueError("Dependency checksum mismatch: " + name)
            with tempfile.NamedTemporaryFile(dir=cache, delete=False) as temporary:
                temporary.write(payload)
                staging = Path(temporary.name)
            staging.replace(payload_path)
        if dependency["format"] == "file":
            paths[name] = payload_path
            continue
        extraction = cache / expected
        marker = extraction / ".complete"
        if not marker.exists():
            if extraction.exists():
                shutil.rmtree(extraction)
            extraction.mkdir()
            with zipfile.ZipFile(payload_path) as archive:
                for member in archive.infolist():
                    destination = extraction / packager.checked_relative_path(member.filename)
                    if (member.external_attr >> 16) & 0o170000 == 0o120000:
                        raise ValueError("Linked dependency archive member is not allowed")
                    if member.is_dir():
                        destination.mkdir(parents=True, exist_ok=True)
                    else:
                        destination.parent.mkdir(parents=True, exist_ok=True)
                        destination.write_bytes(archive.read(member))
            marker.touch()
        paths[name] = extraction / packager.checked_relative_path(dependency.get("base", "."))
    return paths

def validate_tag(manifest, tag):
    expected = "v" + manifest["version"]
    if tag != expected:
        raise ValueError(f"Release tag must match release.json exactly: expected {expected}")


def read_release_notes(manifest):
    notes_path = ROOT / "docs/ReleaseNotes.md"
    if notes_path.is_symlink() or not notes_path.is_file():
        raise ValueError("Checked-in docs/ReleaseNotes.md is required before publication")
    notes = notes_path.read_text(encoding="utf-8")
    expected_header = "# " + manifest["name"] + " " + manifest["version"]
    if not notes.startswith(expected_header + "\n") or not notes[len(expected_header):].strip():
        raise ValueError("Release Notes must contain a body and match the current name/version exactly")
    return notes_path, notes


def normalized_notes(notes):
    return notes.replace("\r\n", "\n").strip()

def find_release(repository, tag, attempts=1):
    # The tag endpoint only returns published releases; drafts need the release list.
    for attempt in range(attempts):
        pages = json.loads(execute(["gh", "api", "--paginate", "--slurp",
                                   "repos/" + repository + "/releases?per_page=100"],
                                  capture=True, timeout=60).stdout)
        matching = [release for page in pages for release in page if release["tag_name"] == tag]
        if len(matching) > 1:
            raise ValueError("Multiple releases use the requested tag: " + tag)
        if matching:
            return matching[0]
        if attempt + 1 < attempts:
            time.sleep(min(2 ** attempt, 16))
    return None

def publish_release(tag):
    manifest = packager.load_manifest()
    validate_publish_context(manifest, tag, os.environ)
    notes_path, notes = read_release_notes(manifest)
    paths = prepare_dependencies(read_json(ROOT / "ci.json"), {"ckan_schema", "netkan_schema"})
    verify_assets(manifest, paths)
    repository = manifest["repository"]
    assets = release_assets(manifest)
    release = find_release(repository, tag)
    if release is None:
        execute(["gh", "release", "create", tag, *assets, "--repo", repository, "--verify-tag", "--draft",
                 "--title", manifest["name"] + " " + manifest["version"], "--notes-file", notes_path])
        # A newly created draft may take a few seconds to appear in the list API.
        release = find_release(repository, tag, attempts=6)
        if release is None:
            raise RuntimeError("Created draft release was not found: " + tag)
    elif release["draft"]:
        execute(["gh", "release", "upload", tag, *assets, "--repo", repository, "--clobber"])
        execute(["gh", "release", "edit", tag, "--repo", repository, "--notes-file", notes_path])
    metadata_command = ["gh", "api", "repos/" + repository + "/releases/" + str(release["id"])]
    uploaded = json.loads(execute(metadata_command, capture=True, timeout=60).stdout)
    if uploaded.get("tag_name") != tag or normalized_notes(uploaded.get("body") or "") != normalized_notes(notes):
        raise ValueError("Uploaded release tag or Release Notes differ from the checked-in source")
    remote_assets = {asset["name"]: asset for asset in uploaded["assets"]}
    if set(remote_assets) != {asset.name for asset in assets}:
        raise ValueError("Uploaded release asset set does not match the verified build")
    for asset in assets:
        expected = "sha256:" + hashlib.sha256(asset.read_bytes()).hexdigest()
        if remote_assets[asset.name].get("digest") != expected or remote_assets[asset.name]["size"] != asset.stat().st_size:
            raise ValueError("Uploaded release asset verification failed: " + asset.name)
    if uploaded["draft"]:
        execute(["gh", "release", "edit", tag, "--repo", repository, "--draft=false", "--latest"])
    print("Verified public release assets for " + repository + " " + tag)


def release_assets(manifest):
    return packager.asset_paths(manifest)


def validate_publish_context(manifest, tag, environment):
    validate_tag(manifest, tag)
    if environment.get("GITHUB_ACTIONS") != "true" or environment.get("GITHUB_EVENT_NAME") != "push":
        raise ValueError("Publication requires a GitHub Actions push event")
    if environment.get("GITHUB_REF") != "refs/tags/" + tag or environment.get("GITHUB_REPOSITORY") != manifest["repository"]:
        raise ValueError("Publication requires the matching tag in the intended repository")


def verify_assets(manifest, paths):
    from jsonschema import Draft4Validator, FormatChecker
    from referencing import Registry, Resource

    schemas = {name: read_json(paths[name]) for name in ("ckan_schema", "netkan_schema")}
    registry = Registry().with_resource("https://raw.githubusercontent.com/KSP-CKAN/CKAN/master/CKAN.schema",
                                        Resource.from_contents(schemas["ckan_schema"]))
    assets = release_assets(manifest)
    metadata = read_json(assets[2])
    netkan = read_json(ROOT / "NetKAN" / (manifest["identifier"] + ".netkan"))
    embedded = packager.release_metadata(manifest)
    for name, payload in (("ckan_schema", metadata), ("ckan_schema", embedded), ("netkan_schema", netkan)):
        failures = list(Draft4Validator(schemas[name], registry=registry, format_checker=FormatChecker()).iter_errors(payload))
        if failures:
            raise ValueError("Metadata validation failed (" + name + "): " + failures[0].message)
    if netkan != packager.netkan_metadata(manifest):
        raise ValueError("NetKAN seed differs from the release manifest")
    for key, value in embedded.items():
        if metadata.get(key) != value:
            raise ValueError("CKAN metadata mismatch: " + key)
    expected_url = "https://github.com/" + manifest["repository"] + "/releases/download/v" + manifest["version"] + "/" + assets[0].name
    checksum = hashlib.sha256(assets[0].read_bytes()).hexdigest()
    if metadata["download"] != expected_url or metadata["download_hash"] != {"sha256": checksum} or metadata["download_size"] != assets[0].stat().st_size:
        raise ValueError("Release URL, SHA-256 or archive size mismatch")
    if assets[1].read_text().split() != [checksum, assets[0].name]:
        raise ValueError("Checksum sidecar mismatch")
    if read_json(assets[3]) != packager.version_metadata(manifest):
        raise ValueError("Release .version mismatch")
    prefix = "GameData/" + manifest["folder"] + "/"
    expected = {prefix + "Plugins/" + name for name in manifest["plugins"]}
    expected.update(prefix + name for name in manifest["documents"])
    expected.add(prefix + manifest["folder"] + ".version")
    expected.add(manifest["identifier"] + ".ckan")
    expected.update(item["destination"] for item in manifest["extra_files"])
    package_manifest = read_json(ROOT / "dist/package-manifest.json")
    if package_manifest["archive"] != assets[0].name or package_manifest["version"] != manifest["version"] or package_manifest["sha256"] != checksum:
        raise ValueError("Package manifest mismatch")
    with zipfile.ZipFile(assets[0]) as archive:
        names = archive.namelist()
        if set(names) != expected or len(names) != len(expected) or len({name.casefold() for name in names}) != len(names):
            raise ValueError("Release archive does not match the explicit file list")
        if archive.testzip() is not None:
            raise ValueError("Release archive CRC check failed")
        if json.loads(archive.read(manifest["identifier"] + ".ckan")) != embedded:
            raise ValueError("Embedded CKAN metadata mismatch")
        if json.loads(archive.read(prefix + manifest["folder"] + ".version")) != packager.version_metadata(manifest):
            raise ValueError("Packaged version file mismatch")
        hashes = {name: hashlib.sha256(archive.read(name)).hexdigest() for name in names}
        if package_manifest["files"] != hashes:
            raise ValueError("Package member hashes differ from the build manifest")
        for name in names:
            packager.checked_relative_path(name)
        for document in manifest["documents"]:
            if archive.read(prefix + document) != (ROOT / document).read_bytes():
                raise ValueError("Packaged document mismatch: " + document)
        for extra in manifest["extra_files"]:
            if archive.read(extra["destination"]) != (ROOT / extra["source"]).read_bytes():
                raise ValueError("Packaged extra mismatch: " + extra["source"])
    return {"identifier": manifest["identifier"], "version": manifest["version"], "sha256": checksum,
            "archive_members": len(expected), "assets": [asset.name for asset in assets]}


def prepare_build(configuration):
    paths = prepare_dependencies(configuration)
    references = ROOT / ".ci-cache/references"
    references.mkdir(parents=True, exist_ok=True)
    for namespace in ("ksp", "kos", "mechjeb"):
        for assembly in paths[namespace].glob("*.dll"):
            if namespace == "ksp" and not assembly.name.startswith(("Assembly-CSharp", "UnityEngine")):
                continue
            shutil.copyfile(assembly, references / assembly.name)
    shutil.copyfile(paths["kspbuildtools"] / "build/include/Log.cs", ROOT / ".ci-cache/Log.cs")
    return paths


def resolve_toolchain(configuration):
    sdk_version = configuration["dotnet_sdk"]
    sdks = execute(["dotnet", "--list-sdks"], capture=True).stdout.splitlines()
    matching = [line for line in sdks if line.startswith(sdk_version + " ")]
    if len(matching) != 1:
        raise ValueError("Install the pinned .NET SDK: " + sdk_version)
    csc = Path(matching[0].split("[", 1)[1].rstrip("]")) / sdk_version / "Roslyn/bincore/csc.dll"
    if sys.platform == "darwin":
        framework = Path("/Library/Frameworks/Mono.framework/Versions/Current/lib/mono/4.8-api")
    else:
        framework = Path("/usr/lib/mono/4.8-api")
    return csc, framework


def check_pipeline():
    manifest = packager.load_manifest()
    read_release_notes(manifest)
    configuration = read_json(ROOT / "ci.json")
    if os.environ.get("GITHUB_REF_TYPE") == "tag":
        validate_tag(manifest, os.environ.get("GITHUB_REF_NAME", ""))
    check_identifiers()
    paths = prepare_build(configuration)
    csc, framework = resolve_toolchain(configuration)
    with tempfile.TemporaryDirectory(prefix="kos-mechjeb-ci-") as temporary:
        workspace = Path(temporary)
        game = workspace / "public-reference-game"
        shutil.copytree(paths["ksp"], game / "KSP_x64_Data/Managed")
        for namespace, relative in (("kos", "kOS"), ("mechjeb", "MechJeb2")):
            target = game / "GameData" / relative / "Plugins"
            target.mkdir(parents=True)
            for assembly in paths[namespace].glob("*.dll"):
                shutil.copyfile(assembly, target / assembly.name)
        verification = workspace / "verification"
        execute([sys.executable, ROOT / "tools/verify_local.py", "--ksp-root", game, "--work-dir", verification,
                 "--csc", csc, "--framework-refs", framework, "--cecil", paths["cecil"] / "Mono.Cecil.dll",
                 "--log-source", paths["kspbuildtools"] / "build/include/Log.cs", "--registry-body-aliases", ROOT / "Tests/BodyAliases.json"], timeout=300)
        plugin = ROOT / "dist/GameData" / manifest["folder"] / "Plugins" / manifest["plugins"][0]
        plugin.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(verification / "build" / manifest["plugins"][0], plugin)
        packager.create_package()
        package_result = verify_assets(manifest, paths)
        native_probe = verification / "build/PackageChecks.exe"
        ckan_runtime = verification / "build/ckan.exe"
        shutil.copyfile(paths["ckan"], ckan_runtime)
        execute(["mcs", "-sdk:4.8", "-warnaserror", "-out:" + str(native_probe), "-r:" + str(ckan_runtime),
                 "-r:System.Web.Extensions", ROOT / "Tests/PackageChecks.cs"])
        probe_result = execute(["mono", native_probe, release_assets(manifest)[2], release_assets(manifest)[0], plugin], capture=True).stdout
        print(probe_result)
        execute([sys.executable, "-m", "unittest", "discover", "-s", "Tests", "-p", "test_release_pipeline.py"])
        records = read_json(verification / "validation.json")
        scripts = read_json(verification / "script-results.json")
        report = {"package": package_result, "checks": records, "scripts": scripts, "native_ckan": json.loads(probe_result),
                  "references": "SHA-256-pinned public stripped KSP 1.12.5 API; official kOS 1.6.0.1 and MechJeb Dev #2128 DLLs",
                  "not_run": ["Live KSP flight, native attitude actuation, staging, optimizer convergence and Unity UI rendering."]}
        packager.write_json(ROOT / "dist/ci-report.json", report)
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        with Path(summary).open("a") as stream:
            stream.write("## kOS.MechJeb2.Addon " + manifest["version"] + "\n\nBuild, managed guidance tests, kOS compilation and native CKAN package mapping passed. Live KSP flight tests were not run.\n")
    print(json.dumps(package_result, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("prepare", "check", "verify", "publish"))
    parser.add_argument("--tag")
    options = parser.parse_args()
    if options.command == "prepare":
        prepare_build(read_json(ROOT / "ci.json"))
    elif options.command == "check":
        check_pipeline()
    elif options.command == "verify":
        print(json.dumps(verify_assets(packager.load_manifest(), prepare_dependencies(read_json(ROOT / "ci.json"), {"ckan_schema", "netkan_schema"})), indent=2))
    else:
        publish_release(options.tag)
