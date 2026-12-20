$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true'){throw 'Run only in disposable GitHub runners.'}
$dir=Join-Path $env:LOCALAPPDATA 'Programs\AIQuotaMonitorPreview'
if(Test-Path $dir){throw 'Expected clean runner.'}
$setup=(Get-ChildItem .\dist\*-setup-x64.exe).FullName
function Run-Quiet([string]$file){
 $log=Join-Path $(if($env:RUNNER_TEMP){$env:RUNNER_TEMP}else{$env:TEMP}) 'setup.log'
 $p=Start-Process -FilePath $file -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',"/LOG=$log") -Wait -PassThru
 if($p.ExitCode -ne 0){
  if(Test-Path $log){Get-Content $log | Select-Object -Last 60 | Out-Host}
  throw "Setup failed $($p.ExitCode)"
 }
}
Run-Quiet $setup
foreach($required in "LICENSE","PRIVACY.md","START.txt","clock.ico"){if(!(Test-Path "$dir\$required")){throw "Missing $required"}}
if(!(Test-Path "$dir\AIQuotaMonitor.exe") -or (Test-Path "$dir\portable.flag")){throw 'Incorrect install layout.'}
Run-Quiet $setup
foreach($required in "LICENSE","PRIVACY.md","START.txt","clock.ico"){if(!(Test-Path "$dir\$required")){throw "Missing $required"}}
Run-Quiet "$dir\unins000.exe"
if(Test-Path "$dir\AIQuotaMonitor.exe"){throw 'Removal failed.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead((Get-ChildItem .\dist\*-portable-x64.zip).FullName)
try{
 $expected=@('AIQuotaMonitor.exe','clock.ico','START.txt','LICENSE','PRIVACY.md','portable.flag')
 if(Compare-Object $expected @($archive.Entries.FullName)){throw 'Unexpected portable package contents'}
}finally{$archive.Dispose()}
foreach($line in (Get-Content .\dist\SHA256SUMS.txt)){
 $hash,$file=$line -split '  ',2
 if((Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path .\dist $file)).Hash -ne $hash){throw 'Hash mismatch'}
}
