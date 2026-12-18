# Eleswad Launcher

A Windows Minecraft: Java Edition launcher built with C# / WPF and CmlLib.Core.

## Current foundation

- Official Microsoft sign-in for accounts that own Minecraft: Java Edition.
- Separate instances with isolated versions, libraries, assets, mods, config, saves, logs, crash-reports, downloads, data, and backups folders.
- Vanilla version choices from the Minecraft version manifest.
- Fabric-supported Minecraft version choices, with 1.21.11 shown as the recommended profile when available.
- Per-instance RAM setting from 540 to 8192 MB.
- Optional Java processor-count limit; 0 means automatic.
- Optional low-graphics settings and hidden in-game chat; both are off by default.
- Fabric JAR metadata preflight checks and crash-report location detection.
- World backups to timestamped ZIP archives.
- Standalone Windows x64 build through GitHub Actions.

## Authentication and server compatibility

The current build uses official Microsoft authentication and expects the signed-in account to own Minecraft: Java Edition. It does not bypass account ownership or authentication. Online-mode servers and Realms require a verified account.

## Build

Every push to main starts the Windows build workflow. When it succeeds, download the EleswadLauncher-Windows-x64 artifact from the Actions run.

For a local build on Windows with .NET 8 SDK installed, run build.ps1.

Output: publish/EleswadLauncher.exe

## Notes on performance and reliability

- The launcher does not change performance-related game settings unless the relevant checkbox is enabled.
- The low-graphics preset writes conservative client options including a 2-chunk render-distance target; exact minimum values can vary by Minecraft version.
- Java's processor-count setting controls the number of processors visible to the JVM. It is not a promise that Minecraft will run faster.
- Mod preflight checks catch malformed JARs, missing Fabric metadata, and duplicate Fabric mod IDs. They cannot prove every mod is compatible with every game/loader version.
- A crash can be caused by mods, Java, drivers, memory, or the game itself. The launcher reports a crash file when Minecraft creates one instead of claiming every crash is a mod fault.

This is an independent community project and is not affiliated with Mojang or Microsoft.
