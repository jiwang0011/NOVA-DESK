param([Parameter(Mandatory)][string]$HostExe,[Parameter(Mandatory)][string]$DownloadDll)
$ErrorActionPreference='Stop'
$toolsDir=$PSScriptRoot
. "$toolsDir/Launcher.ps1"
$original=(Get-FileHash $HostExe).Hash
$workspace=New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid()))
try{
    $current=New-Item -ItemType Directory (Join-Path $workspace.FullName '2.0.19')
    $exe=Join-Path $current.FullName 'NOVA_DESK.exe'
    Copy-Item $HostExe $exe
    $sources=@{}
    $list=@(foreach($name in 'Themes','Layout','Downloads','Gallery','Focus','Monitor','Workbench','Taskbar'){
        $file=if($name -eq 'Downloads'){Get-Item $DownloadDll}else{Get-Item "$toolsDir/../Modules/$name/bin/Release/net8.0-windows/NovaDesk.$name.dll"}
        $url="https://github.com/jiwang0011/NOVA-DESK/releases/download/v2.0.19/$name.dll"
        $sources[$url]=$file.FullName
        @{name=$name;size=$file.Length;sha256=(Get-FileHash $file.FullName).Hash;url=$url}
    })
    $script:transfers=0
    function Receive-Update($source,$partial,$size){Copy-Item $sources[$source] $partial -Force;$script:transfers++}
    $feed=@{schema=1;hostVersion=$current.Name;modules=@($list|Where-Object name -eq Downloads)}
    Sync-ModuleSet $current $feed
    Sync-ModuleSet $current $feed
    $path=Join-Path $current.FullName 'modules/active.json'
    if($transfers -ne 1 -or !(Test-Path $path)){throw 'Incremental update failed'}
    $active=[IO.File]::ReadAllText($path)
    $bad=$feed.modules[0].Clone();$bad.sha256='A'*64
    try{Sync-ModuleSet $current @{schema=1;hostVersion=$current.Name;modules=@($bad)};throw 'Bad checksum accepted'}catch{if($_.Exception.Message -ne 'Module checksum mismatch'){throw}}
    if([IO.File]::ReadAllText($path) -ne $active){throw 'Partial set activated'}
    Sync-ModuleSet $current @{schema=1;hostVersion=$current.Name;modules=$list}
    if(@((Get-Content $path -Raw|ConvertFrom-Json).PSObject.Properties).Count -ne 8){throw 'Set validation failed'}
    Sync-ModuleSet $current @{schema=1;hostVersion=$current.Name;modules=@()}
    if((Get-FileHash $exe).Hash -ne $original -or [IO.File]::ReadAllText($path) -ne '{}'){throw 'Rollback failed'}
    'PASS: single-module transfer, unchanged host, all eight loaded, hash rejection and bundled fallback'
} finally {
    if($workspace.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\')){Remove-Item -LiteralPath $workspace.FullName -Recurse -Force}
}
