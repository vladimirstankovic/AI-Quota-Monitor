param([switch]$Installer,[switch]$Run)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if(!$root){$root=(Get-Location).Path}
Set-Location -LiteralPath $root
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $fx 'csc.exe'
if(!(Test-Path $csc)){throw 'Windows x64 and .NET Framework 4.8 required.'}
$dist=Join-Path $root 'dist'
$work=Join-Path $root ('build\'+[guid]::NewGuid().ToString())
New-Item -ItemType Directory -Force -Path $dist,$work | Out-Null
$exe=Join-Path $work 'AIQuotaMonitor.exe'
$refs=@('System.Windows.Forms','System.Drawing','System.Web.Extensions','System.Core') | ForEach-Object {"/reference:$_.dll"}
foreach($n in 'UIAutomationClient','UIAutomationTypes','WindowsBase','PresentationCore','PresentationFramework','WindowsFormsIntegration'){
 $refs+="/reference:$fx\WPF\$n.dll"
}
try{
 & $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:src\app.manifest /win32icon:src\clock.ico @refs "/out:$exe" src\Monitor.cs src\Design.cs src\Dashboard.cs src\Ui.cs src\QuotaHistory.cs src\SettingsMenu.cs /resource:src\Theme.xaml,Theme.xaml /reference:System.Xaml.dll src\Usage.cs src\Preferences.cs tests\ProviderTests.cs tests\LayoutTests.cs src\Dpi.cs src\Stability.cs src\Gemini.cs src\GeminiPanel.cs src\Language.cs src\Options.cs /reference:Microsoft.CSharp.dll
 if($LASTEXITCODE){throw 'C# compilation failed.'}
 Copy-Item src\clock.ico,docs\START.txt,LICENSE,PRIVACY.md -Destination $work
 $check=Start-Process $exe -ArgumentList '--test' -WorkingDirectory $work -PassThru
 if(!$check.WaitForExit(45000)){$check.Kill();throw 'Self-test timed out.'}
 if($check.ExitCode -ne 0){
  if(Test-Path "$work\test-error.txt"){Get-Content "$work\test-error.txt" | Out-Host}
  throw 'Self-test failed.'
 }
 Write-Host 'Self-tests passed.'
 $previewFolder=Join-Path $root 'build\previews'
 New-Item -ItemType Directory -Force -Path $previewFolder | Out-Null
 Copy-Item "$work\TestData\previews\*.png" -Destination $previewFolder -Force
 $name='AI-Quota-Monitor-1.0.0-beta.3-wpf.2'
 $portable=Join-Path $root 'build\portable'
 New-Item -ItemType Directory -Path $portable -Force | Out-Null
 $files=@('AIQuotaMonitor.exe','clock.ico','START.txt','LICENSE','PRIVACY.md')
 foreach($item in $files){Copy-Item -LiteralPath "$work\$item" -Destination $portable -Force}
 [IO.File]::WriteAllText("$portable\portable.flag",'1')
 $pack=@(($files+'portable.flag') | ForEach-Object {Join-Path $portable $_})
 $zip=Join-Path $dist "$name-portable-x64.zip"
 Compress-Archive -LiteralPath $pack -DestinationPath $zip -Force
 $artifacts=@($zip)
 if($Installer){
  $compiler=Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
  if(!$compiler){$compiler="${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"}
  if(!(Test-Path $compiler)){throw 'Install Inno Setup 6 or put ISCC.exe on PATH.'}
  & $compiler /Qp installer\monitor.iss
  if($LASTEXITCODE){throw 'Inno Setup failed.'}
  $artifacts+=Join-Path $dist "$name-setup-x64.exe"
 }
 $lines=foreach($f in $artifacts){(Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+(Split-Path $f -Leaf)}
 Set-Content -LiteralPath "$dist\SHA256SUMS.txt" -Value $lines -Encoding ASCII
 Write-Host "Packages in $dist"
 if($Run){Start-Process "$portable\AIQuotaMonitor.exe" -WorkingDirectory $portable}
}finally{Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue}
