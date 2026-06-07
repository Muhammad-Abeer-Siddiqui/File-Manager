# Offline Smart File Manager & Storage Cleanup Tool

A Windows-only .NET 8 WPF desktop application for finding empty folders, duplicate files, large files, old files, temporary files, and download clutter without cloud services, accounts, telemetry, or internet-dependent runtime features.

The app defaults to **Simulate Cleanup** mode. Simulation performs read-only analysis and never deletes, moves, renames, modifies, or changes permissions on files.

## Features

- Empty folder detection with path and timestamps.
- Duplicate detection using SHA-256 hashing.
- Large file scanner with configurable threshold in code.
- Old file detector based on last access time.
- Downloads analyzer for installers and archives.
- Temporary file detection.
- Protected Windows folder safety guard.
- Explicit final confirmation before deletion.
- Recycle Bin deletion by default.
- Optional permanent delete mode.
- Local SQLite settings and cleanup history schema.
- CSV, TXT, and PDF-placeholder export hooks.

## Project Structure

```text
src/OfflineSmartFileManager
  Data/          SQLite schema and history repository
  Models/        scan result and option models
  Services/      scanner, safety, cleanup, and report export services
  Themes/        dark and light resource dictionaries
  ViewModels/    MVVM commands and main view model
  Views/         WPF main window
database/        standalone SQLite schema
docs/            roadmap and installer notes
```

## Build

This environment does not currently have `dotnet` on PATH. On a Windows machine with the .NET 8 SDK:

```powershell
dotnet restore .\OfflineSmartFileManager.sln
dotnet build .\OfflineSmartFileManager.sln
```

## Offline Runtime Policy

The application does not call web APIs, does not use cloud storage, does not create accounts, and does not collect telemetry. NuGet packages are build-time dependencies; the published desktop app runs locally.
