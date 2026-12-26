# Alfredo

Bot de música do Discord que toca áudio do YouTube, Spotify e outras fontes.
Node.js + discord.js v14 + yt-dlp. Vem com o **Painel do Alfredo**, um programa
de Windows que liga, desliga e acompanha o bot (pasta `../AlfredoPainel`).

O Alfredo não é um robô de comandos: ele é o mordomo da casa. Mora nesse
servidor desde 2020, quando a casa foi aberta na pandemia para o pessoal
continuar jogando junto. Ele responde com as palavras dele, muda o status
sozinho e trata o servidor como a mansão que é.

## Comandos

| Comando | O que faz |
| --- | --- |
| `/play <busca>` | Toca (ou põe na fila) uma música. Aceita nome ou link do YouTube. |
| `/busca <nome>` | Mostra as 8 primeiras do YouTube e deixa você escolher. |
| `/skip` | Pula a música atual. |
| `/pause` / `/resume` | Pausa e retoma. |
| `/fila` | Mostra o que está na espera. |
| `/agora` | Mostra o que está tocando. |
| `/voltar` | Volta para a música anterior. |
| `/stop` | Limpa a fila e sai do canal de voz. |
| `/alfredo` | Ele conta quem é, desde quando está na casa e o que já serviu hoje. |

Escrever o nome em vez de um link não começa a tocar na hora: aparece a lista
das 8 primeiras, e você diz qual quer. Mix automático do YouTube (aquele
`start_radio=1` que vem junto do link de uma música) é ignorado de propósito —
senão um link vira cinquenta faixas na fila.

### Os mesmos comandos por texto

Tudo funciona também com prefixo, `!` por padrão: `!play`, `!skip`, `!fila`…
E `!prefixo <novo>` troca o prefixo na hora, igual ao campo da aba Ajustes do
painel. Para isso o bot precisa da permissão **Message Content Intent**, no
Portal do Discord → aba **Bot**. Ele confere isso *antes* de entrar no ar: se
a permissão estiver desligada, ele sobe só com os comandos de barra em vez de
morrer no login.

### O player no chat

Quando começa a tocar, o Alfredo publica **um** painel no canal — capa, título,
quem pediu e o que vem a seguir — e vai editando essa mesma mensagem a cada
troca de música, em vez de encher o canal.

Não é um embed com emoji de teclado grudado em botão. É um **container de
Components V2**, com seção, miniatura e separador, e os ícones dos botões são
*application emojis* do próprio bot: vetores desenhados por nós
(`gerar-emojis.js`), subidos uma vez na aplicação (`emojis-app.js`) e usados em
qualquer servidor sem precisar que alguém adicione nada. São os mesmos vetores
do painel do Windows, então o bot e o programa falam a mesma língua visual.

Nos botões: anterior, tocar/pausar, pular, parar, embaralhar, repetir (não /
todas / uma), volume mais e menos. Nos menus: *Pular para…*, que salta direto
para qualquer faixa da fila.

O tempo decorrido **não** aparece aqui — mostrar o segundo que passa obrigaria
a editar a mensagem a cada tique, de graça. No painel do Windows ele aparece,
porque lá a conta é local.

Embaixo dele ficam os botões: **anterior**, **pausar/retomar**, **pular**,
**parar** e **fila**. Qualquer pessoa que possa usar o bot pode apertar; os
botões se desativam sozinhos quando não fazem sentido (não há anterior, não há
nada tocando).

O Alfredo sai sozinho do canal se ficar 2 minutos sem tocar nada, ou se todos os
humanos saírem do canal.

## Quem pode usar

Por padrão, **todo mundo da casa**. É o que faz sentido para um servidor de
amigos: o mordomo atende quem pedir.

Quem manda nisso é a variável `ACESSO` no `.env`:

| `ACESSO` | Quem pode pedir música |
| --- | --- |
| `todos` (padrão) | Qualquer pessoa do servidor. |
| `cargo` | Você, os IDs de `USUARIOS_PERMITIDOS` e quem tiver um cargo de `CARGOS_PERMITIDOS`. |
| `dono` | Só você e os IDs de `USUARIOS_PERMITIDOS`. |

