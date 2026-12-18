param([string]$GameDir, [string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$project=Join-Path $root 'SailwindReturnToMainMenu.csproj'
$meta=Join-Path $root 'thunderstore'
$manifest=Get-Content -LiteralPath (Join-Path $meta 'manifest.json') -Raw | ConvertFrom-Json
$projectVersion=([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
if ($manifest.version_number -cne $projectVersion -or $projectVersion -notmatch '^\d+\.\d+\.\d+$' -or $manifest.name -notmatch '^[A-Za-z0-9_]{1,128}$' -or
    $manifest.description.Length -gt 250 -or @($manifest.dependencies).Count -ne 1 -or $manifest.dependencies[0] -cne 'BepInEx-BepInExPack-5.4.2305') { throw 'Invalid Thunderstore manifest or version mismatch.' }
$icon=Join-Path $root 'icon.png'
$png=[IO.File]::ReadAllBytes($icon)
if ($png.Length -lt 24 -or [BitConverter]::ToString($png[0..7]) -cne '89-50-4E-47-0D-0A-1A-0A' -or
    [BitConverter]::ToString($png[16..23]) -cne '00-00-01-00-00-00-01-00') { throw 'icon.png must be a 256x256 PNG.' }
$opts=@()
if ($GameDir) { $opts+=('-p:GameDir='+$GameDir) }
dotnet build $project -c Release --nologo @opts
if ($LASTEXITCODE) { throw 'Build failed.' }
$dll=Join-Path $root 'bin/Release/net46/SailwindReturnToMainMenu.dll'
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -cne ($projectVersion+'.0')) { throw 'Wrong managed DLL version.' }
if (!$OutputDirectory) { $OutputDirectory=Join-Path $root 'dist/thunderstore' }
[IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$out=Join-Path $OutputDirectory ("pander33-"+$manifest.name+"-"+$projectVersion+"-thunderstore.zip")
$tmp=Join-Path $OutputDirectory ([guid]::NewGuid().ToString()+'.zip')
$entries=[ordered]@{
  'manifest.json'=(Join-Path $meta 'manifest.json')
  'README.md'=(Join-Path $meta 'README.md')
  'CHANGELOG.md'=(Join-Path $meta 'CHANGELOG.md')
  'icon.png'=$icon
  'plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll'=$dll
}
$zip=[IO.Compression.ZipFile]::Open($tmp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($entry in $entries.GetEnumerator()) {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$entry.Value,$entry.Key) | Out-Null
    }
} finally { $zip.Dispose() }
$archive=[IO.Compression.ZipFile]::OpenRead($tmp)
try {
    if ($archive.Entries.Count -ne $entries.Count -or ($archive.Entries | Where-Object { !$entries.Contains($_.FullName) -or $_.Length -le 0 })) { throw 'Unexpected ZIP entry.' }
} finally { $archive.Dispose() }
if ([IO.File]::Exists($out)) { [IO.File]::Replace($tmp,$out,[System.Management.Automation.Language.NullString]::Value) } else { [IO.File]::Move($tmp,$out) }
$sha=(Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant()
($sha+'  '+(Split-Path $out -Leaf)) | Set-Content -LiteralPath (Join-Path $OutputDirectory 'SHA256SUMS.txt') -Encoding ascii
[pscustomobject]@{Version=$projectVersion; Zip=$out; SHA256=$sha}
