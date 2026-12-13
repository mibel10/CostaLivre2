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

$script:UwpPlayerFiles = @('baselib.dll.lib', 'baselib.dll', 'UnityPlayer.winmd')

function Assert-BaselibDllX64([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $reader = [IO.BinaryReader]::new($stream)
        if ($stream.Length -lt 64 -or $reader.ReadUInt16() -ne 0x5A4D) {
            throw "Baselib DLL não possui cabeçalho MZ válido: $Path"
        }
        $stream.Position = 0x3C
        $peOffset = $reader.ReadUInt32()
        if ($peOffset -lt 64 -or $peOffset -gt $stream.Length - 26) {
            throw "Baselib DLL possui cabeçalho PE truncado ou inválido: $Path"
        }
        $stream.Position = $peOffset
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) {
            throw "Baselib DLL não é um PE x64/AMD64: $Path"
        }
        $stream.Position = $peOffset + 20
        $optionalSize = $reader.ReadUInt16()
        $characteristics = $reader.ReadUInt16()
        if ($optionalSize -lt 112 -or ($peOffset + 24L + $optionalSize) -gt $stream.Length -or
            ($characteristics -band 0x2000) -eq 0 -or $reader.ReadUInt16() -ne 0x20B) {
            throw "Baselib DLL não é uma DLL PE32+ válida: $Path"
        }
    }
    finally {
        $stream.Dispose()
    }
}

# WinMD is CLI metadata, not a native x64 DLL. Do not impose the baselib PE32+ rule on it.
function Assert-UnityPlayerWinmd([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
        try {
            if (-not $pe.HasMetadata) { throw "não contém metadados CLI" }
            $metadata = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader(
                $pe, [System.Reflection.Metadata.MetadataReaderOptions]::None, $null)
            if ($metadata.MetadataVersion -notmatch '^WindowsRuntime(?:\s|$)') {
                throw "não contém metadados Windows Runtime"
            }
            foreach ($handle in $metadata.TypeDefinitions) {
                $type = $metadata.GetTypeDefinition($handle)
                $namespace = $metadata.GetString($type.Namespace)
                if ($namespace -ceq 'UnityPlayer' -or $namespace.StartsWith('UnityPlayer.', [StringComparison]::Ordinal)) {
                    return
                }
            }
            throw "não contém nenhum tipo no namespace UnityPlayer"
        }
        finally { $pe.Dispose() }
    }
    catch {
        throw "UnityPlayer.winmd inválido em ${Path}: $($_.Exception.Message)"
    }
    finally { $stream.Dispose() }
}

function Test-UwpPlayerFiles([string]$Directory) {
    foreach ($name in $script:UwpPlayerFiles) {
        if (-not (Test-Path -LiteralPath (Join-Path "$Directory" "$name") -PathType Leaf)) {
            return $false
        }
    }
    return $true
}

function Assert-UwpPlayerFiles([string]$Directory) {
    Assert-BaselibX64 (Join-Path "$Directory" 'baselib.dll.lib')
    Assert-BaselibDllX64 (Join-Path "$Directory" 'baselib.dll')
    Assert-UnityPlayerWinmd (Join-Path "$Directory" 'UnityPlayer.winmd')
}

function Install-UwpPlayerFiles([string]$Source, [string]$Destination) {
    Assert-UwpPlayerFiles "$Source"
    New-Item -ItemType Directory -Path "$Destination" -Force | Out-Null
    foreach ($name in $script:UwpPlayerFiles) {
        Move-Item -LiteralPath (Join-Path "$Source" "$name") -Destination (Join-Path "$Destination" "$name") -Force
    }
}

