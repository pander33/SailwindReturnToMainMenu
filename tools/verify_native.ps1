param([string]$GameDir=(Join-Path $PSScriptRoot '../..'), [string]$CoopDll)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$GameDir=(Resolve-Path $GameDir).Path
Add-Type -Path (Join-Path $GameDir 'BepInEx/core/Mono.Cecil.dll')
$game=[Mono.Cecil.ModuleDefinition]::ReadModule((Join-Path $GameDir 'Sailwind_Data/Managed/Assembly-CSharp.dll'))
$addonFile=Join-Path $root 'bin/Release/net46/SailwindReturnToMainMenu.dll'
$mod=[Mono.Cecil.ModuleDefinition]::ReadModule($addonFile)
function Must([bool]$test, [string]$why) { if (!$test) { throw $why }; "PASS $why" }
function F([string]$f,[string]$n){$game.GetType($f).Fields | Where-Object Name -eq $n}
function M($t,[string]$n){$t.Methods | Where-Object Name -eq $n | Select-Object -first 1}
try {
    $versions=@{'4faf6eb3-f8f7-4713-af9c-79463d20a494'='1.0.3';'29728ed1-14bb-4b0b-b0e3-692350a8edfd'='1.0.4'}
    $version=$versions[$game.Mvid.ToString()]
    Must ($null -ne $version) "target known Steam binary ($version)"
    $bedExit=F 'GameState' 'justGotOutOfBed'
    if ($version -eq '1.0.4') {
        Must ($bedExit.IsStatic -and !$bedExit.IsInitOnly -and !$bedExit.IsLiteral -and $bedExit.FieldType.FullName -eq 'System.Boolean') '1.0.4 wake-up guard is mutable static bool'
        $leave=(M $game.GetType('Sleep') LeaveBed).Body.Instructions.Operand -join ';'
        $embark=(M $game.GetType('PlayerEmbarkerNew') ObserverTriggerExit).Body.Instructions.Operand -join ';'
        Must ($leave.Contains('GameState::justGotOutOfBed') -and $embark.Contains('GameState::justGotOutOfBed')) '1.0.4 uses the guard after leaving bed and when disembarking'
    } else {
        Must ($null -eq $bedExit) '1.0.3 does not require the 1.0.4 wake-up field'
    }
    $save=$game.GetType('SaveLoadManager'); $factory=M $save DoSaveGame
    $invoke=(M $save SaveGame).Body.Instructions.Operand -join ';'
    Must ($factory.ReturnType.FullName -eq 'System.Collections.IEnumerator' -and $invoke.Contains('DoSaveGame(System.Boolean)') -and $invoke.Contains('StartCoroutine(System.Collections.IEnumerator)')) 'native save enters matching IEnumerator'
    $iter=$save.NestedTypes | Where-Object Name -like '<DoSaveGame>*'
    $ops=(M $iter MoveNext).Body.Instructions.Operand | ForEach-Object { [string]$_ }
    $signatures=@('System.Void SaveSlots::PushBackups()', 'System.IO.FileStream System.IO.File::Create(System.String)',
        'System.Void System.Runtime.Serialization.Formatters.Binary.BinaryFormatter::Serialize(System.IO.Stream,System.Object)','System.Void System.IO.Stream::Close()')
    $after=-1
    foreach($sig in $signatures) {
        $hits=@($ops|Where-Object {$_ -ceq $sig})
        $at=[Array]::IndexOf($ops,$sig)
        Must ($hits.Count -eq 1 -and $at -gt $after) "unique native save step $sig"
        $after=$at
    }
    $pointer=(M $game.GetType('MouseButtonPointer') LateUpdate).Body.Instructions.Operand -join ';'
    $ray=(M $game.GetType('MouseButtonPointer') DoRaycast).Body.Instructions.Operand -join ';'
    Must ($pointer.Contains('DoRaycast') -and $ray.Contains('GetComponent<GoPointerButton>') -and $pointer.Contains('GoPointerButton::OnActivate()')) 'original mouse/controller pointer dispatch'
    $pause=(M $game.GetType('StartMenu') GameToSettings).Body.Instructions.Operand -join ';'
    $resume=(M $game.GetType('StartMenu') SettingsToGame).Body.Instructions.Operand -join ';'
    $ours=$mod.GetType('Sailwind.ReturnToMenu.WorldReset')
    $reset=((M $ours Load).Body.Instructions.Operand -join ';') + ((M $ours EnterBoot).Body.Instructions.Operand -join ';')
    Must ($pause.Contains('set_autoSyncTransforms') -and $resume.Contains('set_autoSyncTransforms') -and $reset.Contains('set_autoSyncTransforms')) 'restore paused physics across title entry'
    Must ($reset.Contains('SteamBuilds::ClearBedExit') -and !($reset.Contains('GameState::justGotOutOfBed'))) 'clear the optional disembark guard without a hard reference on 1.0.3'
    foreach ($pair in @('PlayerEmbarkDisembarkTrigger.embarked','CargoStorageUI.loadingCargoMode','SaveSlots.activeSlotsCount','Refs.islands')) {
        $t,$f=$pair.Split('.')
        Must ((F $t $f).IsStatic -and $reset.Contains($t+'::'+$f)) "clear second-voyage state: $pair"
    }
    $boot=(M $game.GetType('LoadingScene') Start).Body.Instructions.Operand -join ';'
    Must ($boot.Contains('LoadingScene::oceanSceneIndex') -and $boot.Contains('SceneManager::LoadScene(System.Int32)')) 'scene zero uses native ocean/title loader'
    Must (!($mod.AssemblyReferences.Name -contains 'SailwindCoop')) 'standalone DLL has no hard Co-op reference'
    if ($CoopDll) {
        $binary=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($addonFile))
        $coop=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Resolve-Path $CoopDll).Path))
        $bridge=$coop.GetType('SailwindCoop.Api.ReturnToTitleIntegration',$true)
        $router=$binary.GetType('Sailwind.ReturnToMenu.CoopBridge',$true).GetMethod('Select',[Reflection.BindingFlags]'Static,NonPublic')
        $enabled=$bridge.GetProperty('Enabled',[Reflection.BindingFlags]'Static,NonPublic')
        Must (!$enabled.GetValue($null)) 'Co-op button initially opts out'
        $route=$router.Invoke($null,@($true,$bridge))
        Must ($route.ToString() -eq 'Cooperative' -and $enabled.GetValue($null)) 'compiled add-on enables the actual Co-op integration'
        $route=$router.Invoke($null,@($true,$bridge))
        Must ($route.ToString() -eq 'Cooperative') 'duplicate registration is harmless'
        $route=$router.Invoke($null,@($true,$null))
        Must ($route.ToString() -eq 'IncompatibleCoop') 'older Co-op never falls back to solo'
    }
} finally { $game.Dispose(); $mod.Dispose() }
