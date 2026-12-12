# Magpie for Android

There is no Android app yet, and none is planned. This folder exists because every repo has the
`docs/`, `windows/`, `macOS/` and `android/` folders (Krishna's GitHub rule).

## How CI would pick it up

The **android** job of the one workflow, `.github/workflows/build.yml`, is skipped while `android/build.sh`
is absent. Once an app exists, every new version builds it together with Windows and the Mac (one version
number for every platform): the job calls `android/build.sh <version>` and expects
`android/out/Magpie_<version>.apk`, and the `package` job of the same run puts it in `Android/` inside
`Magpie_<version>.zip` and on the release. An Android-only change that keeps the released version runs
this job alone.
