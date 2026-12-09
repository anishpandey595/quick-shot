# QuickShot

Ultra-lightweight (~32 KB), instant 1-click Windows full-screen screenshot utility built with native .NET Framework 4 C# (`csc.exe`) — zero Python, zero runtime installers, zero background bloat.

## Features

- **1-Click Taskbar Capture**: Pin `QuickShot.exe` to your Windows Taskbar for instant full-screen capture with a single click.
- **Instant Clipboard Copy**: Automatically copies the captured image to the Windows Clipboard (`Ctrl+V` works immediately even after the process exits).
- **Auto-Save PNG**: Saves full-resolution, DPI-aware PNGs to `Pictures\Screenshots\QuickShot_yyyyMMdd_HHmmss.png` (auto-creates the folder if missing).
- **Crisp Shutter Feedback**: Synthesizes a two-click mechanical camera shutter sound in memory and flashes a subtle, click-through dark screen tint (~140 ms fade) after capture so the saved screenshot stays completely bright and unaltered.
- **System Tray & Global Hotkey (`--tray`)**: Run `QuickShot.exe --tray` for a lightweight system tray icon (single-instance mutex) with global `Alt+Q` capture, left-click capture, and a right-click menu (`Take Screenshot Now (Alt+Q)`, `Open Screenshots Folder`, `Exit`).

## Download & Quick Start

1. Go to the [**GitHub Releases**](../../releases/latest) page and download `QuickShot-v1.0.0-Windows.zip`.
2. Extract `QuickShot.exe` to a permanent folder of your choice (e.g., `C:\Tools\QuickShot\`).
3. **1-Click Mode**: Right-click `QuickShot.exe` -> **Pin to taskbar**. Click it anytime to capture your screen.
4. **Tray & Hotkey Mode** (optional): Run `QuickShot.exe --tray` (or create a shortcut with `--tray` in your Windows Startup folder) to enable the `Alt+Q` global hotkey.

### Windows SmartScreen Note

Because `QuickShot.exe` is an unsigned open-source executable, Windows SmartScreen may show *"Windows protected your PC"* on first launch. Click **More info** -> **Run anyway** to proceed, or build from source in one command using `build.bat`.

## Build from Source

Requires Windows 10/11 (uses the built-in .NET Framework 4 C# compiler):

```bat
build.bat
```
