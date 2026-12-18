# Eleswad Launcher

A lightweight Windows launcher for Minecraft: Java Edition, built with C# and WPF.

## Features

- Microsoft account sign-in using CmlLib's authentication package.
- Separate instances, each with its own game directory and mods folder.
- Vanilla and Fabric installation.
- Per-instance Minecraft version and RAM settings.
- Launch multiple separately configured instances.
- Quick access to instance and mods folders.
- Activity log and installation status.
- Self-contained Windows x64 single-file publish.

## Account and server compatibility

This build uses Microsoft authentication. The signed-in Microsoft account must have Minecraft: Java Edition entitlement to launch the game. It does not provide offline/cracked authentication or bypass account verification. Online-mode servers and Realms require a valid authenticated account.

## Build locally on Windows

1. Install the .NET 8 SDK.
2. Open PowerShell in this folder.
3. Run the process-scoped execution-policy command if PowerShell requires it.
4. Run the build.ps1 script.
5. Find the app at publish/EleswadLauncher.exe.

## Build using GitHub Actions

Every push to main starts Build Eleswad Launcher. You can also start it manually from the repository's Actions tab. When the workflow succeeds, download the artifact named EleswadLauncher-Windows-x64.

The artifact is a self-contained Windows x64 application; .NET does not need to be installed on the target PC. Minecraft game files are downloaded by the launcher when an instance is installed.

## Technology

- .NET 8 / WPF
- CmlLib.Core
- CmlLib.Core.Auth.Microsoft

This is an independent community project and is not affiliated with Mojang or Microsoft. Minecraft is a trademark of Microsoft/Mojang.
