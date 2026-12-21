param([Parameter(Mandatory=$true)][string]$GameRoot,[string]$Zig="zig")
$ErrorActionPreference='Stop'
$GameRoot=(Resolve-Path -LiteralPath $GameRoot).Path
Set-Location -LiteralPath $PSScriptRoot
& $Zig cc native/Core.cpp -target x86_64-windows-gnu -O2 -g0 -s -fno-exceptions -fno-rtti -shared -o SpeakInCharacterCore.bin
if($LASTEXITCODE){throw "Core build failed"}
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$managed=Join-Path $GameRoot 'CasualtiesUnknown_Data\Managed'
$ref=@('mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.TextRenderingModule','UnityEngine.IMGUIModule','Unity.TextMeshPro','Assembly-CSharp','UnityEngine.UI') | ForEach-Object {"/r:$managed\$_.dll"}
$ref+="/r:$GameRoot\BepInEx\core\BepInEx.dll","/r:$GameRoot\BepInEx\core\0Harmony.dll","/r:$GameRoot\BepInEx\plugins\Together\CasualtiesMP.dll"
$ref+="/r:$managed\UnityEngine.InputLegacyModule.dll"
& $csc /noconfig /nostdlib+ /nologo /codepage:65001 /target:library /out:HeadSpeechTogether.dll @ref Voice.cs EnglishVoice.cs EnglishRules.cs Plugin.cs Draft.cs Send.cs SpeechOptions.cs
if($LASTEXITCODE){throw 'Managed build failed'}
& $csc /nologo /codepage:65001 /platform:x64 /target:exe /out:VoiceTests.exe Voice.cs EnglishVoice.cs EnglishRules.cs VoiceTests.cs EnglishTests.cs Draft.cs
if($LASTEXITCODE){throw 'Test build failed'}
& .\VoiceTests.exe
if($LASTEXITCODE){throw 'Voice tests failed'}
& $csc /noconfig /nostdlib+ /nologo /codepage:65001 /platform:x64 /target:exe /out:HookTests.exe @ref /r:HeadSpeechTogether.dll HookTests.cs
if($LASTEXITCODE){throw 'Integration test build failed'}
& .\HookTests.exe $GameRoot
if($LASTEXITCODE){throw 'Together integration test failed'}

$soloRef=$ref | Where-Object {$_ -notmatch "CasualtiesMP"}
& $csc /noconfig /nostdlib+ /nologo /codepage:65001 /target:library /out:SpeakInCharacter.dll /resource:HeadSpeechTogether.dll,HeadSpeech.Together @soloRef Voice.cs EnglishVoice.cs EnglishRules.cs Solo.cs SpeechOptions.cs
if($LASTEXITCODE){throw "Unified build failed"}
& $csc /nologo /platform:x64 /out:ModeTests.exe ModeTests.cs
if($LASTEXITCODE){throw "Mode test compile failed"}
foreach($mode in "solo","together"){
 & .\ModeTests.exe $GameRoot $mode
 if($LASTEXITCODE){throw "Mode test failed"}
}

$stage=New-Item -ItemType Directory -Path 'dist/BepInEx/plugins/SpeakInCharacter' -Force
Copy-Item SpeakInCharacter.dll,SpeakInCharacterCore.bin,README.md,LICENSE,THIRD-PARTY-NOTICES.txt -Destination $stage.FullName -Force
Compress-Archive -LiteralPath 'dist/BepInEx' -DestinationPath 'dist/Speak-in-Character-0.1.0-beta.zip' -Force