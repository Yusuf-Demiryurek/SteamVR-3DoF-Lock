# Building SteamVR 3DoF Lock

## Build the Windows x64 package

Use a Windows x64 machine with Visual Studio Build Tools (Desktop development with C++, MSVC, Windows SDK) and the x64 .NET Framework 4.8 compiler. The script locates Visual Studio with `vswhere.exe`. An x64 Native Tools Command Prompt also works. The repository includes the OpenVR header. Building and running the offline checks requires no headset.

From the repository root in Command Prompt, run

```bat
scripts\Build-Windows.cmd
```

The script compiles the driver with the static MSVC runtime, verifies the factory export, builds the WinForms panel and optional console probe, and runs C++ filter and C# shared-memory checks. The output folder is `build\app`. Keep the whole directory together. Building does not register a SteamVR add-on.

For a separate image of the panel populated with example values, run

```bat
build\app\SteamVR-3DoF-Lock.exe --preview build\Panel-example.png
```

Preview mode avoids the live driver channel, registration and global hotkeys.

## Run the portable C++ checks

On an x86-64 Linux system with Bash and a C++17 compiler, run `bash tests/run.sh`. The Linux tests use an in-memory stand-in for the Windows host. They cover normal tracking, capture and recenter, angular data preservation, controller pass-through, invalid samples, timeout, standby, cleanup, the shared-memory layout and the 32-bit clock wrap.

To inspect the values behind the README illustration, run

```sh
g++ -std=c++17 -Isrc/driver -Ithird_party/openvr tests/demo.cpp -o /tmp/lock-demo
/tmp/lock-demo > /tmp/motion.csv
```

The example uses a deterministic horizontal displacement and yaw. It contains no telemetry from a user's headset. The first animation frame begins 34 samples into the repeating cycle.

## GitHub Actions

The workflow builds on pushes to `main`, pull requests, manual runs and tags beginning with `v`. It verifies the Linux simulation before compiling on Windows. The Actions artifact includes a portable ZIP, a SHA-256 file and a UI example. Only the release job has repository write permission.

To prepare a draft, push a tag matching `v` plus `VERSION` or select that tag under **Actions → Build and verify → Run workflow**. Branch runs normally only produce a downloadable artifact. For a new version without a tag, a push to main with the exact commit message `Prepare draft vX.Y.Z` matching `VERSION` prepares a draft targeting that commit. It never publishes automatically. An existing release is left unchanged.

Tags retain their original workflow. For the original `v1.0.0` tag, open the successful tag run and download **Windows-x64**. Extract the outer archive, check the inner ZIP against `SHA256SUMS.txt`, then attach that ZIP and the checksum to a new draft for the existing tag. The original automated preview may omit controls. Check the real application before publishing.

For a future release, update `VERSION`, assembly versions, panel version text, quick start and release notes, then commit and push. Tag that same commit with `v` followed by the version number. Review the draft, run the packaged application on a headset, and publish the draft from **Releases**. The CI check cannot validate live hardware or an individual game's rendering path.

## Test a release on a rig

1. Keep the seat stopped. Confirm that the panel starts in 6DoF and the input values follow the headset.
2. Enable the lock, lean a few centimetres and turn your head. The output XYZ readings should stay fixed and the view should rotate.
3. Recenter, check the new anchor, release with Ctrl + Alt + F11 and check that leaning works again.
4. Close the panel while locked and confirm tracking resumes. Exit SteamVR and test removal and reinstallation.
5. Record the version, headset, runtime, connection method and game. Report a combination as tested only after trying it.

## Prototype compatibility

The source retains the `ds3lock` ID and v1 memory layout to work with the earlier x64 driver. A separate local evaluation ZIP can pair this panel with the original v0.2 driver binary using `Start.cmd` at the package root and `scripts\Build-Panel.cmd`. First launch then compiles the panel and probe locally. GitHub Actions builds a fresh driver from source and packages the compiled applications. Differences in compiler and build flags can produce different DLL hashes.
