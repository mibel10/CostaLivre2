<#
.SYNOPSIS
    Script de build automatizado do Costa Livre 2 para Android, Windows, Linux e Xbox em Dev Mode (UWP .appx).
.EXAMPLE
    .\build.ps1 -Target windows
    .\build.ps1 -Target xbox
    .\build.ps1 -Target xbox -DevModePackage # mesma preparação da CI; certificado de teste
    .\build.ps1 -Target all
#>
param(
    [ValidateSet("menu", "android", "windows", "linux", "xbox", "all")]
    [string]$Target = "menu",
    [string]$UnityPath = "",
    [switch]$PackageOnly,
    [switch]$DevModePackage,
    [string]$XboxUltraPayload = ""
)

$ErrorActionPreference = "Stop"
if ($PackageOnly -and $Target -ne "xbox") { throw "PackageOnly exige -Target xbox." }
if ($DevModePackage -and $Target -notin @("xbox", "all")) {
    throw "DevModePackage exige -Target xbox ou -Target all."
}
if ($XboxUltraPayload -and (($Target -notin @("xbox", "all")) -or (-not ($PackageOnly -or $DevModePackage)))) {
    throw "XboxUltraPayload exige empacotamento Xbox Dev Mode."
}
$ProjectRoot = $PSScriptRoot
$BuildsDir = Join-Path $ProjectRoot "Builds"
New-Item -ItemType Directory -Force -Path $BuildsDir | Out-Null

function Resolve-UnityExe {
    if ($UnityPath -and (Test-Path -LiteralPath "$UnityPath" -PathType Leaf)) { return $UnityPath }
    $versionFile = Join-Path $ProjectRoot "ProjectSettings\ProjectVersion.txt"
    $editorVersion = "6000.3.29f1"
    if (Test-Path $versionFile) {
        $match = Select-String -Path $versionFile -Pattern "m_EditorVersion:\s*(.+)" | Select-Object -First 1
        if ($match) { $editorVersion = $match.Matches.Groups[1].Value.Trim() }
    }
    $candidates = @(
        "C:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe",
        "D:\Program Files\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe",
        "$env:LOCALAPPDATA\Programs\Unity\Hub\Editor\$editorVersion\Editor\Unity.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    throw "Unity $editorVersion nao encontrado. Informe -UnityPath 'C:\...\Unity.exe'."
}

function Resolve-MSBuild {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) { return $found }
    }
    throw "MSBuild nao encontrado. Instale o Visual Studio com suporte a UWP/C++."
}

function Resolve-BuildOutput([string]$Configured, [string]$Default) {
    $path = if ([string]::IsNullOrWhiteSpace($Configured)) { $Default } else { $Configured }
    if (-not [IO.Path]::IsPathRooted($path)) { $path = Join-Path "$ProjectRoot" "$path" }
    return [IO.Path]::GetFullPath($path)
}

function Assert-BuildFile([string]$Path) {
    if (-not (Test-Path -LiteralPath "$Path" -PathType Leaf) -or (Get-Item -LiteralPath "$Path").Length -eq 0) {
        throw "Arquivo da build ausente ou vazio: $Path"
    }
}

function Assert-PlayerOutput([string]$BuildTarget, [string]$OutputPath) {
    Assert-BuildFile "$OutputPath"
    if ($BuildTarget -eq "Android") { return }
    $dir = [IO.Path]::GetDirectoryName($OutputPath)
    $stem = [IO.Path]::GetFileNameWithoutExtension($OutputPath)
    $motor = if ($BuildTarget -eq "Win64") { "UnityPlayer.dll" } else { "UnityPlayer.so" }
    Assert-BuildFile (Join-Path "$dir" "$motor")
    Assert-BuildFile (Join-Path "$dir" "${stem}_Data/globalgamemanagers")
}

function Get-UwpSolution([string]$Directory) {
    if (-not (Test-Path -LiteralPath "$Directory" -PathType Container)) {
        throw "Diretório UWP ausente: $Directory"
    }
    $solutions = @(Get-ChildItem -LiteralPath "$Directory" -Filter "*.sln" -File)
    if ($solutions.Count -ne 1) { throw "Esperava uma solução UWP em $Directory." }
    Assert-BuildFile "$($solutions[0].FullName)"
    return $solutions[0]
}

