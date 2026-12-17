# 在独立工程中从零导入资源并运行回归检查。保留日志和临时工程供排错。
[CmdletBinding()]
param(
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe',
    [string]$Output = ''
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Editor -PathType Leaf)) {
    throw "找不到 Unity 2022.3.62f3，请用参数 -Editor 指定路径。"
}
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
if (!$Output) {
    $Output = Join-Path ([IO.Path]::GetTempPath()) ('Windrise-Check-' + [guid]::NewGuid().ToString('N'))
}
$Output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (Test-Path -LiteralPath $Output) { throw "请提供一个新目录，保留已有的检查记录。"}
# 防止输出到输入目录内造成递归复制或被编辑器作为美术资源导入。
foreach ($name in 'Assets','Packages','ProjectSettings') {
    $part = Join-Path $root $name
    if ($Output.StartsWith($part+'\',[StringComparison]::OrdinalIgnoreCase)) {
        throw "输出目录不能放在 $part 中。"
    }
}
$stage = Join-Path $Output 'Runner'
$log = Join-Path $Output 'Verification.log'
[IO.Directory]::CreateDirectory($stage) | Out-Null
Write-Output "检查日志 $log"
foreach ($name in 'Assets','Packages','ProjectSettings') {
    Copy-Item -LiteralPath (Join-Path $root $name) -Destination (Join-Path $stage $name) -Recurse -Force
}
# 只注入本检查使用的源码，避免把同目录下临时调试脚本带进工程。
foreach ($name in 'WindriseChecks.cs','WindriseJourney.cs','WindriseRoutes.cs','WindriseTrial.cs') {
    $probe = Join-Path $stage "Assets\Editor\$name"
    if (Test-Path -LiteralPath $probe) { throw "副本中已有 $name，请先核对。" }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $probe
}

# 只改副本里的产品名。验证脚本进入 Play 前会再次检查产品名和批处理模式。
$project = Join-Path $stage 'ProjectSettings\ProjectSettings.asset'
$before = [IO.File]::ReadAllText($project)
$after = [regex]::Replace($before,'(?m)^  productName: [^\r\n]+','  productName: WindriseVerification')
if ($before -eq $after) { throw '未能隔离验证工程的产品名。' }
[IO.File]::WriteAllText($project,$after,[Text.UTF8Encoding]::new($false))
$arguments = '-batchmode -force-d3d11 -job-worker-count 5 -projectPath "' + $stage + '" -logFile "' + $log + '" -executeMethod WindriseChecks.Run'
$job = Start-Process -FilePath $Editor -ArgumentList $arguments -WindowStyle Hidden -PassThru
$job.WaitForExit()
# Unity 可在依赖就绪后重试某些导入。即使最终通过，也要发现此前的首次导入错误。
$bad = Select-String -LiteralPath $log -Encoding UTF8 -Pattern '^Asset import failed,|^WINDRISE FAIL|error CS[0-9]+:'
$report = Select-String -LiteralPath $log -Encoding UTF8 -Pattern '^WINDRISE (PASS|ROUTES|SCORE|SCHEDULE|MARKET|PRACTICE|REWARD|AUDIO|RUSH|RACE|FAIL) '
$report | ForEach-Object { Write-Output $_.Line }
if ($job.ExitCode -ne 0 -or $bad -or !($report | Where-Object { $_.Line -like 'WINDRISE PASS *' })) {
    throw "回归检查失败。详情见 $log"
}
Write-Output "检查完成。日志与工程副本保存在 $Output"