Quem não pode recebe uma recusa polida, visível só para ela, e a tentativa fica
registrada no console. O travamento por servidor continua valendo em qualquer
modo: o Alfredo só serve na sua casa.

| Onde | Variável no `.env` | Efeito |
| --- | --- | --- |
| Pessoa | `OWNER_ID` | Você. Sempre pode. Preenchido sozinho na primeira vez. |
| Pessoa | `USUARIOS_PERMITIDOS` | IDs extras, separados por vírgula. |
| Cargo | `CARGOS_PERMITIDOS` | Quem tiver o cargo pode. Útil para um cargo "DJ". |
| Servidor | `GUILD_ID` + `SERVIDORES_PERMITIDOS` | O Alfredo recusa comandos em qualquer outro servidor e **sai sozinho** se alguém o adicionar em um. |

Você não precisa descobrir nenhum ID: na primeira vez que o Alfredo entra no
servidor, ele anota o `GUILD_ID` e o `OWNER_ID` (o dono do servidor) no `.env`
sozinho. Se um dia quiser mudar na mão, ligue o Modo Desenvolvedor no Discord
(Configurações → Avançado) e copie o ID com o botão direito.

### Trave também no Developer Portal

Mesmo deixando a casa aberta para os amigos, convém impedir que o Alfredo seja
convidado para fora dela. No portal, aba **Bot**, **desligue** a opção
**Public Bot**. Assim ninguém além de você consegue gerar um link de convite.

## Instalação

### Jeito curto

Dê **dois cliques em `Alfredo.cmd`**. Ele instala o que falta, pergunta o token,
mostra o link de convite e liga o bot. É só isso.

Você só precisa fazer duas coisas que eu não posso fazer no seu lugar:

**1. Pegar o token** (uma vez só)

- Abra <https://discord.com/developers/applications>
- **New Application** → nome `Alfredo`
- Aba **Bot** → **Reset Token** → copie
- Aba **Bot** → **desligue** a opção **Public Bot**
- Cole o token quando o `Alfredo.cmd` pedir

O token vai direto para o `.env`, que está no `.gitignore`. Ele é a senha do bot:
quem tem o token controla o bot. Se vazar, é só dar **Reset Token** de novo.

**2. Clicar no link de convite**

O programa monta o link sozinho, já com as permissões certas, e mostra na tela.
Você clica, escolhe seu servidor e pronto.

Daí em diante o Alfredo se vira: ao entrar no servidor pela primeira vez, ele
descobre qual é o servidor e quem é o dono, grava os dois no `.env` e registra os
comandos. Você não copia nenhum ID.

### Pré-requisitos

O `Alfredo.cmd` avisa se faltar algo. Para instalar tudo de uma vez:

```powershell
winget install OpenJS.NodeJS.LTS yt-dlp.yt-dlp Gyan.FFmpeg
```

- **Node.js 20+** — roda o bot
- **yt-dlp** — busca e extrai o áudio do YouTube
- **ffmpeg** — converte o áudio para o formato que o Discord aceita

### Pelo terminal, se preferir

```powershell
npm install
```

```powershell
npm run setup
```

```powershell
npm start
```

## Avatar

O retrato oficial do Alfredo fica em [`painel/Recursos/alfredo.png`](../painel/Recursos/alfredo.png);
[`avatar.png`](avatar.png) é a mesma imagem em 512 px, pronta para o Discord.
Se trocar o retrato, regenere os ícones do Windows:

```powershell
npm run icone
```

Para aplicar a imagem no bot sem abrir o Developer Portal (precisa do `TOKEN` no `.env`):

```powershell
npm run avatar:set
```

Funciona com qualquer imagem sua, não só a gerada aqui:

```powershell
npm run avatar:set -- minha-imagem.png
```

E dá para trocar o nome junto:

```powershell
npm run avatar:set -- avatar.png --nome Alfredo
```

O Discord aceita `.png`, `.jpg` e `.gif` até 10 MB, e limita as trocas a poucas
por hora — se vier erro de rate limit, espere alguns minutos.

## De onde ele toca

Cole um link ou escreva o nome. O `/play` aceita:

