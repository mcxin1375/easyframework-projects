#requires -Version 7.0
# 在独立副本中运行，保留测试报告、编译日志和失败现场供 CI 归档。
param([string]$UnityPath)

$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'EasyFramework.Unity2022'
if (!$UnityPath) {
    $version = (Get-Content "$source\ProjectSettings\ProjectVersion.txt" -First 1).Split(' ')[-1]
    $UnityPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) { throw "找不到 Unity 编辑器 $UnityPath，请传入 -UnityPath。" }

$work = Join-Path $env:TEMP ("EasyFrameworkTests-" + [Guid]::NewGuid().ToString('N'))
$project = Join-Path $work 'Unity'
Write-Host "验证目录 $work"
function Copy-ValidationFiles([string]$From, [string]$To) {
    robocopy $From $To /E /R:1 /W:1 /XJ /NFL /NDL /NJH /NJS /NP /XD .git /XF .git | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "复制失败 $From" }
}

function Invoke-UnityValidation([string]$Stage) {
    $log = Join-Path $work "$Stage.log"
    $arguments = @('-batchmode', '-projectPath', ('"{0}"' -f $project), '-logFile', ('"{0}"' -f $log))
    if ($Stage -eq 'Samples') {
        $arguments += @('-quit', '-nographics')
    } else {
        $xml = Join-Path $work "$Stage.xml"
        $arguments += @('-runTests', '-testPlatform', $Stage, '-testFilter', '^(EasyFramework|Game)', '-testResults', ('"{0}"' -f $xml))
    }
    $editor = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $editor.WaitForExit()
    if ($Stage -ne 'Samples') {
        if (!(Test-Path -LiteralPath $xml)) { throw "$Stage 未生成测试报告，查看 $log" }
        $run = ([xml](Get-Content -LiteralPath $xml -Raw)).'test-run'
        Write-Host "$Stage 通过 $($run.passed)/$($run.total)"
        $required = if ($Stage -eq 'EditMode') { 'EasyFramework.Tests.dll' } else { 'EasyFramework.Lifecycle.Tests.dll' }
        if (!$run.SelectSingleNode(".//test-suite[@name='$required' and @total>0]") -or
            [int]$run.passed -ne [int]$run.total) { throw "$Stage 测试未全部执行通过，查看 $xml" }
    }
    if ($editor.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern 'warning CS8785|error CS\d+' -Quiet)) {
        throw "$Stage 编译或执行失败，查看 $log"
    }
}

dotnet test "$PSScriptRoot\EasyFramework.Tools\EasyFramework.Tools.slnx" -c Release --logger trx --results-directory "$work\DotNet"
if ($LASTEXITCODE -ne 0) { throw '配套工具测试失败' }

foreach ($folder in 'Assets', 'Packages', 'ProjectSettings', 'Config', 'Library\PackageCache') {
    if (Test-Path -LiteralPath "$source\$folder") {
        Copy-ValidationFiles "$source\$folder" "$project\$folder"
    }
}
Invoke-UnityValidation EditMode
Invoke-UnityValidation PlayMode

# Samples~ 不参与正常包编译，最后单独模拟导入，使用包内实际生成器。
$package = "$project\Packages\easyframework-unity"
$sample = (Get-Content "$package\package.json" -Raw | ConvertFrom-Json).samples[0]
$import = "$project\Assets\Samples\EasyFramework"
Copy-ValidationFiles "$package\$($sample.path)" $import
Invoke-UnityValidation Samples
if (!(Test-Path -LiteralPath "$project\Library\ScriptAssemblies\EasyFramework.Samples.Modules.dll") -or
    !(Test-Path -LiteralPath "$project\Library\ScriptAssemblies\EasyFramework.Samples.Modules.Editor.dll")) {
    throw '未生成完整的示例程序集。'
}
Write-Host "全部验证通过，报告位于 $work"
exit 0
