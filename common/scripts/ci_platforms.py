"""Which platform jobs of the one workflow (build.yml) a run builds.

    python3 common/scripts/ci_platforms.py exists                 -> has_macos / has_android: the platforms this
                                                                     repository has an app for (Windows always)
    python3 common/scripts/ci_platforms.py --released true|false  -> windows / macos / android: the jobs to run

One pipeline, one version number for every platform (Krishna, 12 Dec 2026): a version that has no complete release
yet is built for every platform the repository has, whatever the change touched. A change that keeps a released
version (docs, CI, tests, build scripts) builds only the platforms whose files it touches.
"""

import json
import os
import sys
import urllib.error
import urllib.request
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
SHARED = ("common/",)
GLOBAL = {"Directory.Build.props", "CHANGELOG.md", "Magpie.sln", "global.json"}
WORKFLOW = ".github/workflows/build.yml"
PLATFORMS = ("windows", "macos", "android")


def affected(paths: set[str], *, android_exists: bool) -> dict[str, bool]:
    """The platforms whose own files, shared code, global files or the workflow itself are among the changed paths."""
    everything = bool(paths & GLOBAL) or WORKFLOW in paths or any(path.startswith(SHARED) for path in paths)
    return {
        "windows": everything or any(path.startswith("windows/") for path in paths),
        "macos": everything or any(path.startswith("macOS/") for path in paths),
        "android": android_exists and (everything or any(path.startswith("android/") for path in paths)),
    }


def existing(root: Path = ROOT) -> dict[str, bool]:
    """The platforms with an app to build. A folder without one is skipped, never failed."""
    return {
        "windows": True,
        "macos": (root / "macOS/build/build.sh").exists() and any((root / "macOS/Magpie.Mac").glob("*.csproj")),
        "android": (root / "android/build.sh").exists(),
    }


def select(changed: set[str] | None, exists: dict[str, bool], *, released: bool) -> dict[str, bool]:
    """The jobs of this run. `changed` is None when the changed files are not known (a run started by hand)."""
    if not released or changed is None:
        return {name: bool(exists[name]) for name in PLATFORMS}
    touched = affected(changed, android_exists=exists["android"])
    return {name: touched[name] and bool(exists[name]) for name in PLATFORMS}


def api(path: str, token: str) -> tuple[dict | list, dict]:
    request = urllib.request.Request(
        "https://api.github.com/" + path,
        headers={"Accept": "application/vnd.github+json", "Authorization": f"Bearer {token}",
                 "X-GitHub-Api-Version": "2022-11-28", "User-Agent": "Magpie-CI"},
    )
    with urllib.request.urlopen(request, timeout=30) as response:
        return json.load(response), dict(response.headers)


def changed_paths(event_name: str, event: dict, repository: str, token: str) -> set[str] | None:
    if event_name == "pull_request":
        number = event["pull_request"]["number"]
        paths = set()
        for page in range(1, 101):
            files, _ = api(f"repos/{repository}/pulls/{number}/files?per_page=100&page={page}", token)
            for file in files:
                paths.add(file["filename"])
                if file.get("previous_filename"):   # a renamed file counts for the folder it left, too
                    paths.add(file["previous_filename"])
            if len(files) < 100:
                return paths
        raise ValueError("Pull request has too many changed files for a reliable path decision")
    if event_name == "push" and event.get("ref", "").startswith("refs/heads/"):
        before, after = event["before"], event["after"]
        if before == "0" * 40:
            return None
        comparison, _ = api(f"repos/{repository}/compare/{before}...{after}?per_page=100", token)
        if len(comparison.get("files", [])) >= 300:
            raise ValueError("Push changed too many files for a reliable path decision")
        paths = set()
        for file in comparison["files"]:
            paths.add(file["filename"])
            if file.get("previous_filename"):
                paths.add(file["previous_filename"])
        return paths
    return None  # A run started by hand: build every platform the repository has.


def write_outputs(values: dict[str, bool]) -> None:
    output = os.environ.get("GITHUB_OUTPUT")
    if not output:
        raise ValueError("GITHUB_OUTPUT is unavailable")
    with open(output, "a", encoding="utf-8") as writer:
        for name, enabled in values.items():
            writer.write(f"{name}={'true' if enabled else 'false'}\n")


def main(argv: list[str]) -> int:
    exists = existing()
    if argv == ["exists"]:
        write_outputs({"has_macos": exists["macos"], "has_android": exists["android"]})
        print("Platforms with an app: " + ", ".join(name for name in PLATFORMS if exists[name]))
        return 0
    if len(argv) != 2 or argv[0] != "--released" or argv[1] not in ("true", "false"):
        raise ValueError("Usage: ci_platforms.py exists | --released true|false")
    released = argv[1] == "true"
    source = os.environ.get("GITHUB_EVENT_PATH")
    if not source or not os.environ.get("GITHUB_REPOSITORY"):
        raise ValueError("GitHub event metadata is unavailable")
    with open(source, encoding="utf-8") as reader:
        event = json.load(reader)
    # The changed files only matter for a version that is released already; a new version builds everything.
    changed = changed_paths(os.environ.get("GITHUB_EVENT_NAME", ""), event,
                            os.environ["GITHUB_REPOSITORY"], os.environ.get("GH_TOKEN", "")) if released else None
    flags = select(changed, exists, released=released)
    write_outputs(flags)
    why = "a version without its complete release" if not released else \
        "started by hand" if changed is None else "the files this change touches"
    print("Platform jobs: " + (", ".join(name for name in PLATFORMS if flags[name]) or "none") + f" ({why})")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main(sys.argv[1:]))
    except (OSError, ValueError, KeyError, urllib.error.URLError) as exc:
        print(f"Platform selection error: {exc}", file=sys.stderr)
        raise SystemExit(1)
