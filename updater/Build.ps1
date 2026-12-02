param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,[Parameter(Mandatory)][string]$Exe)
$ErrorActionPreference='Stop'
$out=Join-Path (Split-Path $PSScriptRoot) "Release\v$Version"
if(Test-Path $out){throw "Output already exists: $out"}
New-Item -ItemType Directory $out | Out-Null
Copy-Item -LiteralPath $Exe -Destination (Join-Path $out 'NOVA_DESK.exe')
Copy-Item "$PSScriptRoot\Launcher.ps1","$PSScriptRoot\Install.cmd","$PSScriptRoot\Test-Update.ps1","$PSScriptRoot\Test-Update.cmd" $out
@{version=$Version;size=(Get-Item (Join-Path $out 'NOVA_DESK.exe')).Length;sha256=(Get-FileHash (Join-Path $out 'NOVA_DESK.exe')).Hash} | ConvertTo-Json | Set-Content (Join-Path $out 'nova-update.json') -Encoding ascii
tar.exe -a -cf "$out\NOVA_DESK_Setup.zip" -C $out Launcher.ps1 Install.cmd Test-Update.ps1 Test-Update.cmd nova-update.json NOVA_DESK.exe
if($LASTEXITCODE){throw 'Packaging failed'}

