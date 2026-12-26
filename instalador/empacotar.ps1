<#
    Monta o instalador num unico .exe.

    .\empacotar.ps1

    Tres passos: publica o painel, costura a carga num zip, e compila o
    instalador com esse zip embutido. O resultado vai para a raiz do
    projeto, pronto para copiar num pen drive.

    O painel sai self-contained de proposito: a maquina de destino pode nao
    ter o .NET, e um instalador que pede pre-requisito para rodar a si
    mesmo nao e um instalador.
#>

$ErrorActionPreference = 'Stop'

$raiz       = Split-Path -Parent $PSScriptRoot
$instalador = Join-Path $raiz 'instalador'
$painel     = Join-Path $raiz 'painel'
$bot        = Join-Path $raiz 'bot'

$trabalho = Join-Path $env:TEMP ('alfredo-carga-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$zip      = Join-Path $instalador 'Recursos\carga.zip'

function Passo($texto) {
    Write-Host ''
    Write-Host "== $texto" -ForegroundColor Cyan
}

# ---------------------------------------------------------------- 0. limpar
Passo 'Fechando o que estiver rodando'

# So as copias que rodam de dentro do projeto (bin\Debug, bin\Release):
# essas seguram arquivos que a compilacao vai reescrever. O painel instalado
# em Arquivos de Programas fica em paz.
foreach ($nome in @('AlfredoPainel', 'Instalar Alfredo')) {
    Get-Process -Name $nome -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and $_.Path.StartsWith($raiz, [StringComparison]::OrdinalIgnoreCase) } |
        ForEach-Object {
        Write-Host "   fechando $($_.ProcessName) ($($_.Id))"
        $_.Kill()
        $_.WaitForExit(5000) | Out-Null
    }
}

# ------------------------------------------------------- 1. publicar painel
Passo 'Publicando o painel'

$saidaPainel = Join-Path $trabalho 'painel'

dotnet publish $painel `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:PublishReadyToRun=true `
    -p:DebugType=none `
    -p:GenerateDocumentationFile=false `
    -o $saidaPainel

if ($LASTEXITCODE -ne 0) { throw "A publicacao do painel falhou ($LASTEXITCODE)." }

# O .pdb e as linguagens que nao usamos so engordam a carga.
Get-ChildItem $saidaPainel -Filter *.pdb -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

# -------------------------------------------------------- 2. copiar o bot
Passo 'Copiando o codigo do bot'

$saidaBot = Join-Path $trabalho 'bot'
New-Item -ItemType Directory -Path $saidaBot -Force | Out-Null

# O que NAO vai: dependencias (o npm baixa na maquina de destino), segredos
# e marcadores de estado.
robocopy $bot $saidaBot /E /NFL /NDL /NJH /NJS /NP `
    /XD node_modules emojis `
    /XF .env .env.local .icones-versao *.log | Out-Null

if ($LASTEXITCODE -ge 8) { throw "O robocopy falhou ($LASTEXITCODE)." }

# Conferencia: um .env que escapasse iria para dentro do instalador. O
# .env.example fica — e so um modelo de linhas comentadas.
Get-ChildItem $saidaBot -Recurse -Force |
    Where-Object { $_.Name -in '.env', '.env.local' -or $_.Extension -eq '.log' } |
    ForEach-Object {
        Write-Host "   removendo $($_.Name)" -ForegroundColor Yellow
        Remove-Item $_.FullName -Force
    }

if (Test-Path (Join-Path $saidaBot 'node_modules')) {
    Remove-Item (Join-Path $saidaBot 'node_modules') -Recurse -Force
}

# ------------------------------------------------------------ 3. zipar
Passo 'Montando a carga'

New-Item -ItemType Directory -Path (Split-Path $zip) -Force | Out-Null
if (Test-Path $zip) { Remove-Item $zip -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $trabalho, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "   carga.zip: $mb MB"

# ------------------------------------------------- 4. publicar instalador
Passo 'Compilando o instalador'

$saidaInst = Join-Path $trabalho 'instalador'

dotnet publish $instalador `
    -c Release `
    -o $saidaInst `
    -p:DebugType=none

if ($LASTEXITCODE -ne 0) { throw "A compilacao do instalador falhou ($LASTEXITCODE)." }

# ------------------------------------------------------------ 5. entregar
Passo 'Entregando'

# A versao mora num lugar so: VERSION.txt, na raiz (lido tambem pelo
# Directory.Build.props na hora de compilar).
$versao = (Get-Content (Join-Path $raiz 'VERSION.txt') -Raw).Trim()

$final = Join-Path $raiz "Instalar Alfredo $versao.exe"
Copy-Item (Join-Path $saidaInst 'Instalar Alfredo.exe') $final -Force

Remove-Item $trabalho -Recurse -Force -ErrorAction SilentlyContinue

$tamanho = [math]::Round((Get-Item $final).Length / 1MB, 1)

Write-Host ''
Write-Host "Pronto: $final ($tamanho MB)" -ForegroundColor Green
Write-Host 'Copie esse arquivo para a outra maquina e clique duas vezes.'
