$ErrorActionPreference = 'Stop'

Write-Host 'Restoring Eleswad Launcher packages...' -ForegroundColor Cyan
dotnet restore .\EleswadLauncher.csproj

Write-Host 'Publishing standalone Windows x64 application...' -ForegroundColor Cyan
dotnet publish .\EleswadLauncher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o .\publish

Write-Host ''
Write-Host 'Done. EXE location: .\publish\EleswadLauncher.exe' -ForegroundColor Green