function Invoke-UnityBuild([string]$BuildTarget, [string]$Method, [string]$LogName,
    [string]$DefaultOutput, [string]$ReportTarget) {
    $unity = Resolve-UnityExe
    $log = Join-Path "$BuildsDir" "$LogName"
    $outputVar = if ($BuildTarget -eq "WSAPlayer") { "COSTA_UWP_OUTPUT" } else { "COSTA_BUILD_OUTPUT" }
    $configured = [Environment]::GetEnvironmentVariable($outputVar, "Process")
    $output = Resolve-BuildOutput "$configured" "$DefaultOutput"
    Write-Host "`n==> Iniciando Unity ($BuildTarget -> $Method)..." -ForegroundColor Cyan
    Write-Host "    Log: $log"
    $args = @(
        "-batchmode",
        "-nographics",
        "-quit",
        "-projectPath", "`"$ProjectRoot`"",
        "-buildTarget", $BuildTarget,
        "-executeMethod", $Method,
        "-logFile", "`"$log`""
    )
    # Correlaciona o relatório a esta execução e ao caminho escolhido pelo wrapper.
    if (Test-Path -LiteralPath "$log") { Remove-Item -LiteralPath "$log" -Force }
    try {
        [Environment]::SetEnvironmentVariable($outputVar, $output, "Process")
        $proc = Start-Process -FilePath "$unity" -ArgumentList $args -Wait -PassThru
    }
    finally {
        [Environment]::SetEnvironmentVariable($outputVar, $configured, "Process")
    }
    if ($proc.ExitCode -ne 0) {
        Write-Host "ERRO: Unity falhou (codigo $($proc.ExitCode)). Ultimas linhas do log:" -ForegroundColor Red
        if (Test-Path -LiteralPath "$log" -PathType Leaf) { Get-Content -LiteralPath "$log" -Tail 40 }
        exit $proc.ExitCode
    }
    $report = if ($BuildTarget -eq "WSAPlayer") {
        "UWP Visual Studio project generated at $output ("
    } else {
        "$ReportTarget build saved at $output ("
    }
    if (-not (Test-Path -LiteralPath "$log" -PathType Leaf)) {
        throw "Unity terminou sem registrar relatório em $log."
    }
    $saved = Select-String -LiteralPath "$log" -SimpleMatch "$report" | Select-Object -Last 1
    if (-not $saved) { throw "Unity terminou sem relatório de sucesso para $output." }
    if ($BuildTarget -eq "WSAPlayer") {
        $null = Get-UwpSolution "$output"
    } else {
        Assert-PlayerOutput "$BuildTarget" "$output"
    }
    Write-Host "OK: Unity concluiu $BuildTarget." -ForegroundColor Green
    Write-Host $saved.Line -ForegroundColor Green
}

function Build-Android {
    Invoke-UnityBuild "Android" "CostaLivre.Editor.CostaPlatformBuild.Android" "build_android.log" "Builds/Android/CostaLivre2.apk" "Android"
}

function Build-Windows {
    Invoke-UnityBuild "Win64" "CostaLivre.Editor.CostaPlatformBuild.Windows" "build_windows.log" "Builds/Windows/CostaLivre2.exe" "StandaloneWindows64"
}

function Build-Linux {
    Invoke-UnityBuild "Linux64" "CostaLivre.Editor.CostaPlatformBuild.Linux" "build_linux.log" "Builds/Linux/CostaLivre2.x86_64" "StandaloneLinux64"
}

