# AGENTS.md

Windows-only .NET Framework 4.8 WinForms/CLI tool for VideoJet printer configuration archives. UI and docs are in Russian; keep user-facing strings in Russian.

## Build and verification

- No test project exists. Verify changes by building and, when relevant, exercising the Service CLI/HTTP API against a sample archive.
- Build: `dotnet build .\VideoJetPrinterTechnician.sln -c Release`
- CI (`.github\workflows\ci.yml`) runs the same Release build on `windows-latest` plus a Service CLI smoke check.
- Outputs: `src\VideoJetPrinterTechnician.App\bin\Release\net48\VideoJetPrinterTechnician.exe` and `src\VideoJetPrinterTechnician.Service\bin\Release\net48\VideoJetPrinterTechnician.Service.exe`
- All projects target `net48`; App, Protocol, ServiceHost, Service are `x86`/`Prefer32Bit` because `ZBC2.dll` is 32-bit. Do not switch to x64/AnyCPU.
- `vendor\ZBC2.dll` is proprietary and gitignored. Build succeeds without it; network backup/write fail at runtime unless the DLL is present (fetched via `.\tools\fetch-vendor.ps1`, or loaded from `C:\Program Files (x86)\CLARICOM\CLARiTYConfig\ZBC2.dll`). Archive, compare, export, and USB features work without it.
- Do not commit `ZBC2.dll` or anything under `dist/`.

## Architecture

- `Core`: parameter model/parser/writer, comparison, export, archive storage, settings, state catalog. No WinForms dependency.
- `Protocol`: talks to printers via `ZBC2.dll` loaded dynamically through `lib\ZBC2.Interop.dll`. ZBC2 is an STA COM component: calls must run on an STA thread. `Zbc2NativeClient` marshals and pumps `Application.DoEvents`; `ServiceHost` uses `StaTaskRunner` for that reason. Preserve this when adding network paths.
- `ServiceHost`: hand-rolled `TcpListener` HTTP API (`/health`, `/backup`, `/write`, `/list`, `/restore-usb`), optional `X-Api-Key`/`?key=`, bind `localhost` (default) or `any`. Used both by App's embedded server and the Service CLI `serve`.
- `App`: WinForms UI. `Program.Main()` takes no args; options like `--minimized` are read with `Environment.GetCommandLineArgs()` in `MainForm`.
- `Service`: CLI with subcommands `check`, `backup`, `write`, `import`, `list`, `restore-usb`, `compare`, `export`, `serve`. `write` performs a safety backup first unless `--no-backup`.

## Data and generated files

- Archives are single **extensionless files** containing UTF-16LE XML with root `<Params>` (e.g. `...\Line1`, not `...\Line1\`). Default folder: `%USERPROFILE%\Documents\VideoJet Printer Technician Archives`; legacy `CLARiTYConfig Archives` files are auto-migrated.
- Settings live in `%APPDATA%\VideoJetPrinterTechnician\settings.xml` (falls back to legacy `%APPDATA%\ClarityConfig\settings.xml`).
- `assets\state-types.xml` is embedded into `Core` and powers human-readable state names. Regenerate only with `.\tools\extract-state-types.ps1` (needs installed CLARiTYConfig `en.lang.xml`), then rebuild.
- Protocol/wire notes are in `docs\PROTOCOL.md`; read it before touching ZBC2 framing or XML requests.
