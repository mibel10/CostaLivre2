param(
    [string]$ProjectVersionPath = 'ProjectSettings/ProjectVersion.txt',
    [string]$UnityRoot = 'C:/UnityEditor',
    [string]$UwpOutput = 'Builds/UWP'
)

$ErrorActionPreference = 'Stop'
$script:MandatoryOutput = $PSBoundParameters.ContainsKey('UwpOutput')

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

$script:UwpPlayerFiles = @('baselib.dll.lib', 'baselib.dll', 'UnityPlayer.winmd', 'UnityPlayer.dll')

function Assert-NativeDllX64([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $reader = [IO.BinaryReader]::new($stream)
        if ($stream.Length -lt 64 -or $reader.ReadUInt16() -ne 0x5A4D) {
            throw "DLL UWP não possui cabeçalho MZ válido: $Path"
        }
        $stream.Position = 0x3C
        $peOffset = $reader.ReadUInt32()
        if ($peOffset -lt 64 -or $peOffset -gt $stream.Length - 26) {
            throw "DLL UWP possui cabeçalho PE truncado ou inválido: $Path"
        }
        $stream.Position = $peOffset
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) {
            throw "DLL UWP não é um PE x64/AMD64: $Path"
        }
        $stream.Position = $peOffset + 20
        $optionalSize = $reader.ReadUInt16()
        $characteristics = $reader.ReadUInt16()
        if ($optionalSize -lt 112 -or ($peOffset + 24L + $optionalSize) -gt $stream.Length -or
            ($characteristics -band 0x2000) -eq 0 -or $reader.ReadUInt16() -ne 0x20B) {
            throw "DLL UWP não é uma DLL PE32+ válida: $Path"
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
    Assert-NativeDllX64 (Join-Path "$Directory" 'baselib.dll')
    Assert-UnityPlayerWinmd (Join-Path "$Directory" 'UnityPlayer.winmd')
    Assert-NativeDllX64 (Join-Path "$Directory" 'UnityPlayer.dll')
}

function Install-UwpPlayerFiles([string]$Source, [string]$Destination) {
    Assert-UwpPlayerFiles "$Source"
    New-Item -ItemType Directory -Path "$Destination" -Force | Out-Null
    foreach ($name in $script:UwpPlayerFiles) {
        Move-Item -LiteralPath (Join-Path "$Source" "$name") -Destination (Join-Path "$Destination" "$name") -Force
    }
}

# A solução é criada no contêiner, mas o compilador e o gerador do APPX rodam no host.
# Deixe o MSBuild resolver propriedades, imports e Condition (inclusive Debug/ARM64).
# Sem -target, -getItem (MSBuild >= 17.8) só avalia: não executa uma segunda build.
function Get-UwpRuntimeFiles([string]$Version, [string]$Output) {
    if (-not (Test-Path -LiteralPath "$Output" -PathType Container)) {
        if ($env:GITHUB_WORKSPACE -or $script:MandatoryOutput) {
            throw "Saída UWP não encontrada: $Output"
        }
        # Uso isolado para validar apenas os binários do player, sem solução gerada.
        return
    }

    $solutions = @(Get-ChildItem -LiteralPath "$Output" -File -Filter '*.sln')
    if ($solutions.Count -ne 1) { throw "Esperava uma solução UWP em $Output." }
    $solution = $solutions[0]
    $projects = @(Get-ChildItem -LiteralPath "$Output" -File -Filter '*.vcxproj' -Recurse |
        Where-Object { Select-String -LiteralPath $_.FullName -Pattern 'Package\.appxmanifest|UnityPlayer\.winmd|AgilitySdk|C:[\\/]UnityEditor[\\/]' -Quiet })
    if (-not $projects.Count) { throw 'Projeto do player UWP não encontrado para a verificação do APPX.' }

    $vswhere = Join-Path ([Environment]::GetEnvironmentVariable('ProgramFiles(x86)')) 'Microsoft Visual Studio/Installer/vswhere.exe'
    $tools = @(& "$vswhere" -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe')
    $msbuild = $tools | Select-Object -First 1
    if ($LASTEXITCODE -ne 0 -or -not $msbuild -or -not (Test-Path -LiteralPath "$msbuild" -PathType Leaf)) {
        throw 'MSBuild não encontrado para avaliar os projetos UWP.'
    }

    $required = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    # A geração de payload também pode acrescentar arquivos por target, depois da avaliação.
    # Dependência comprovada pelo MSB3819 no editor 6000.3.29f1 (build Xbox #55).
    if ($Version -eq '6000.3.29f1') { [void]$required.Add('External/AgilitySdk/x64/D3D12Core.dll') }
    $prefix = "C:/UnityEditor/$Version/Editor/Data/PlaybackEngines/MetroSupport/"
    $kinds = 'None,Content,DeploymentContent,Reference,NativeReference,WinMDReference,CopyFileToFolders,Image,Media,Library,CustomBuild'
    $pkgDir = Join-Path "$($solution.DirectoryName)" 'AppPackagesAppx'
    $solutionDir = $solution.DirectoryName.Replace('\','/') + '/'
    foreach ($project in $projects) {
        # Mesmas propriedades de Build-XboxUwp -PackageOnly. SDK e toolset vêm do .vcxproj.
        $out = @(& "$msbuild" "$($project.FullName)" -nologo -verbosity:quiet "-getItem:$kinds" `
            '-p:Configuration=Master' '-p:Platform=x64' "-p:SolutionDir=$solutionDir" `
            "-p:SolutionPath=$($solution.FullName)" '-p:UapAppxPackageBuildMode=SideloadOnly' `
            '-p:AppxBundle=Never' '-p:AppxPackageExtension=.appx' '-p:GenerateAppxPackageOnBuild=true' `
            "-p:AppxPackageDir=$pkgDir" '-p:AppxPackageSigningEnabled=false')
        if ($LASTEXITCODE -ne 0) {
            $out | Select-Object -First 10 | Write-Host
            throw "Falha ao avaliar $($project.Name) em Master/x64."
        }
        # Eventuais avisos do toolset antes do JSON não invalidam uma avaliação bem-sucedida.
        $json = $out -join "`n"
        $open = $json.IndexOf('{')
        $close = $json.LastIndexOf('}')
        if ($open -lt 0 -or $close -le $open) { throw "MSBuild sem JSON para $($project.Name)." }
        $items = ($json.Substring($open, $close - $open + 1) | ConvertFrom-Json -AsHashtable).Items
        if ($items -isnot [Collections.IDictionary] -or -not $items.Count) {
            throw "MSBuild sem itens para $($project.Name)."
        }
        foreach ($group in $items.Values) {
            foreach ($item in $group) {
                # Itens de outras arquiteturas podem permanecer no projeto, mas sem implantação.
                if ($item.ExcludedFromBuild -eq 'true' -or $item.DeploymentContent -eq 'false') { continue }
                foreach ($value in @($item.FullPath, $item.HintPath, $item.Identity)) {
                    if (-not $value) { continue }
                    $path = ([string]$value).Replace('\','/')
                    if (-not $path.StartsWith('C:/UnityEditor/', [StringComparison]::OrdinalIgnoreCase) -or
                        $path -notmatch '\.(dll|lib|winmd)$') { continue }
                    if (-not $path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
                        throw "Referência fora do módulo UWP esperado: $path"
                    }
                    $relative = $path.Substring($prefix.Length)
                    if ($relative -in @('Players/UAP/il2cpp/x64/Master/baselib.dll',
                        'Players/UAP/il2cpp/x64/Master/baselib.dll.lib',
                        'Players/UAP/il2cpp/x64/Master/UnityPlayer.winmd',
                        'Players/UAP/il2cpp/x64/Master/UnityPlayer.dll')) { continue }
                    # Só binários de distribuição x64 nos dois diretórios permitidos.
                    if ($relative -notmatch '^(?:External/[a-z0-9_-][a-z0-9_.-]*/x64|Players/UAP/il2cpp/x64/Master)/[a-z0-9_-][a-z0-9_.-]*\.dll$' -or
                        $relative -match '/\.{1,2}/') {
                        throw "Referência do editor fora da lista permitida para o APPX x64: $path"
                    }
                    [void]$required.Add($relative)
                }
            }
        }
    }
    return $required
}

function Assert-UwpRuntimes([string]$Metro, [string[]]$Files) {
    foreach ($file in $Files) {
        $target = Join-Path "$Metro" "$file"
        Assert-NativeDllX64 "$target"
        Write-Host "Dependência UWP validada: $file (PE x64)."
    }
}

# GameCI usa um container Windows; o MSBuild roda no host e espera o mesmo caminho.
function Copy-UwpPlayerFromGameCiImage([string]$Version, [string]$Destination, [string]$Metro, [string[]]$Files) {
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
            # Não instalar um conjunto parcial se um dos arquivos do APPX estiver ausente.
            Assert-UwpPlayerFiles "$candidate"
            $missing = @()
            foreach ($relative in $Files) {
                $download = Join-Path "$stage" "$relative"
                New-Item -ItemType Directory -Path (Split-Path -Parent "$download") -Force | Out-Null
                $source = '{0}:C:/UnityEditor/{1}/Editor/Data/PlaybackEngines/MetroSupport/{2}' -f $container, $Version, $relative
                & docker cp "$source" "$download" | Out-Host
                if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath "$download" -PathType Leaf)) {
                    $missing += $relative
                }
            }
            if ($missing.Count) { throw "Dependências UWP ausentes na imagem ${image}: $($missing -join ', ')." }
            Assert-UwpRuntimes "$stage" $Files
            Install-UwpPlayerFiles "$candidate" "$Destination"
            foreach ($relative in $Files) {
                $target = Join-Path "$Metro" "$relative"
                New-Item -ItemType Directory -Path (Split-Path -Parent "$target") -Force | Out-Null
                Move-Item -LiteralPath (Join-Path "$stage" "$relative") -Destination "$target" -Force
            }
            Write-Host "Player UWP x64/Master da imagem GameCI $Version instalado no host (inclui UnityPlayer.dll)."
            return
        }
        throw "Conjunto do player UWP x64/Master, incluindo UnityPlayer.dll, incompleto nos dois layouts da imagem $image."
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
        $metro = Join-Path "$unity" 'Editor/Data/PlaybackEngines/MetroSupport'
        $required = @(Get-UwpRuntimeFiles "$version" "$UwpOutput")
        if ($required.Count -or -not (Test-UwpPlayerFiles "$containerDest")) {
            Copy-UwpPlayerFromGameCiImage "$version" "$containerDest" "$metro" $required
        }
        Assert-UwpPlayerFiles "$containerDest"
        Assert-UwpRuntimes "$metro" $required
        Write-Host "Player UWP x64/Master validado no host (inclui UnityPlayer.dll)."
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
        throw "Conjunto do player UWP x64/Master, incluindo UnityPlayer.dll, incompleto na instalação Unity $version."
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
Write-Host "Player UWP x64/Master validado na instalação Unity $version (inclui UnityPlayer.dll)."
