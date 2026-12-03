#!/usr/bin/env python3
"""Build deterministic release archives and CKAN metadata from an explicit file list."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import zipfile

ROOT = Path(__file__).resolve().parents[1]


def write_json(destination, payload):
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(json.dumps(payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def checked_relative_path(value):
    relative = Path(value)
    if relative.is_absolute() or ".." in relative.parts or "\\" in value:
        raise ValueError("Release paths must be relative and stay inside their root: " + value)
    return relative


def load_manifest():
    manifest = json.loads((ROOT / "release.json").read_text())
    manifest["version"] = (ROOT / "version.txt").read_text().strip()
    if not re.fullmatch(r"[A-Za-z][A-Za-z0-9-]*", manifest["identifier"]):
        raise ValueError("Invalid CKAN identifier")
    for key in ("version", "ksp_version"):
        if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", manifest[key]):
            raise ValueError("Expected a three-component version: " + key)
    if manifest["folder"] != "kOS.MechJeb2.Addon" or manifest["repository"] != "belpyro/kOS.MechJeb2.Addon":
        raise ValueError("Unexpected mod folder or repository")
    if manifest["plugins"] != ["kOS.MechJeb2.Addon.dll"]:
        raise ValueError("Only the addon's assembly belongs in a release")
    return manifest


def release_metadata(manifest):
    metadata = {key: manifest[key] for key in ("identifier", "name", "author", "license", "abstract", "description", "tags", "ksp_version", "depends")}
    url = "https://github.com/" + manifest["repository"]
    metadata.update({"spec_version": "v1.34", "version": manifest["version"], "ksp_version_strict": True,
                     "release_status": "stable", "resources": {"homepage": url, "repository": url, "bugtracker": url + "/issues", "manual": url + "/blob/main/README.md"},
                     "download": url + "/releases/download/v" + manifest["version"] + "/" + manifest["folder"] + "-v" + manifest["version"] + ".zip",
                     "download_content_type": "application/zip",
                     "install": [{"file": "GameData/" + manifest["folder"], "install_to": "GameData"}]})
    return metadata


def version_metadata(manifest):
    url = "https://github.com/" + manifest["repository"]
    return {"NAME": manifest["name"], "URL": url + "/releases/latest/download/" + manifest["folder"] + ".version",
            "DOWNLOAD": release_metadata(manifest)["download"], "VERSION": dict(zip(("MAJOR", "MINOR", "PATCH"), map(int, manifest["version"].split(".")))),
            "KSP_VERSION": dict(zip(("MAJOR", "MINOR", "PATCH"), map(int, manifest["ksp_version"].split("."))))}


def netkan_metadata(manifest):
    return {"identifier": manifest["identifier"],
            "$kref": "#/ckan/ksp-avc/" + version_metadata(manifest)["URL"],
            "$vref": "#/ckan/ksp-avc"}


def asset_paths(manifest):
    stem = manifest["folder"] + "-v" + manifest["version"]
    return [ROOT / "dist" / (stem + suffix) for suffix in (".zip", ".zip.sha256", ".ckan")] + [ROOT / "dist" / (manifest["folder"] + ".version")]


def synchronize_metadata():
    manifest = load_manifest()
    write_json(ROOT / "GameData" / manifest["folder"] / (manifest["folder"] + ".version"), version_metadata(manifest))
    write_json(ROOT / "NetKAN" / (manifest["identifier"] + ".netkan"), netkan_metadata(manifest))


def package_payloads(manifest):
    prefix = "GameData/" + manifest["folder"] + "/"
    payloads = {manifest["identifier"] + ".ckan": (json.dumps(release_metadata(manifest), indent=2) + "\n").encode()}

    def include_file(source, destination):
        checked_relative_path(destination)
        if source.is_symlink() or not source.is_file():
            raise ValueError("Missing or linked package input: " + str(source))
        if destination.casefold() in {name.casefold() for name in payloads}:
            raise ValueError("Duplicate archive destination: " + destination)
        payloads[destination] = source.read_bytes()

    for filename in manifest["plugins"]:
        include_file(ROOT / "dist/GameData" / manifest["folder"] / "Plugins" / filename, prefix + "Plugins/" + filename)
    include_file(ROOT / "GameData" / manifest["folder"] / (manifest["folder"] + ".version"), prefix + manifest["folder"] + ".version")
    for document in manifest["documents"]:
        if checked_relative_path(document).name != document:
            raise ValueError("Root release documents must have plain filenames")
        include_file(ROOT / document, prefix + document)
    for extra in manifest["extra_files"]:
        destination = extra["destination"]
        if not destination.startswith(prefix) or Path(destination).suffix not in (".md", ".ks"):
            raise ValueError("Release extras must be documentation or kOS examples inside the mod folder")
        include_file(ROOT / checked_relative_path(extra["source"]), destination)
    return payloads


def create_package():
    manifest = load_manifest()
    version_file = ROOT / "GameData" / manifest["folder"] / (manifest["folder"] + ".version")
    if json.loads(version_file.read_text()) != version_metadata(manifest):
        raise ValueError("Source .version differs from version.txt/release.json")
    if json.loads((ROOT / "NetKAN" / (manifest["identifier"] + ".netkan")).read_text()) != netkan_metadata(manifest):
        raise ValueError("NetKAN seed differs from the release manifest")
    assets = asset_paths(manifest)
    assets[0].parent.mkdir(exist_ok=True)
    payloads = package_payloads(manifest)
    with zipfile.ZipFile(assets[0], "w", zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for name, payload in sorted(payloads.items()):
            info = zipfile.ZipInfo(name, date_time=(2026, 1, 1, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            archive.writestr(info, payload, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
    checksum = hashlib.sha256(assets[0].read_bytes()).hexdigest()
    assets[1].write_text(checksum + "  " + assets[0].name + "\n")
    metadata = release_metadata(manifest)
    metadata.update({"download": "https://github.com/" + manifest["repository"] + "/releases/download/v" + manifest["version"] + "/" + assets[0].name,
                     "download_size": assets[0].stat().st_size, "download_hash": {"sha256": checksum}, "download_content_type": "application/zip"})
    write_json(assets[2], metadata)
    assets[3].write_bytes(version_file.read_bytes())
    write_json(ROOT / "dist/package-manifest.json", {"version": manifest["version"], "archive": assets[0].name, "sha256": checksum,
                                                    "files": {name: hashlib.sha256(payload).hexdigest() for name, payload in sorted(payloads.items())}})
    return assets[0]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sync-metadata", action="store_true")
    options = parser.parse_args()
    if options.sync_metadata:
        synchronize_metadata()
    else:
        print(create_package())
