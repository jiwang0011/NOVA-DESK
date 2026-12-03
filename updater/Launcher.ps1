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
# NOVA updater protocol 2 compatibility marker
# NOVA updater protocol 6
function Check-UpdateWindow {
    if(!$Prompt){return}
    [Windows.Forms.Application]::DoEvents()
    if($updateState.Cancelled){throw [OperationCanceledException]::new()}
}
function Get-UpdateHash($path) {
    if(!$Prompt){return (Get-FileHash -LiteralPath $path).Hash}
    $digest=[Security.Cryptography.SHA256]::Create()
    $stream=[IO.File]::OpenRead($path)
    try {
        $buffer=New-Object byte[] (1MB)
        while(($count=$stream.Read($buffer,0,$buffer.Length)) -gt 0){
            [void]$digest.TransformBlock($buffer,0,$count,$buffer,0)
            Check-UpdateWindow
        }
        [void]$digest.TransformFinalBlock($buffer,0,0)
        return [BitConverter]::ToString($digest.Hash).Replace('-','')
    } finally {$stream.Dispose();$digest.Dispose()}
}
function Set-DownloadProgress($received,$total,$speed) {
    if(!$Prompt){return}
    if($total -gt 0){
        $bar.Style='Continuous'
        $bar.Value=[Math]::Min(100,[int][Math]::Floor(100.0*$received/$total))
        $remaining=if($speed -gt 0){' · 约 {0:N0} 秒剩余' -f ([Math]::Max(0,$total-$received)/$speed)}else{''}
        $label.Text='{0}% · {1:N1}/{2:N1} MB · {3:N2} MB/s{4}' -f $bar.Value,($received/1MB),($total/1MB),($speed/1MB),$remaining
    } else {
        $label.Text='已下载 {0:N1} MB · {1:N2} MB/s' -f ($received/1MB),($speed/1MB)
    }
    Check-UpdateWindow
}

