<div align="center">

<img src="painel/Recursos/alfredo.png" width="148" alt="Alfredo" />

# Alfredo

**The house butler: a Discord music bot that runs on your own PC,<br>free, ad-free and unlimited, with a Windows panel that starts, controls and updates it all.**

[![Version](https://img.shields.io/github/v/release/thgdsrbrANJOS/alfredo-releases?label=version&color=4a8cff)](https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest)
[![MIT License](https://img.shields.io/badge/license-MIT-3fb950)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4)
![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)
![Node.js 20+](https://img.shields.io/badge/Node.js-20%2B-5fa04e)

[Português](README.md) · **English**

<br>

<a href="https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest">
  <img src="https://img.shields.io/badge/Download%20the%20installer-4a8cff?style=for-the-badge&logo=windows&logoColor=white" alt="Download the installer" />
</a>
<a href="#-support-the-project">
  <img src="https://img.shields.io/badge/Support%20the%20project-e5484d?style=for-the-badge&logo=paypal&logoColor=white" alt="Support the project" />
</a>

<br><br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/imagens/inicio-en-escuro.png">
  <img src="docs/imagens/inicio-en-claro.png" width="820" alt="Alfredo Panel playing music" />
</picture>

</div>

---

## A bot that runs on your PC

Alfredo isn't a third-party hosted bot you invite to your server: **it runs on your machine**, with your own Discord bot. That changes everything:

| Advantage | How it works |
| --- | --- |
| 💸 **Truly free** | No premium plan, no subscription, no locked features. Everything here works from day one. |
| 🎶 **Many platforms** | YouTube, YouTube Music, Spotify and SoundCloud in the same bot, in the same queue. |
| ⏯️ **No interruptions** | No ads between songs, no "vote to keep playing", no session time limit. |
| ♾️ **Unlimited** | Play as much as you want, for as long as you want: the only limit is your PC being on. |
| 🪟 **Discord closed? Doesn't matter** | The bot talks to Discord directly. The Discord app doesn't need to be open on the host PC, and everyone can request songs from their phone, their PC or the panel. |

> **All it takes is the host PC being on and online.** Turn on "Open the panel with Windows, minimized" and "Start Alfredo when the panel opens" in Settings, and he goes on duty by himself as soon as the computer boots.

## Why Alfredo

- 🎵 **Plays almost anything:** YouTube, YouTube Music, Spotify (track, album and playlist links) and SoundCloud. Paste a link or just type the song name.
- 🖥️ **A real panel, not just commands:** a drag-to-reorder queue, search where you pick the result, history, skip and seek anywhere in the song, all in a window that looks at home on Windows 11.
- 💬 **Always a clean chat:** on Discord he posts a single player with buttons (previous, pause, skip, stop, shuffle, repeat and volume) and keeps editing that one message instead of flooding the channel.
- 🌗 **Light and dark themes**, following Windows or your choice.
- 🌎 **Portuguese and English** in the panel, the installer and the bot's replies.
- 🔄 **Signed automatic updates:** the panel tells you when a new version is out and only installs a package whose signature checks out.
- 🔐 **Your token stays with you:** everyone runs their own bot. The token is pasted only into the panel and kept encrypted by Windows; nothing leaves your machine.
- 🧭 **Guided first steps:** a walkthrough takes someone who has never made a bot from the Developer Portal to the first song, and even offers Alfredo's portrait to use as the bot's picture.
- ⌨️ **Keyboard media keys** control Alfredo, and he also answers `/commands` or a `!prefix` in chat.

## Screens

<table>
  <tr>
    <th width="50%">Dark</th>
    <th width="50%">Light</th>
  </tr>
  <tr>
    <td><img src="docs/imagens/inicio-en-escuro.png" alt="Home, dark theme" /></td>
    <td><img src="docs/imagens/inicio-en-claro.png" alt="Home, light theme" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Home:</b> what's playing, the queue, the server and the console.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/busca-en-escuro.png" alt="Search, dark theme" /></td>
    <td><img src="docs/imagens/busca-en-claro.png" alt="Search, light theme" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Search:</b> pick YouTube Music, YouTube or Spotify and queue exactly the right result.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/historico-en-escuro.png" alt="History, dark theme" /></td>
    <td><img src="docs/imagens/historico-en-claro.png" alt="History, light theme" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>History:</b> everything that has played and who asked, ready to go back in the queue.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/tutorial-en-escuro.png" alt="Getting started, dark theme" /></td>
    <td><img src="docs/imagens/tutorial-en-claro.png" alt="Getting started, light theme" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Getting started:</b> from the Developer Portal to the server invite, in seven steps.</sub></td></tr>
  <tr>
    <td><img src="docs/imagens/apoio-en-escuro.png" alt="Support the project, dark theme" /></td>
    <td><img src="docs/imagens/apoio-en-claro.png" alt="Support the project, light theme" /></td>
  </tr>
  <tr><td colspan="2" align="center"><sub><b>Support the project:</b> the heart in the top bar opens the QR code and the donation link.</sub></td></tr>
</table>

### Installer

<table>
  <tr>
    <td width="33%"><img src="docs/imagens/instalador-en-1.png" alt="Installer: welcome" /></td>
    <td width="33%"><img src="docs/imagens/instalador-en-2.png" alt="Installer: options and support programs" /></td>
    <td width="33%"><img src="docs/imagens/instalador-en-3.png" alt="Installer: done" /></td>
  </tr>
</table>

The installer checks for and installs through winget whatever is missing (Node.js, yt-dlp, FFmpeg and WebView2), creates the shortcuts and registers the uninstaller in Installed apps.

## Getting started

1. Download the **[latest installer](https://github.com/thgdsrbrANJOS/alfredo-releases/releases/latest)** and run it.
2. On first launch the panel opens the walkthrough: create your application in the [Discord Developer Portal](https://discord.com/developers/applications), copy the token and paste it into the panel.
3. Invite Alfredo to your server with the walkthrough's button, join a voice channel and ask for the first song with `/play`.

## Discord commands

| Command | What it does |
| --- | --- |
| `/play <name or link>` | Plays, or queues, a song or playlist |
| `/busca <name>` | Shows the results and lets you pick |
| `/skip` · `/voltar` | Skips to the next or goes back to the previous one |
| `/pause` · `/resume` | Pauses and resumes |
| `/fila` · `/agora` | Shows the queue and what's playing |
| `/stop` | Clears the queue and leaves the voice channel |
| `/alfredo` | He introduces himself and tells what he has served today |

With text commands turned on in Settings, everything also works with a prefix: `!play`, `!skip`, `!fila`…

## How it works

```
 Panel (WPF, .NET 10)  ──local HTTP 127.0.0.1──▶  Bot (Node.js, discord.js)
        │                                             │
  encrypted token (DPAPI)                  yt-dlp ──▶ FFmpeg ──▶ Opus ──▶ Discord
```

- **[`painel/`](painel):** the Windows app, WPF with WebView2. It starts the bot as a child process and talks to it through a local API that only accepts connections from the same machine.
- **[`bot/`](bot):** the bot, Node.js with discord.js v14 and @discordjs/voice. Audio comes from yt-dlp and is converted by FFmpeg.
- **[`instalador/`](instalador):** the WPF installer and uninstaller, with the panel and the bot embedded.
- **[`ferramentas/Publicador/`](ferramentas/Publicador):** signs each version's `latest.json` with ECDSA.
- **[`notas/`](notas):** what's new in each version.

Each folder has its own README (in Portuguese) with the details.

## Security and privacy

- The bot token is pasted only into the panel and stored with Windows DPAPI, tied to your account: not even another person on the same PC can read it.
- The API between the panel and the bot listens only on `127.0.0.1`.
- Every update ships a signed `latest.json`; the panel checks the signature and the installer's SHA-256 before running anything. The public key lives in [`ChavePublica.cs`](painel/Servicos/ChavePublica.cs).
- Alfredo doesn't collect or send usage data. The full terms and privacy policy are in [`instalador/Recursos`](instalador/Recursos).

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 20+](https://nodejs.org).

```powershell
# the bot
cd bot
npm install

# the panel (looks for the bot in ..\bot)
cd ..\painel
dotnet run

# the full installer: writes "Instalar Alfredo <version>.exe" to the root
cd ..\instalador
.\empacotar.ps1
```

## 💙 Support the project

<table>
  <tr>
    <td width="210" align="center">
      <a href="https://www.paypal.com/donate/?business=5VSCNP5YATGR2&no_recurring=0&item_name=O+Alfredo+%C3%A9+gr%C3%A1tis%2C+sem+an%C3%BAncios+e+sem+limites.+Se+ele+anima+o+seu+servidor%2C+apoie+o+projeto%21+%F0%9F%92%99&currency_code=BRL"><img src="docs/imagens/doacao-qr.png" width="180" alt="QR code for the donation page" /></a>
      <br><sub>Point your phone's camera</sub>
    </td>
    <td>
      Alfredo is made with care and given away for free: no ads, no paid plan and no song limits.
      If he has already livened up your server's nights, consider supporting the project. Any amount helps
      keep the butler on duty and bring new features to everyone.
      <br><br>
      <a href="https://www.paypal.com/donate/?business=5VSCNP5YATGR2&no_recurring=0&item_name=O+Alfredo+%C3%A9+gr%C3%A1tis%2C+sem+an%C3%BAncios+e+sem+limites.+Se+ele+anima+o+seu+servidor%2C+apoie+o+projeto%21+%F0%9F%92%99&currency_code=BRL">
        <img src="https://img.shields.io/badge/Donate%20with%20PayPal-0070ba?style=for-the-badge&logo=paypal&logoColor=white" alt="Donate with PayPal" />
      </a>
      <br><br>
      <sub>Donations go through PayPal, by card or balance, and you choose the amount (charged in Brazilian reais, converted automatically). You can also donate from the heart ❤ in the panel's top bar. If you don't donate, you still get all of Alfredo, just the same.</sub>
    </td>
  </tr>
</table>

## License

Code under the [MIT](LICENSE) license. Alfredo isn't affiliated with Discord, YouTube, Spotify or SoundCloud; it only uses their public services.
