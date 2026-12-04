---
sessionId: session-261203-192028-uqgh
---

# Requirements

### Overview & Goals
Publish `OLEDSaver` as one portable executable per platform that runs without .NET installed. Users copy the file anywhere and run it. Its config and logs are written next to it.

### Scope
**In scope**
- Self-contained single-file publishing for `win-x64`, `linux-x64` and `osx-arm64`.
- Publish profiles, so you can publish from Rider or with a single `dotnet publish` command for each platform.
- Moving the logs from LocalAppData to a `logs` folder next to the executable. The config is already stored there.
- A short "Publishing" section in `README.md`.

**Out of scope**
- Trimming and Native AOT. Both conflict with the reflection in `ViewLocator` and `System.Text.Json`.
- A macOS `.app` bundle, notarization, code-signing certificates, and installers.
- CI pipelines.

### Functional Requirements
- `dotnet publish OLEDSaver/OLEDSaver.csproj -p:PublishProfile=<rid>` produces one executable for that platform in `OLEDSaver/bin/publish/<rid>/`: `OLEDSaver.exe` on Windows and `OLEDSaver` on Linux and macOS. The folder contains no loose `.dll`, `.so`, `.dylib` or `.pdb` files.
- The executable starts on a machine without the .NET runtime.
- Release builds produce no PDB files, so the output stays a single file. Stack traces still include line numbers because the symbols are embedded.
- `OLEDSaverConfig.json` and `logs/oledsaver-YYYYMMDD.log` are created in the executable's folder.
- If that folder isn't writable (for example under `Program Files`), logging falls back to LocalAppData instead of failing. The log records which location is used.
- Debug builds and `dotnet run` keep working as they do today.

# Technical Design

### Current Implementation
- `OLEDSaver/OLEDSaver.csproj` is a plain `WinExe` for `net10.0` with no publish settings. It references Avalonia 12.2.1, which bundles native SkiaSharp and HarfBuzz libraries (plus `libAvaloniaNative` on macOS), as well as Serilog and CommunityToolkit.Mvvm.
- `MainViewModel` already builds the config path from `AppContext.BaseDirectory`. In a single-file app that resolves to the executable's folder, so the config needs no change.
- `Program.ConfigureLogging()` writes logs to `LocalApplicationData/OLEDSaver/logs`.
- Nothing uses `Assembly.Location`, which is empty in single-file apps. The version is read with `GetName().Version`, which still works.

### Key Decisions
- **Self-contained single file:** set `PublishSingleFile`, `SelfContained`, `IncludeNativeLibrariesForSelfExtract` and `EnableCompressionInSingleFile`. Native libraries are packed into the executable and extracted to a temp cache on first run, which keeps the output to one file.
- **No trimming:** `ViewLocator` uses `Type.GetType`/`Activator`, and `ConfigSettingsProvider` uses reflection-based `System.Text.Json`. Trimming would need those rewritten. Compression keeps the file around 40–60 MB without them.
- **Shared settings in the csproj, platform in profiles:** the shared publish properties go in a `PropertyGroup` in `OLEDSaver.csproj`. Each platform gets a small `Properties/PublishProfiles/<rid>.pubxml` with its `RuntimeIdentifier` and output folder. Rider shows these profiles in its Publish menu.
- **Embedded symbols in Release:** use `DebugType=embedded` so no `.pdb` files sit next to the executable.
- **Invariant globalization:** set `InvariantGlobalization=true`, so the Linux build doesn't need `libicu` on the target machine. The app has no culture-specific UI.
- **Logs next to the executable, with a fallback:** `ConfigureLogging()` uses `AppContext.BaseDirectory/logs` when that folder can be created and written to (checked with a test write). Otherwise it falls back to the current LocalAppData path.

### Proposed Changes
- **`OLEDSaver/OLEDSaver.csproj`:** add the shared publish properties. Set `DebugType=embedded` only when `'$(Configuration)' == 'Release'`. Debug builds and `dotnet run` are unaffected, because the single-file settings only apply at publish.
- **Publish profiles:** add three profiles that set `Configuration=Release`, `RuntimeIdentifier`, `SelfContained=true`, `PublishSingleFile=true` and `PublishDir=bin/publish/<rid>/`.
- **`OLEDSaver/Program.cs`:**
  - In `ConfigureLogging()`, pick the log folder with a new helper, `ResolveLogDirectory()`. It tries `Path.Combine(AppContext.BaseDirectory, "logs")`, creates it, and does a test write. On `IOException` or `UnauthorizedAccessException` it falls back to the LocalAppData folder.
  - Log the chosen folder and whether the fallback was used.
- **`README.md`:** add a "Publishing" section with:
  - The three publish commands.
  - Where the output goes.
  - That the config and logs are created next to the executable.
  - macOS notes: run `chmod +x` and clear quarantine with `xattr -d com.apple.quarantine OLEDSaver`.

