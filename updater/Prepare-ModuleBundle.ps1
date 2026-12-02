param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference='Stop'
$deps=Get-Content -LiteralPath $Source -Raw | ConvertFrom-Json
foreach($target in $deps.targets.PSObject.Properties){
    foreach($library in @($target.Value.PSObject.Properties)){
        if($library.Name -like 'NovaDesk.*/*'){$target.Value.PSObject.Properties.Remove($library.Name);continue}
        foreach($reference in @($library.Value.dependencies.PSObject.Properties)){
            if($reference.Name -like 'NovaDesk.*'){$library.Value.dependencies.PSObject.Properties.Remove($reference.Name)}
        }
    }
}
foreach($library in @($deps.libraries.PSObject.Properties)){
    if($library.Name -like 'NovaDesk.*/*'){$deps.libraries.PSObject.Properties.Remove($library.Name)}
}
[IO.File]::WriteAllText($Destination,($deps|ConvertTo-Json -Depth 32 -Compress))