# GameCI usa um container Windows; o MSBuild roda no host e espera o mesmo caminho.
function Copy-UwpPlayerFromGameCiImage([string]$Version, [string]$Destination) {
    $image = 'unityci/editor:windows-{0}-universal-windows-platform-4' -f $Version
    if (-not (Get-Command docker -CommandType Application -ErrorAction SilentlyContinue)) {
        throw 'Docker indisponível para extrair os arquivos UWP do GameCI.'
    }

    $PSNativeCommandUseErrorActionPreference = $false
    $images = @(& docker image inspect --format '{{.Id}}' $image)
    if ($LASTEXITCODE -ne 0 -or $images.Count -ne 1 -or $images[0] -notmatch '^sha256:[0-9a-f]{64}$') {
        throw "Imagem UWP local do GameCI não encontrada: $image"
    }
    $containers = @(& docker create --pull=never $images[0])
    if ($LASTEXITCODE -ne 0 -or $containers.Count -ne 1 -or $containers[0] -notmatch '^[0-9a-f]{64}$') {
        throw "Não foi possível criar o container temporário da imagem $image."
    }

    $container = $containers[0]
    $stage = $null
    try {
        $parent = Split-Path -Parent "$Destination"
        $stage = Join-Path "$parent" ("uwp-player-{0}.tmp" -f [guid]::NewGuid())
        New-Item -ItemType Directory -Path "$stage" -Force | Out-Null
        $base = "C:/UnityEditor/$Version/Editor/Data/PlaybackEngines/MetroSupport/Players/UAP/il2cpp"
        foreach ($layout in @('x64/Master', 'Master/x64')) {
            $candidate = Join-Path "$stage" ($layout -replace '/', '-')
            New-Item -ItemType Directory -Path "$candidate" -Force | Out-Null
            $complete = $true
            foreach ($name in $script:UwpPlayerFiles) {
                $path = '{0}:{1}/{2}/{3}' -f $container, $base, $layout, $name
                $file = Join-Path "$candidate" "$name"
                & docker cp $path "$file" | Out-Host
                if ($LASTEXITCODE -ne 0) {
                    $complete = $false
                    break
                }
            }
            if (-not $complete) { continue }
            Install-UwpPlayerFiles "$candidate" "$Destination"
            Write-Host "Baselib DLL, biblioteca e UnityPlayer.winmd UWP x64/Master da imagem GameCI $Version instaladas no host."
            return
        }
        throw "Conjunto baselib.dll.lib, baselib.dll e UnityPlayer.winmd UWP x64/Master incompleto nos dois layouts da imagem $image."
    }
    finally {
        try {
            if ($stage -and (Test-Path -LiteralPath "$stage")) { Remove-Item -LiteralPath "$stage" -Recurse }
        }
        finally {
            & docker rm $container | Out-Null
            if ($LASTEXITCODE -ne 0) { Write-Warning "Não foi possível remover o container temporário $container." }
        }
    }
}

$pattern = '^m_EditorVersion:\s*([0-9]+\.[0-9]+\.[0-9]+[a-z][0-9]+)\s*$'
$found = @(Select-String -LiteralPath "$ProjectVersionPath" -Pattern "$pattern")
if ($found.Count -ne 1) { throw 'Não foi possível determinar a versão exata do editor Unity da build.' }
$version = $found[0].Matches[0].Groups[1].Value
$unity = Join-Path "$UnityRoot" "$version"
$installedExe = Join-Path "$unity" 'Editor/Unity.exe'
if (-not (Test-Path -LiteralPath "$installedExe" -PathType Leaf)) {
    $hubUnity = Join-Path 'C:/Program Files/Unity/Hub/Editor' "$version"
    $hubExe = Join-Path "$hubUnity" 'Editor/Unity.exe'
    if (Test-Path -LiteralPath "$hubExe" -PathType Leaf) {
        $unity = $hubUnity
    } elseif ($env:GITHUB_ACTIONS -eq 'true') {
        $containerDest = Join-Path "$unity" 'Editor/Data/PlaybackEngines/MetroSupport/Players/UAP/il2cpp/x64/Master'
        if (-not (Test-UwpPlayerFiles "$containerDest")) {
            Copy-UwpPlayerFromGameCiImage "$version" "$containerDest"
        }
        Assert-UwpPlayerFiles "$containerDest"
        Write-Host "Baselib DLL, biblioteca e UnityPlayer.winmd UWP x64/Master validados no host."
        exit 0
    } else {
        throw "Instalação Unity $version não encontrada em $unity nem em $hubUnity. A verificação/reparo dos arquivos do player UWP x64/Master não foi executado."
    }
}

$il2cpp = Join-Path "$unity" 'Editor/Data/PlaybackEngines/MetroSupport/Players/UAP/il2cpp'
$dest = Join-Path "$il2cpp" 'x64/Master'
if (-not (Test-UwpPlayerFiles "$dest")) {
    # Nunca misture arquivos de dois layouts, configurações, arquiteturas ou editores.
    $source = Join-Path "$il2cpp" 'Master/x64'
    if (-not (Test-UwpPlayerFiles "$source")) {
        throw "Conjunto baselib.dll.lib, baselib.dll e UnityPlayer.winmd UWP x64/Master incompleto na instalação Unity $version."
    }
    $stage = Join-Path "$il2cpp" ("uwp-player-{0}.tmp" -f [guid]::NewGuid())
    try {
        New-Item -ItemType Directory -Path "$stage" | Out-Null
        foreach ($name in $script:UwpPlayerFiles) {
            Copy-Item -LiteralPath (Join-Path "$source" "$name") -Destination (Join-Path "$stage" "$name")
        }
        Install-UwpPlayerFiles "$stage" "$dest"
    }
    finally {
        if (Test-Path -LiteralPath "$stage") { Remove-Item -LiteralPath "$stage" -Recurse }
    }
}
Assert-UwpPlayerFiles "$dest"
Write-Host "Baselib DLL, biblioteca e UnityPlayer.winmd UWP x64/Master validados na instalação Unity $version."
