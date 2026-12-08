# NV Control Panel Installer

[简体中文](README.md) | English

**NVIDIAControlPanel-APPX-Installer** — A Windows utility that checks system status and helps install the legacy NVIDIA Control Panel via APPX. Intended for LTSC and trimmed-down systems without the Microsoft Store.

## Purpose

Designed for LTSC and trimmed-down systems without the Microsoft Store, as well as older machines and special use cases that still need the legacy control panel.

NVIDIA has discontinued the legacy control panel and moved to the new NVIDIA App. The legacy panel can still be installed via APPX, but the manual steps are tedious. This tool simplifies them.

## Prerequisites

`Add-AppxPackage` requires two services to be running:

- Windows Defender Firewall service
- NVIDIA Display Container LS driver service

Both are required. Some trimmed systems disable these services; this tool detects and helps enable them.

## Features

- Environment check: GPU model and driver version, NV service status, firewall service status, control panel installation status
- Install NVIDIA Control Panel: APPX bundled, no download needed, supports overwrite install
- Enable / disable firewall service
- Enable / disable NV service
- Instant Chinese / English interface switching

## Usage

1. Run `NVIDIAControlPanelInstaller.exe` as administrator
2. Click the blue "Check Environment" button
3. Follow the status hints; the green install button becomes clickable once all three conditions are met
4. Click install and wait for the PowerShell window to finish

If the firewall service is disabled, enabling it requires a restart to take effect.

## Requirements

- Windows 10 / 11
- .NET Framework 4.8.1
- Administrator privileges

## Bundled APPX Version

`NVIDIACorp.NVIDIAControlPanel_8.1.969.0_x64`

## Build

```
cd src
dotnet build NvidiaPanelTool.csproj -c Release
```

Output: `src/bin/Release/net48/NVIDIAControlPanelInstaller.exe`

## Project Structure

```
src/
  NvidiaPanelTool.csproj     project file
  app.manifest               manifest, declares admin rights and DPI awareness
  app.ico                    application icon
  Program.cs                 entry point
  MainForm.cs                main window
  Lang.cs                    Chinese / English text resources
  EnvironmentChecker.cs      environment check
  ServiceManager.cs          service query and start/stop
  PackageInstaller.cs        APPX deployment
  Logger.cs                  logging
  Resources/                 embedded APPX
```

## Author

SUNNY15007

## License

GPL-3.0, see [LICENSE](LICENSE).
