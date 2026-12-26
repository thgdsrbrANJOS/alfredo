# Cria (ou remove) o atalho do Alfredo na Area de Trabalho e na inicializacao
# do Windows. Nao mexe no registro e nao precisa de administrador: sao apenas
# dois arquivos .lnk em pastas do seu usuario.
#
#   Instalar:  powershell -ExecutionPolicy Bypass -File atalhos.ps1
#   Remover:   powershell -ExecutionPolicy Bypass -File atalhos.ps1 -Remover

param([switch]$Remover)

$ErrorActionPreference = 'Stop'

$pasta     = Split-Path -Parent $MyInvocation.MyCommand.Path
$alvo      = Join-Path $pasta 'Alfredo.cmd'
$icone     = Join-Path $pasta 'avatar.ico'

$areaTrabalho = Join-Path ([Environment]::GetFolderPath('Desktop'))  'Alfredo.lnk'
$inicializar  = Join-Path ([Environment]::GetFolderPath('Startup'))  'Alfredo.lnk'

if ($Remover) {
  foreach ($lnk in @($areaTrabalho, $inicializar)) {
    if (Test-Path $lnk) {
      Remove-Item $lnk -Force
      Write-Host "Removido: $lnk"
    } else {
      Write-Host "Ja nao existia: $lnk"
    }
  }
  Write-Host ''
  Write-Host 'Atalhos removidos. O bot em si continua na pasta, intacto.'
  return
}

if (-not (Test-Path $alvo))  { throw "Nao achei o Alfredo.cmd em $pasta" }

$shell = New-Object -ComObject WScript.Shell

function New-AlfredoShortcut {
  param($Caminho, $Descricao, $Estilo, $Argumentos = '')

  $atalho = $shell.CreateShortcut($Caminho)
  $atalho.TargetPath       = $alvo
  $atalho.Arguments        = $Argumentos
  $atalho.WorkingDirectory = $pasta
  $atalho.Description      = $Descricao
  $atalho.WindowStyle      = $Estilo   # 1 = normal, 7 = minimizado
  if (Test-Path $icone) { $atalho.IconLocation = "$icone,0" }
  $atalho.Save()
  Write-Host "Criado: $Caminho"
}

# Area de Trabalho: abre normal, para voce ver o que ele esta tocando.
New-AlfredoShortcut -Caminho $areaTrabalho `
  -Descricao 'Liga o Alfredo, o bot de musica do Discord' -Estilo 1

# Inicializacao: sobe minimizado junto com o Windows. O argumento "auto" faz
# com que ele saia quieto se ainda nao houver token, em vez de abrir um
# assistente de configuracao numa janela minimizada que voce nao veria.
New-AlfredoShortcut -Caminho $inicializar `
  -Descricao 'Alfredo inicia junto com o Windows (minimizado)' -Estilo 7 -Argumentos 'auto'

Write-Host ''
Write-Host 'Pronto.'
Write-Host '  - Icone do Alfredo na Area de Trabalho: liga o bot.'
Write-Host '  - Na inicializacao: sobe minimizado junto com o Windows.'
Write-Host ''
Write-Host 'Para desfazer a qualquer momento:'
Write-Host '  powershell -ExecutionPolicy Bypass -File atalhos.ps1 -Remover'
Write-Host ''
Write-Host 'Ou apague o atalho na mao: tecle Win+R, digite  shell:startup'
