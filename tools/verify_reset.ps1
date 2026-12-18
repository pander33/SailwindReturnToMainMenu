# Run in a separate Windows PowerShell process (.NET Framework, as required by Harmony).
# Only in-memory game statics are touched. No scene load or save operation runs.
param([string]$GameDir=(Join-Path $PSScriptRoot '../..'),
      [string]$Plugin=(Join-Path $PSScriptRoot '../bin/Release/net46/SailwindReturnToMainMenu.dll'))
$ErrorActionPreference='Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop') { throw 'Use powershell.exe -NoProfile -File tools/verify_reset.ps1' }
foreach ($file in @('BepInEx/core/0Harmony.dll','Sailwind_Data/Managed/UnityEngine.CoreModule.dll',
                    'Sailwind_Data/Managed/UnityEngine.dll','Sailwind_Data/Managed/Assembly-CSharp.dll')) {
    [void][Reflection.Assembly]::LoadFrom((Resolve-Path (Join-Path $GameDir $file)).Path)
}
$assembly=[Reflection.Assembly]::LoadFrom((Resolve-Path $Plugin).Path)
$reset=$assembly.GetType('Sailwind.ReturnToMenu.WorldReset',$true)
$flags=[Reflection.BindingFlags]'Static,NonPublic'
if (!$reset.GetProperty('HasRequiredFields',$flags).GetValue($null)) { throw 'Incompatible game layout.' }
$boot=$reset.GetMethod('EnterBoot',$flags)
$guard=[GameState].GetField('justGotOutOfBed')
foreach ($day in @(123,678)) {
    [GameState]::day=$day
    [GameState]::playerKnownPrices=[PriceReport[]]::new(1)
    [GameState]::modData['previous']='old'
    $prior=[GameState]::modData
    [PlayerNeeds]::alcohol=50
    [WeatherStorms]::totemAttraction=100
    if ($guard) { $guard.SetValue($null,$true) }
    $boot.Invoke($null,@())
    if ([GameState]::day -ne 0 -or $null -ne [GameState]::playerKnownPrices -or
        $null -eq [GameState]::modData -or [GameState]::modData.Count -ne 0 -or $prior['previous'] -ne 'old' -or
        [PlayerNeeds]::alcohol -ne 0 -or [WeatherStorms]::totemAttraction -ne 0 -or
        ($guard -and $guard.GetValue($null))) { throw "Stale voyage data after day $day." }
    "PASS reset after day $day"
}
