# Eleswad Launcher

A lightweight Windows Minecraft: Java Edition launcher built with C# / WPF and CmlLib.Core.

## Current design

This is a single-game launcher. It does not create multiple instances or multi-window sessions.

- Offline player name configured in Settings.
- A local offline session is used for the player name.
- Vanilla and Fabric version selection.
- Fabric 1.21.11 is placed first and recommended when Fabric reports it as supported.
- RAM can be entered from 540 to 8192 MB.
- Optional Java processor-count limit; 0 means automatic.
- Optional low-graphics and hidden-chat settings; disabled by default.
- A single game directory with mods, config, saves, backups, versions, libraries, assets, downloads, data, logs, crash reports, resource packs and the server resource-pack cache.
- A first-pass Fabric JAR check for invalid metadata, missing required mod IDs, duplicate IDs and declared mod conflicts.
- Timestamped world backups.
- Reuses downloaded game files and the game's server resource-pack cache.
- Standalone Windows x64 publish through GitHub Actions.

## Offline account limitations

The offline name is not a verified Minecraft identity. It is intended for single-player and servers configured to allow offline-mode sessions. It cannot authenticate to online-mode servers or Minecraft Realms. It does not impersonate a verified account or bypass server authentication.

## Performance notes

- Normal game settings remain unchanged until a performance option is enabled.
- The low-graphics preset writes a 2-chunk render-distance target, a low simulation distance, fast graphics, minimal particles, hidden clouds, reduced entity distance and no entity shadows. Minecraft may enforce version-specific minimums.
- The launcher does not claim to load only the block under the player's feet: Minecraft needs surrounding chunks for rendering and game simulation.
- The hidden-chat option hides chat in the client UI, but does not stop the server from sending chat packets.
- The entity-distance setting reduces entity rendering distance; it does not make every player invisible.
- Java's processor-count limit changes the CPU count visible to the JVM. It is not guaranteed to improve FPS.
- The mod check catches several common metadata problems, but it cannot prove full compatibility for every mod and version.
- Minecraft can close for reasons other than mods, including Java, graphics drivers, memory limits, or game bugs. When a crash report exists, the launcher displays its location.

## Build

Pushes to main run the Windows build workflow. A successful run publishes EleswadLauncher-Windows-x64 as an artifact.

For a local build on Windows with .NET 8 SDK, run build.ps1.

Output: publish/EleswadLauncher.exe

This is an independent community project and is not affiliated with Mojang or Microsoft.
