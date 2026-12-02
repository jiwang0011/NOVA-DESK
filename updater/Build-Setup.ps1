param(
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$Manifest,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
$exePath=(Resolve-Path -LiteralPath $Exe).Path
$manifestPath=(Resolve-Path -LiteralPath $Manifest).Path
$launcher=Join-Path $PSScriptRoot 'Launcher.ps1'
$icon=(Resolve-Path (Join-Path $PSScriptRoot '../Studio/NovaDesk.ico')).Path
$metadata=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if((Get-FileHash -LiteralPath $exePath).Hash -ne $metadata.sha256){throw 'Manifest hash mismatch'}
$outputPath=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$csc=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$launch=Join-Path ([IO.Path]::GetDirectoryName($outputPath)) ([guid]::NewGuid().ToString()+'.exe')
try {
    & $csc /nologo /target:winexe /platform:x64 /optimize+ /reference:System.Windows.Forms.dll "/win32icon:$icon" "/out:$launch" (Join-Path $PSScriptRoot 'Launch.cs')
    if($LASTEXITCODE){throw 'Launcher compilation failed'}
    & $csc /nologo /target:winexe /platform:x64 /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/win32icon:$icon" "/out:$outputPath" "/resource:$exePath,NOVA_DESK.exe" "/resource:$manifestPath,nova-update.json" "/resource:$launcher,Launcher.ps1" "/resource:$icon,NovaDesk.ico" "/resource:$launch,NovaDeskLaunch.exe" (Join-Path $PSScriptRoot 'Setup.cs')
    if($LASTEXITCODE){throw 'Installer compilation failed'}
    $assembly=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($outputPath))
    foreach($entry in @{ 'NOVA_DESK.exe'=$exePath; 'nova-update.json'=$manifestPath; 'Launcher.ps1'=$launcher; 'NovaDesk.ico'=$icon; 'NovaDeskLaunch.exe'=$launch }.GetEnumerator()){
        $stream=$assembly.GetManifestResourceStream($entry.Key)
        if(!$stream){throw "Missing embedded file: $($entry.Key)"}
        try{
            if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $entry.Value).Hash){throw "Embedded file mismatch: $($entry.Key)"}
        }finally{$stream.Dispose()}
    }
} finally {
    if(Test-Path -LiteralPath $launch){Remove-Item -LiteralPath $launch}
}
