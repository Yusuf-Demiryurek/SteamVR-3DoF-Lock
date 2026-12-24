# Troubleshooting

## Driver registration

The SteamVR add-on is named **ds3lock** for compatibility with the earlier prototype. Keep one registered copy. If the panel reports an older installation, exit SteamVR and use **Remove driver**. Review the paths in the confirmation window. This removes registrations and leaves the folders on disk. Then install from the folder you intend to keep.

If SteamVR cannot start after installation, leave its safe mode protections in place, exit it completely and unregister the driver. Avoid running multiple pose hooks.

## Manual removal

Open PowerShell in the extracted folder containing `ds3lock`. Set the first line to your actual SteamVR installation. Exit SteamVR before changing registration.

```powershell
$tool = "C:\Program Files (x86)\Steam\steamapps\common\SteamVR\bin\win64\vrpathreg.exe"
& $tool show
& $tool removedriver "$PWD\ds3lock"
& $tool show
```

If the registered path belongs to an old folder, use that exact absolute path instead. Confirm that the intended entry is gone before deleting the folder. See Valve's [driver registration commands](https://github.com/ValveSoftware/openvr/blob/master/docs/Driver_API_Documentation.md#vrpathreg).

## Understanding the readings

In v1.1.0, open **⚙ Advanced** for the three diagnostic commands. Check lock requires an active lock. Read OpenVR pose requires SteamVR to be running.

| Observation | Next check |
| --- | --- |
| Waiting for SteamVR | Check that SteamVR is running and `ds3lock` is enabled. Restart SteamVR after installation. |
| Driver interface unavailable | The hook failed. Disable other pose modifiers and check for a SteamVR update. Unregister if the problem persists. |
| Waiting for headset tracking | Wear the headset, confirm the headset icon is active and verify the streaming connection. |
| Input changes, driver output stays fixed, game still moves | Check that the game really uses SteamVR. Try the separate client check. Application transforms and streaming reprojection can still affect the image. |
| View rotates with the seat | Expected. The lock keeps roll, pitch and yaw from both the user and the rig. |
| No change while leaning | With 3DoF active this is intended. Use Ctrl + Alt + F11 to restore 6DoF. |
| Shortcut unavailable | Another app may already own it. Use the panel buttons. |

**Driver check.** While locked, lean about 5 cm with the seat stopped. The check looks for at least 2 cm of input movement and no more than 2 mm of output change across more than ten distinct samples. These thresholds help diagnose a setup. They are not a tracking accuracy certification.

**Client check.** The optional `PoseCheck.exe` loads `openvr_api.dll` from the selected SteamVR win64 folder. It uses `FnTable:IVRSystem_026` only. Missing support for that interface does not prevent the driver from working. Compare the same motion first in 6DoF and then in 3DoF. A stationary headset alone cannot validate a position lock.

**Recovery after signal loss.** Invalid poses pass through and reset the anchor. A short loss can cause a new anchor to be captured. The panel cancels the request when it detects invalid or stale tracking. Stop, verify your position and re-enable deliberately if needed.

**Logs.** Copy diagnostics places a plain text summary on your local clipboard. It includes XYZ coordinates. Check anything you share. If necessary, include only relevant `ds3lock` lines from Steam's `logs\vrserver.txt`, after removing usernames and local paths.
