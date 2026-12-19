param([string]$KitsRoot = '')

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($KitsRoot)) {
    $KitsRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10'
}
$bin = Join-Path $KitsRoot 'bin'
if (-not (Test-Path -LiteralPath $bin -PathType Container)) {
    throw "Windows SDK não encontrado: $KitsRoot"
}
$kit = Get-ChildItem -LiteralPath $bin -Directory | Where-Object {
    $_.Name -match '^10\.0\.[0-9]+\.[0-9]+$' -and
    ([version]$_.Name) -ge ([version]'10.0.19041.0') -and
    (Test-Path -LiteralPath (Join-Path $_.FullName 'x64/signtool.exe') -PathType Leaf) -and
    (Test-Path -LiteralPath (Join-Path $_.FullName 'x64/makeappx.exe') -PathType Leaf) -and
    (Test-Path -LiteralPath (Join-Path $KitsRoot "Include/$($_.Name)/um/Windows.h") -PathType Leaf)
} | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (-not $kit) {
    throw 'Windows SDK UWP 10.0.19041+ com cabeçalhos, MakeAppx x64 e SignTool x64 na mesma versão não encontrado.'
}
[pscustomobject]@{
    Version = $kit.Name
    SignTool = Join-Path $kit.FullName 'x64/signtool.exe'
    MakeAppx = Join-Path $kit.FullName 'x64/makeappx.exe'
}
