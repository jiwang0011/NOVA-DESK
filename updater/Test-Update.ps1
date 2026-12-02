$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Launcher.ps1')
$testRoot=New-Item -ItemType Directory (Join-Path (Get-Location).Path ('nova-update-test-'+[guid]::NewGuid()))
try {
    $apps=Join-Path $testRoot.FullName 'versions'
    [IO.Directory]::CreateDirectory($apps) | Out-Null
    $manifest=Get-Content (Join-Path $PSScriptRoot 'nova-update.json') -Raw | ConvertFrom-Json
    $payload=Join-Path $PSScriptRoot 'NOVA_DESK.exe'
    $baseline='0.0.0'
    Install-Version $baseline $payload $manifest.sha256

    # Replace the GitHub metadata request with a local fixture. WebClient copies
    # the actual packaged executable through a file URI and verifies its hash.
    function Invoke-RestMethod($Uri,$TimeoutSec) { $manifest }
    $base=([uri]$testRoot.FullName).AbsoluteUri
    $feed=New-Item -ItemType Directory (Join-Path $testRoot.FullName "download/v$($manifest.version)")
    Copy-Item -LiteralPath $payload -Destination $feed.FullName
    Update-App (Get-Current) $base
    $current=Get-Current
    if($current.Name -ne $manifest.version){throw 'The installed version did not advance.'}
    $installed=Join-Path $current.FullName 'NOVA_DESK.exe'
    if((Get-FileHash -LiteralPath $installed).Hash -ne $manifest.sha256){throw 'Installed EXE hash mismatch.'}
    Write-Host "PASS: $baseline -> $($current.Name), SHA-256 matched."
    Write-Host 'Local simulation only. No GitHub release was contacted.'
} finally {
    if($testRoot.Parent.FullName -eq (Get-Location).Path){
        Remove-Item -LiteralPath $testRoot.FullName -Recurse -Force
    }
}
