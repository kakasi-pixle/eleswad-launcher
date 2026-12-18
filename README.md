# Eleswad Launcher

A lightweight Windows Minecraft: Java Edition launcher built with C# / WPF and CmlLib.Core.

## Launcher

- One shared game directory.
- Official Microsoft sign-in for Minecraft: Java Edition accounts.
- Vanilla and Fabric version selection.
- Fabric 1.21.11 is recommended when Fabric reports it as supported.
- RAM from 540 to 8192 MB and optional Java processor-count limit.
- Timestamped world backups.
- Crash-report and first-pass Fabric mod diagnostics.
- Standalone Windows x64 build through GitHub Actions.

## Normal Minecraft settings

The launcher does not apply a low-graphics preset or hide chat. It leaves video, chat, particles, entity distance and key bindings under Minecraft's own menus. If an older launcher build previously forced settings, the next launch restores the saved original values once.

Change settings inside Minecraft:
- Options → Video Settings: graphics quality, render distance, simulation distance, particles, clouds, entity distance and related options.
- Options → Chat Settings: chat visibility.
- Options → Controls: key bindings.

## Optional in-game visibility tools

For Minecraft **1.21.11 + Fabric**, choose **Install in-game tools** in the launcher. The launcher retrieves the latest stable compatible releases directly from their Modrinth project endpoints:

- Fabric API and Mod Menu.
- Player Visibility: local client-side controls for hiding players/entities, shadows, hitboxes, fire and nametags. The mod's in-game key is V; its configuration commands begin with `/visibility config`.
- Item Render Toggle: toggles rendering of dropped items. Default behavior is to show them; its key is I and can be rebound in Options → Controls.

These tools do not delete entities or items and do not change what other players see. All the visual hiding controls remain disabled until you enable them in Minecraft. The add-on installer is currently limited to the verified 1.21.11 Fabric releases; other game versions are left untouched.

## Limits

- Hiding chat in Minecraft only hides the local HUD. It does not prevent chat packets from reaching the client; a client-only toggle cannot guarantee that network data is not received.
- Hiding other players is local rendering only; it does not make your own character invisible to the server or to other players.
- Client-side visual hiding can be disallowed by some multiplayer server rules. Check the server's rules.
- The mod checker identifies common malformed JARs, duplicate IDs, missing required IDs and declared conflicts. It cannot prove every mod combination is compatible or predict every runtime crash. Fabric Loader performs additional dependency checks when the game starts.
- The launcher uses official Microsoft authentication for accounts that own Minecraft: Java Edition. It does not create fake identities or bypass account ownership checks for servers.

## Build

Pushes to main run the Windows build workflow. A successful run publishes EleswadLauncher-Windows-x64 as an artifact.

For a local build on Windows with .NET 8 SDK, run build.ps1.

Output: publish/EleswadLauncher.exe

This is an independent community project and is not affiliated with Mojang or Microsoft.
