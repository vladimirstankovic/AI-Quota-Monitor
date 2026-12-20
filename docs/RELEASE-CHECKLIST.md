# Maintainer release checklist

1. Review the exact commit and Windows run. Inspect the workflow, log output, artifacts, author metadata and all refs before changing visibility. Review repository secrets, external collaborators and write permissions in GitHub settings.
2. Confirm licensing of project assets and third-party marks. Confirm copyright attribution. Arrange a private security reporting channel and test it.
3. Complete live and high-DPI tests in tests/MANUAL.md. Document failures. Check install, upgrade and removal as a standard user.
4. After approval, merge the reviewed changes, set visibility deliberately and create a prerelease for v1.0.0-beta.1 from the reviewed commit. Attach the matching installer, portable archive and SHA256SUMS.txt from one successful build. Use BETA-1.md as release copy, converting relative links to absolute repository URLs.
5. Update README download links once release assets exist. Test anonymous downloads and issue links from a signed-out browser. Never imply signed status until both the executable and installer signatures have been verified.

## SignPath Foundation preparation

Project: AI Quota Monitor. Maintainer: Vladimir Stanković. License: MIT. Platform: Windows x64. Source: https://github.com/vladimirstankovic/ai-quota-monitor. Build: GitHub-hosted Windows runner, .NET Framework C# compiler and Inno Setup. Proposed signing targets: AIQuotaMonitor.exe and the setup executable. Privacy disclosure: PRIVACY.md.

Before applying, review https://signpath.org/terms and document the public release URL, independent review process, identities and roles, multifactor authentication, protected branches and build provenance. Do not claim approval. Sign the application first, rebuild the installer and portable archive using the signed binary, then sign the installer and recalculate checksums.
