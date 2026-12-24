## SteamVR 3DoF Lock 1.1.0

A Windows x64 tool for seated SteamVR simulators. Anchor headset position at your seat, keep yaw, pitch and roll, and restore normal tracking with **Ctrl + Alt + F11**.

**AI vibe coding disclosure** — ChatGPT generated the code, tests and documentation from the creator's requirements and feedback. The original filter was tested on a Meta Quest 3 through SteamVR with Assetto Corsa, DiRT Rally 2.0 and NoLimits 2. The creator also confirmed that v1.0.0 worked. Version 1.1.0 still needs a headset test.

### What's new

The main panel keeps five everyday controls and live XYZ readings. Open **⚙ Advanced** for **Check lock**, **Read OpenVR pose** and **Copy diagnostics**. Hover over each tool for a short explanation. The driver and shortcuts are unchanged.

### What's included

- An English control panel with live input/output readings and three global shortcuts.
- An eight-second position check and a separate OpenVR pose reader.
- Driver installation and removal using SteamVR's own registration utility.
- A Windows ZIP, SHA-256 checksum and a panel image with example values.

### First run

Extract the full Windows ZIP to a permanent location. Close SteamVR. Run `SteamVR-3DoF-Lock.exe`, remove earlier `ds3lock` registrations if needed, then select **Install driver**. Start SteamVR and keep the panel open.

The driver is experimental and unsigned. It hooks SteamVR's server and may break after updates. Disable other tracking filters and avoid anti-cheat-protected sessions. Test seated with the rig stopped. This tool suppresses intentional leaning and preserves rig rotation. Direct VDXR and standalone Quest sessions are outside its scope.

To remove the add-on, close SteamVR and click **Remove driver** in the panel before deleting its files.