function Receive-Update($source,$partial,[long]$size) {
    $uri=[uri]$source
    if($uri.IsFile){Copy-Item -LiteralPath $uri.LocalPath -Destination $partial -Force;return}
    $curl=Join-Path ([Environment]::GetFolderPath('System')) 'curl.exe'
    if(!(Test-Path -LiteralPath $curl)){throw 'Windows curl.exe is required for online updates.'}
    $asset=[IO.Path]::GetFileName($uri.AbsolutePath)
    $kind=if($asset -like '*.delta'){'增量包'}elseif($asset -like '*.dll'){'功能模块'}else{'完整程序'}
    $mirror=$null
    if($uri.AbsoluteUri -cmatch '^https://github\.com/jiwang0011/NOVA-DESK/releases/download/v(\d+\.\d+\.\d+)/(NOVA_DESK_from-\d+\.\d+\.\d+\.delta)$'){
        $mirror="https://raw.githubusercontent.com/jiwang0011/NOVA-DESK/v$($Matches[1])/updater/patches/$($Matches[2])"
    }
    for($attempt=1;$attempt -le 3;$attempt++){
        $existing=Get-Item -LiteralPath $partial -ErrorAction SilentlyContinue
        $offset=if($existing){$existing.Length}else{0L}
        if($size -gt 0 -and $offset -eq $size){return}
        if($size -gt 0 -and $offset -gt $size){Remove-Item -LiteralPath $partial; $offset=0L}
        $arguments=@('-q','--fail','--location','--silent','--connect-timeout','12','--speed-limit','1','--speed-time','15','--output',('"{0}"' -f $partial))
        if($offset -gt 0){$arguments+=@('--continue-at','-')}
        $useMirror=$attempt -eq 2 -and $mirror
        $endpoint=if($useMirror){$mirror}else{$uri.AbsoluteUri}
        $route=if($useMirror){'备用线路'}else{'发布服务器'}
        $arguments+=('"{0}"' -f $endpoint)
        $process=Start-Process -FilePath $curl -ArgumentList $arguments -WindowStyle Hidden -PassThru
        $timer=[Diagnostics.Stopwatch]::StartNew()
        try {
            while(!$process.WaitForExit(120)){
                $file=Get-Item -LiteralPath $partial -ErrorAction SilentlyContinue
                $received=if($file){$file.Length}else{$offset}
                if($Prompt -and $received -eq $offset){
                    $bar.Style="Marquee"; $label.Text="正在连接$kind · $route（$attempt/3） · 已等待 $([int]$timer.Elapsed.TotalSeconds) 秒"; Check-UpdateWindow; continue
                }
                Set-DownloadProgress $received $size ([Math]::Max(0,$received-$offset)/[Math]::Max(0.25,$timer.Elapsed.TotalSeconds))
            }
            if($process.ExitCode -eq 0){return}
            $lastCode=$process.ExitCode
            if($process.ExitCode -eq 33 -or $process.ExitCode -eq 36){
                if(Test-Path -LiteralPath $partial){Remove-Item -LiteralPath $partial}
            }
            if($Prompt){$label.Text="连接中断，正在重试（$attempt/3）…"; $window.Refresh()}
        } finally {try {if(!$process.HasExited){$process.Kill();$process.WaitForExit()}} finally {$process.Dispose()}}
    }
    throw "下载$kind 失败（已尝试 3 次，curl 错误 $lastCode）。已保留可续传的数据。"
}
function Expand-UpdateDelta($baseExe,$patchFile,$outputExe,[long]$targetSize) {
    $basis=[IO.File]::OpenRead($baseExe)
    try {
        $patch=[IO.BinaryReader]::new([IO.File]::OpenRead($patchFile))
        try {
            if($patch.ReadInt32() -ne 0x31444F4E -or $patch.ReadInt64() -ne $targetSize){
                throw 'Invalid delta header'
            }
            $output=[IO.File]::Open($outputExe,'CreateNew','Write','None')
            try {
                $buffer=New-Object byte[] (1MB)
                while($output.Position -lt $targetSize){
                    $command=$patch.ReadInt32()
                    $length=[Math]::Abs([long]$command)
                    if(!$length -or $length -gt $targetSize-$output.Position){throw 'Invalid delta length'}
                    $source=$patch.BaseStream
                    if($command -lt 0){
                        $offset=$patch.ReadInt64()
                        if($offset -lt 0 -or $offset -gt $basis.Length-$length){throw 'Invalid delta offset'}
                        $basis.Position=$offset
                        $source=$basis
                    }
                    while($length -gt 0){
                        $read=$source.Read($buffer,0,[int][Math]::Min($length,$buffer.Length))
                        if(!$read){throw 'Truncated delta'}
                        $output.Write($buffer,0,$read)
                        $length-=$read
                        Check-UpdateWindow
                    }
                    Check-UpdateWindow
                }
                if($patch.BaseStream.Position -ne $patch.BaseStream.Length){throw 'Unexpected delta data'}
            } finally {$output.Dispose()}
        } finally {$patch.Dispose()}
    } finally {$basis.Dispose()}
}

