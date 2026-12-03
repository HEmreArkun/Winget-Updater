# Winget Updater

A Windows desktop application built with C# / WPF and .NET 8.

## Requirements
- Windows 10 or Windows 11
- .NET 8 SDK
- Windows App Installer (provides the `winget` command)
- Visual Studio Code with Microsoft's C# extension (C# Dev Kit is optional)

## Run in Visual Studio Code
Open this folder in VS Code, open **Terminal → New Terminal**, then run:

```powershell
dotnet restore
dotnet run
```

## Publish a standalone EXE
Run this from the project directory on Windows:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable will be generated under:

`bin\Release\net8.0-windows\win-x64\publish\WingetUpdater.exe`

The .NET runtime is bundled, but Windows App Installer / WinGet must still be installed on the target PC.

## Current behavior
- The first main button runs a WinGet update scan and then runs `winget upgrade --all --silent` with the package/source agreement flags.
- The middle button clears the update list held in memory and clears the operation output. It does **not** uninstall applications or roll back versions.
- The third button opens the Windows Update page in Settings.
- The output panel always shows detailed WinGet output; the simple/detailed switch has been removed.
- Settings include English (default) and Turkish language options, as well as light and dark themes. The GitHub button opens `https://github.com/HEmreArkun`.

## Notes
- Some package installers may not support silent installation. In that case WinGet can report an installation failure; inspect the detailed output panel.
- Some updates may require administrator privileges or may need the application to be closed.
- WinGet output formatting varies between versions. The update table parser is deliberately tolerant, while the actual bulk upgrade is delegated to `winget upgrade --all` so installation does not depend on parsing each package row.

## Application icon
- `Assets/app-icon.ico`: multi-resolution Windows icon used by the EXE and app window.
- `Assets/app-icon.png`: high-resolution source image for the repository/README.