| Fonte | Como |
| --- | --- |
| Busca por nome | `/play billie jean` |
| YouTube, um vídeo | cole o link |
| YouTube, playlist inteira | cole o link com `&list=` |
| SoundCloud, Bandcamp, Twitch, Vimeo | cole o link |
| Link direto de `.mp3`, `.m4a`, `.ogg` | cole o link |
| Spotify: música, álbum ou playlist | cole o link (ver abaixo) |

Qualquer um dos ~1800 sites que o yt-dlp suporta funciona colando o link.

Playlists entram inteiras, até **100 músicas** por vez. Para mudar esse teto,
ponha `LIMITE_PLAYLIST=250` no `.env` (máximo 1000).

### Spotify

O Spotify **não** permite baixar o áudio deles — é criptografado e os Termos de
Uso proíbem. Nenhum bot de música toca "do Spotify" de verdade.

O que o Alfredo faz é ler a **lista de nomes** e tocar cada faixa pelo YouTube.
Você cola o link do Spotify e funciona; o som vem do YouTube. Por isso, de vez
em quando uma faixa sai numa versão diferente (ao vivo, remaster, cover) — é a
busca errando.

**Não precisa de chave, cadastro nem Premium.** Antes precisava, e deixou de
precisar porque a API oficial parou de servir. No changelog de fevereiro de
2026 o `Get Playlist` passou a devolver, nas palavras deles, *"only an items
object for the user's playlist, other playlists will only provide metadata
(not the contents of the playlist)"*. Traduzindo: mesmo com credencial válida,
pedir uma playlist que não é sua devolve o nome e a capa, nunca as faixas.
Junte a isso que a conta precisa de Spotify Premium e que um app novo tem um
Client ID só, e a API virou um caminho que não chega onde a gente quer.

No lugar dela, o bot lê a **página do player embutido** — a mesma que qualquer
site carrega ao incorporar um Spotify numa postagem. É pública, não pede nada,
e traz o JSON com a lista inteira. Funciona com música, álbum e playlist,
inclusive as editoriais do próprio Spotify, e aceita links `intl-pt` e com
`?si=`.

Duas ressalvas honestas. A primeira: depender de página em vez de API significa
que, se o Spotify mudar o formato dela, isto quebra — e aí o bot avisa com
todas as letras em vez de devolver fila vazia. A segunda: playlist muito grande
vem cortada no que a página carrega (vi 85 faixas sem problema).

As faixas do Spotify são procuradas no YouTube **uma de cada vez, na hora de
tocar**. Isso é de propósito: procurar 80 músicas de uma vez levaria minutos e
deixaria o comando pendurado. Se alguma não for encontrada, ele avisa no canal e
pula para a próxima.

## Quando der problema

**Entra no canal mas não sai som**
O `ffmpeg` não está no PATH. Abra um PowerShell novo depois de instalar. Se
continuar, rode `npm i ffmpeg-static` e adicione no topo do `index.js`:

```js
process.env.FFMPEG_PATH = (await import('ffmpeg-static')).default;
```

**`yt-dlp nao encontrado`**
Mesma coisa: terminal novo, ou confirme com `Get-Command yt-dlp`.

**`Sign in to confirm you're not a bot`**
O YouTube bloqueou o IP. Primeiro atualize:

```powershell
winget upgrade yt-dlp.yt-dlp
```

Se persistir, preencha `COOKIES_FROM_BROWSER=chrome` no `.env` — o yt-dlp vai usar
os cookies da sua sessão logada. Feche o navegador antes de rodar.

**Os comandos `/` não aparecem**
Confira o `GUILD_ID`. Sem ele, os comandos são globais e demoram até 1 hora.
Também vale sair e entrar no servidor para o Discord recarregar a lista.

**`Cannot find module 'sodium'` ou erro de criptografia**
Rode `npm install` de novo — o `libsodium-wrappers` precisa estar instalado.

**Erro de compilação no `npm install` (node-gyp / MSBuild)**
Não deve acontecer: o projeto usa `opusscript` e `libsodium-wrappers`, os dois em
JavaScript puro, justamente para não precisar do Visual Studio Build Tools. Se você
trocar por `@discordjs/opus` ou `sodium-native`, aí sim vai precisar de compilador.

