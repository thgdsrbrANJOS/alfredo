<div align="center">

<img src="painel/Recursos/alfredo.png" width="148" alt="Alfredo" />

# Alfredo

**O mordomo da casa: um bot de música para o seu servidor do Discord que roda no seu próprio PC,<br>de graça, sem anúncios e sem limites, com um painel para Windows que liga, comanda e atualiza tudo.**

[![Versão](https://img.shields.io/github/v/release/thgdsrbrANJOS/alfredo-releases?label=vers%C3%A3o&color=4a8cff)](https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-3fb950)](LICENSE)
![Windows 10 e 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4)
![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)
![Node.js 20+](https://img.shields.io/badge/Node.js-20%2B-5fa04e)

**Português** · [English](README.en.md)

<br>

<a href="https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest">
  <img src="https://img.shields.io/badge/Baixar%20o%20instalador-4a8cff?style=for-the-badge&logo=windows&logoColor=white" alt="Baixar o instalador" />
</a>
<a href="#-apoie-o-projeto">
  <img src="https://img.shields.io/badge/Apoie%20o%20projeto-e5484d?style=for-the-badge&logo=paypal&logoColor=white" alt="Apoie o projeto" />
</a>

<br><br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/imagens/inicio-pt-escuro.png">
  <img src="docs/imagens/inicio-pt-claro.png" width="820" alt="Painel do Alfredo tocando música" />
</picture>

</div>

---

## Um bot que roda no seu PC

O Alfredo não é um bot hospedado por terceiros que você convida para o servidor: **ele roda na sua máquina**, com o seu próprio bot do Discord. Isso muda tudo:

| Vantagem | Como funciona |
| --- | --- |
| 💸 **De graça, de verdade** | Sem plano premium, sem assinatura, sem recurso trancado. Tudo o que está aqui funciona desde o primeiro dia. |
| 🎶 **Várias plataformas** | YouTube, YouTube Music, Spotify e SoundCloud no mesmo bot, na mesma fila. |
| ⏯️ **Sem interrupções** | Sem anúncio entre as músicas, sem "vote para continuar", sem limite de tempo por sessão. |
| ♾️ **Ilimitado** | Toque o quanto quiser, pelo tempo que quiser: o único limite é o seu PC estar ligado. |
| 🪟 **Discord fechado? Tanto faz** | O bot fala direto com o Discord. Não é preciso deixar o Discord aberto no PC que hospeda, e o pessoal pede música pelo celular, pelo PC ou pelo painel. |

> **Basta o PC do host estar ligado e com internet.** Ligando em Ajustes "Abrir o painel junto com o Windows, minimizado" e "Ligar o Alfredo ao abrir o painel", ele entra em serviço sozinho assim que o computador liga.

## Por que o Alfredo

- 🎵 **Toca de quase tudo:** YouTube, YouTube Music, Spotify (links de faixa, álbum e playlist) e SoundCloud. Basta colar o link ou escrever o nome da música.
- 🖥️ **Painel de verdade, não só comandos:** fila com arrastar para reordenar, busca com escolha do resultado, histórico, pular e saltar para qualquer ponto da música, tudo numa janela com a cara do Windows 11.
- 💬 **Chat sempre limpo:** no Discord ele publica um único player com botões (anterior, pausar, pular, parar, embaralhar, repetir e volume) e vai editando essa mesma mensagem, em vez de encher o canal.
- 🌗 **Tema claro e escuro**, seguindo o Windows ou à sua escolha.
- 🌎 **Português e inglês** no painel, no instalador e nas respostas do bot.
- 🔄 **Atualização automática e assinada:** o painel avisa quando sai versão nova e só instala um pacote cuja assinatura confere.
- 🔐 **O token fica com você:** cada pessoa usa o próprio bot. O token é colado só no painel e guardado criptografado pelo Windows; nada sai da sua máquina.
- 🧭 **Primeiros passos guiados:** um passo a passo leva quem nunca criou um bot do Portal do Desenvolvedor até a primeira música, e ainda oferece o retrato do Alfredo para usar como foto do bot.
- ⌨️ **Teclas de mídia** do teclado mandam no Alfredo, e ele também atende por `/comandos` ou `!prefixo` no chat.

## Telas

<table>
  <tr>
    <th width="50%">Escuro</th>
    <th width="50%">Claro</th>
  </tr>
  <tr>
    <td><img src="docs/imagens/inicio-pt-escuro.png" alt="Início, tema escuro" /></td>
    <td><img src="docs/imagens/inicio-pt-claro.png" alt="Início, tema claro" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Início:</b> o que está tocando, a fila, o servidor e o console.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/busca-pt-escuro.png" alt="Busca, tema escuro" /></td>
    <td><img src="docs/imagens/busca-pt-claro.png" alt="Busca, tema claro" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Busca:</b> escolha entre YouTube Music, YouTube e Spotify e ponha na fila o resultado certo.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/historico-pt-escuro.png" alt="Histórico, tema escuro" /></td>
    <td><img src="docs/imagens/historico-pt-claro.png" alt="Histórico, tema claro" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Histórico:</b> tudo o que já tocou, com quem pediu, pronto para voltar à fila.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/tutorial-pt-escuro.png" alt="Primeiros passos, tema escuro" /></td>
    <td><img src="docs/imagens/tutorial-pt-claro.png" alt="Primeiros passos, tema claro" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Primeiros passos:</b> do Portal do Desenvolvedor ao convite no servidor, em sete passos.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/apoio-pt-escuro.png" alt="Apoie o projeto, tema escuro" /></td>
    <td><img src="docs/imagens/apoio-pt-claro.png" alt="Apoie o projeto, tema claro" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Apoie o projeto:</b> o coração na barra de cima abre o QR code e o link da doação.</sub></td></tr>
</table>

### Instalador

<table>
  <tr>
    <td width="33%"><img src="docs/imagens/instalador-pt-1.png" alt="Instalador: boas-vindas" /></td>
    <td width="33%"><img src="docs/imagens/instalador-pt-2.png" alt="Instalador: opções e programas de apoio" /></td>
    <td width="33%"><img src="docs/imagens/instalador-pt-3.png" alt="Instalador: fim" /></td>
  </tr>
</table>

O instalador confere e instala pelo winget o que faltar (Node.js, yt-dlp, FFmpeg e WebView2), cria os atalhos e registra o desinstalador em Aplicativos instalados.

## Como começar

1. Baixe o **[instalador mais recente](https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest)** e abra.
2. Na primeira vez, o painel abre o passo a passo: crie o seu aplicativo no [Portal do Desenvolvedor do Discord](https://discord.com/developers/applications), copie o token e cole no painel.
3. Convide o Alfredo para o seu servidor pelo botão do passo a passo, entre num canal de voz e peça a primeira com `/play`.

## Comandos no Discord

| Comando | O que faz |
| --- | --- |
| `/play <nome ou link>` | Toca, ou põe na fila, uma música ou playlist |
| `/busca <nome>` | Mostra os resultados e deixa você escolher |
| `/skip` · `/voltar` | Pula para a próxima ou volta para a anterior |
| `/pause` · `/resume` | Pausa e retoma |
| `/fila` · `/agora` | Mostra a fila e o que está tocando |
| `/stop` | Limpa a fila e sai do canal de voz |
| `/alfredo` | Ele se apresenta e conta o que já serviu hoje |

Com os comandos de texto ligados em Ajustes, tudo funciona também com prefixo: `!play`, `!skip`, `!fila`…

## Como funciona

```
 Painel (WPF, .NET 10)  ──HTTP local 127.0.0.1──▶  Bot (Node.js, discord.js)
        │                                              │
   token cifrado (DPAPI)                     yt-dlp ──▶ FFmpeg ──▶ Opus ──▶ Discord
```

- **[`painel/`](painel):** o programa do Windows, em WPF com WebView2. Liga o bot como processo filho e conversa com ele por uma API local que só aceita conexões da própria máquina.
- **[`bot/`](bot):** o bot, em Node.js com discord.js v14 e @discordjs/voice. O áudio vem do yt-dlp e é convertido pelo FFmpeg.
- **[`instalador/`](instalador):** instalador e desinstalador em WPF, com o painel e o bot embutidos.
- **[`ferramentas/Publicador/`](ferramentas/Publicador):** assina o `latest.json` de cada versão com ECDSA.
- **[`notas/`](notas):** as novidades de cada versão.

Cada pasta tem o seu README com os detalhes.

## Segurança e privacidade

- O token do bot é colado só no painel e guardado com a DPAPI do Windows, amarrado à sua conta: nem outra pessoa no mesmo PC consegue ler.
- A API entre o painel e o bot escuta só em `127.0.0.1`.
- Cada atualização traz um `latest.json` assinado; o painel confere a assinatura e o SHA-256 do instalador antes de rodar qualquer coisa. A chave pública fica em [`ChavePublica.cs`](painel/Servicos/ChavePublica.cs).
- O Alfredo não coleta nem envia dados de uso. Os termos e a política de privacidade completos estão em [`instalador/Recursos`](instalador/Recursos).

## Compilar a partir do código

Precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download) e do [Node.js 20+](https://nodejs.org).

```powershell
# o bot
cd bot
npm install

# o painel (procura o bot na pasta ..\bot)
cd ..\painel
dotnet run

# o instalador completo: gera "Instalar Alfredo <versão>.exe" na raiz
cd ..\instalador
.\empacotar.ps1
```

## 💙 Apoie o projeto

<table>
  <tr>
    <td width="210" align="center">
      <a href="https://www.paypal.com/donate/?business=5VSCNP5YATGR2&no_recurring=0&item_name=O+Alfredo+%C3%A9+gr%C3%A1tis%2C+sem+an%C3%BAncios+e+sem+limites.+Se+ele+anima+o+seu+servidor%2C+apoie+o+projeto%21+%F0%9F%92%99&currency_code=BRL"><img src="docs/imagens/doacao-qr.png" width="180" alt="QR code da página de doação" /></a>
      <br><sub>Aponte a câmera do celular</sub>
    </td>
    <td>
      O Alfredo é feito com carinho e distribuído de graça: sem anúncios, sem plano pago e sem limite de músicas.
      Se ele já animou as noites do seu servidor, considere apoiar o projeto. Qualquer valor ajuda a manter o
      mordomo em serviço e a trazer novidades para todo mundo.
      <br><br>
      <a href="https://www.paypal.com/donate/?business=5VSCNP5YATGR2&no_recurring=0&item_name=O+Alfredo+%C3%A9+gr%C3%A1tis%2C+sem+an%C3%BAncios+e+sem+limites.+Se+ele+anima+o+seu+servidor%2C+apoie+o+projeto%21+%F0%9F%92%99&currency_code=BRL">
        <img src="https://img.shields.io/badge/Doar%20pelo%20PayPal-0070ba?style=for-the-badge&logo=paypal&logoColor=white" alt="Doar pelo PayPal" />
      </a>
      <br><br>
      <sub>A doação é pelo PayPal, com cartão ou saldo, e você escolhe o valor. Também dá para doar pelo coração ❤ na barra de cima do painel. Quem não doar continua com o Alfredo inteiro, do mesmo jeito.</sub>
    </td>
  </tr>
</table>

## Licença

Código sob a licença [MIT](LICENSE). O Alfredo não tem ligação com o Discord, o YouTube, o Spotify nem o SoundCloud; ele só usa os serviços públicos deles.
