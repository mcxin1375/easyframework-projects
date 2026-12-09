$ErrorActionPreference = 'Stop'

$toolDirectory = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\EasyFramework.Tools\EasyFramework.Excel'))
$executable = Join-Path $toolDirectory 'EasyFramework.Excel.exe'
$configPath = Join-Path $toolDirectory 'EasyFramework.Excel.Config.json'
$config = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json

if ([string]::IsNullOrWhiteSpace($config.InputExcelPath) -or
    [string]::IsNullOrWhiteSpace($config.OutputScriptPath) -or
    [string]::IsNullOrWhiteSpace($config.OutputDataPath)) {
    throw 'InputExcelPath, OutputScriptPath and OutputDataPath are required.'
}

$inputDirectory = [IO.Path]::GetFullPath([IO.Path]::Combine($toolDirectory, $config.InputExcelPath))
$codeDirectory = [IO.Path]::GetFullPath([IO.Path]::Combine($toolDirectory, $config.OutputScriptPath))
$dataDirectory = [IO.Path]::GetFullPath([IO.Path]::Combine($toolDirectory, $config.OutputDataPath))

function Test-Overlap([string]$first, [string]$second) {
    $first = $first.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
    $second = $second.TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)
    return $first.Equals($second, [StringComparison]::OrdinalIgnoreCase) -or
        $first.StartsWith($second + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or
        $second.StartsWith($first + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)
}

if ((Test-Overlap $inputDirectory $codeDirectory) -or
    (Test-Overlap $inputDirectory $dataDirectory) -or
    (Test-Overlap $codeDirectory $dataDirectory)) {
    throw 'Excel input, code output and data output directories must not overlap.'
}

$temporary = Join-Path ([IO.Path]::GetTempPath()) ("EasyFramework.Excel.Example." + [Guid]::NewGuid().ToString('N'))
try {
    $stagedCode = Join-Path $temporary 'Code'
    $stagedData = Join-Path $temporary 'Data'
    [IO.Directory]::CreateDirectory($temporary) | Out-Null
    $config.InputExcelPath = $inputDirectory
    $config.OutputScriptPath = $stagedCode
    $config.OutputDataPath = $stagedData
    $stagedConfig = Join-Path $temporary 'EasyFramework.Excel.Config.json'
    [IO.File]::WriteAllText($stagedConfig, ($config | ConvertTo-Json -Depth 32), [Text.UTF8Encoding]::new($false))

    & $executable --config $stagedConfig
    if ($LASTEXITCODE -ne 0) { throw "Excel export failed with exit code $LASTEXITCODE." }

    $generated = @(Get-ChildItem -LiteralPath $stagedCode, $stagedData -File -Recurse)
    if ($generated | Where-Object { $_.Extension -ieq '.meta' }) {
        throw 'Generated files must not use the .meta extension.'
    }
    foreach ($pair in @(@($stagedCode, $codeDirectory), @($stagedData, $dataDirectory))) {
        foreach ($file in Get-ChildItem -LiteralPath $pair[0] -File -Recurse) {
            $relativePath = $file.FullName.Substring($pair[0].Length).TrimStart([IO.Path]::DirectorySeparatorChar)
            $target = Join-Path $pair[1] $relativePath
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target -Force
        }
    }
}
finally {
    if (Test-Path -LiteralPath $temporary) {
        $resolvedTemporary = (Resolve-Path -LiteralPath $temporary).Path
        if (-not $resolvedTemporary.Equals($temporary, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Unexpected temporary directory: $resolvedTemporary"
        }
        Remove-Item -LiteralPath $resolvedTemporary -Recurse -Force
    }
}
