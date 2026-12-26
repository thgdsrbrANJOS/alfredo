# Painel do Alfredo

Programa de Windows que liga, desliga e acompanha o bot [Alfredo](../bot).
C# / .NET 10 / WPF, com **um único pacote NuGet** — o WebView2, que desenha o
navegador da aba YouTube. Mica, DPAPI, bandeja e atalhos vêm do próprio
Windows, sem pacote nenhum.

## O que ele faz

- **Guarda o token criptografado.** Você digita uma vez; o Windows cifra com a
  sua conta (DPAPI) e grava em `%APPDATA%\Alfredo\token.dat`. Esse arquivo é
  inútil em qualquer outra máquina ou para qualquer outro usuário, e o token
  nunca aparece em texto puro — nem na tela, nem em arquivo de configuração.
- **Liga e desliga o bot** por um botão, passando o token só por variável de
  ambiente do processo filho.
- **Mostra o que está acontecendo**, atualizado a cada segundo: música atual
  com capa e barra de progresso, fila, servidor e membros, tempo no ar,
  latência com o Discord, e o console do bot ao vivo.
- **Controla a música do desktop**: anterior, pausar/retomar, pular, parar.
- **Pede música daqui**: cole um link ou escreva o nome no campo *Pedir daqui*,
  sem passar pelo Discord.
- **Reordena a fila arrastando** a faixa, no estilo do YouTube Music, e tira
  faixa pelo xis.
- **Um acento de cor só.** O azul do destaque é da ação principal: ligar o
  Alfredo, a página ativa, a barra de progresso. O botão do Discord era
  roxo-azulado da marca, colado no azul do destaque — dois azuis lado a
  lado brigam, e nenhum dos dois diz "clique aqui primeiro". Ele virou
  secundário e neutro; o símbolo já o identifica sem a cor.
- **Estados vazios desenhados** na fila, no console e na capa do tocador:
  ícone apagado, uma frase que nomeia o estado e outra que diz como sair
  dele. Área vazia não é área quebrada, e dizer isso é trabalho da tela.
- **Uma escala de tipografia só** — 11 rótulo e metadado, 12 secundário,
  13 corpo e botões, 15 valor em destaque, 20 título — e espaçamento numa
  grade de 4 px. Tamanho avulso cria hierarquia que ninguém planejou.
- **Cartão sem moldura**: ele separa por fundo e por espaço. No tema claro
  sobra um fio de borda, porque lá o cartão é quase branco sobre cinza
  claro e sumiria no fundo; no escuro não há borda nenhuma.
- **Página Buscar**: escolha onde procurar — YouTube Music (padrão, música
  catalogada) ou YouTube (tudo o que foi postado) —, escreva o nome, veja a
  lista com canal e duração, e ponha na fila a que você quiser — em vez de aceitar o primeiro resultado,
  que é o que o campo "Pedir daqui" faz. Quem procura é o bot, pela ação
  `buscar` da API local, então ele precisa estar ligado.
- **Barra de progresso clicável**: clicar salta na música. A área de
  clique tem 24 px de altura, não os 5 px do fio, e a sombra sob o ponteiro
  mostra para onde o clique vai. Faixa sem duração conhecida não vira
  mãozinha nem dica: ali o salto não existe.
- **Página Histórico**: o que já tocou, com quem pediu e há quanto tempo,
  e um botão para pôr de volta na fila. A lista é do bot e sobrevive a
  reiniciar — por isso ela só aparece com ele ligado.
- **Aviso na bandeja quando a música troca**, pelo ícone que o painel já
  tem — sem dependência nova. Só dispara com o painel fora do foco, não
  avisa ao abrir com música já tocando e não repete a mesma faixa. Tem
  interruptor nos Ajustes.
- **Teclas de mídia do teclado** (tocar/pausar, próxima, anterior, parar)
  mandando no Alfredo com o painel aberto, mesmo na bandeja. Reservar uma
  tecla no Windows é exclusivo e vale para a máquina inteira: enquanto
  estiverem ligadas, o Spotify e o navegador não respondem a elas. Por isso
  há um interruptor nos Ajustes, e o painel devolve as teclas ao desligar ou
  ao fechar. Se outro programa chegou primeiro, o Windows recusa a reserva
  sem avisar — o painel diz no console quantas conseguiu.
- **Tocador fixo no rodapé**, atravessando a lateral e o conteúdo: capa,
  título, quem pediu, transporte e progresso. Era um cartão no topo do
  Início, e isso tinha dois defeitos — sumia quando você ia para os Ajustes
  ou o navegador, e era a primeira coisa a ser fatiada quando a página
  rolava.
- **Lateral de navegação** à esquerda, no estilo do Windows 11: retrato,
  nome e estado no topo, as páginas no meio, e ligar/Discord fixos embaixo.
  O item ativo não muda de tamanho — ganha fundo, cor e uma barrinha de
  acento —, então a lista não pula ao trocar de página. Por dentro ainda é
  um `TabControl`, só que sem a faixa de abas: a lateral manda nele pelo
  `SelectedIndex`, e ele devolve a marca pela `SelectionChanged`, para o
  código poder trocar de página sozinho sem a lateral ficar para trás.
