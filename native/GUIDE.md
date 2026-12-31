# Leva for Windows 11 x64

Extract the complete archive to a writable folder. Launch Leva.exe. A second process supervises the desktop. Keep both running. Press **Ctrl + Alt + F12** to exit and restore the previous taskbar. Leva can temporarily close a running Smooth installation and reopen it on exit. The build is unsigned. There are no automatic updates or startup entries.

Optional per-user installation from PowerShell is available through `./Setup.ps1`. Exit Leva before updating the installed copy. Run `./Setup.ps1 -Remove` from the extracted folder to remove the installed program and Start shortcuts. Both operations preserve your Leva settings and files. The portable executable works independently of the installer.

## Desktop interactions

- Tap either Windows key to open Start. Tap again to close it. Win+S opens Windows Search. Leva handles standalone Windows key releases while it runs. It does not save keystrokes.
- The pink pill between CPU and Wi-Fi opens the tray. Use the star to pin or remove an icon. Up to three pins show directly. Extra pins are available in the tray. Click an icon for activation or right-click for the app menu. The chevron opens the full list.
- Open the tray once after launch to refresh the icon list. Before refresh, stored pins can show initials. Controls → Background apps shows unpinned icons from the latest scan. Use Load background apps when the list has not loaded yet.
- Controls → Running apps supports right-click for window actions. End app requests a normal close for the listed windows. Save prompts can appear and background processes may continue.
- Right-click a running app on the dock for a compact preview. Left-click switches to the app at its existing Windows size. Panels grow from the wave, release into a floating sheet and fold back toward the original button.

## Where to find things

Open **Controls → More** for the panel directory. You can also type the panel name in Start. Use the running copy from PowerShell with `./Leva.exe --panel Weather` or `./Leva.exe --panel "Screen time"`.

| Gesture or Start query | Result |
| --- | --- |
| Tray | Search the icons Explorer exposes, use the star to pin one to the top and click to activate it. Right-click or use the three dots for the app menu. Explorer's overflow may briefly appear. If the list is empty, try Refresh or Windows tray. |
| Notifications | Timer and planner alerts are local. Import Windows opts into ongoing sync of available Windows notification text, which may include codes. Stop sync pauses future imports. Clear local removes archived copies without dismissing Windows notifications. Expand a row to copy text, copy a suggested code or ignore its app. |
| Weather | Enter a city, press Find city and select the match. Switch °C and °F or use Forget city to clear the cache. Leva sends the search and selected coordinates to [Open-Meteo](https://open-meteo.com/) for a seven-day forecast. Reopening refreshes data older than 30 minutes. No GPS lookup. |
| Pocket | Type or paste text and choose Make QR for an offline QR code. Pin text stores an encrypted copy. Right-click a text entry in Clips history to bring it here. |
| GitHub and Feeds | Load a public username or direct HTTPS RSS or Atom URL. Save reopens the last source automatically when you next open its panel. Forget removes it. Use public sources only. |
| Wallpaper and Pick screen color | Browse local images, then choose Apply to change the Windows background. Undo works only if a prior static image is available. The picker samples one pixel on click. Esc cancels. |
| Drives | Open a volume and check free space. Removable devices with an English Eject verb can be ejected after confirmation. Wait for Windows before unplugging. |
| Limits | Choose a local JSON file with account usage. The panel checks file changes while open. Forget only removes the reference. |
| Approach the bottom edge | Reveal the black wave. Auto-hide cycles through on, smart and off in preferences. Smart hides when a window reaches the edge. |
| Right-click empty wave space | Preferences, system tray access and Exit. The tray shortcut briefly shows Explorer for nine seconds. Escape ends this early. |
| Personalize | Accent, motion, pinned applications and quick control order. Drag labels or use arrows. First eight controls appear. Running apps may appear even after unpinning. |
| Ctrl + Alt + Space or Windows | Filter windows by title or app. Click a preview to activate it. Right-click a preview for placement. Right-click a running dock icon to limit previews to that app. |
| Performance | CPU, memory, busiest GPU engine, network throughput, disk I/O and free space. Charts show a rolling panel session. |
| Screen time | Optional per-app time sampled every five seconds. Local daily records expire on subsequent saves after 30 days. Tracking starts only when enabled. |
| Displays | Query monitors for hardware brightness. The laptop slider remains in Controls. |
| Sound | Select output or input, adjust volume and mute. Active sessions can expose individual controls and peak meters. |
| Bluetooth | Pair nearby devices. Supported headsets show Connect or Disconnect. Windows must report the changed endpoint before Leva confirms success. |
| files report | Search filenames in the local Windows index. Click a result to open it. |
| 12*7 or timer 10 | Calculate or start a timer. Start also discovers local Steam manifests. |
| Planner | Pick a date from Home. Type a task, a daily habit or a reminder such as 18:30 Walk. Reminders need Leva running. Import ICS supports simple one-time all-day, floating and UTC events. Named time zones and recurring rules are skipped. |
| Stopwatch | Start, pause and record laps. The stopwatch continues across panel changes until exit. |
| Clips | Take a snip, open an image or explicitly read clipboard content. Drag to capture, Esc to cancel. Mark up with pen or highlighter, read text locally, copy or save to Home. History reads up to 25 recent Windows clipboard entries and displays text. |
| Home | Files, tasks, timers, weekly planner and controls for compatible Windows media sessions. |

### Shortcuts

In Start, List switches to compact rows. Search prioritizes exact and prefix matches, then apps picked in this session. Try `today + 90`, `gh rust`, `yt watercolor` or `web local events`. Web shortcuts send your query to the corresponding service after you activate the result. In Planner, try `Dentist at 3 pm tomorrow`.

In Windows, Page Up and Page Down change pages. Ctrl or Alt with a number activates that preview. Down moves from search to the first preview. Delete or Ctrl+W on a focused preview asks that app to close its window.

### Example usage file

```json
{"name":"Project","windows":[{"label":"Credits","used":40,"of":200,"resets_at":"2027-02-01"}]}
```

If the total is omitted, Leva treats the used value as a percentage. A JSON array or an object with an accounts array can represent multiple accounts.

## Data and recovery

Notification text and saved Pocket entries use Windows account encryption. Notifications are limited to 250 items and 14 days. Windows import polls every eight seconds while Leva runs and sync is on. Short-lived notifications can be missed. Weather cache, tray pin labels, feed addresses, app settings and local file references are ordinary files under %LOCALAPPDATA%\LevaFlow. Removing the program leaves these files intact.

QR generation uses QRCoder 1.6.0. Its MIT license accompanies the package and is also embedded with the library in Leva.exe.

Leva stores settings, tasks and saved images in %LOCALAPPDATA%\LevaFlow. Removing a Home file reference leaves the file on disk. A region snip stays in memory until copied or saved. No background clipboard history collector runs. The session log sits beside the executable.

If the previous shell is missing after a forced shutdown, relaunch Smooth or restart Windows Explorer in Task Manager and check the Windows taskbar auto-hide preference. See the project feature comparison for current gaps and test limits.
