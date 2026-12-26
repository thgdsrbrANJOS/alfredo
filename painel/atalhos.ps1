# Cria (ou remove) os atalhos do Painel do Alfredo: Area de Trabalho, Menu
# Iniciar e inicializacao do Windows.
#
# Nao mexe no registro e nao precisa de administrador: sao arquivos .lnk em
# pastas do seu proprio usuario.
#
#   Instalar:  powershell -ExecutionPolicy Bypass -File atalhos.ps1
#   Remover:   powershell -ExecutionPolicy Bypass -File atalhos.ps1 -Remover

param([switch]$Remover)

$ErrorActionPreference = 'Stop'

$pasta = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe   = Join-Path $pasta 'bin\Release\net10.0-windows\AlfredoPainel.exe'
$icone = Join-Path $pasta 'Recursos\alfredo.ico'

$areaTrabalho = Join-Path ([Environment]::GetFolderPath('Desktop'))      'Painel do Alfredo.lnk'
$menuIniciar  = Join-Path ([Environment]::GetFolderPath('Programs'))     'Painel do Alfredo.lnk'
$inicializar  = Join-Path ([Environment]::GetFolderPath('Startup'))      'Painel do Alfredo.lnk'

# O atalho antigo, que abria o console do bot direto.
$antigoDesktop = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Alfredo.lnk'
$antigoStartup = Join-Path ([Environment]::GetFolderPath('Startup')) 'Alfredo.lnk'

if ($Remover) {
  foreach ($lnk in @($areaTrabalho, $menuIniciar, $inicializar)) {
    if (Test-Path $lnk) { Remove-Item $lnk -Force; Write-Host "Removido: $lnk" }
    else { Write-Host "Ja nao existia: $lnk" }
  }
  Write-Host ''
  Write-Host 'Atalhos removidos. O painel e o bot continuam na pasta, intactos.'
  return
}

if (-not (Test-Path $exe)) {
  throw "Nao achei o executavel em $exe. Compile antes com:  dotnet build -c Release"
}

$shell = New-Object -ComObject WScript.Shell

function New-AtalhoPainel {
  param($Caminho, $Descricao, $Estilo)

  $atalho = $shell.CreateShortcut($Caminho)
  $atalho.TargetPath       = $exe
  $atalho.WorkingDirectory = Split-Path -Parent $exe
  $atalho.Description      = $Descricao
  $atalho.WindowStyle      = $Estilo   # 1 = normal, 7 = minimizado
  if (Test-Path $icone) { $atalho.IconLocation = "$icone,0" }
  $atalho.Save()
  Write-Host "Criado: $Caminho"
}

New-AtalhoPainel -Caminho $areaTrabalho `
  -Descricao 'Painel de controle do Alfredo' -Estilo 1

New-AtalhoPainel -Caminho $menuIniciar `
  -Descricao 'Painel de controle do Alfredo' -Estilo 1

# Na inicializacao sobe minimizado: o painel se recolhe para a bandeja e,
# se a opcao estiver marcada nas configuracoes, ja chama o Alfredo.
New-AtalhoPainel -Caminho $inicializar `
  -Descricao 'Painel do Alfredo junto com o Windows' -Estilo 7

# Os atalhos da versao anterior abriam a janela preta do console. O painel
# cobre o mesmo caso com mais conforto, entao saem de cena.
foreach ($velho in @($antigoDesktop, $antigoStartup)) {
  if (Test-Path $velho) {
    Remove-Item $velho -Force
    Write-Host "Removido o atalho antigo de console: $velho"
  }
}

Write-Host ''
Write-Host 'Pronto.'
Write-Host '  - Area de Trabalho e Menu Iniciar: abrem o painel.'
Write-Host '  - Inicializacao: sobe junto com o Windows, direto na bandeja.'
Write-Host ''
Write-Host 'Para o Alfredo entrar em servico sozinho, marque nas configuracoes'
Write-Host 'do painel a opcao "Ligar o Alfredo ao abrir o painel".'
Write-Host ''
Write-Host 'Para desfazer:'
Write-Host '  powershell -ExecutionPolicy Bypass -File atalhos.ps1 -Remover'
