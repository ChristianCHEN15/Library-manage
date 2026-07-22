# 修复腾讯 EDR (ztsm RTP) 实时压坏 dotnet.exe 写的 *.nuget.g.targets 的问题
#
# 现象：dotnet restore / VS 还原生成的 obj\*.nuget.g.targets 被压成 %TSD-Header 乱码，
#       VS/dotnet build 报 MSB4024 "未能加载导入的项目文件...根级别上的数据无效"。
# 根因：腾讯终端安全 (ztsm rtp service, C:\Program Files (x86)\ZtsmEnt\) 实时拦截
#       dotnet.exe 写入的 .targets 文件并压缩，但 PowerShell Set-Content 写入不受影响。
# 修复：用 PowerShell 把所有 obj\*.nuget.g.targets 重写为合法的最小 XML 空壳。
#       g.targets 的包导入主要在 g.props（不受影响），空壳 g.targets 不影响编译/测试。
#
# 用法：每次 `dotnet restore` 或 VS 还原后，运行一次：
#   powershell -NoProfile -ExecutionPolicy Bypass -File fix-gtargets.ps1
# 然后即可正常 `dotnet build` / VS 生成。

$ErrorActionPreference = 'Stop'
$solutionRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projDir = Join-Path $solutionRoot 'Library-manage'

$xml = '<?xml version="1.0" encoding="utf-8" standalone="no"?>' + "`r`n" + '<Project ToolsVersion="14.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003" />' + "`r`n"

$fixed = 0
Get-ChildItem $projDir -Recurse -Filter '*.nuget.g.targets' -ErrorAction SilentlyContinue | ForEach-Object {
    $bytes = [System.IO.File]::ReadAllBytes($_.FullName)
    $corrupt = $bytes.Length -lt 5 -or $bytes[0] -ne 0x3C   # 不以 '<' 开头即损坏
    if ($corrupt) {
        Set-Content -Path $_.FullName -Value $xml -Encoding UTF8 -NoNewline
        Write-Host ("fixed: " + $_.FullName.Substring($solutionRoot.Length))
        $fixed++
    }
}
Write-Host ""
Write-Host "done. fixed $fixed corrupted g.targets file(s)."
