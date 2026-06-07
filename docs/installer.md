# Installer Instructions

## Build

Install the .NET 8 SDK and run:

```powershell
dotnet restore .\OfflineSmartFileManager.sln
dotnet publish .\src\OfflineSmartFileManager\OfflineSmartFileManager.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The published app will be in:

```text
src\OfflineSmartFileManager\bin\Release\net8.0-windows\win-x64\publish
```

## MSIX

Create a Windows Application Packaging Project in Visual Studio, reference the WPF project, and configure:

- Target platform: `x64`
- Capabilities: none beyond local file access chosen by the user
- Distribution: sideloaded or Microsoft Store

## WiX

Use WiX Toolset v4 for a traditional installer:

```powershell
dotnet tool install --global wix
wix extension add WixToolset.UI.wixext
```

Create a WiX project that installs the published folder under `Program Files\Offline Smart File Manager` and creates Start Menu shortcuts.
