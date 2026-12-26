# Instalador do Alfredo

Um `.exe` só, com o painel e o bot dentro, para levar o Alfredo para outra
máquina sem clonar repositório nem instalar SDK.

```powershell
.\empacotar.ps1
```

Sai `Instalar Alfredo 2.0.0.exe` na raiz do projeto, com cerca de 134 MB.
Copie para um pen drive, clique duas vezes na outra máquina, pronto.

## As telas

1. **Boas-vindas** — o que vem junto e quanto pesa.
2. **Termos e privacidade** — os dois textos, com um seletor entre eles e a
   caixa de aceite. Sem marcar, o botão de continuar fica desligado.
3. **Opções** — onde instalar, quais programas de apoio faltam, e os atalhos.
4. **Instalando** — barra de progresso e o console de verdade: o que o winget
   e o npm responderam, linha por linha. Instalador que esconde isso é
   instalador que parece travado.
5. **Fim** — e o aviso de que o token se cola na janela do painel, nunca em
   conversa.

O botão no canto do cabeçalho alterna **segue o Windows → claro → escuro**. A
janela tem Mica, cantos arredondados e barra de título no tom do tema, porque
são as mesmas `Temas/*.xaml` e o mesmo `JanelaModerna.cs` do painel — não
copiados, **linkados** pelo `.csproj`. O instalador nunca fica com uma paleta
velha.

## O que ele faz na máquina

| Passo | Detalhe |
| --- | --- |
| Fecha o que está rodando | Pede ao bot que se desligue pelo canal dele; depois encerra painel, `yt-dlp` e `ffmpeg` órfãos. |
| Copia os arquivos | Descompacta `painel\` e `bot\` em `%ProgramFiles%\Alfredo` (ou onde você escolher). |
| Programas de apoio | Node.js, yt-dlp, FFmpeg e WebView2, **pelo winget**, só o que faltar. |
| Bibliotecas do bot | `npm install --omit=dev` na pasta do bot. |
| Atalhos | Menu Iniciar sempre; Área de Trabalho e Inicialização, se você pedir. |
| Registro | Entra em *Configurações → Aplicativos instalados*, com desinstalador que funciona. |

Pede elevação de cara (`app.manifest`), porque escrever em Arquivos de
Programas e no `HKLM` precisa — melhor pedir na porta do que falhar na metade.

Nenhum passo falha em silêncio. Se o winget recusar um pacote, a linha do erro
aparece na tela e a instalação continua: o painel abre e avisa o que falta.

## Desinstalar

O instalador se copia para dentro da pasta como `Desinstalar Alfredo.exe`. Ele
é o mesmo programa: pelo nome do arquivo (ou com `/desinstalar`) ele entra em
modo de remoção, e com `/silencioso` faz isso sem janela, que é como o Windows
chama quando remove por script.

Oferece apagar também `%APPDATA%\Alfredo` — token, configurações e o login do
navegador embutido. Node.js, yt-dlp e FFmpeg ficam: outros programas podem
estar usando.

Sim, o desinstalador carrega a carga de novo, e isso engorda a instalação em
uns 70 MB. Já tentei compilar uma versão magra e pôr dentro do zip: o exe que
*viaja* ficou 56 MB maior, porque o que já está comprimido não comprime duas
vezes. Entre inchar o arquivo que você carrega e inchar uma pasta num disco de
terabyte, escolhi o disco.

## Por que self-contained

O painel e o instalador saem com o .NET inteiro dentro. A máquina de destino
pode não ter runtime nenhum, e um instalador que precisa de pré-requisito para
rodar a si mesmo não é um instalador. Dá 134 MB em vez de uns 65; em troca,
funciona em Windows recém-formatado.

## Mapa dos arquivos

| Arquivo | O que tem dentro |
| --- | --- |
| `JanelaInstalador.xaml` / `.cs` | As cinco telas, a navegação e o console. |
| `Recursos/Termos.txt` | Termos de uso, embutidos no exe. |
| `Recursos/Privacidade.txt` | Política de privacidade, embutida no exe. |
| `Servicos/Carga.cs` | Lê o `carga.zip` de dentro do próprio exe e descompacta. |
| `Servicos/Requisitos.cs` | Detecta Node, yt-dlp, FFmpeg e WebView2; chama o winget. |
| `Servicos/Instalacao.cs` | A ordem dos passos e o peso de cada um na barra. |
| `Servicos/Desinstalacao.cs` | Desfaz tudo, inclusive apagar a pasta onde ele mesmo está. |
| `Servicos/Registro.cs` | A chave de *Aplicativos instalados*. |
| `Servicos/Atalhos.cs` | Os `.lnk`, pelo WScript.Shell do próprio Windows. |
| `Servicos/Ambiente.cs` | Relê o `PATH` do registro depois do winget. |
| `Servicos/Processos.cs` | Roda winget e npm mostrando a saída, sem lixo de ANSI. |
| `empacotar.ps1` | Publica o painel, monta a carga, compila, entrega. |

## Detalhes que custaram tempo

- **O `PATH` é uma foto.** O npm que o winget acabou de instalar não existe
  para um processo que já estava de pé. Daí o `Ambiente.RecarregarCaminho()`
  entre os dois passos.
- **O npm é um `.cmd`.** O `CreateProcess` do Windows não roda script de lote;
  vai pelo `cmd.exe /d /c`.
- **Abrir o painel no fim.** Nós estamos elevados; um `Process.Start` normal
  abriria o painel como administrador, e aí o cofre DPAPI do token ficaria na
  conta errada. Passa pelo `explorer.exe`, que roda sem elevação.
- **Não instalo na raiz de um disco.** O desinstalador apaga a pasta que
  instalou. Em `D:\` isso levaria o disco inteiro.
- **O `.env` não viaja.** O `empacotar.ps1` exclui `.env`, `.env.local`,
  `node_modules` e `*.log`, e depois varre a pasta de preparo conferindo. O
  `.env.example` fica, que é só modelo comentado.
