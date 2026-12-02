param([Parameter(Mandatory)][string]$ThemeDirectory,[Parameter(Mandatory)][string]$Package)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root=(Get-Item -LiteralPath $ThemeDirectory).FullName
$reference=Join-Path $PSScriptRoot '../Themes/CYBER TECH'
foreach($icon in Get-ChildItem -LiteralPath $reference -Filter '*.ico'){
    foreach($ext in '.ico','.png'){
        $required=Join-Path $root ($icon.BaseName+$ext)
        if(!(Test-Path -LiteralPath $required -PathType Leaf)){throw "Missing theme icon: $required"}
    }
}
$archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
try {
    $entries=@{}
    foreach($entry in $archive.Entries){
        $key=$entry.FullName.Replace('\','/') -replace '^\./',''
        if($entries.ContainsKey($key)){throw "Duplicate ZIP entry: $key"}
        $entries[$key]=$entry
    }
    foreach($file in Get-ChildItem -LiteralPath $root -Recurse -File){
        $key=$file.FullName.Substring($root.Length+1).Replace('\','/')
        if(!$entries.ContainsKey($key)){throw "Missing ZIP entry: $key"}
        $stream=$entries[$key].Open()
        try {
            if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash){throw "ZIP content mismatch: $key"}
        } finally {$stream.Dispose()}
    }
} finally {$archive.Dispose()}
