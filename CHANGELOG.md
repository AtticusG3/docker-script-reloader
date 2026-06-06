# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.2.0] - 2026-06-06

### Added

- `tests/ScriptReloader.Core.Tests`: xUnit coverage for shell quoting, connection validation, docker JSON parsing, and list-result warnings.

### Changed

- Internal refactor: shared JSON options, consolidated Docker lifecycle commands, unified UI async operation runner.
- MainWindow split into partial classes; lifecycle action metadata and confirm-message helpers extracted.
- Container list warnings formatted via `ContainerListResult.FormatWarnings()` and appended consistently to status text.
- Session save uses the same port validation rules as connect; invalid port on close skips overwriting the remembered session.
- Restart all running now lists container IDs with `docker ps -q` and reuses the same quoted batch restart path as multi-select restart.
- Connect form: invalid port text is rejected instead of silently coerced to 22; configured password fallback is shown in the status bar when used.
- Remembered session file is written atomically (temp file then replace).
- Container list omits rows without a usable id/name; status bar warns when parse lines fail or rows are skipped.

### Fixed

- Corrupt or undecryptable remembered SSH session files now show a status message instead of silently falling back to defaults.

## [1.1.0] - 2026-03-20

### Added

- **Restart all running**: confirms, then runs `docker restart $(docker ps -q)` on the remote host (via `sh` so there is no error when no containers are running).
- Multi-select in the container grid (Ctrl/click, Shift/click). **Restart selected** runs a single remote `docker restart --time 10` with all selected container IDs/names as separate quoted arguments (one command, not one SSH exec per row).
- **Stop selected** and **Start selected** run one remote `docker stop --time 10` or `docker start` with all selected IDs/names as separate quoted arguments (same batching model as restart).

### Changed

- When a remembered SSH session exists on disk, the app connects automatically on launch (if host, user, and password are available).

## [1.0.2] - 2026-03-20

### Added

- Single self-contained **win-x64** portable publish (`portable-win-x64` profile): one `ScriptReloader.exe`, compression, no PDB; default config embedded; optional side-by-side `appsettings.json` overrides.

### Fixed

- Embedded `appsettings.json` stream lifetime during startup configuration build.

## [1.0.1] - 2026-03-19

### Fixed

- README and release links for portable binary downloads.

## [1.0.0] - 2026-03-19

### Added

- Initial WPF release: SSH password auth, `docker ps` grid, stop/start/restart selected containers.
- Remember connection (DPAPI-protected password in `%LocalAppData%`).
- Configuration via `appsettings.json`, user secrets, and environment variables.
