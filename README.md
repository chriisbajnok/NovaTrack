# NovaTrack

See what’s playing on the OLED display of your SteelSeries Arctis Nova Pro Wireless base station. NovaTrack shows the track title, artist, and playback progress using media information shared with Windows. It works with desktop and browser players that publish this information, including Spotify and YouTube Music.

![OLED preview with battery indicators, USB-1, and Night Ride by NovaTrack at 2:28 of 3:37](docs/player.png)

*Illustrative preview. The base station controls the top status bar. NovaTrack draws the player below it.*

## Install

1. Install [SteelSeries GG](https://steelseries.com/gg) and the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/download/dotnet/10). NovaTrack targets 64-bit Windows 10 version 2004 or later.
2. Download the Windows ZIP from the [latest release](https://github.com/chriisbajnok/NovaTrack/releases/latest). Extract it to a folder where you can save settings.
3. Connect the base station, start SteelSeries GG, then run **NovaTrack.exe**. The executable is unsigned.

Left-click the system tray icon to open the control panel. Right-click it for playback controls, display options, and **Exit**. Closing the panel keeps NovaTrack running. To launch it at sign-in, place a shortcut to NovaTrack.exe in the folder opened by pressing **Win + R** and entering `shell:startup`.

## Customize the display

| Feature | How it works |
| --- | --- |
| Player | Choose **Graphical player**, **Classic**, or **Two lines without progress bar** from the tray menu. Use **Test display** to check the connection. |
| Cover art | Choose **Show cover art in graphical view** for a monochrome thumbnail. Turn off **Large cover art** to make more room for text. |
| Source icons | If Windows identifies YouTube Music only as a browser, **Use YouTube Music icon for browsers** applies that icon to all browser playback. |
| Startup animation | Enter up to 14 characters in the panel and select **Replay** to preview the 7.6-second animation. |
| Idle clock | After 12 seconds on the pause screen, the graphical view switches to the clock. Disable **Show clock when idle** to return control to the base station instead. |
| OLED pixel shift | Moves the graphic by up to one pixel each minute to distribute wear. This cannot guarantee protection against burn-in. |

Playback commands depend on the active player. Unsupported commands appear dimmed. During track changes, NovaTrack keeps the previous title visible for up to two seconds, or four seconds after a skip from the tray. Selecting **Pause** directly bypasses this delay.

## GPU temperature

Press **Ctrl + Alt + G** or select **Show GPU on dock** to display the first NVIDIA GPU’s temperature for 15 seconds. Repeat to return early. A dash means no reading is available. If idle rotation is enabled, the clock appears for 13 seconds and the GPU temperature for seven.

**Show GPU with dial** is experimental and off by default. In volume mode, turn the dial down one step and back up, then repeat quickly. This briefly changes the actual volume and requires the dock to report each step over USB. It does not work in ChatMix mode.

## Discord

Configure OLED notifications in **SteelSeries GG → Engine → Apps → Discord**. NovaTrack can give GG control of the display during a call. GG handles speaker names and other notifications. If no alert is active, the dock may show its standard screen.

Automatic handoff checks whether Discord has an active Windows microphone session. A microphone test may trigger it, and listen-only calls may go undetected. NovaTrack does not record audio. Use **Switch to Discord** or **Back to NovaTrack** for manual control.

## Build from source

Install the .NET 10 SDK on Windows. From the repository root, run the following command in PowerShell.

```powershell
dotnet publish .\src\NovaTrack.csproj -c Release -o .\work\publish -p:DebugType=None
```

Run `work\publish\NovaTrack.exe` to start the app. Use `--live-test` from a writable test directory to check playback transitions and render sample OLED frames.

NovaTrack is an independent project. It uses the local GameSense interface and does not modify the dock firmware. Settings are stored alongside the executable. Third-party notices are in [notices](notices).