### Data Models / Contracts
```xml
<!-- OLEDSaver.csproj: shared settings -->
<PropertyGroup>
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
  <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
  <InvariantGlobalization>true</InvariantGlobalization>
  <PublishTrimmed>false</PublishTrimmed>
</PropertyGroup>
<PropertyGroup Condition="'$(Configuration)' == 'Release'">
  <DebugType>embedded</DebugType>
</PropertyGroup>
```
```xml
<!-- Properties/PublishProfiles/win-x64.pubxml (linux-x64 and osx-arm64 are the same apart from the RID) -->
<Project>
  <PropertyGroup>
    <Configuration>Release</Configuration>
    <RuntimeIdentifier>win-x64</RuntimeIdentifier>
    <SelfContained>true</SelfContained>
    <PublishSingleFile>true</PublishSingleFile>
    <PublishDir>bin/publish/win-x64/</PublishDir>
  </PropertyGroup>
</Project>
```
```csharp
// Program.cs
private static (string Directory, bool IsFallback) ResolveLogDirectory();
```

### File Structure
- Modified: `OLEDSaver/OLEDSaver.csproj`, `OLEDSaver/Program.cs`, `README.md`.
- Added: `OLEDSaver/Properties/PublishProfiles/win-x64.pubxml`, `linux-x64.pubxml`, `osx-arm64.pubxml`.

### Risks
- **macOS:** a bare executable built on Linux is unsigned apart from the SDK's ad-hoc apphost signing. Gatekeeper may block it, and it has no Dock icon or `.app` metadata. The README covers the workaround, and a proper bundle is out of scope.
- **Native library extraction:** on first run the bundled native libraries are extracted to a temp cache (`%TEMP%/.net` or `~/.net`). A locked-down machine that blocks writes there would need `DOTNET_BUNDLE_EXTRACT_BASE_DIR` set. This goes in the README.
- **Read-only install folder:** the config save already fails gracefully and is logged, and logs fall back to LocalAppData.
- **Cross-publishing:** building win-x64 and osx-arm64 from Linux downloads runtime packs on the first publish, so it needs network access.

# Testing

### Validation Approach
- Run `dotnet build OLEDSaver/OLEDSaver.csproj` (Debug) to confirm that normal builds are unchanged.
- Run `dotnet publish OLEDSaver/OLEDSaver.csproj -p:PublishProfile=<rid>` for each of the three platforms, then list each output folder.
- Lint `Program.cs` in Rider.
- Launching the published executables is left to the user (you declined app launches earlier). The Windows and macOS binaries can only be run on those platforms.

### Key Scenarios
- Each `bin/publish/<rid>/` contains exactly one executable and no `.dll`, `.so`, `.dylib` or `.pdb` files.
- The Linux binary is marked executable, and `file` reports it as an ELF x86-64 binary. The macOS binary is Mach-O arm64, and the Windows binary is PE32+.
- For the user: run the executable from a fresh folder. `OLEDSaverConfig.json` (after Save) and `logs/` should appear beside it, and the log should show the log folder and `IsFallback=False`.

### Edge Cases
- Running from a read-only folder: the log should record the fallback to LocalAppData, and the app should still start.
- Debug builds and `dotnet run` still write `logs/` under `bin/Debug/net10.0/`. That is expected, because it's the folder the app runs from.

# Delivery Steps

### ✓ Step 1: Configure self-contained single-file publishing with per-platform profiles
Running `dotnet publish -p:PublishProfile=<rid>` produces a single portable executable for win-x64, linux-x64 and osx-arm64.
- Add the shared publish `PropertyGroup` to `OLEDSaver.csproj`: single file, self-contained, native libraries packed in, compression, invariant globalization, and no trimming.
- Add the Release-only `DebugType=embedded` group.
- Add `Properties/PublishProfiles/win-x64.pubxml`, `linux-x64.pubxml` and `osx-arm64.pubxml`, each publishing to `bin/publish/<rid>/`.
- Run the Debug build to confirm nothing changed.
- Publish all three platforms and confirm each output folder contains only the executable.

###   Step 2: Write logs next to the executable with a LocalAppData fallback
The published executable creates `logs/` in its own folder, and falls back to LocalAppData when that folder is read-only.
- Add `ResolveLogDirectory()` to `Program.cs`. It tries `AppContext.BaseDirectory/logs` with a test write and returns the LocalAppData path on `IOException` or `UnauthorizedAccessException`.
- Use it in `ConfigureLogging()`, and log the chosen folder and whether the fallback was used.
- Rebuild, republish linux-x64, and lint `Program.cs`.

###   Step 3: Document publishing in README
`README.md` explains how to build and distribute the portable executables.
- Add a "Publishing" section with the three commands and the output folders.
- Note that the config and logs live next to the executable, and when logging falls back to LocalAppData.
- Add platform notes: `chmod +x` on Linux and macOS, clearing macOS quarantine, and `DOTNET_BUNDLE_EXTRACT_BASE_DIR` for locked-down temp folders.