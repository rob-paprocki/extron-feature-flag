# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
