param([Parameter(Mandatory)][string]$Theme,[Parameter(Mandatory)][string]$Zip)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=(Resolve-Path -LiteralPath $Theme).Path
$names=@(Get-ChildItem -LiteralPath $root -Filter '*.ico' -File | ForEach-Object BaseName)
$reference=Join-Path $PSScriptRoot '../Themes/ORBIT BLOOM'
foreach($icon in Get-ChildItem -LiteralPath $reference -Filter '*.ico' -File){
    if($icon.BaseName -notin $names){throw "Missing icon: $($icon.Name)"}
}
foreach($name in $names){
    if(!(Test-Path -LiteralPath (Join-Path $root "$name.png"))){throw "Missing preview: $name.png"}
}
$path=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Zip)
if(!(Test-Path -LiteralPath $path)){[IO.Compression.ZipFile]::CreateFromDirectory($root,$path)}
$archive=[IO.Compression.ZipFile]::OpenRead($path)
try{
    foreach($file in Get-ChildItem -LiteralPath $root -File -Recurse){
        $relative=$file.FullName.Substring($root.Length+1).Replace('\','/')
        $entry=$archive.GetEntry($relative)
        if(!$entry){throw "ZIP missing $relative"}
        $stream=$entry.Open()
        try{if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){throw "ZIP mismatch: $relative"}}
        finally{$stream.Dispose()}
    }
}finally{$archive.Dispose()}
Write-Output "$Theme verified: $($names.Count) icon pairs"
