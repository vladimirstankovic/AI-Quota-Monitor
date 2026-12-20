$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true'){throw 'Run only in disposable GitHub runners.'}
$dir=Join-Path $env:LOCALAPPDATA 'Programs\AIQuotaMonitorPreview'
if(Test-Path $dir){throw 'Expected clean runner.'}
$setup=(Get-ChildItem .\dist\*-setup-x64.exe).FullName
function Run-Quiet([string]$file){
 $p=Start-Process -FilePath $file -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
 if($p.ExitCode -ne 0){throw "Setup failed $($p.ExitCode)"}
}
Run-Quiet $setup
if(!(Test-Path "$dir\AIQuotaMonitor.exe") -or (Test-Path "$dir\portable.flag")){throw 'Incorrect install layout.'}
Run-Quiet $setup
Run-Quiet "$dir\unins000.exe"
if(Test-Path "$dir\AIQuotaMonitor.exe"){throw 'Removal failed.'}
