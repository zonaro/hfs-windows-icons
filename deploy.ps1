Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$sourceDir = Join-Path $scriptDir "dist"
$pluginBinDir = Join-Path $sourceDir "bin"
$iconProjectDir = Join-Path $scriptDir "icon-extractor"
$destDir = "D:\hfs\plugins\windows-icons"

if (-not (Test-Path -LiteralPath $sourceDir -PathType Container)) {
    Write-Error "Erro: diretorio de origem nao encontrado: $sourceDir"
    exit 1
}

if (-not (Test-Path -LiteralPath $iconProjectDir -PathType Container)) {
    Write-Error "Erro: diretorio do projeto icon-extractor nao encontrado: $iconProjectDir"
    exit 1
}

if (-not (Test-Path -LiteralPath $pluginBinDir -PathType Container)) {
    New-Item -ItemType Directory -Path $pluginBinDir -Force | Out-Null
}

Write-Host "Compilando o icon extractor..."
Push-Location $iconProjectDir
try {
    dotnet publish -c Release -r win-x64 -o "$pluginBinDir" --self-contained false
}
finally {
    Pop-Location
}

$iconExtractor = Join-Path $pluginBinDir "IconExtractor.exe"
if (-not (Test-Path -LiteralPath $iconExtractor -PathType Leaf)) {
    Write-Error "Erro: IconExtractor.exe nao foi gerado em: $iconExtractor"
    exit 1
}

if (-not (Test-Path -LiteralPath $destDir -PathType Container)) {
    New-Item -ItemType Directory -Path $destDir -Force | Out-Null
}

# Copia o conteudo de dist para o diretorio de plugin alvo.
Copy-Item -Path (Join-Path $sourceDir "*") -Destination $destDir -Recurse -Force

Write-Host "Deploy concluido com sucesso."
Write-Host "Origem: $sourceDir"
Write-Host "Destino: $destDir"