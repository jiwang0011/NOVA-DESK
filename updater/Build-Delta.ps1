param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$FromVersion,
    [Parameter(Mandatory)][string]$BaseExe,
    [Parameter(Mandatory)][string]$ReleaseDirectory
)
$ErrorActionPreference='Stop'
$directory=(Resolve-Path -LiteralPath $ReleaseDirectory).Path
$manifest=Join-Path $directory 'nova-update.json'
$release=Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$target=Get-Item -LiteralPath (Join-Path $directory 'NOVA_DESK.exe')
$basis=Get-Item -LiteralPath $BaseExe
if([version]$FromVersion -ge [version]$release.version -or (Get-FileHash -LiteralPath $target.FullName).Hash -ne $release.sha256){
    throw 'Base version or release executable does not match the release metadata.'
}
Add-Type -Path (Join-Path $PSScriptRoot 'DeltaBuilder.cs')
$asset="NOVA_DESK_from-$FromVersion.delta"
$patch=Join-Path $directory $asset
if(Test-Path -LiteralPath $patch){throw "Asset already exists: $patch"}
[NovaDeltaBuilder]::Build($basis.FullName,$target.FullName,$patch)
$bytes=(Get-Item -LiteralPath $patch).Length
if($bytes -ge $target.Length * 0.8){
    Remove-Item -LiteralPath $patch
    Write-Host 'Delta skipped because it would save less than 20 percent.'
    return
}
$patches=@($release.patches | Where-Object {$_ -and $_.from -ne $FromVersion})
$patches+=@{from=$FromVersion; baseSha256=(Get-FileHash -LiteralPath $basis.FullName).Hash; sha256=(Get-FileHash -LiteralPath $patch).Hash; size=$bytes}
$release | Add-Member -NotePropertyName size -NotePropertyValue $target.Length -Force
$release | Add-Member -NotePropertyName patches -NotePropertyValue $patches -Force
$release | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $manifest -Encoding ascii
Write-Host ("{0}: {1:N0} bytes, {2:P1} of full executable" -f $asset,$bytes,($bytes/$target.Length))