- **Página Navegador** com navegador embutido: Spotify, YouTube Music e YouTube,
  cada um na sua própria vista. Abre no Spotify. Trocar de site é trocar qual está visível — a
  de trás continua carregada, na página e na rolagem onde você parou, então a
  volta é instantânea. Elas nascem só quando você entra no site pela primeira
  vez, porque cada uma é um renderizador próprio. Clicar no site onde você já
  está volta para a página inicial dele. Os três dividem um perfil
  (`%APPDATA%\Alfredo\navegador`), então o login num vale no outro; entram
  mudos, e põem *Adicionar à fila* no
  botão da barra e no menu do clique direito — em cima de um link ele usa o
  link, então dá para encher a fila sem abrir vídeo nenhum. Do Spotify sai a
  lista de nomes; o som vem do YouTube. No Spotify e no YouTube Music o
  clique direito precisa de um script nosso para funcionar: os dois cancelam
  o evento e desenham o próprio menu, e nas listas a capa nem tem link acima
  dela — o alvo é procurado na linha ou no cartão inteiro. Em cima de uma
  faixa, o menu do site cede o lugar ao do navegador, com o nosso item; fora
  dela, e no tocador de vídeo, o menu deles continua inteiro.
- **Guarda o tamanho e o lugar da janela** entre sessões, maximizada
  inclusive. Se a janela tiver ficado num monitor que não existe mais, ele
  ignora o que estava salvo em vez de abrir fora da tela.
- **Canto do navegador arredondado por região do Windows**: o WebView2 é uma
  janela Win32 por cima do WPF e não obedece a `CornerRadius`, então o canto
  quadrado dele vazava pela moldura.
- **Expõe e troca o prefixo** do chat (`!` por padrão), tanto na aba Ajustes
  quanto pelo comando `!prefixo` no Discord.
- **Fecha para a bandeja**, com menu desenhado por nós: cantos arredondados,
  ícones vetoriais e as duas paletas, como manda o Windows 11.
- **Três abas** numa janela só — Início, Ajustes e Navegador. Antes os ajustes
  abriam em outra janela; não abrem mais.
- **Botão do Discord** no cabeçalho, para abrir o aplicativo antes de ligar o
  bot (o bot sobe de qualquer jeito, mas sem o Discord aberto você não
  consegue entrar no canal de voz para ouvir).
- **Tema claro e escuro**, seguindo o Windows por padrão, com acabamento do
  Windows 11: fundo Mica, cantos arredondados, barra de título no tom do tema.
- **Pode subir com o Windows**, minimizado na bandeja.
- **Uma instância só**: abrir de novo não abre nada — traz para a frente a
  janela que já existe, mesmo que ela esteja minimizada ou recolhida na
  bandeja. A segunda cópia toca um sinal nomeado, entrega a vez com
  `AllowSetForegroundWindow` e sai calada.

## Compilar

```powershell
dotnet build -c Release
```

O executável sai em `bin\Release\net10.0-windows\AlfredoPainel.exe`.

Para gerar o instalador que leva painel e bot para outra máquina, veja
[`../instalador`](../instalador).

Para criar os atalhos (Área de Trabalho, Menu Iniciar e, opcionalmente,
Inicialização do Windows):

```powershell
powershell -ExecutionPolicy Bypass -File atalhos.ps1
```

## Como ele conversa com o bot

O bot abre um servidor HTTP em `127.0.0.1:49731` que só aceita conexões da
própria máquina. O painel consulta `GET /status` uma vez por segundo e manda
comandos em `POST /acao`.

Consequência prática: se você ligar o bot pelo terminal (`npm start`), o painel
reconhece que ele já está no ar e comanda esse processo do mesmo jeito. E se
você abrir o bot duas vezes, a segunda vê a porta ocupada e sai sozinha.

Quando o bot não está rodando, `/status` simplesmente não responde — é assim
que o painel sabe que ele está desligado. Não há polling de erro nem retentativa
agressiva.

## Mapa dos arquivos

| Arquivo | O que tem dentro |
| --- | --- |
| `MainWindow.xaml` / `.cs` | A janela: as três abas, bandeja, laço de atualização, arraste da fila. |
| `Servicos/Cofre.cs` | Cifra e decifra o token com DPAPI (P/Invoke em crypt32). |
| `Servicos/ProcessoBot.cs` | Sobe e derruba o Node, e guarda as preferências. |
| `Servicos/ClienteStatus.cs` | Cliente HTTP do servidor local do bot. |
| `Modelos/Status.cs` | O formato do que o bot responde. |
| `Interop/JanelaModerna.cs` | Mica, cantos, barra de título escura (dwmapi). |
| `Interop/MenuFlutuante.cs` | Mostra um menu WPF a partir do ícone da bandeja. |
| `Servicos/AtalhoDeInicializacao.cs` | O atalho de "abrir com o Windows". |
| `Temas/Claro.xaml`, `Escuro.xaml` | As duas paletas, tiradas da arte do Alfredo. |
| `Temas/Estilos.xaml` | Botões, cartões, interruptores, barra de rolagem, ícones. |
| `atalhos.ps1` | Cria os atalhos do Windows. |

As preferências (tema, fechar na bandeja, ligar ao abrir, caminho do bot) ficam
em `%APPDATA%\Alfredo\config.json`. O token **não** fica lá.

## Se precisar esquecer o token

Aba **Ajustes** → botão **Esquecer**, ao lado do campo do token. Ou apague
`%APPDATA%\Alfredo\token.dat` na mão. Se o token tiver vazado em qualquer
lugar, não basta esquecer aqui: gere um novo no Discord Developer Portal
(aba **Bot** → **Reset Token**), porque o antigo continua válido até ser
resetado.
