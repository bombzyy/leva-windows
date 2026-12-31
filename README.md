# Leva | Floating taskbar for Windows 11

Leva is a native Windows 11 taskbar replacement built with C# and WPF. Move to the bottom edge to reveal a floating dock. Open Start, switch windows or adjust audio, then move away to get your desktop space back.

[**Website & interactive demo**](https://bombzyy.github.io/leva-windows/) · [**Download for Windows x64**](https://github.com/bombzyy/leva-windows/releases/download/v0.1.0/Leva-Windows-x64.zip) · [Release notes and checksum](https://github.com/bombzyy/leva-windows/releases/tag/v0.1.0) · [User guide](native/GUIDE.md)

![Illustration of Leva’s floating Windows 11 taskbar with a rose accent and curved dock](docs/leva-windows-11-taskbar.svg)

## Try Leva

1. Download the ZIP and extract it to a writable folder on Windows 11 x64.
2. Launch `Leva.exe`. Keep its desktop supervisor running. Leva temporarily hides the Windows taskbar and may close a running copy of Smooth during the session.
3. Tap **Win** to toggle Leva Start. Use **Win + S** for Windows Search.
4. Press **Ctrl + Alt + F12** to exit and restore your previous taskbar.

This first preview is unsigned. Review the source or check the ZIP against the release checksum before running it. The optional per-user installer and removal steps are in the [guide](native/GUIDE.md).

## Explore the dock

| Area | What you can do |
| --- | --- |
| Start and windows | Search apps and recent files, preview windows and switch between running apps. |
| System tray | Pin up to three icons directly on the dock. Open the chevron for the full list or right-click an icon for its app menu. |
| Quick settings | Browse Wi-Fi networks and Bluetooth devices, switch audio outputs and adjust volume or brightness. Device support varies by driver and display. |
| Performance | Inspect memory use, CPU load, GPU activity and network traffic. |
| Daily tools | Plan tasks, start focus timers, check a seven-day forecast and review archived notifications. |
| Capture and Pocket | Extract text locally with OCR, save items and generate QR codes. |

Open **Controls → More** for the panel directory. For keyboard access, search for a panel by name in Start.

## Privacy and desktop integration

- Leva handles standalone Windows key presses while running. It does not store keystrokes.
- Windows notification import and screen time tracking are opt-in. Imported text may contain sensitive codes. Notification text and saved Pocket entries use Windows account encryption.
- Weather sends your city search and selected coordinates to [Open-Meteo](https://open-meteo.com/). Settings and caches remain under `%LOCALAPPDATA%\LevaFlow` after removal.

## Build and test

Use Windows 11 x64 with PowerShell 7, the .NET Framework 4.x compiler and WPF assemblies, and the Windows SDK with `UnionMetadata\Facade\Windows.WinMD`. The first build downloads QRCoder and Microsoft Windows SDK Contracts from NuGet.

Run each command from the repository root after the previous one succeeds.

```powershell
pwsh -NoProfile -File .\native\build.ps1
pwsh -NoProfile -File .\native\package.ps1
```

The packaging script checks the extracted files and runs wave, hidden-state and panel smoke tests before writing `Leva-Windows-x64.zip`.

[Report a bug](https://github.com/bombzyy/leva-windows/issues/new/choose) with your Windows build, display scale and steps to reproduce. Redact personal information from screenshots and logs.

## Credits

[Smooth](https://github.com/fursonek/smooth) inspired Leva’s taskbar interactions. QR generation uses [QRCoder](native/QRCoder-License.txt) under its MIT license.
