<#
    Publica uma versao do Alfredo.

    .\Publicar.ps1                 empacota, assina e publica a versao do VERSION.txt
    .\Publicar.ps1 -SoPreparar     faz tudo menos subir para o GitHub

    Antes:
      1. Suba o numero em VERSION.txt.
      2. Escreva as notas em notas\<versao>.md (uma linha "- " por novidade).
      3. gh auth login (uma vez por maquina).

    O que sobe para o repositorio PUBLICO de versoes: o instalador, o
    latest.json assinado e as notas. Nunca codigo-fonte. O codigo vai para
    o repositorio de codigo (thgdsrbrANJOS/alfredo) com git push, separado disto.
#>
param(
    [switch] $SoPreparar
)

$ErrorActionPreference = 'Stop'

$raiz   = $PSScriptRoot
$repo   = 'thgdsrbrANJOS/alfredo-releases'
$versao = (Get-Content (Join-Path $raiz 'VERSION.txt') -Raw).Trim()
$tag    = "v$versao"
$notas  = Join-Path $raiz "notas\$versao.md"
$saida  = Join-Path $raiz "Publicado\$versao"

function Passo($texto) { Write-Host ''; Write-Host "== $texto" -ForegroundColor Cyan }

if ($versao -notmatch '^\d+\.\d+\.\d+$') { throw "VERSION.txt tem '$versao'; esperava algo como 2.1.0." }
if (-not (Test-Path $notas)) { throw "Faltam as notas: $notas" }

# Confere se a repo do repositorio publico conhece o dono que o painel usa.
$links = Get-Content (Join-Path $raiz 'painel\Servicos\Links.cs') -Raw
if ($links -notmatch [regex]::Escape("`"$($repo.Split('/')[0])`"")) {
    throw "Links.cs aponta para outro dono; ajuste `$repo aqui ou o Links.cs."
}

# ---------------------------------------------------- 1. versao do bot
Passo "Versao $versao no package.json do bot"

$pacote = Join-Path $raiz 'bot\package.json'
$texto  = [IO.File]::ReadAllText($pacote).TrimStart([char]0xFEFF)
$texto  = [regex]::Replace($texto, '"version":\s*"[^"]*"', "`"version`": `"$versao`"", 1)
[IO.File]::WriteAllText($pacote, $texto, [Text.UTF8Encoding]::new($false))

# ------------------------------------------------- 2. chave publica
Passo 'Conferindo a chave de assinatura'

$publicador = Join-Path $raiz 'ferramentas\Publicador'
dotnet build $publicador -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'O Publicador nao compilou.' }

$exePub = Join-Path $publicador 'bin\Release\net10.0-windows\Publicador.exe'
$publica = & $exePub publica
if ($LASTEXITCODE -ne 0) { throw 'Sem chave de assinatura nesta conta. Rode "Publicador chave" ou "Publicador importar".' }

if ((Get-Content (Join-Path $raiz 'painel\Servicos\ChavePublica.cs') -Raw) -notmatch [regex]::Escape($publica)) {
    throw 'A chave guardada nao e a que esta no ChavePublica.cs. O painel recusaria esta versao.'
}

# ----------------------------------------------------- 3. instalador
Passo 'Empacotando'

& (Join-Path $raiz 'instalador\empacotar.ps1')

$instalador = Join-Path $raiz "Instalar Alfredo $versao.exe"
if (-not (Test-Path $instalador)) { throw "O empacotar nao gerou $instalador." }

# O GitHub troca espaco por ponto no nome do anexo; mandamos sem espaco
# para o link do latest.json bater com o que fica la.
New-Item -ItemType Directory -Path $saida -Force | Out-Null
$anexo = Join-Path $saida "Instalar-Alfredo-$versao.exe"
Copy-Item $instalador $anexo -Force

# -------------------------------------------------------- 4. assinar
Passo 'Assinando o latest.json'

$latest = Join-Path $saida 'latest.json'
& $exePub assinar --instalador $anexo --notas $notas --saida $latest --nome-no-release (Split-Path $anexo -Leaf)
if ($LASTEXITCODE -ne 0) { throw 'A assinatura falhou.' }

if ($SoPreparar) {
    Write-Host ''
    Write-Host "Pronto para subir, em $saida" -ForegroundColor Green
    return
}

# --------------------------------------------------------- 5. publicar
Passo "Publicando $tag em $repo"

# Estas duas consultas escrevem no stderr quando a resposta e "nao": no
# Windows PowerShell, com Stop, isso viraria erro. Aqui so vale o codigo.
$ErrorActionPreference = 'Continue'

gh auth status 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'O gh nao esta logado. Rode: gh auth login' }

gh release view $tag --repo $repo 2>$null | Out-Null
if ($LASTEXITCODE -eq 0) { throw "O release $tag ja existe em $repo. Suba o VERSION.txt." }

$ErrorActionPreference = 'Stop'

gh release create $tag $anexo $latest `
    --repo $repo `
    --title "Alfredo $versao" `
    --notes-file $notas

if ($LASTEXITCODE -ne 0) { throw 'O gh release create falhou.' }

Write-Host ''
Write-Host "Publicado: https://github.com/$repo/releases/tag/$tag" -ForegroundColor Green
Write-Host 'Os paineis instalados vao achar a versao nova na proxima procura (ao abrir, ou a cada 6 h).'
