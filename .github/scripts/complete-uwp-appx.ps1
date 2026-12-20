param(
    [Parameter(Mandatory)][string]$PackagePath,
    [Parameter(Mandatory)][string]$MakeAppx,
    [string]$ProjectVersionPath = 'ProjectSettings/ProjectVersion.txt',
    [string]$UnityRoot = 'C:/UnityEditor',
    [string]$UnityEditorDir = '',
    [string]$UltraPayload = ''
)

$ErrorActionPreference = 'Stop'

$versionLine = @(Select-String -LiteralPath $ProjectVersionPath -Pattern '^m_EditorVersion:\s*(\d+\.\d+\.\d+[a-z]\d+)\s*$')
if ($versionLine.Count -ne 1) { throw 'Versão exata do editor Unity não encontrada.' }
$version = $versionLine[0].Matches[0].Groups[1].Value
if ([string]::IsNullOrWhiteSpace($UnityEditorDir)) {
    $UnityEditorDir = Join-Path $UnityRoot "$version/Editor"
}
$runtime = Join-Path $UnityEditorDir 'Data/PlaybackEngines/MetroSupport/Players/UAP/il2cpp/x64/Master/UnityPlayer.dll'
if (-not (Test-Path -LiteralPath $runtime -PathType Leaf)) {
    throw "UnityPlayer.dll UWP x64/Master não foi preparada no host: $runtime"
}
$package = (Get-Item -LiteralPath $PackagePath).FullName
if (-not (Test-Path -LiteralPath $MakeAppx -PathType Leaf)) { throw 'MakeAppx não encontrado no Windows SDK.' }

function Update-StartupManifest([string]$ManifestPath) {
    $doc = [Xml.XmlDocument]::new()
    $doc.Load($ManifestPath)
    $ns = 'http://schemas.microsoft.com/appx/manifest/foundation/windows10'
    if ($doc.DocumentElement.LocalName -cne 'Package' -or $doc.DocumentElement.NamespaceURI -cne $ns) {
        throw 'Manifesto UWP não reconhecido.'
    }
    $mgr = [Xml.XmlNamespaceManager]::new($doc.NameTable)
    $mgr.AddNamespace('f', $ns)
    $query = '/f:Package/f:Extensions/f:Extension[@Category="windows.activatableClass.inProcessServer"]'
    $registrations = @($doc.SelectNodes("$query/f:InProcessServer/f:ActivatableClass[@ActivatableClassId='UnityPlayer.AppCallbacks']", $mgr))
    if ($registrations.Count -gt 0) {
        $path = $registrations[0].ParentNode.SelectSingleNode('f:Path', $mgr)
        if ($registrations.Count -ne 1 -or -not $path -or $path.InnerText -ine 'UnityPlayer.dll') {
            throw 'Manifesto tem um registro conflitante de UnityPlayer.AppCallbacks.'
        }
        return
    }
    $servers = @($doc.SelectNodes("$query/f:InProcessServer", $mgr) | Where-Object {
        $path = $_.SelectSingleNode('f:Path', $mgr)
        $path -and $path.InnerText -ieq 'UnityPlayer.dll'
    })
    if ($servers.Count -gt 1) { throw 'Manifesto tem mais de um servidor UnityPlayer.dll.' }
    if ($servers.Count -eq 1) {
        $server = $servers[0]
    } else {
        $extensions = $doc.SelectSingleNode('/f:Package/f:Extensions', $mgr)
        if (-not $extensions) {
            $extensions = $doc.CreateElement('Extensions', $ns)
            $metadata = $doc.SelectSingleNode('/f:Package/*[local-name()="Metadata"]', $mgr)
            [void]$doc.DocumentElement.InsertBefore($extensions, $metadata)
        }
        $extension = $doc.CreateElement('Extension', $ns)
        $extension.SetAttribute('Category', 'windows.activatableClass.inProcessServer')
        [void]$extensions.AppendChild($extension)
        $server = $doc.CreateElement('InProcessServer', $ns)
        [void]$extension.AppendChild($server)
        $path = $doc.CreateElement('Path', $ns)
        $path.InnerText = 'UnityPlayer.dll'
        [void]$server.AppendChild($path)
    }
    $class = $doc.CreateElement('ActivatableClass', $ns)
    $class.SetAttribute('ActivatableClassId', 'UnityPlayer.AppCallbacks')
    $class.SetAttribute('ThreadingModel', 'both')
    [void]$server.AppendChild($class)
    $doc.Save($ManifestPath)
}

# Normalize the unsigned MSBuild output BEFORE the existing signing step.
$source = [IO.Compression.ZipFile]::OpenRead($package)
try {
    if ($source.GetEntry('AppxSignature.p7x')) { throw 'Esperava o APPX original sem assinatura.' }
}
finally { $source.Dispose() }

$stage = Join-Path ([IO.Path]::GetTempPath()) ("costa-uwp-package-" + [guid]::NewGuid())
try {
    New-Item -Path $stage -ItemType Directory | Out-Null
    $payload = Join-Path $stage 'payload'
    $output = Join-Path $stage 'CostaLivre2.appx'
    & $MakeAppx unpack /p $package /d $payload
    if ($LASTEXITCODE -ne 0) { throw 'MakeAppx não conseguiu abrir o pacote UWP.' }
    Copy-Item -LiteralPath $runtime -Destination (Join-Path $payload 'UnityPlayer.dll') -Force
    Update-StartupManifest (Join-Path $payload 'AppxManifest.xml')
    if ($UltraPayload) {
        $ultra = Join-Path $UltraPayload 'CL2-ULTRA'
        if (-not (Test-Path -LiteralPath (Join-Path $ultra 'manifest.txt') -PathType Leaf)) {
            throw "Pacote Ultra Xbox não preparado: $ultra"
        }
        $streaming = Join-Path $payload 'Data/StreamingAssets'
        $destino = Join-Path $streaming 'CL2-ULTRA'
        if (Test-Path -LiteralPath $destino) { throw 'O APPX original já contém uma pasta CL2-ULTRA.' }
        New-Item -Path $streaming -ItemType Directory -Force | Out-Null
        Copy-Item -LiteralPath $ultra -Destination $destino -Recurse
    }

    # MakeAppx regenerates container metadata; retain the PRI and game payload.
    foreach ($relative in @('[Content_Types].xml', 'AppxBlockMap.xml', 'AppxMetadata/CodeIntegrity.cat')) {
        $generated = Join-Path $payload $relative
        if (Test-Path -LiteralPath $generated -PathType Leaf) { Remove-Item -LiteralPath $generated }
    }
    & $MakeAppx pack /d $payload /p $output
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $output -PathType Leaf)) {
        throw 'MakeAppx falhou ao remontar o APPX com UnityPlayer.dll.'
    }
    Copy-Item -LiteralPath $output -Destination $package -Force
    Write-Host "APPX preparado para assinatura: UnityPlayer.dll UWP x64 e AppCallbacks registrados."
}
finally {
    if (Test-Path -LiteralPath $stage -PathType Container) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
