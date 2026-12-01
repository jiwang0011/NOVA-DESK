param([switch]$Install)
$ErrorActionPreference='Stop'
$root=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\NOVA DESK'
if($Install -and $env:NOVA_DESK_SETUP_PATH){
    $root=[IO.Path]::GetFullPath($env:NOVA_DESK_SETUP_PATH)
} elseif(!$Install -and $PSScriptRoot) {
    $root=$PSScriptRoot
}
$apps=Join-Path $root 'versions'
function Get-Current {
    Get-ChildItem -LiteralPath $apps -Directory | Where-Object {
        $_.Name -match '^\d+\.\d+\.\d+$' -and (Test-Path (Join-Path $_.FullName 'NOVA_DESK.exe'))
    } | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
}
function Install-Version($version,$source,$hash,[switch]$Online) {
    if($version -notmatch '^\d+\.\d+\.\d+$' -or $hash -notmatch '^[a-fA-F0-9]{64}$'){throw 'Invalid release metadata'}
    $dest=Join-Path $apps $version
    $installed=Join-Path $dest 'NOVA_DESK.exe'
    if((Test-Path $installed) -and (Get-FileHash -LiteralPath $installed).Hash -eq $hash){return}
    $stage=New-Item -ItemType Directory (Join-Path $apps ([guid]::NewGuid()))
    try {
        $exe=Join-Path $stage.FullName 'NOVA_DESK.exe'
        if($Online){$client=New-Object Net.WebClient; try {$task=$client.DownloadFileTaskAsync([uri]$source,$exe); while(!$task.IsCompleted){if($Prompt){[Windows.Forms.Application]::DoEvents()}; Start-Sleep -Milliseconds 100}; $task.GetAwaiter().GetResult()} finally {$client.Dispose()}}
        else {Copy-Item -LiteralPath $source -Destination $exe}
        if((Get-FileHash $exe).Hash -ne $hash){throw 'Download verification failed'}
        if(Test-Path $dest){
            if(Test-Path $installed){[IO.File]::Replace($exe,$installed,[NullString]::Value)}
            else{[IO.File]::Move($exe,$installed)}
        }else{
            [IO.Directory]::Move($stage.FullName,$dest)
        }
    } finally {if(Test-Path $stage.FullName){Remove-Item -LiteralPath $stage.FullName -Recurse -Force}}
}
function Update-App($current,$base='https://github.com/jiwang0011/NOVA-DESK/releases',[switch]$Prompt) {
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    $m=Invoke-RestMethod "$base/latest/download/nova-update.json" -TimeoutSec 8
    if([version]$m.version -gt [version]$current.Name){
        if($Prompt){
            Add-Type -AssemblyName System.Windows.Forms
            $choice=[Windows.Forms.MessageBox]::Show("发现新版本 $($m.version)。现在更新并打开吗？选择否将打开当前版本。","NOVA DESK 更新",4,32)
            if($choice -ne 'Yes'){return}
            $window=New-Object Windows.Forms.Form
            $window.Text="NOVA DESK · 正在更新"
            $window.Width=380
            $window.Height=115
            $window.ControlBox=$false
            $window.StartPosition='CenterScreen'
            $label=New-Object Windows.Forms.Label
            $label.AutoSize=$true
            $label.Text="正在下载并校验 $($m.version)，完成后自动打开…"
            $label.Left=16
            $label.Top=20
            $window.Controls.Add($label)
            $window.Show()
            $window.Refresh()
        }
        try { Install-Version $m.version "$base/download/v$($m.version)/NOVA_DESK.exe" $m.sha256 -Online } finally {if($Prompt){$window.Dispose()}}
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
        $icon=Join-Path $root 'NovaDesk.ico'
        $packagedIcon=Join-Path $PSScriptRoot 'NovaDesk.ico'
        if(Test-Path -LiteralPath $packagedIcon){
            Copy-Item -LiteralPath $packagedIcon -Destination $icon -Force
        }
        if(!(Test-Path -LiteralPath $icon)){
            $icon=Join-Path (Get-Current).FullName 'NOVA_DESK.exe'
        }
        $arguments='-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "'+(Join-Path $root 'Launcher.ps1')+'"'
        $target=Join-Path $PSHOME 'powershell.exe'
        $shortcutArguments=$arguments
        $packagedLaunch=Join-Path $PSScriptRoot 'NovaDeskLaunch.exe'
        $installedLaunch=Join-Path $root 'NovaDeskLaunch.exe'
        if(Test-Path -LiteralPath $packagedLaunch){
            Copy-Item -LiteralPath $packagedLaunch -Destination $installedLaunch -Force
        }
        if(Test-Path -LiteralPath $installedLaunch){
            $target=$installedLaunch
            $shortcutArguments=''
        }
        $start=Join-Path ([Environment]::GetFolderPath('Programs')) 'NOVA DESK.lnk'
        $desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'NOVA DESK.lnk'
        $shortcuts=@($start)
        if($env:NOVA_DESK_SETUP_DESKTOP -eq '1'){
            $shortcuts+=$desktop
        } elseif($env:NOVA_DESK_SETUP_DESKTOP -eq '0' -and (Test-Path -LiteralPath $desktop)){
            $existing=$ws.CreateShortcut($desktop)
            if($existing.TargetPath -eq $installedLaunch -or $existing.Arguments -eq $arguments){
                Remove-Item -LiteralPath $desktop
            }
        }
        foreach($path in $shortcuts){
            $s=$ws.CreateShortcut($path)
            $s.TargetPath=$target
            $s.Arguments=$shortcutArguments
            $s.WorkingDirectory=$root
            $s.IconLocation=$icon+',0'
            $s.Save()
        }
    } else {
        $current=Get-Current
        try { Update-App $current -Prompt } catch { $_.Exception.Message | Set-Content (Join-Path $root 'last-update-error.txt') -ErrorAction SilentlyContinue }
        $current=Get-Current
        Start-Process (Join-Path $current.FullName 'NOVA_DESK.exe') -WorkingDirectory $current.FullName
    }
} catch {Add-Type -AssemblyName System.Windows.Forms; [void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'NOVA DESK');exit 1}


