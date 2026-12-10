param(
    [string]$ProjectVersionPath = 'ProjectSettings/ProjectVersion.txt',
    [string]$UnityRoot = 'C:/UnityEditor'
)

$ErrorActionPreference = 'Stop'

function Assert-BaselibX64([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $reader = [IO.BinaryReader]::new($stream)
        if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(8)) -ne "!<arch>`n") {
            throw "Baselib não é uma biblioteca COFF: $Path"
        }

        $objects = 0
        while ($stream.Position -lt $stream.Length) {
            $header = $reader.ReadBytes(60)
            if ($header.Length -ne 60 -or $header[58] -ne 0x60 -or $header[59] -ne 0x0a) {
                throw "Cabeçalho COFF truncado ou inválido: $Path"
            }
            $name = [Text.Encoding]::ASCII.GetString($header, 0, 16).Trim()
            $lengthField = [Text.Encoding]::ASCII.GetString($header, 48, 10).Trim()
            $length = 0L
            if ($lengthField -notmatch '^\d+$' -or -not [long]::TryParse($lengthField, [ref]$length) -or
                $length -gt $stream.Length - $stream.Position) {
                throw "Membro COFF de tamanho inválido: $Path"
            }
            $next = $stream.Position + $length + ($length % 2)
            if ($next -gt $stream.Length) { throw "Preenchimento COFF inválido: $Path" }

            if ($name -notin @('/', '//', '/SYM64/')) {
                if ($length -lt 20) { throw "Membro de objeto COFF inválido: $Path" }
                $machine = $reader.ReadUInt16()
                # Objetos de importação e bigobj usam 0, FFFF e guardam Machine após Version.
                if ($machine -eq 0 -and $reader.ReadUInt16() -eq 0xFFFF) {
                    $null = $reader.ReadUInt16()
                    $machine = $reader.ReadUInt16()
                }
                if ($machine -ne 0x8664) {
                    throw ("Baselib não é inteiramente x64/AMD64 (Machine 0x{0:X4}): {1}" -f $machine, $Path)
                }
                $objects++
            }
            $stream.Position = $next
        }
        if ($objects -eq 0) { throw "Baselib não contém objetos COFF x64: $Path" }
    }
    finally {
        $stream.Dispose()
    }
}

$pattern = '^m_EditorVersion:\s*([0-9]+\.[0-9]+\.[0-9]+[a-z][0-9]+)\s*$'
$found = @(Select-String -LiteralPath "$ProjectVersionPath" -Pattern "$pattern")
if ($found.Count -ne 1) { throw 'Não foi possível determinar a versão exata do editor Unity da build.' }
$version = $found[0].Matches[0].Groups[1].Value
$unity = Join-Path "$UnityRoot" "$version"
if (-not (Test-Path -LiteralPath "$unity" -PathType Container)) {
    $hubUnity = Join-Path 'C:/Program Files/Unity/Hub/Editor' "$version"
    if (Test-Path -LiteralPath "$hubUnity" -PathType Container) {
        $unity = $hubUnity
    } else {
        throw "Instalação Unity $version não encontrada em $unity nem em $hubUnity. A verificação/reparo do baselib UWP x64/Master não foi executado."
    }
}

$il2cpp = Join-Path "$unity" 'Editor/Data/PlaybackEngines/MetroSupport/Players/UAP/il2cpp'
$dest = Join-Path "$il2cpp" 'x64/Master/baselib.dll.lib'
if (Test-Path -LiteralPath "$dest" -PathType Leaf) {
    Assert-BaselibX64 "$dest"
    Write-Host "Baselib UWP x64/Master válida na instalação Unity $version."
    exit 0
}

# Só aceita a ordem invertida das duas pastas, nunca Debug, ARM, Release ou outra versão.
$source = Join-Path "$il2cpp" 'Master/x64/baselib.dll.lib'
if (-not (Test-Path -LiteralPath "$source" -PathType Leaf)) {
    throw "Baselib UWP x64/Master ausente na instalação Unity $version. Nenhum arquivo foi copiado de outra versão, arquitetura ou configuração."
}
Assert-BaselibX64 "$source"
$directory = Split-Path -Parent "$dest"
New-Item -ItemType Directory -Path "$directory" -Force | Out-Null
$temp = Join-Path "$directory" ("baselib-{0}.tmp" -f [guid]::NewGuid())
try {
    Copy-Item -LiteralPath "$source" -Destination "$temp"
    Assert-BaselibX64 "$temp"
    Move-Item -LiteralPath "$temp" -Destination "$dest"
}
finally {
    if (Test-Path -LiteralPath "$temp" -PathType Leaf) { Remove-Item -LiteralPath "$temp" }
}
Write-Host "Baselib UWP x64/Master validada e copiada dentro da instalação Unity $version."
