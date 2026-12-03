$ErrorActionPreference='Stop'
. "$PSScriptRoot/Launcher.ps1"
$test=New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))
try {
    $apps=$test.FullName
    $base=Join-Path $apps 'basis'
    [IO.File]::WriteAllText($base,'test base')
    $delta=@{size=4;sha256='A'*64;baseSha256=(Get-FileHash $base).Hash}
    $script:requests=@()
    function Start-Process($FilePath,$ArgumentList,$WindowStyle,[switch]$PassThru){
        $script:requests+=@($ArgumentList[-1])
        $process=[pscustomobject]@{ExitCode=28;HasExited=$true}
        $process|Add-Member ScriptMethod WaitForExit {return $true}
        $process|Add-Member ScriptMethod Dispose {}
        return $process
    }
    $url='https://github.com/jiwang0011/NOVA-DESK/releases/download/v2.0.21'
    try{
        Install-Version '2.0.21' "$url/NOVA_DESK.exe" ('B'*64) -Online -Size 10 -Delta $delta -BaseExe $base -DeltaSource "$url/NOVA_DESK_from-2.0.20.delta"
        throw 'Network failure ignored'
    }catch{if($_.Exception.Message -notlike '*curl*28*'){throw}}
    if($requests.Count -ne 3 -or $requests[1] -notlike '*raw.githubusercontent.com*' -or ($requests -match 'NOVA_DESK.exe')){throw 'Unexpected request sequence'}
    'PASS: exactly three delta requests, backup route used, timeout surfaced, no full download.'
}finally{
    if($test.Parent.FullName.TrimEnd('\') -eq [IO.Path]::GetTempPath().TrimEnd('\')){Remove-Item -LiteralPath $test.FullName -Recurse -Force}
}
