# NovaTrack Studio

**A Windows companion for the SteelSeries Arctis Nova Pro Wireless OLED base station.**

Show the current song, artist and timeline on your dock. Choose one of four layouts or build your own in the OLED editor. NovaTrack reads media sessions from Windows, so Spotify, YouTube Music and compatible desktop and browser players can share the same display.

[**Download for Windows x64**](https://github.com/chriisbajnok/NovaTrack/releases/latest) · [Installation](#installation) · [Preview gallery](#preview-gallery) · [Build from source](#build-from-source)

[![NovaTrack Studio home page with a live dock preview, media controls and quick settings](docs/home.png)](docs/home.png)

## Installation

1. Use 64-bit Windows 10 version 2004 or later, or Windows 11. Install [SteelSeries GG](https://steelseries.com/gg), the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0) and the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) if missing.
2. Extract **NovaTrack-2.1.0-win-x64.zip** to a writable folder. The executable is unsigned.
3. Connect the base station, start GG, then run **NovaTrack.exe**. Left-click the tray icon to open Studio. Right-click for playback controls and display profiles.
4. Start a track. The title appears when the player shares media information with Windows. Use **Player** to select a layout and **OLED editor** to customize it.

Closing the window keeps the app in the system tray. Choose **Exit** from the tray to quit. To start at sign-in, enable **Settings → Start at sign-in**.

**Upgrading?** Exit NovaTrack from the tray, back up your existing folder, then replace the executable. Keep your settings files. New installations open in English.

## Preview gallery

Select any screenshot to view it at full size. The screenshots use demo track, battery, Bluetooth and performance data.

### Headset battery

Open **Home → Device details** to switch between the headset and the base station. The ring tracks the headset battery only. The spare battery is excluded. Enable **Settings → Battery level on tray icon** to replace the logo with a number. This is off by default. Low battery notifications are independent.

NovaTrack reads the [base station’s USB status report](https://github.com/Sapd/HeadsetControl/blob/master/lib/devices/steelseries_arctis_nova_pro_wireless.hpp) every 30 seconds when connected. The dock reports a level from 0 to 8. NovaTrack drops fractional percentage points, so 5/8 displays as 62%. This is an estimate. A missing reading appears as a dash.

| Headset | Live dock preview |
| --- | --- |
| [![Battery detail](docs/power.png)](docs/power.png) | [![Base station](docs/station.png)](docs/station.png) |
| **Settings** | **Purple accent** |
| [![Appearance and tray settings](docs/theme.png)](docs/theme.png) | [![Alternative accent](docs/violet.png)](docs/violet.png) |

### On the dock

![Illustration of the dock status bar and the original NovaTrack player](docs/player.png)

The base station controls the top status bar. NovaTrack draws the content below it through the local GameSense interface. The app runs on the PC and leaves the dock firmware unchanged.

[![Focus, Vinyl and Split players at 64, 52, 48 and 40 pixels high](docs/layouts.png)](docs/layouts.png)

From left to right, **Focus** centers the title, **Vinyl** adds a rotating record, and **Split** shows the source and clock. Each row previews a different display height.

### Startup animations

| Orbit | Particles | Terminal |
| :---: | :---: | :---: |
| ![Orbit animation](docs/orbit.gif) | ![Particles animation](docs/particles.gif) | ![Terminal animation](docs/terminal.gif) |

These four-second loops use the app’s OLED renderer. Set your own name and animation duration, shuffle nine scenes or import a GIF.

### Inside Studio

| Player layouts | Idle screens |
| --- | --- |
| [![Vinyl player and layout selector](docs/player-settings.png)](docs/player-settings.png) | [![Orbit clock and eight idle screen choices](docs/idle.png)](docs/idle.png) |
| **OLED editor** | **Icon library** |
| [![Drag layers and adjust their positions](docs/editor.png)](docs/editor.png) | [![Edit an icon on the pixel grid](docs/icons.png)](docs/icons.png) |
| **Startup settings** | **Notifications** |
| [![Select a startup scene](docs/boot.png)](docs/boot.png) | [![Pause, resume and Bluetooth alerts](docs/alerts.png)](docs/alerts.png) |
| **Gaming profiles** | **Mini player** |
| [![Per-game FPS, time and GPU layouts](docs/gaming.png)](docs/gaming.png) | [![Compact playback window](docs/mini.png)](docs/mini.png) |

<details>
<summary>Show the system tray menu</summary>

![Tray menu with playback, profiles, timers and night mode](docs/menu.png)

</details>

## Make it yours

- **Player** supports elapsed or remaining time. Cover art is optional in the original graphical layout. The browser icon override applies to all browser playback.
- **OLED editor** lets you drag layers, use the arrow keys for one-pixel adjustments and save or share layouts as JSON. Choose from 20 built-in icons or draw your own. Image imports support up to 12 MB and 300 frames, subject to decoded image limits.
- **Idle screens** include clocks, Matrix, Space, weather, system stats and custom artwork. The graphical player switches to idle after 12 seconds on pause. Night mode uses a simplified display on a schedule.
- **Notifications** can be enabled separately for pause, resume and Bluetooth connections or disconnections. Track changes stay silent. A phone paired directly with the headset may be invisible to Windows.
- **Gaming** switches profiles by process name. FPS requires data from RivaTuner Statistics Server. GPU readings require a compatible NVIDIA driver. A dash indicates missing data. Press **Ctrl + Alt + G** to show GPU temperature for 15 seconds, or change the shortcut in Settings.
- **Discord** can hand the screen to the official Discord integration in GG during calls. Enable it under **GG → Engine → Apps → Discord**. NovaTrack checks for an active Discord microphone session without recording audio. Listen-only calls may go undetected.
- **Settings** lets you change the accent color, disable animations, and choose whether the mini player stays on top. It includes import, export, reset and up to 20 in-session undo steps. Use **Ctrl + Z** outside text fields.

## Troubleshooting and privacy

If the dock stays blank, confirm GG is running and open **Display → Test (10s)** from the tray. Check that the display is not blanked or handed to Discord. If the timeline or playback controls are missing, check whether your player exposes them to Windows.

Settings and a recovery copy are stored beside the executable. A full export may include your city, saved titles and images. To share only a layout, export it from the OLED editor. Weather uses [Open-Meteo](https://open-meteo.com/) when you enter a city. Optional release checks contact GitHub.

## Build from source

Install the .NET 10 SDK on Windows and run these commands from the repository root in PowerShell.

```powershell
dotnet publish .\src\NovaTrack.csproj -c Release -o .\work\publish -p:DebugType=None
.\work\publish\NovaTrack.exe --panel
```

For offline rendering and UI checks, use a separate writable test directory. The Studio test writes demo screenshots and animated GIFs there.

```powershell
Set-Location .\work\publish
foreach ($test in '--live-test', '--regression', '--menu-test', '--studio-test') {
    $run = Start-Process .\NovaTrack.exe -ArgumentList $test -PassThru -Wait
    if ($run.ExitCode -ne 0) { throw "$test failed" }
}
```

NovaTrack is an independent project. See [third-party notices](notices).
