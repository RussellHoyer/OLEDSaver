# OLEDSaver
Just a quick tool to help preserve OLED screens from burn in if you're not actively using one in a multi monitor setup.

## Publishing

The self-contained publish profiles produce a single executable for each platform. Run the desired command from the repository root; the .NET 10 SDK is required to publish, but the .NET runtime is not required on machines running the published app.

```bash
dotnet publish OLEDSaver/OLEDSaver.csproj -p:PublishProfile=win-x64
dotnet publish OLEDSaver/OLEDSaver.csproj -p:PublishProfile=linux-x64
dotnet publish OLEDSaver/OLEDSaver.csproj -p:PublishProfile=osx-arm64
```

The executables are written to `OLEDSaver/bin/publish/<rid>/`: `OLEDSaver.exe` for Windows and `OLEDSaver` for Linux and macOS. Each folder contains only the executable.

The configuration file and `logs/` directory are created next to the executable. If the executable's folder isn't writable, logs fall back to the platform's LocalAppData location under `OLEDSaver/logs`; configuration changes may not be saved in a read-only folder.

On Linux and macOS, make the executable runnable if needed:

```bash
chmod +x OLEDSaver
```

On macOS, downloaded unsigned binaries may be blocked by Gatekeeper. To clear the quarantine attribute, run this from the directory containing the executable:

```bash
xattr -d com.apple.quarantine OLEDSaver
```

The app extracts bundled native libraries to the .NET bundle cache on first launch (normally under `%TEMP%/.net` on Windows or `~/.net` on Linux and macOS). If that location is not writable, set `DOTNET_BUNDLE_EXTRACT_BASE_DIR` to a writable directory before launching the app.

## Installation

The package is compiled into a single executable for convenience and portability, so the only installation step is to extract the EXE to wherever you keep portable applications and just run it.

## Issues and Feedback

If you run into any problems or have any feedback on features you'd like to see, feel free to open an issue.
