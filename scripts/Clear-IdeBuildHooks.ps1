# VS Code の C# Dev Kit (11.x 以降) が統合ターミナルへ注入する ProjectData フックは
# .NET 10 向けタスク DLL を参照するため、.NET 8 SDK 固定の本リポジトリのビルドで MSB4062 を起こす。
# 当該ターゲットを指している環境変数だけを、このプロセスのスコープ内で外す。
$projectDataMarker = 'Microsoft.NET.ProjectData.targets'
$clearedProjectData = $false

foreach ($name in @('CustomAfterMicrosoftCommonTargets', 'CustomAfterMicrosoftCommonCrossTargetingTargets')) {
    $envPath = "Env:$name"
    if (Test-Path $envPath) {
        $val = (Get-Item $envPath).Value
        if ($val -like "*$projectDataMarker*") {
            Remove-Item $envPath
            $clearedProjectData = $true
        }
    }
}

if ($clearedProjectData) {
    foreach ($name in @('EnableProjectDataOnBuild', 'EnableProjectDataInProjectFolder')) {
        $envPath = "Env:$name"
        if (Test-Path $envPath) {
            Remove-Item $envPath
        }
    }
}
