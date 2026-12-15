# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.4.0] - 2026-12-15

**Upgrading:** re-run the Feature Flag Manager and click Apply, which swaps in this build. If you copied the DLL in by hand, drop in the new one the same way. After this, GC Pro no longer offers Export to JSON.

### Changed

- One more flag stays off by default: `gcp-allow-json-export`. With it on, GC Pro shows an Export to JSON command, and that export always runs a project-repair pass. The repair reconciles embedded drivers on a worker thread while touching a UI component that only works on the main thread, so GC Pro throws "The calling thread must be STA" and the export crashes. The bug is in GC Pro itself; keeping the flag off keeps the command hidden so you can't reach it. The four flags from 1.3.0 stay off as well, and the Feature Flag Control menu still shows. To turn one back on, edit the default-off set in `src/AllEnabledUserFeatures.cs` and rebuild.

## [1.3.0] - 2026-12-06

**Upgrading:** re-run the Feature Flag Manager and click Apply. It swaps the earlier all-on DLL for this one, which switches four flags off. If you copied the DLL in by hand, drop in the new build the same way.

### Changed

- The drop-in no longer turns on every flag. Four stay off by default. Two are what crashes or disconnects devices: `ignore-firmware-capability-check` (the app stops checking whether a device's firmware supports a feature before using it) and `tb-allow-unknown-devices` (Toolbelt sends commands to devices it doesn't recognize). `bypass-hardware-verification` skips the build-and-upload hardware check, and `allow-internal-metrics` is internal telemetry. Everything else stays on, and the Feature Flag Control menu still shows. To turn one back on, edit the default-off set in `src/AllEnabledUserFeatures.cs` and rebuild.

## [1.2.0] - 2026-12-06

**Upgrading:** nothing to do. This release adds the optional Feature Flag Manager, and the DLLs are unchanged.

### Added

- `tools/FeatureFlagManager`: a small Windows app that turns the Feature Flag Control menu on or off per app from checkboxes, in place of copying DLLs by hand. It writes the DLL under the exact name the app loads and with no Mark-of-the-Web, so a copy that failed to load after a browser download is fixed in one click, and it puts the file back after an Extron update clears the install folder. It prompts for admin. GlobalScripter isn't covered yet; it needs the native shim.

## [1.1.0] - 2026-12-02
**Upgrading:** on GCP or Toolbelt, swap in the new `Extron.Features.Factory.dll` for each; the old one stopped loading once those apps updated. GUI Designer is untouched, so leave its DLL alone.

### Changed

- Rebuilt the GCP and Toolbelt DLLs against `Extron.Features.Contracts` 5.20.0.0, which both apps now ship (GCP 3.35, Toolbelt 2.36). MEF matches the import by exact assembly version, so the 5.4.0.0 DLLs no longer composed on the updated apps and the Feature Flag Control menu went missing. GUI Designer still ships 5.4.0.0 and keeps its existing DLL.
- Nothing changed in the flags themselves. The 5.20.0.0 interface and the full flag list match 5.4.0.0 exactly, so the source in `src/` is untouched; only the compiled assembly version moved.
- `scripts/build.sh` now builds with `DebugType=none`, so the DLL no longer carries a PDB build path (on Windows that path held a user name). It also hands native paths to MSBuild when run under Git Bash, so a build works there instead of silently producing nothing. Rebuilt the GUI Designer DLL the same clean way; it stays on 5.4.0.0 with no functional change.

## [1.0.0] - 2026-11-15
**Upgrading:** nothing to do.

### Added

- First release: prebuilt `Extron.Features.Factory.dll` for GCP, GUI Designer and Toolbelt (Contracts 5.4.0.0), the C# source in `src/`, install and build scripts, and a disclaimer.
- Each release gets a GitHub release page listing the three DLLs and their SHA-256 sums.

[Unreleased]: https://github.com/rob-paprocki/extron-feature-flag/commits/main
