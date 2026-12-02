param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$HostVersion,
    [Parameter(Mandatory)][ValidateSet('Downloads','Gallery','Layout','Themes','Focus','Monitor','Workbench','Taskbar')][string[]]$Module,
    [string]$BinaryDirectory
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$api='https://api.github.com/repos/jiwang0011/NOVA-DESK'
$credential="protocol=https`nhost=github.com`n`n"|git credential fill|ConvertFrom-StringData
$headers=@{Authorization="Bearer "+$credential.password;'User-Agent'='NOVA-DESK'}
$release=Invoke-RestMethod "$api/releases/tags/v$HostVersion" -Headers $headers
$path="$api/contents/updater/modules/$HostVersion.json"
$original=Invoke-RestMethod "$($path)?ref=main" -Headers $headers
$feed=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($original.content))|ConvertFrom-Json
if($feed.hostVersion -ne $HostVersion -or $feed.schema -ne 1){throw 'Incompatible feed'}
foreach($name in $Module){
    if($BinaryDirectory){$output=$BinaryDirectory}else{
        $output=Join-Path $root "Release/module-build/$HostVersion/$name"
        dotnet build "$root/Modules/$name/NovaDesk.$name.csproj" -c Release "-p:Version=$HostVersion" -o $output
        if($LASTEXITCODE){throw "Build failed: $name"}
    }
    $file=Get-Item (Join-Path $output "NovaDesk.$name.dll")
    if([Reflection.AssemblyName]::GetAssemblyName($file.FullName).Name -cne "NovaDesk.$name"){throw "Assembly identity mismatch: $name"}
    $hash=(Get-FileHash $file.FullName).Hash
    $asset="$name-$hash.dll"
    $upload=$release.assets|Where-Object name -eq $asset
    if(!$upload){
        $upload=Invoke-RestMethod ($release.upload_url.Split('{')[0]+'?name='+$asset) -Method Post -Headers $headers -ContentType application/octet-stream -InFile $file.FullName
    }
    if($upload.digest -ne "sha256:$hash"){throw "GitHub digest mismatch: $name"}
    $feed.modules=@($feed.modules|Where-Object name -ne $name)+@(@{name=$name;size=$file.Length;sha256=$hash;url=$upload.browser_download_url})
}
$json=$feed|ConvertTo-Json -Depth 6
$body=@{branch='main';sha=$original.sha;message="Update $($Module -join ', ') modules for host $HostVersion";content=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($json))}
Invoke-RestMethod $path -Method Put -Headers $headers -ContentType application/json -Body ($body|ConvertTo-Json)|Out-Null
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "modules/$HostVersion.json"),$json)
