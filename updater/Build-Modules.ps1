param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string[]]$Module
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$projects=@(Get-ChildItem (Join-Path $root Modules) -Recurse -Filter 'NovaDesk.*.csproj')
if($Module){
    $available=$projects.Directory.Name
    foreach($name in $Module){
        if($name -notin $available){throw "Unknown module: $name. Available: $($available -join ', ')"}
    }
    $projects=@($projects | Where-Object {$_.Directory.Name -in $Module})
}
$output=Join-Path $root "Release/modules/$Version"
foreach($project in $projects){
    & dotnet pack $project.FullName -c Release "-p:PackageVersion=$Version" -o $output --nologo
    if($LASTEXITCODE){throw "Failed to pack $($project.Name)"}
}
