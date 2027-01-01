param([Parameter(Mandatory=$true)][string]$GameDir,
[string]$UMM="$env:USERPROFILE\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager",
[string]$Destination="$PSScriptRoot\build\BridgeCustomizer")
$ErrorActionPreference='Stop'
$managed=Join-Path $GameDir 'WH40KRT_Data\Managed'
New-Item -Type Directory -Force $Destination | Out-Null
$refs=Get-ChildItem $managed -Filter '*.dll' | Where-Object { $_.Name -match '^(AstarPathfindingProject|Unity\.RenderPipelines\.Core\.Runtime|Unity\.VisualEffectGraph\.Runtime|ContextData|StateHasher|Newtonsoft.Json|MemoryPack|mscorlib|netstandard|System|System.Core|System.Xml|Code|0Harmony|RogueTrader\..*|Kingmaker\..*|Owlcat\..*|UnityEngine(\..*)?|AK.Wwise.Unity.API)\.dll$' } | ForEach-Object {"/reference:" + $_.Name}
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Push-Location $managed
try {
& $compiler /nologo /target:library /optimize+ /nostdlib /noconfig "/out:$Destination\BridgeCustomizer.dll" "/reference:$UMM\UnityModManager.dll" $refs "/resource:$PSScriptRoot\EarlyBridgeLayout.txt,EarlyBridgeLayout.txt" "/resource:$PSScriptRoot\CabinLayout.txt,CabinLayout.txt" "/resource:$PSScriptRoot\CabinEffects.txt,CabinEffects.txt" "/resource:$PSScriptRoot\DecorationSounds.txt,DecorationSounds.txt" "$PSScriptRoot\EnvironmentAudio.cs" "$PSScriptRoot\Cabin.cs" "/resource:$PSScriptRoot\PalaceLayout.txt,PalaceLayout.txt" "/resource:$PSScriptRoot\PalaceCollision.txt,PalaceCollision.txt" "$PSScriptRoot\DecorationCollision.cs" "/resource:$PSScriptRoot\PalaceEffects.txt,PalaceEffects.txt" "$PSScriptRoot\PalaceEffects.cs" "$PSScriptRoot\SceneWatch.cs" "$PSScriptRoot\Palace.cs" "$PSScriptRoot\PalaceProfiles.cs" "$PSScriptRoot\PalaceVisuals.cs" "$PSScriptRoot\BridgeInteractions.cs" "$PSScriptRoot\NativeCrowd.cs" "$PSScriptRoot\Main.cs" "$PSScriptRoot\Flags.cs" "$PSScriptRoot\Crowds.cs" "$PSScriptRoot\Ambient.cs" "$PSScriptRoot\Routines.cs" "$PSScriptRoot\NativePlayback.cs" "$PSScriptRoot\Scripts.cs"
if ($LASTEXITCODE) {throw 'Build failed'}
} finally { Pop-Location }
Copy-Item "$PSScriptRoot\Info.json" $Destination -Force
Copy-Item "$PSScriptRoot\README.md","$PSScriptRoot\COMPATIBILITY.md" $Destination -Force
