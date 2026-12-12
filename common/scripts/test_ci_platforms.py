"""Which platform jobs the one workflow runs (one pipeline, one version for every platform — 12 Dec 2026)."""

import tempfile
import unittest
from pathlib import Path

from ci_platforms import PLATFORMS, WORKFLOW, affected, existing, select


ALL = {"windows": True, "macos": True, "android": True}
NO_ANDROID = {"windows": True, "macos": True, "android": False}
NONE = {"windows": False, "macos": False, "android": False}


class ChangedFileTests(unittest.TestCase):
    """A change that keeps a released version builds only what it touches."""

    def test_windows_only_does_not_build_mac_or_android(self):
        self.assertEqual(affected({"windows/Magpie.App/Program.cs"}, android_exists=True),
                         {"windows": True, "macos": False, "android": False})

    def test_mac_only_does_not_build_windows(self):
        self.assertEqual(affected({"macOS/Magpie.Mac/App.axaml.cs"}, android_exists=True),
                         {"windows": False, "macos": True, "android": False})

    def test_android_only(self):
        self.assertEqual(affected({"android/app/Main.kt"}, android_exists=True),
                         {"windows": False, "macos": False, "android": True})

    def test_shared_code_and_global_version_affect_supported_platforms(self):
        self.assertEqual(affected({"common/src/Magpie.Core/Updates/Updates.cs"}, android_exists=False), NO_ANDROID)
        self.assertEqual(affected({"Directory.Build.props"}, android_exists=False), NO_ANDROID)
        self.assertEqual(affected({"CHANGELOG.md"}, android_exists=True), ALL)

    def test_the_workflow_file_is_every_platforms_file(self):
        self.assertEqual(affected({WORKFLOW}, android_exists=True), ALL)
        self.assertEqual(affected({WORKFLOW}, android_exists=False), NO_ANDROID)
        self.assertEqual(affected({".github/workflows/remove-release.yml"}, android_exists=True), NONE)

    def test_windows_icon_does_not_build_mac(self):
        self.assertEqual(affected({"windows/Magpie.App/Assets/app-256.png"}, android_exists=False),
                         {"windows": True, "macos": False, "android": False})

    def test_multiple_changed_platforms_build_only_those(self):
        self.assertEqual(affected({"windows/Magpie.App/Program.cs", "macOS/Magpie.Mac/App.axaml.cs"},
                                  android_exists=True),
                         {"windows": True, "macos": True, "android": False})

    def test_docs_only_does_not_build_any_platform(self):
        self.assertEqual(affected({"docs/CI-CD.md"}, android_exists=False), NONE)


class OneVersionForEveryPlatformTests(unittest.TestCase):
    def test_a_new_version_builds_every_platform_whatever_the_change_touched(self):
        for changed in ({"windows/Magpie.App/Program.cs"}, {"macOS/Magpie.Mac/App.axaml.cs"},
                        {"android/app/Main.kt"}, {"docs/CI-CD.md"}, set(), None):
            self.assertEqual(select(changed, ALL, released=False), ALL, changed)

    def test_a_platform_without_an_app_is_skipped_not_failed(self):
        self.assertEqual(select({"windows/Magpie.App/Program.cs"}, NO_ANDROID, released=False), NO_ANDROID)
        self.assertEqual(select({"android/README.md"}, NO_ANDROID, released=True), NONE)
        self.assertEqual(select({"macOS/README.md"}, {"windows": True, "macos": False, "android": False},
                                released=True), NONE)
        self.assertEqual(select({"Directory.Build.props"}, {"windows": True, "macos": False, "android": False},
                                released=False), {"windows": True, "macos": False, "android": False})

    def test_a_released_version_builds_only_what_the_change_touches(self):
        self.assertEqual(select({"windows/build/xaml_check.py"}, ALL, released=True),
                         {"windows": True, "macos": False, "android": False})
        self.assertEqual(select({"macOS/build/build.sh"}, ALL, released=True),
                         {"windows": False, "macos": True, "android": False})
        self.assertEqual(select({"docs/CI-CD.md", "CLAUDE.md"}, ALL, released=True), NONE)
        self.assertEqual(select({"common/scripts/ci_platforms.py"}, NO_ANDROID, released=True), NO_ANDROID)

    def test_a_run_started_by_hand_builds_every_platform(self):
        self.assertEqual(select(None, NO_ANDROID, released=True), NO_ANDROID)

    def test_every_platform_always_gets_an_answer(self):
        for released in (True, False):
            self.assertEqual(tuple(select({"docs/x.md"}, ALL, released=released)), PLATFORMS)


class ExistingPlatformTests(unittest.TestCase):
    def test_this_repository(self):
        found = existing()
        self.assertTrue(found["windows"])
        self.assertTrue(found["macos"])
        self.assertFalse(found["android"], "android/build.sh appeared: update docs/CI-CD.md and android/README.md")

    def test_an_app_is_found_by_its_build_script(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            self.assertEqual(existing(root), {"windows": True, "macos": False, "android": False})
            (root / "android").mkdir()
            (root / "android/build.sh").write_text("#!/bin/bash\n", encoding="utf-8")
            (root / "macOS/build").mkdir(parents=True)
            (root / "macOS/build/build.sh").write_text("#!/bin/bash\n", encoding="utf-8")
            self.assertEqual(existing(root), {"windows": True, "macos": False, "android": True})
            (root / "macOS/Magpie.Mac").mkdir()
            (root / "macOS/Magpie.Mac/Magpie.Mac.csproj").write_text("<Project />", encoding="utf-8")
            self.assertEqual(existing(root), ALL)


class WorkflowShapeTests(unittest.TestCase):
    """The repository has one build workflow; the platform jobs wait for the version job."""

    WORKFLOWS = Path(__file__).resolve().parents[2] / ".github/workflows"

    def test_one_build_workflow(self):
        names = sorted(path.name for path in self.WORKFLOWS.glob("*.y*ml"))
        self.assertEqual(names, ["build.yml", "remove-release.yml"])

    def test_the_jobs_and_their_order(self):
        text = (self.WORKFLOWS / "build.yml").read_text(encoding="utf-8")
        jobs = text.split("\njobs:\n", 1)[1]
        found = [line[2:-1] for line in jobs.splitlines() if line.startswith("  ") and not line.startswith("   ")
                 and line.rstrip().endswith(":") and not line.lstrip().startswith("#")]
        self.assertEqual(found, ["version", "windows", "macos", "android", "package"])
        for platform in PLATFORMS:
            block = jobs.split(f"\n  {platform}:\n", 1)[1].split("\n  package:\n", 1)[0]
            head = block.split("\n    steps:\n", 1)[0]
            self.assertIn("needs: version", head, platform)
            self.assertIn(f"if: needs.version.outputs.{platform} == 'true'", head, platform)
        package = jobs.split("\n  package:\n", 1)[1].split("\n    steps:\n", 1)[0]
        self.assertIn("needs: [ version, windows, macos, android ]", package)


if __name__ == "__main__":
    unittest.main()
