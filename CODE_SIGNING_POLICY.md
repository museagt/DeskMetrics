# Code Signing Policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Covered Artifacts
- `DeskMetrics.exe` (x64 Windows desktop executable)
- `DeskMetrics-<version>-x64.msi` (Per-User WiX v5 Windows Installer package)

## Build & Release Provenance
- All official release binaries and installers are built exclusively from source in GitHub Actions (`windows-latest` runners) via `.github/workflows/release.yml`.
- Releases are triggered only from tagged commits (`v*.*.*`) or explicit maintainer `workflow_dispatch` runs, accompanied by `SHA256SUMS.txt` and GitHub Build Provenance Attestation (`actions/attest-build-provenance`).

## Team & Access Controls
- Maintainer accounts with commit, tag, release, or signing approval privileges enforce Multi-Factor Authentication (MFA).
- SignPath API tokens (`SIGNPATH_API_TOKEN`) are stored exclusively as encrypted GitHub Actions repository secrets and are never committed to source control.

## Privacy & Local Storage Policy
- **Zero Telemetry**: DeskMetrics does not collect analytics, usage telemetry, crash uploads, or any network-transmitted personal data.
- **Local-Only Operation**: System metrics are sampled locally on the user's machine; preferences are stored locally in `%AppData%\DeskMetrics\config.json`.
