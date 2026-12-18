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
    Must (!($mod.GetMemberReferences().Name -contains 'get_ModuleVersionId')) 'no game assembly ID gate'
    $bedExit=F 'GameState' 'justGotOutOfBed'
    if ($null -ne $bedExit) {
        Must ($bedExit.IsStatic -and !$bedExit.IsInitOnly -and !$bedExit.IsLiteral -and $bedExit.FieldType.FullName -eq 'System.Boolean') 'optional wake-up guard is mutable static bool'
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
    Must ($reset.Contains('NativeFields::ClearBedExit') -and !($reset.Contains('GameState::justGotOutOfBed'))) 'clear the optional disembark guard without a hard reference'
    $plugin=$mod.GetType('Sailwind.ReturnToMenu.Plugin')
    $failure=(M $plugin Fail).Body.Instructions.Operand -join ';'
    $tick=(M $plugin Tick).Body.Instructions.Operand -join ';'
    Must ($failure.Contains('MenuRow::SetText') -and $failure.Contains('get_realtimeSinceStartup') -and $tick.Contains('get_realtimeSinceStartup')) 'pause menu shows errors using unscaled time'
    Must ($tick.Contains('get_BackupWarning') -and $tick.Contains('SlotWrite::VerifyPublished')) 'recheck the saved slot after a backup warning'
    Must ((F 'Refs' 'islands').IsStatic -and $reset.Contains('Refs::islands')) 'clean stale island references in place'
    foreach ($pair in @('PlayerEmbarkDisembarkTrigger.embarked','CargoStorageUI.loadingCargoMode','SaveSlots.activeSlotsCount',
            'GameState.day','GameState.playerKnownPrices','GameState.modData','PlayerNeeds.alcohol','WeatherStorms.totemAttraction')) {
        $t,$f=$pair.Split('.')
        $stores = @((M $ours EnterBoot).Body.Instructions | Where-Object {
            $_.OpCode.Name -eq 'stsfld' -and $_.Operand.DeclaringType.Name -eq $t -and $_.Operand.Name -eq $f
        })
        Must ((F $t $f).IsStatic -and $stores.Count -eq 1) "clear second-voyage state: $pair"
        if ($pair -in 'PlayerNeeds.alcohol','WeatherStorms.totemAttraction') {
            $value=$stores[0].Previous
            Must ($value.OpCode.Name -eq 'ldc.r4' -and $value.Operand -eq 0) "zero old effect: $pair"
        }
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
