# Implementation Roadmap

1. Foundation
   - .NET 8 WPF desktop app for Windows.
   - MVVM layout with scanner, cleanup, safety, export, and persistence services.
   - Local SQLite database in `%LOCALAPPDATA%\OfflineSmartFileManager`.

2. Safety-first scanning
   - Default launch state is Simulate Cleanup.
   - Scanner only reads metadata and file streams for SHA-256 hashing.
   - Protected system folders are skipped.
   - User exclusions cover paths and extensions.

3. Review workflow
   - Results are grouped by category with checkbox selection.
   - Cleanup requires an explicit final confirmation dialog.
   - Default deletion sends items to Recycle Bin.
   - Permanent delete is optional and visible.

4. Production hardening
   - Add folder picker dialogs and persisted scan presets.
   - Add category tabs and duplicate-group keep rules.
   - Add full PDF generation package or XPS printing workflow.
   - Add integration tests with a temporary fixture tree.
   - Add MSIX or WiX installer pipeline.
