"""Regression checks for release boundaries and archive contents."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest import mock
from types import SimpleNamespace
import zipfile
from tools import ci, package


class ReleasePipelineChecks(unittest.TestCase):
    def test_release_notes_require_matching_header_and_body(self):
        manifest = package.load_manifest()
        with tempfile.TemporaryDirectory() as temporary:
            fixture = Path(temporary)
            notes_path = fixture / "docs/ReleaseNotes.md"
            notes_path.parent.mkdir()
            header = "# " + manifest["name"] + " " + manifest["version"]
            with mock.patch.object(ci, "ROOT", fixture):
                with self.assertRaises(ValueError):
                    ci.read_release_notes(manifest)
                for content in ("", header + "\n", "# Wrong version\n\nBody\n"):
                    notes_path.write_text(content)
                    with self.assertRaises(ValueError):
                        ci.read_release_notes(manifest)
                notes_path.write_text(header + "\n\nReviewed notes.\n")
                selected, content = ci.read_release_notes(manifest)
                self.assertEqual(selected, notes_path)
                self.assertEqual(content, notes_path.read_text())

    def _exercise_publication(self, draft=True, remote_changes=None):
        manifest = package.load_manifest()
        tag = "v" + manifest["version"]
        environment = {"GITHUB_ACTIONS": "true", "GITHUB_EVENT_NAME": "push",
                       "GITHUB_REF": "refs/tags/" + tag, "GITHUB_REPOSITORY": manifest["repository"]}
        with tempfile.TemporaryDirectory() as temporary:
            fixture = Path(temporary)
            notes_path = fixture / "docs/ReleaseNotes.md"
            notes_path.parent.mkdir()
            notes = "# " + manifest["name"] + " " + manifest["version"] + "\n\nReviewed changes and limitations.\n"
            notes_path.write_text(notes)
            assets = [fixture / name for name in ("candidate.zip", "candidate.zip.sha256", "candidate.ckan", "candidate.version")]
            for asset in assets:
                asset.write_bytes(("Fixture " + asset.name).encode())
            uploaded = {"id": 123, "draft": draft, "tag_name": tag, "body": notes.replace("\n", "\r\n"),
                        "assets": [{"name": asset.name, "size": asset.stat().st_size,
                                    "digest": "sha256:" + hashlib.sha256(asset.read_bytes()).hexdigest()} for asset in assets]}
            uploaded.update(remote_changes or {})
            commands, consumed_notes = [], []

            def fake_execute(arguments, environment=None, capture=False, timeout=180):
                commands.append([str(argument) for argument in arguments])
                if "--notes-file" in arguments:
                    consumed_notes.append(Path(arguments[arguments.index("--notes-file") + 1]).read_text())
                return SimpleNamespace(stdout=json.dumps(uploaded) if arguments[1] == "api" else "")

            try:
                with mock.patch.object(ci, "ROOT", fixture), \
                     mock.patch.object(package, "load_manifest", return_value=manifest), \
                     mock.patch.object(ci, "read_json", return_value={}), \
                     mock.patch.object(ci, "prepare_dependencies", return_value={}), \
                     mock.patch.object(ci, "verify_assets"), \
                     mock.patch.object(ci, "release_assets", return_value=assets), \
                     mock.patch.object(ci, "find_release", return_value={"id": 123, "draft": draft}), \
                     mock.patch.object(ci, "execute", side_effect=fake_execute), \
                     mock.patch.dict(ci.os.environ, environment, clear=True), \
                     mock.patch("builtins.print"):
                    ci.publish_release(tag)
            finally:
                self.publication_commands = commands
                self.consumed_notes = consumed_notes
            return notes

    def test_draft_publishes_reviewed_notes_after_remote_verification(self):
        notes = self._exercise_publication()
        self.assertEqual(self.consumed_notes, [notes])
        self.assertEqual(self.publication_commands[-2][1], "api")
        self.assertIn("--draft=false", self.publication_commands[-1])

    def test_mismatched_remote_notes_tag_or_assets_cannot_publish(self):
        for changes in ({"body": "Unexpected notes"}, {"tag_name": "v9.9.9"}, {"assets": []}):
            with self.subTest(changes=changes), self.assertRaises(ValueError):
                self._exercise_publication(remote_changes=changes)
            self.assertFalse(any("--draft=false" in command for command in self.publication_commands))

    def test_published_retry_does_not_replace_mismatched_notes(self):
        with self.assertRaises(ValueError):
            self._exercise_publication(draft=False, remote_changes={"body": "Different published notes"})
        self.assertEqual(len(self.publication_commands), 1)
        self.assertEqual(self.publication_commands[0][1], "api")

    def test_existing_identifier_and_exact_dependencies(self):
        manifest = package.load_manifest()
        self.assertEqual(manifest["identifier"], "kOS-MechJeb2")
        self.assertEqual(manifest["depends"], [{"name": "kOS", "version": "1:1.6.0.1"},
                                               {"name": "MechJeb2-dev", "version": "2.16.0.0-2128"}])

    def test_source_metadata_and_asset_selection(self):
        manifest = package.load_manifest()
        version_file = package.ROOT / "GameData" / manifest["folder"] / (manifest["folder"] + ".version")
        self.assertEqual(json.loads(version_file.read_text()), package.version_metadata(manifest))
        assets = package.asset_paths(manifest)
        version = package.version_metadata(manifest)
        self.assertEqual(package.netkan_metadata(manifest)["$kref"], "#/ckan/ksp-avc/" + version["URL"])
        self.assertTrue(version["DOWNLOAD"].endswith("/v" + manifest["version"] + "/" + assets[0].name))
        self.assertEqual(version["DOWNLOAD"], package.release_metadata(manifest)["download"])

    def test_publishing_requires_matching_tag_and_repository(self):
        manifest = package.load_manifest()
        tag = "v" + manifest["version"]
        environment = {"GITHUB_ACTIONS": "true", "GITHUB_EVENT_NAME": "push",
                       "GITHUB_REF": "refs/tags/" + tag, "GITHUB_REPOSITORY": manifest["repository"]}
        ci.validate_publish_context(manifest, tag, environment)
        for key, value in [("GITHUB_ACTIONS", "false"), ("GITHUB_EVENT_NAME", "pull_request"),
                           ("GITHUB_EVENT_NAME", "workflow_dispatch"), ("GITHUB_REF", "refs/heads/main"),
                           ("GITHUB_REPOSITORY", "example/fork")]:
            altered = dict(environment)
            altered[key] = value
            with self.assertRaises(ValueError):
                ci.validate_publish_context(manifest, tag, altered)
        with self.assertRaises(ValueError):
            ci.validate_publish_context(manifest, "v0.0.4", environment)

    def test_unsafe_archive_paths_rejected(self):
        for value in ("../escape", "/absolute", "sub/../../escape", "sub\\escape"):
            with self.assertRaises(ValueError):
                package.checked_relative_path(value)

    def test_package_is_reproducible_and_excludes_unlisted_files(self):
        with tempfile.TemporaryDirectory() as temporary:
            fixture = Path(temporary)
            original = package.load_manifest()
            manifest = copy.deepcopy(original)
            manifest["documents"] = ["README.md", "LICENSE"]
            manifest["extra_files"] = []
            manifest.pop("version")
            (fixture / "release.json").write_text(json.dumps(manifest))
            (fixture / "version.txt").write_text(original["version"])
            for filename in manifest["documents"]:
                (fixture / filename).write_text("Fixture " + filename)
            built = fixture / "dist/GameData" / manifest["folder"] / "Plugins"
            built.mkdir(parents=True)
            (built / manifest["plugins"][0]).write_bytes(b"MZfixture")
            source = fixture / "GameData" / manifest["folder"]
            source.mkdir(parents=True)
            (source / "Assembly-CSharp.dll").write_bytes(b"Unlisted private binary")
            (source / "settings.cfg").write_text("User preferences")
            with mock.patch.object(package, "ROOT", fixture):
                package.synchronize_metadata()
                first = package.create_package().read_bytes()
                second_path = package.create_package()
                self.assertEqual(first, second_path.read_bytes())
                with zipfile.ZipFile(second_path) as archive:
                    names = archive.namelist()
                    self.assertFalse(any(name.endswith(("settings.cfg", "Assembly-CSharp.dll")) for name in names))
                    self.assertIn("kOS-MechJeb2.ckan", names)
                    embedded = json.loads(archive.read("kOS-MechJeb2.ckan"))
                    self.assertEqual(embedded["depends"], original["depends"])
                    self.assertNotIn("download_hash", embedded)

    def test_duplicate_or_foreign_extras_rejected(self):
        manifest = package.load_manifest()
        for extra in [{"source": "README.md", "destination": "GameData/OtherMod/README.md"},
                      {"source": "README.md", "destination": "GameData/kOS.MechJeb2.Addon/README.md"},
                      {"source": "README.md", "destination": "GameData/kOS.MechJeb2.Addon/foreign.dll"}]:
            altered = copy.deepcopy(manifest)
            altered["extra_files"].append(extra)
            with self.assertRaises(ValueError):
                package.package_payloads(altered)


if __name__ == "__main__":
    unittest.main()
