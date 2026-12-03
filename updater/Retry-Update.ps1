param([string]$InstallRoot)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
try{
    if(!$InstallRoot){
        $shell=New-Object -ComObject WScript.Shell
        foreach($folder in @([Environment]::GetFolderPath('DesktopDirectory'),[Environment]::GetFolderPath('Programs'))){
            $link=Join-Path $folder 'NOVA DESK.lnk'
            if(Test-Path $link){
                $target=$shell.CreateShortcut($link).TargetPath
                if([IO.Path]::GetFileName($target) -ieq 'NovaDeskLaunch.exe'){$InstallRoot=Split-Path $target;break}
            }
        }
        if(!$InstallRoot){$InstallRoot=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs/NOVA DESK'}
    }
    . "$PSScriptRoot/Launcher.ps1"
    $root=(Resolve-Path -LiteralPath $InstallRoot).Path
    $apps=Join-Path $root 'versions'
    $current=Get-Current
    if(!$current -or !(Test-Path (Join-Path $root 'Launcher.ps1'))){throw '未找到 NOVA DESK 安装目录。'}
    Update-App $current -Prompt
}catch{[void][Windows.Forms.MessageBox]::Show($_.Exception.Message,'NOVA DESK 更新');exit 1}
