<#
Gera a pasta final do sistema (dist/Agendamento) do zero:

  Agendamento/
  ├── Instalador.exe
  ├── Desinstalador.exe
  └── app/
      ├── servidor/   executável do servidor (único, sem exigir .NET instalado)
      ├── config/     appsettings.json
      └── mobile/     Agendamento.apk (quando já tiver sido gerado)

Uso:  pwsh build/build-release.ps1 [-Versao 1.0.0] [-Apk caminho\Agendamento.apk]
Falha se encontrar na pasta final qualquer arquivo fora das regras (documentação, símbolos, scripts, código).
#>
param(
    [string] $Versao = "1.0.0",
    [string] $Apk = ""
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$raiz = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $raiz "dist/Agendamento"
$app = Join-Path $destino "app"
$temporaria = Join-Path $raiz "dist/.publicacao"

function Publicar([string] $projeto, [string] $saida) {
    Write-Host "Publicando $projeto..." -ForegroundColor Cyan
    dotnet publish (Join-Path $raiz "src/$projeto") `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --output $saida `
        -p:PublishSingleFile=true `
        -p:Version=$Versao `
        -p:DebugType=none `
        -p:SatelliteResourceLanguages=pt-BR `
        --nologo --verbosity quiet
    if ($LASTEXITCODE -ne 0) { throw "Falha ao publicar $projeto." }
}

function Remover-Sobras([string] $pasta) {
    # O SDK web ainda gera web.config (IIS), que não usamos.
    Get-ChildItem $pasta -Recurse -File -Include "web.config" | Remove-Item -Force
}

function Validar-PastaFinal {
    $proibidas = @(".md", ".txt", ".pdb", ".xml", ".bat", ".cmd", ".ps1", ".cs", ".csproj", ".sln", ".razor", ".tmp", ".log", ".db")
    $erros = @()

    $naRaiz = Get-ChildItem $destino | Select-Object -ExpandProperty Name
    $permitidos = @("Instalador.exe", "Desinstalador.exe", "app")
    $erros += $naRaiz | Where-Object { $_ -notin $permitidos } | ForEach-Object { "Item não permitido na raiz: $_" }

    $erros += Get-ChildItem $destino -Recurse -File |
        Where-Object { $_.Extension.ToLowerInvariant() -in $proibidas } |
        ForEach-Object { "Arquivo proibido: $($_.FullName.Substring($destino.Length + 1))" }

    $erros += Get-ChildItem $destino -Recurse -Directory |
        Where-Object { $_.Name -match '^(tests?|src|obj|bin|\.vs)$' } |
        ForEach-Object { "Pasta proibida: $($_.FullName.Substring($destino.Length + 1))" }

    if ($erros.Count -gt 0) {
        $erros | ForEach-Object { Write-Host $_ -ForegroundColor Red }
        throw "A pasta final tem $($erros.Count) item(ns) fora das regras."
    }
}

Remove-Item $destino, $temporaria -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path (Join-Path $app "servidor"), (Join-Path $app "config"), (Join-Path $app "mobile") | Out-Null

Publicar "Agendamento.Server" (Join-Path $app "servidor")
Publicar "Agendamento.Instalador" (Join-Path $temporaria "instalador")
Publicar "Agendamento.Desinstalador" (Join-Path $temporaria "desinstalador")

Copy-Item (Join-Path $temporaria "instalador/Instalador.exe") $destino
Copy-Item (Join-Path $temporaria "desinstalador/Desinstalador.exe") $destino
Copy-Item (Join-Path $raiz "src/Agendamento.Server/appsettings.json") (Join-Path $app "config")
Remove-Item $temporaria -Recurse -Force

if ($Apk -and (Test-Path $Apk)) {
    Copy-Item $Apk (Join-Path $app "mobile/Agendamento.apk")
} else {
    Write-Host "APK não informado: app/mobile ficará vazia." -ForegroundColor Yellow
}

Remover-Sobras $app
Validar-PastaFinal

Write-Host "`nPasta final pronta em $destino" -ForegroundColor Green
Get-ChildItem $destino -Recurse -File | ForEach-Object {
    "{0,10:N0} KB  {1}" -f ($_.Length / 1KB), $_.FullName.Substring($destino.Length + 1)
}
