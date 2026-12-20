# Contributing

Keep changes focused. Use a branch and open a pull request with the problem, approach and Windows test results. Include an offline regression test for changed behavior. Use only synthetic readings in screenshots and fixtures. Check both English and Serbian in full and mini modes.

Build with Windows PowerShell 5.1 and .NET Framework 4.8 using Test-Portable.cmd. The installer build additionally needs Inno Setup 6. See [manual tests](tests/MANUAL.md).

Do not commit credentials, logs, real quota data, generated installers or personal paths. Never request a user’s authentication files. See [security reporting](SECURITY.md). Contributions must be compatible with the project's [MIT license](LICENSE).
