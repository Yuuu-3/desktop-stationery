[Back to Desktop Stationery](../README.md)

# Updates, builds, and tests

## Run the Windows app

Tested on Windows 11 with .NET Framework 4.8. Download `DesktopStationery-0.1.0-beta.3-Windows.zip` from **Releases**. The **Source code** archives are for developers.

1. Extract the entire ZIP to a writable folder. Keep `DesktopStationery.exe`, `QuickStart.txt`, `assets`, and `locales` together.
2. Open `DesktopStationery.exe`. The beta executable is unsigned. Check the source of the download before running it.
3. Double-click the sticky note icon in the system tray to create a plain note. Right-click it for **Show all notes** or **Browse the spike**.

To verify your download, run this command in the download folder and compare the result with `SHA256SUMS.txt` from the same release.

```powershell
Get-FileHash -Algorithm SHA256 .\DesktopStationery-0.1.0-beta.3-Windows.zip
```

### Update or move your notes

- If you enabled **Start when I sign in to Windows**, turn it off before moving the app. Choose **Quit and keep notes**. If saving fails, check the data folder before discarding any edits.
- Back up the entire `%LOCALAPPDATA%\DesktopStationery\Preview` folder. `notes.xml` holds notes and settings. `notes.xml.bak` holds the previous save when available. Keep both private.
- Extract the new ZIP into a separate folder. Beta versions sharing the same data folder pick up your notes automatically. Enable startup again if you want it.
- To migrate from an older version with a different data folder, quit that version and choose **Import notes from an older version…** in the new tray menu. Select the old `notes.xml` once. Importing adds notes, so changes in text or position can result in duplicates.
- To uninstall, disable startup, quit, and delete the extracted app folder. Your notes remain in the separate data folder.

## Build from source

Use a Windows desktop with .NET Framework 4.8 and Windows PowerShell 5.1 or PowerShell 7. From the repository root, run the following commands in order. The scripts use the local .NET Framework C# compiler and require no package downloads.

```powershell
.\build.ps1
.\tests\run.ps1
.\package.ps1
```

| Script | Output |
| --- | --- |
| [build.ps1](../build.ps1) | Builds `bin\Release\DesktopStationery.exe` and copies paper textures and translations. |
| [tests/run.ps1](../tests/run.ps1) | Builds a test executable with isolated data under `bin\Test\runs`. Temporary windows may appear. |
| [package.ps1](../package.ps1) | Packages the latest Release build under `bin\packages`. Run the build again after source changes. |

For Visual Studio, install the .NET Framework 4.8 Developer Pack and open [DesktopStationery.csproj](../src/DesktopStationery.csproj). A regular build uses the same data folder as the distributed app. Use the test script for isolated runs.

## Code guide

| Area | Files |
| --- | --- |
| WPF notes, text formatting, context menus | [PaperWindow.cs](../src/PaperWindow.cs) · [PaperMenu.cs](../src/PaperMenu.cs) |
| Window management and Windows Forms tray icon | [TextureNotes.cs](../src/TextureNotes.cs) |
| Paper textures and layout | [SkinImage.cs](../src/SkinImage.cs) · [NoteLayout.cs](../src/NoteLayout.cs) |
| Filing, arranging, and retrieving notes | [Rack.cs](../src/Rack.cs) · [SpreadLayout.cs](../src/SpreadLayout.cs) · [SpreadScene.cs](../src/SpreadScene.cs) |
| Paper airplane folds and flight | [Flight.cs](../src/Flight.cs) |
| XML and RTF storage, recovery, and import | [Storage.cs](../src/Storage.cs) |
| Menus and first-run samples | [Localization.cs](../src/Localization.cs) · [English strings](../locales/en.json) |

Paper filenames match IDs in existing notes. Edit the JSON files in `locales` to change display names.

## Tests

The test runner checks interruption, end-of-session saving, restart, ruled paper, and regression cases. Look for `PASS` at the end.

- [Storage and recovery](../tests/DayOne.cs) checks pauses and continuous typing, failed writes, backups, imports, and language switching.
- [Ruled paper](../tests/Ruled.cs) checks both columns, text width, switching paper, and first-run layouts in all five languages.
- [Desktop interactions](../tests/LegacyChecks.cs) checks formatting, click-through locking, and paper airplane behavior.
- [Note spike](../tests/Review.cs) uses 15 sample notes to check paging, reading, canceling a drag, retrieving a note, and preserving the pinhole.

The shutdown test calls the session save routine and restarts the test process. It does not shut down Windows or simulate power loss. Check input methods, startup on sign-in, and multiple displays manually.