function Build-XboxUwp {
    $msbuild = Resolve-MSBuild
    $prepareDevMode = $PackageOnly -or $DevModePackage
    $kit = $null
    if ($prepareDevMode) {
        $kit = & (Join-Path $PSScriptRoot '.github/scripts/find-uwp-sdk.ps1')
    }
    if (-not $PackageOnly) {
        Invoke-UnityBuild "WSAPlayer" "CostaLivre.Editor.CostaUwpBuild.BuildUwp" "build_xbox_uwp.log" "Builds/UWP" "WSAPlayer"
    }
    $uwpDir = Resolve-BuildOutput "$env:COSTA_UWP_OUTPUT" "Builds/UWP"
    $sln = (Get-UwpSolution "$uwpDir").FullName
    $pkgDir = Join-Path $uwpDir "AppPackagesAppx"
    # O modo normal continua usando a assinatura configurada no projeto.
    # CI/DevModePackage só assinam novamente depois de aplicar a correção.
    $signWithProject = (-not $prepareDevMode).ToString().ToLowerInvariant()
    $tempoMSBuild = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "`n==> Empacotando .appx via MSBuild..." -ForegroundColor Cyan
    & $msbuild $sln /t:Build /m `
        /p:Configuration=Master `
        /p:Platform=x64 `
        /p:UapAppxPackageBuildMode=SideloadOnly `
        /p:AppxBundle=Never `
        /p:AppxPackageExtension=.appx `
        /p:GenerateAppxPackageOnBuild=true `
        "/p:AppxPackageDir=$pkgDir" `
        "/p:AppxPackageSigningEnabled=$signWithProject" `
        /v:minimal
    $msbuildExit = $LASTEXITCODE
    $tempoMSBuild.Stop()
    Write-Host "Tempo MSBuild UWP: $($tempoMSBuild.Elapsed)"
    if ($msbuildExit -ne 0) {
        Write-Host "ERRO: MSBuild falhou ao gerar o .appx." -ForegroundColor Red
        exit $msbuildExit
    }
    $packages = @(Get-ChildItem -LiteralPath $pkgDir -Filter "*.appx" -File -Recurse |
        Where-Object { $_.DirectoryName -notmatch '[\\/]Dependencies([\\/]|$)' })
    if ($packages.Count -ne 1) { throw "Esperava um pacote .appx do jogo em $pkgDir." }
    if ($prepareDevMode) {
        $tempoDevMode = [Diagnostics.Stopwatch]::StartNew()
        $manifest = Get-ChildItem -LiteralPath $uwpDir -Filter "Package.appxmanifest" -File -Recurse | Select-Object -First 1
        if (-not $manifest) { throw "Manifesto UWP não encontrado em $uwpDir." }
        $document = [xml](Get-Content -LiteralPath $manifest.FullName -Raw)
        $publisher = $document.Package.Identity.Publisher
        if (-not $publisher) { throw "O manifesto UWP não informa o publicador." }
        $packageArgs = @{
            PackagePath = $packages[0].FullName
            MakeAppx = $kit.MakeAppx
            ProjectVersionPath = Join-Path $PSScriptRoot 'ProjectSettings/ProjectVersion.txt'
        }
        if ($XboxUltraPayload) { $packageArgs.UltraPayload = $XboxUltraPayload }
        if (-not $PackageOnly) {
            $packageArgs.UnityEditorDir = Split-Path -Parent (Resolve-UnityExe)
        }
        & (Join-Path $PSScriptRoot '.github/scripts/complete-uwp-appx.ps1') @packageArgs

        $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $publisher `
            -CertStoreLocation "Cert:\CurrentUser\My" -HashAlgorithm SHA256
        try {
            & $kit.SignTool sign /fd SHA256 /sha1 "$($cert.Thumbprint)" "$($packages[0].FullName)"
            if ($LASTEXITCODE -ne 0) { throw "Falha ao assinar o pacote de teste do Xbox." }
            $publicCert = Join-Path $packages[0].DirectoryName "CostaLivre2-Test.cer"
            Export-Certificate -Cert $cert -FilePath $publicCert | Out-Null
        }
        finally {
            Remove-Item -LiteralPath "Cert:\CurrentUser\My\$($cert.Thumbprint)"
        }
        $tempoDevMode.Stop()
        Write-Host "Tempo preparo + assinatura Dev Mode: $($tempoDevMode.Elapsed)"
    }
    Write-Host "APPX gerado em: $pkgDir" -ForegroundColor Green
}

if ($Target -eq "menu") {
    Write-Host "========================================" -ForegroundColor Yellow
    Write-Host "  COSTA LIVRE 2 - GERADOR DE BUILDS" -ForegroundColor Yellow
    Write-Host "========================================" -ForegroundColor Yellow
    Write-Host "1) Windows (x64)"
    Write-Host "2) Linux (x64)"
    Write-Host "3) Android (APK)"
    Write-Host "4) Xbox UWP Dev Mode (.appx)"
    Write-Host "5) Todas as plataformas (Windows, Linux, Android, Xbox UWP)"
    $choice = Read-Host "Escolha uma opcao [1-5]"
    $Target = switch ($choice) {
        "1" { "windows" }
        "2" { "linux" }
        "3" { "android" }
        "4" { "xbox" }
        "5" { "all" }
        default { Write-Host "Opcao invalida."; exit 1 }
    }
}

switch ($Target) {
    "android"     { Build-Android }
    "windows"     { Build-Windows }
    "linux"       { Build-Linux }
    "xbox"        { Build-XboxUwp }
    "all" {
        if (-not [string]::IsNullOrWhiteSpace($env:COSTA_BUILD_OUTPUT)) {
            throw "COSTA_BUILD_OUTPUT define um arquivo único. Remova a variável para -Target all ou faça uma build por vez com destinos diferentes."
        }
        Build-Windows
        Build-Linux
        Build-Android
        Build-XboxUwp
    }
}
