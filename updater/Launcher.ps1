param([switch]$Install)
$ErrorActionPreference='Stop'
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\NOVA DESK'
$apps=Join-Path $root 'versions'
function Get-Current {
    Get-ChildItem -LiteralPath $apps -Directory | Where-Object {
        $_.Name -match '^\d+\.\d+\.\d+$' -and (Test-Path (Join-Path $_.FullName 'NOVA_DESK.exe'))
    } | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
}
function Install-Version($version,$source,$hash,[switch]$Online) {
    if($version -notmatch '^\d+\.\d+\.\d+$' -or $hash -notmatch '^[a-fA-F0-9]{64}$'){throw 'Invalid release metadata'}
    $dest=Join-Path $apps $version
    if(Test-Path $dest){return}
    $stage=New-Item -ItemType Directory (Join-Path $apps ([guid]::NewGuid()))
    try {
        $exe=Join-Path $stage.FullName 'NOVA_DESK.exe'
        if($Online){$client=New-Object Net.WebClient; try {$client.DownloadFile($source,$exe)} finally {$client.Dispose()}}
        else {Copy-Item -LiteralPath $source -Destination $exe}
        if((Get-FileHash $exe).Hash -ne $hash){throw 'Download verification failed'}
        [IO.Directory]::Move($stage.FullName,$dest)
    } finally {if(Test-Path $stage.FullName){Remove-Item -LiteralPath $stage.FullName -Recurse -Force}}
}
function Update-App($current) {
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    $base='https://github.com/jiwang0011/NOVA-DESK/releases'
    $m=Invoke-RestMethod "$base/latest/download/nova-update.json" -TimeoutSec 8
    if([version]$m.version -gt [version]$current.Name){
        Install-Version $m.version "$base/download/v$($m.version)/NOVA_DESK.exe" $m.sha256 -Online
    }
}
if($MyInvocation.InvocationName -eq '.'){return}
try {
    [IO.Directory]::CreateDirectory($apps) | Out-Null
    if($Install){
        $m=Get-Content (Join-Path $PSScriptRoot 'nova-update.json') -Raw | ConvertFrom-Json
        Install-Version $m.version (Join-Path $PSScriptRoot 'NOVA_DESK.exe') $m.sha256
        Copy-Item $PSCommandPath (Join-Path $root 'Launcher.ps1') -Force
        $ws=New-Object -ComObject WScript.Shell
        $s=$ws.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) 'NOVA DESK.lnk'))
        $s.TargetPath=Join-Path $PSHOME 'powershell.exe'
        $s.Arguments='-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "'+(Join-Path $root 'Launcher.ps1')+'"'
        $s.IconLocation=(Join-Path (Get-Current).FullName 'NOVA_DESK.exe')+',0'
        $s.Save()
    } else {
        $current=Get-Current
        try { Update-App $current } catch { $_.Exception.Message | Set-Content (Join-Path $root 'last-update-error.txt') -ErrorAction SilentlyContinue }
        $current=Get-Current
        Start-Process (Join-Path $current.FullName 'NOVA_DESK.exe') -WorkingDirectory $current.FullName
    }
} catch {Add-Type -AssemblyName System.Windows.Forms; [void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'NOVA DESK');exit 1}
