param([string]$GameDir)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$opts=@()
if ($GameDir) { $opts+=('-p:GameDir='+$GameDir) }
dotnet build (Join-Path $root 'SailwindReturnToMainMenu.csproj') -c Release --nologo @opts
if ($LASTEXITCODE) { throw 'Build failed' }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dll=Join-Path $root 'bin/Release/net46/SailwindReturnToMainMenu.dll'
$dir=Join-Path $root 'dist'
[IO.Directory]::CreateDirectory($dir) | Out-Null
$out=Join-Path $dir 'SailwindReturnToMainMenu-0.1.0.zip'
$tmp=Join-Path $dir ([guid]::NewGuid().ToString()+'.zip')
$zip=[IO.Compression.ZipFile]::Open($tmp,[IO.Compression.ZipArchiveMode]::Create)
try {
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$dll,'BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll') | Out-Null
    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $root 'README.md'),'README.md') | Out-Null
    foreach ($asset in @('banner.svg', 'pause-menu.svg', 'icon.svg', 'README.md')) {
        $entry = "art/$asset"
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $root $entry),$entry) | Out-Null
    }
} finally { $zip.Dispose() }
if ([IO.File]::Exists($out)) { [IO.File]::Replace($tmp,$out,[System.Management.Automation.Language.NullString]::Value) } else { [IO.File]::Move($tmp,$out) }
Get-FileHash -Algorithm SHA256 $dll,$out | Select-Object Hash,Path
