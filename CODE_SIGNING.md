# Code signing policy

**Status: not signed yet.** Beta 1 installers and executables are currently unsigned. This page describes how signing will work once a certificate is available. It does not mean the project has been approved by any signing provider.

## Plan

The project intends to apply to the [SignPath Foundation](https://signpath.org) open-source programme. If approved, Windows release artifacts will carry this attribution:

> Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

With a SignPath Foundation certificate, SignPath Foundation appears as the publisher of the signed files.

## Scope

- `AIQuotaMonitor.exe` and the setup executable are the intended signing targets.
- Only artifacts built from this public repository by GitHub-hosted runners are submitted.
- The signed binary is used to rebuild the installer and the portable archive. The installer is then signed and `SHA256SUMS.txt` is recalculated.
- Third-party components and system libraries are not signed with the project certificate.

## Roles

| Role | Person |
| --- | --- |
| Maintainer, committer, reviewer and release approver | [Vladimir Stanković](https://github.com/vladimirstankovic) |

Multi-factor authentication is required on GitHub and on SignPath for every account with signing or approval rights. The `main` branch cannot be force-pushed or deleted.

## Privacy

The application does not send data to the signing service. See [PRIVACY.md](PRIVACY.md) for what the monitor reads and stores locally.

## Verification

Until signatures exist, compare downloaded files with `SHA256SUMS.txt` from the same release. A matching hash confirms integrity, not publisher identity. Never run a build whose hash does not match.

## Reporting

Report signing or integrity concerns privately, as described in [SECURITY.md](SECURITY.md).