## O Painel do Alfredo

Na pasta vizinha `AlfredoPainel` existe um programa de Windows (C# / WPF) que
poupa você do terminal. Ele:

- guarda o token **criptografado** pela sua conta do Windows (DPAPI), em
  `%APPDATA%\Alfredo	oken.dat` — você digita uma vez e nunca mais;
- liga e desliga o bot por um botão, e mostra o que ele está fazendo ao vivo:
  música atual com barra de progresso, fila, tempo no ar, latência, membros;
- repete no desktop os controles do chat (anterior, pausar, pular, parar);
- fecha para a bandeja do Windows, com menu no ícone;
- tem tema claro e escuro, acompanhando o do Windows, com acabamento do
  Windows 11 (Mica, cantos arredondados);
- pode subir junto com o Windows, minimizado.

Para compilar: `dotnet build -c Release` dentro de `../painel`. O script
`atalhos.ps1` cria os atalhos na Área de Trabalho, no Menu Iniciar e, se você
quiser, na Inicialização.

Para instalar os dois em outra máquina, de uma vez, veja
[`../instalador`](../instalador): sai um `.exe` só, com os dois dentro.

Instalado em Arquivos de Programas, a pasta do código fica somente leitura.
Por isso todo arquivo que o bot escreve enquanto roda mora em
`%APPDATA%\Alfredo` (`dados.js` resolve o caminho): o marcador de versão dos
emojis e, se você quiser um, o `.env`.

### Como os dois conversam

O bot abre um servidorzinho HTTP em `127.0.0.1:49731`, que só aceita conexões da
própria máquina:

| Rota | Para quê |
| --- | --- |
| `GET /status` | Estado completo: faixa atual, fila, servidor, tempo no ar. |
| `POST /acao` | `pausar`, `retomar`, `pular`, `voltar`, `parar`, `desligar`, `tocar` (link ou busca), `mover` (`"de,para"`), `remover`, `prefixo`, `prefixo_ligado`, `acesso`, `buscar`, `historico`, `limpar_historico`, `saltar` (segundo). |

`buscar` recebe `"fonte|texto"`, com fonte `music` ou `youtube` (prefixo
desconhecido vira texto, e um titulo com barra sobrevive porque so o
primeiro pedaco e testado). O Music filtra "Somente musicas" na propria URL
e, como a busca dele nao traz duracao nem canal, uma segunda chamada monta
uma playlist temporaria (`watch_videos?video_ids=`) e le os dados de todos
de uma vez. Da uns sete segundos contra tres do YouTube comum.

Spotify nao esta na lista: procurar no catalogo deles exige credencial de
aplicativo, e a pagina de embed que o bot ja usa so resolve link que voce
ja tem.

`buscar` e a unica que devolve dados: `{ ok, mensagem, resultados: [{ titulo,
url, canal, duracao }] }`, ate dez, em segundos. Ela so procura — nada entra
na fila. Quem escolher no painel manda um `tocar` com o link.

`historico` devolve o mesmo formato, mais um `quando` em milissegundos.
A lista mora em `%APPDATA%\Alfredo\historico.json` (ver `historico.js`):
as 200 ultimas, gravadas com cinco segundos de atraso para varias faixas
seguidas virarem uma escrita so. Nao confundir com `fila.historico`, que
vive na memoria e existe so para o botao de voltar.

`saltar` refaz o cano de audio a partir do segundo pedido — e o mesmo
`refazerStream` que muda o volume, agora com um alvo. Recusa faixa sem
duracao conhecida (ao vivo) e para dois segundos antes do fim, senao o
cano secaria na hora e pareceria que a musica foi pulada.


Essa porta também serve de tranca: se você abrir o bot duas vezes, a segunda
percebe que a porta já está ocupada e sai. Por isso o painel reconhece um bot
que você tenha ligado pelo terminal, e consegue comandá-lo do mesmo jeito.

## Observação

Puxar áudio do YouTube vai contra os Termos de Uso deles. Para um servidor de
amigos, sem problema prático; não leve isso para um bot público com milhares de
servidores. Se um dia quiser escalar, o caminho é **Lavalink** + `shoukaku`, que
move o processamento de áudio para fora do Node.
