# SteamVR 3DoF Lock

**Keep your cockpit viewpoint in place while you look around.** This experimental Windows utility freezes the headset's X, Y and Z coordinates in SteamVR. Yaw, pitch and roll stay live. It works without a reference tracker, a controller mounted on the rig or changes to the headset firmware.

## 🎥 Video Demo

[![SteamVR 3DoF Lock Demo](https://img.youtube.com/vi/h_wIr7Izr_w/0.jpg)](https://youtu.be/h_wIr7Izr_w)

> **AI disclosure — this is an AI vibe coding project.** The creator described the problem, guided development and tested the original driver on a real Quest 3. ChatGPT generated the implementation, tests and documentation. The code has not had an independent audit. Please review it before installing a driver inside SteamVR.

![Simulated top-down view. The input headset moves and rotates. The output headset rotates around a fixed point.](docs/media/rotation-only.gif)

[Build from source](docs/BUILD.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

The illustration uses [synthetic motion passed through the C++ filter](tests/demo.cpp). It shows lateral movement and yaw. During use the lock holds all three coordinates at the position you choose.

## What it feels like

When your motion seat lifts you, your virtual head stays at the same height. Turn your head and you can still look through the side window. Leaning forward to read a gauge also stops working while the lock is active. Press **Ctrl + Alt + F11** to restore normal tracking.

This is a simple rotation-only mode. It keeps **all** rotation, including seat-induced pitch and roll. Full motion compensation with a rig reference works differently and can preserve intentional leaning.

## Tested setups

| Headset | Runtime | Game | Creator's report |
| --- | --- | --- | --- |
| Meta Quest 3 | SteamVR | Assetto Corsa | Working |
| Meta Quest 3 | SteamVR | DiRT Rally 2.0 | Working |
| Meta Quest 3 | SteamVR | NoLimits 2 Roller Coaster Simulation | Working |

Other headsets, connection methods and games remain unverified. Only poses that reach the SteamVR driver can be filtered. Standalone Quest apps and games using VDXR or Meta OpenXR directly bypass this driver. The lock does not restore a native setting in Horizon OS.

## Install on Windows x64

1. Open **Releases** on this repository and download the Windows x64 ZIP. The automatic source archives require a build. If there is no public release yet, use the [build guide](docs/BUILD.md).
2. Extract the entire folder to a permanent location you control. Keep the executable and the `ds3lock` directory together.
3. Disable other pose modifiers, including OpenVR Motion Compensation. Exit SteamVR completely.
4. Open `SteamVR-3DoF-Lock.exe` as your usual Windows user. If upgrading from a different folder, click **Remove driver** and review the listed paths first. Then click **Install driver**. If prompted, select SteamVR's `bin\win64\vrpathreg.exe`.
5. Connect the headset and start SteamVR. Check **Settings → Startup / Shutdown → Manage Add-ons** for `ds3lock`. Wait for **6DoF free tracking** in the panel.
6. Sit in your usual position with the rig stopped. Center the view in your game and click **Enable 3DoF**. Keep the panel open. Turn your head, then lean gently and compare the two rows.

**Use seated only.** Stop if you feel discomfort or if the view jumps. Returning to 6DoF can shift the viewpoint. Restore tracking before standing up. Controllers continue to move independently.

## Shortcuts

| Windows shortcut | Action |
| --- | --- |
| **Ctrl + Alt + F9** | Toggle between 3DoF and 6DoF |
| **Ctrl + Alt + F10** | Capture a new XYZ anchor while locked |
| **Ctrl + Alt + F11** | Request normal 6DoF tracking |

Recenter XYZ changes position only. Use the game's own control for viewing direction. If another program owns a shortcut, use the corresponding button.

## Optional diagnostics

Open **⚙ Advanced** in the top right. Hover over any command for help. **Copy diagnostics** copies status and XYZ readings to the local clipboard. **Check lock** compares input and output over eight seconds. **Read OpenVR pose** starts a separate read-only client check when a compatible OpenVR library is available. Neither check sees the final image in the headset.

## How it works and what can go wrong

The `ds3lock` add-on loads into `vrserver` and intercepts the headset pose update on `IVRServerDriverHost_006`. It holds position and clears linear velocity and acceleration. Orientation and angular motion pass through unchanged. Controller poses are untouched. The panel sends a heartbeat through local shared memory. The driver passes through subsequent poses after more than 1.5 seconds without a heartbeat.

The hook depends on SteamVR internals. Updates or conflicting drivers can prevent it from working or crash SteamVR. The binaries are unsigned. Avoid anti-cheat-protected sessions. Closing the panel releases the lock, but the registered driver can still load on later SteamVR starts.

**To uninstall**, exit SteamVR, open the panel, click **Remove driver** and check the listed paths. Delete the folder only after removal. See [manual removal and recovery](docs/TROUBLESHOOTING.md#manual-removal) if the panel will not open.

## Feedback and licensing

Open an issue with the compatibility report template. It asks for the headset, connection method, runtime, game, launch mode and result. Review coordinates and any personal information before posting diagnostics.

Original project files are distributed under the [MIT License](LICENSE). The bundled OpenVR header has its own [Valve license](third_party/openvr/LICENSE). See [third-party notices](THIRD_PARTY.md). This is an independent community project, unaffiliated with Valve or Meta.

## ☕ Buy me a coffee

If you find this project useful and feel like supporting
my work, you can buy me a coffee. 😊

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/qnpizybfu)