function Try-UpdateDelta($entry,$basis,$source,$exe,[long]$targetSize,$targetHash) {
    if(!$entry -or !$basis -or $entry.baseSha256 -notmatch '^[a-fA-F0-9]{64}$' -or
       $entry.sha256 -notmatch '^[a-fA-F0-9]{64}$' -or $targetSize -le 0 -or
       [long]$entry.size -le 0 -or [long]$entry.size -ge $targetSize){return $false}
    $partial=Join-Path $apps "$($entry.sha256).delta.partial"
    try {
        if((Get-UpdateHash $basis) -ne $entry.baseSha256){return $false}
        $transferring=$true
        Receive-Update $source $partial $entry.size
        $transferring=$false
        if((Get-UpdateHash $partial) -ne $entry.sha256){
            Remove-Item -LiteralPath $partial
            throw 'Delta SHA-256 mismatch'
        }
        if($Prompt){$label.Text='正在合成并校验新版…';$window.Refresh()}
        try {
            Expand-UpdateDelta $basis $partial $exe $targetSize
            if((Get-UpdateHash $exe) -ne $targetHash){throw 'Rebuilt executable SHA-256 mismatch'}
        } finally {Remove-Item -LiteralPath $partial -ErrorAction SilentlyContinue}
        return $true
    } catch {
        if($transferring -or ($Prompt -and $updateState.Cancelled)){throw}
        if(Test-Path -LiteralPath $exe){Remove-Item -LiteralPath $exe}
        if($Prompt){$label.Text='增量包无法使用，正在下载完整更新…';$window.Refresh()}
        return $false
    }
}
function Install-Version($version,$source,$hash,[switch]$Online,[long]$Size,$Delta,$BaseExe,$DeltaSource) {
    if($version -notmatch '^\d+\.\d+\.\d+$' -or $hash -notmatch '^[a-fA-F0-9]{64}$'){throw 'Invalid release metadata'}
    $dest=Join-Path $apps $version
    $installed=Join-Path $dest 'NOVA_DESK.exe'
    if((Test-Path $installed) -and (Get-UpdateHash $installed) -eq $hash){return}
    $stage=New-Item -ItemType Directory (Join-Path $apps ([guid]::NewGuid()))
    try {
        $exe=Join-Path $stage.FullName 'NOVA_DESK.exe'
        if($Online -and (Try-UpdateDelta $Delta $BaseExe $DeltaSource $exe $Size $hash)){
            # The reconstructed executable already passed the full release hash.
        } elseif($Online){
            $partial=Join-Path $apps "$version-$hash.partial"
            Receive-Update $source $partial $Size
            if($Prompt){$label.Text='正在校验下载文件…';$window.Refresh()}
            if((Get-UpdateHash $partial) -ne $hash){
                Remove-Item -LiteralPath $partial
                throw '下载文件校验失败，请重新更新。'
            }
            [IO.File]::Move($partial,$exe)
        } else {
            Copy-Item -LiteralPath $source -Destination $exe
            if((Get-UpdateHash $exe) -ne $hash){throw 'Installation verification failed'}
        }
        Check-UpdateWindow
        if(Test-Path $dest){
            if(Test-Path $installed){[IO.File]::Replace($exe,$installed,[NullString]::Value)}
            else{[IO.File]::Move($exe,$installed)}
        }else{
            [IO.Directory]::Move($stage.FullName,$dest)
        }
    } finally {if(Test-Path $stage.FullName){Remove-Item -LiteralPath $stage.FullName -Recurse -Force}}
}
function Sync-ModuleSet($current,$feed) {
    if($feed.hostVersion -cne $current.Name -or $feed.schema -ne 1){return}
    $known=@('Themes','Layout','Downloads','Gallery','Focus','Monitor','Workbench','Taskbar')
    $dir=Join-Path $current.FullName 'modules'
    [IO.Directory]::CreateDirectory($dir)|Out-Null
    try{$guard=[IO.File]::Open((Join-Path $dir 'sync.lock'),'OpenOrCreate','ReadWrite','None')}catch [IO.IOException]{return}
    try{
        $map=[ordered]@{}
        foreach($item in $feed.modules){
            if($item.name -cnotin $known -or $map.Contains($item.name) -or $item.sha256 -cnotmatch '^[A-F0-9]{64}$' -or
                $item.url -cnotmatch '^https://github\.com/jiwang0011/NOVA-DESK/releases/download/[A-Za-z0-9._-]+/[A-Za-z0-9._-]+\.dll$' -or
                $item.size -le 0 -or $item.size -gt 32MB){throw 'Invalid module metadata'}
            $map[$item.name]=$item.sha256
            $file=Join-Path $dir ($item.sha256+'.dll')
            if((Test-Path $file) -and (Get-FileHash $file).Hash -eq $item.sha256){continue}
            $partial=$file+'.partial'
            Receive-Update $item.url $partial $item.size
            if((Get-FileHash $partial).Hash -ne $item.sha256){Remove-Item -LiteralPath $partial;throw 'Module checksum mismatch'}
            Move-Item -LiteralPath $partial -Destination $file -Force
        }
        $json=ConvertTo-Json -InputObject $map -Compress
        $active=Join-Path $dir 'active.json'
        if((Test-Path $active) -and [IO.File]::ReadAllText($active) -ceq $json){return}
        $candidate=Join-Path $dir 'candidate.json'
        [IO.File]::WriteAllText($candidate,$json)
        $report=Join-Path $dir ([guid]::NewGuid().ToString()+'.json')
        $process=Start-Process (Join-Path $current.FullName 'NOVA_DESK.exe') -ArgumentList ('--verify-module-set "'+$report+'"') -WindowStyle Hidden -PassThru
        try {
            if(!$process.WaitForExit(45000)){$process.Kill();throw 'Module validation timed out'}
            if($process.ExitCode -ne 0 -or !(Test-Path $report)){throw 'Module validation failed'}
            if(Test-Path $active){[IO.File]::Replace($candidate,$active,[NullString]::Value)}else{[IO.File]::Move($candidate,$active)}
        } finally {$process.Dispose();if(Test-Path $report){Remove-Item -LiteralPath $report}}
    } finally {$guard.Dispose()}
}
function Update-App($current,$base='https://github.com/jiwang0011/NOVA-DESK/releases',[switch]$Prompt) {
    [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
    $m=Invoke-RestMethod "$base/latest/download/nova-update.json" -TimeoutSec 8
    if($m.version -eq $current.Name -and $base -eq 'https://github.com/jiwang0011/NOVA-DESK/releases'){
        $feed=Invoke-RestMethod "https://raw.githubusercontent.com/jiwang0011/NOVA-DESK/main/updater/modules/$($current.Name).json" -TimeoutSec 15
        $Prompt=$false
        Sync-ModuleSet $current $feed
        return
    }
    if([version]$m.version -gt [version]$current.Name){
        if($Prompt){
            Add-Type -AssemblyName System.Windows.Forms
            $choice=[Windows.Forms.MessageBox]::Show("发现新版本 $($m.version)。现在下载更新吗（下次启动生效）？选择否将打开当前版本。","NOVA DESK 更新",4,32)
            if($choice -ne 'Yes'){return}
            $window=New-Object Windows.Forms.Form
            $window.Text="NOVA DESK · 正在更新"
            $window.Width=515
            $window.Height=145
            $window.ControlBox=$true
            $window.MinimizeBox=$false
            $window.MaximizeBox=$false
            $updateState=@{Cancelled=$false}
            $window.Add_FormClosing({param($sender,$eventArgs)
                $updateState.Cancelled=$true
                $eventArgs.Cancel=$true
                $sender.Hide()
            })
            $window.StartPosition='CenterScreen'
            $label=New-Object Windows.Forms.Label
            $label.AutoSize=$true
            $label.Text="正在检查本机版本，准备更新至 $($m.version)…"
            $label.Left=16
            $label.Top=20
            $window.Controls.Add($label)
            $bar=New-Object Windows.Forms.ProgressBar
            $bar.SetBounds(16,56,464,18)
            $bar.Style='Marquee'
            $window.Controls.Add($bar)
            $window.Show()
            $window.Refresh()
        }
        try {
            try {$lock=[IO.File]::Open((Join-Path $apps 'update.lock'),'OpenOrCreate','ReadWrite','None')}
            catch [IO.IOException] {return}
            try {
                $delta=$m.patches | Where-Object {$_.from -eq $current.Name} | Select-Object -First 1
                $releasePath="$base/download/v$($m.version)"
                $baseExe=if($current.FullName){Join-Path $current.FullName 'NOVA_DESK.exe'}
                Install-Version $m.version "$releasePath/NOVA_DESK.exe" $m.sha256 -Online -Size $m.size -Delta $delta -BaseExe $baseExe -DeltaSource "$releasePath/NOVA_DESK_from-$($current.Name).delta"
            } finally {$lock.Dispose()}
            if($Prompt){[void][Windows.Forms.MessageBox]::Show('更新已下载并校验，下次启动时生效。','NOVA DESK 更新')}
        } catch {
            if($Prompt -and $updateState.Cancelled){return}
            if($Prompt){[void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'NOVA DESK 更新')}
            throw
        } finally {if($Prompt){$window.Dispose()}}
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
        Start-Process (Join-Path $current.FullName 'NOVA_DESK.exe') -WorkingDirectory $current.FullName
        try { Update-App $current -Prompt } catch { $_.Exception.Message | Set-Content (Join-Path $root 'last-update-error.txt') -ErrorAction SilentlyContinue }
    }
} catch {Add-Type -AssemblyName System.Windows.Forms; [void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'NOVA DESK');exit 1}



