# Code signing policy

**Status: not signed yet.** Beta 1 installers and executables are currently unsigned. This page describes how signing will work once a certificate is available. It does not mean the project has been approved by any signing provider.

## Plan

An application to the [SignPath Foundation](https://signpath.org) open-source programme was not accepted in December 2026. The Foundation looks for existing public visibility and community adoption, and this project is still new. The project may reapply later or use another signing provider. Until a certificate is issued, releases stay unsigned. This page will be updated before any signed release is published.

## Scope

- `AIQuotaMonitor.exe` and the setup executable are the intended signing targets.
- Only artifacts built from this public repository by GitHub-hosted runners are submitted.
- The signed binary is used to rebuild the installer and the portable archive. The installer is then signed and `SHA256SUMS.txt` is recalculated.
- Third-party components and system libraries are not signed with the project certificate.

## Roles

| Role | Person |
| --- | --- |
| Maintainer, committer, reviewer and release approver | [Vladimir Stanković](https://github.com/vladimirstankovic) |

Multi-factor authentication will be required on GitHub and on the signing service for every account with signing or approval rights. The `main` branch cannot be force-pushed or deleted.

## Privacy

The application does not send data to the signing service. See [PRIVACY.md](PRIVACY.md) for what the monitor reads and stores locally.

## Verification

Until signatures exist, compare downloaded files with `SHA256SUMS.txt` from the same release. A matching hash confirms integrity, not publisher identity. Never run a build whose hash does not match.

## Reporting

Report signing or integrity concerns privately, as described in [SECURITY.md](SECURITY.md).
