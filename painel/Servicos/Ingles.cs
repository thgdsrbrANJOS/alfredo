namespace AlfredoPainel.Servicos;

/// <summary>
/// O painel em inglês. A chave é o texto exato em português, como está no
/// código e no XAML; o {0}, {1}... tem de continuar na tradução.
///
/// Frase nova no painel sem linha aqui aparece em português para quem usa
/// inglês — no Debug, Idioma.Faltando lista quais são.
/// </summary>
public static class Ingles
{
    public static readonly IReadOnlyDictionary<string, string> Frases = new Dictionary<string, string>
    {
        // ------------------------------------------------------ moldura
        ["Painel do Alfredo"] = "Alfredo Panel",
        ["Painel do Alfredo {0}"] = "Alfredo Panel {0}",
        ["Painel do Alfredo {0}  •  o mordomo da casa desde 2020"] = "Alfredo Panel {0}  •  the house butler since 2020",
        ["Atualizar"] = "Update",
        ["Como conseguir o token e ligar o Alfredo"] = "How to get the token and start Alfredo",
        ["Tutorial"] = "Tutorial",
        ["Versões publicadas e novidades"] = "Published versions and what's new",
        ["Versões"] = "Releases",
        ["Alfredo no GitHub"] = "Alfredo on GitHub",
        ["Minimizar"] = "Minimize",
        ["Maximizar"] = "Maximize",
        ["Restaurar"] = "Restore",

        // ------------------------------------------------------ lateral
        ["Desligado"] = "Off",
        ["O mordomo da casa. Ligue para ele entrar em serviço."] = "The house butler. Start him to put him on duty.",
        ["Início"] = "Home",
        ["Buscar"] = "Search",
        ["Histórico"] = "History",
        ["Ajustes"] = "Settings",
        ["Navegador"] = "Browser",
        ["Ligar o Alfredo"] = "Start Alfredo",
        ["Dispensar o Alfredo"] = "Dismiss Alfredo",
        ["Dispensar"] = "Dismiss",
        ["Abrir o Discord"] = "Open Discord",
        ["Pausado"] = "Paused",
        ["Tocando"] = "Playing",
        ["De prontidão"] = "Standing by",
        ["Na voz em {0}  •  acesso: {1}"] = "In voice at {0}  •  access: {1}",
        ["Em serviço  •  acesso: {0}"] = "On duty  •  access: {0}",

        // ------------------------------------------------------- início
        ["Pedir daqui"] = "Request from here",
        ["Cole um link do YouTube, do YouTube Music ou do Spotify, ou escreva o nome da música. Você precisa estar num canal de voz da casa."] =
            "Paste a YouTube, YouTube Music or Spotify link, or type the song name. You need to be in one of the server's voice channels.",
        ["Link ou nome da música"] = "Link or song name",
        ["Tocar"] = "Play",
        ["Casa"] = "Server",
        ["No ar há"] = "Online for",
        ["Latência"] = "Latency",
        ["Na fila"] = "In queue",
        ["Próximas"] = "Up next",
        ["Arraste pelos pontinhos para reordenar"] = "Drag by the dots to reorder",
        ["Limpar fila"] = "Clear queue",
        ["Tira todas as músicas da espera. A que está tocando continua."] = "Removes every waiting song. The one playing keeps going.",
        ["Arraste para mudar a ordem"] = "Drag to change the order",
        ["Tirar da fila"] = "Remove from queue",
        ["A fila está vazia"] = "The queue is empty",
        ["Peça uma música em “Pedir daqui”, pelo navegador, ou direto no Discord."] =
            "Request a song in “Request from here”, through the browser, or right in Discord.",
        ["Console"] = "Console",
        ["Limpar"] = "Clear",
        ["Nada no console"] = "Nothing in the console",
        ["O que o Alfredo fizer aparece aqui enquanto ele estiver ligado."] = "What Alfredo does shows up here while he's running.",
        ["{0}\n{1} membros"] = "{0}\n{1} members",
        ["{0} ms"] = "{0} ms",
        ["{0}d {1}h {2}min"] = "{0}d {1}h {2}m",
        ["{0}h {1}min"] = "{0}h {1}m",
        ["{0}min"] = "{0}m",
        ["{0}s"] = "{0}s",
        ["...e mais {0}."] = "...and {0} more.",
        ["Pedida pelo Spotify; o áudio toca pelo YouTube"] = "Requested from Spotify; the audio plays from YouTube",
        ["Pedida pelo YouTube Music"] = "Requested from YouTube Music",
        ["Pedida pelo YouTube"] = "Requested from YouTube",

        // ------------------------------------------------------- player
        ["Nada tocando"] = "Nothing playing",
        ["A casa está em silêncio."] = "The house is quiet.",
        ["De prontidão, aguardando um pedido."] = "Standing by, waiting for a request.",
        ["pedido por {0}"] = "requested by {0}",
        ["{0}\npedido por {1}"] = "{0}\nrequested by {1}",
        ["Tocando agora"] = "Now playing",
        ["Alfredo — desligado"] = "Alfredo — off",
        ["Alfredo — {0}"] = "Alfredo — {0}",
        ["Alfredo — de prontidão"] = "Alfredo — standing by",
        ["Música anterior"] = "Previous song",
        ["Pausar ou retomar"] = "Pause or resume",
        ["Próxima música"] = "Next song",
        ["Parar e limpar a fila"] = "Stop and clear the queue",
        ["Clique para saltar"] = "Click to seek",
        ["Saltar para {0}"] = "Seek to {0}",
        ["Esta faixa não aceita salto: duração desconhecida."] = "This track can't seek: unknown duration.",
        ["Não saltei: {0}"] = "Didn't seek: {0}",

        // --------------------------------------------------- avisos da fila
        ["Ligue o Alfredo primeiro"] = "Start Alfredo first",
        ["Ligue o Alfredo primeiro."] = "Start Alfredo first.",
        ["Pedindo: {0}"] = "Requesting: {0}",
        ["Pedido aceito."] = "Request accepted.",
        ["Adicionada à fila."] = "Added to the queue.",
        ["Recusado: {0}"] = "Refused: {0}",
        ["Não entrou na fila. {0}"] = "Not queued. {0}",
        ["O Alfredo não aceitou o pedido."] = "Alfredo didn't accept the request.",
        ["Não entrou na fila. Entre num canal de voz da casa antes de pedir."] = "Not queued. Join one of the server's voice channels before requesting.",
        ["Não movi: {0}"] = "Didn't move it: {0}",
        ["Não tirei: {0}"] = "Didn't remove it: {0}",
        ["Faixa tirada da fila."] = "Track removed from the queue.",
        ["Fila limpa ({0})."] = "Queue cleared ({0}).",
        ["Fila limpa. A música atual continua tocando."] = "Queue cleared. The current song keeps playing.",
        ["Não consegui limpar a fila."] = "Couldn't clear the queue.",
        ["Abrindo o Discord."] = "Opening Discord.",
        ["Discord não está instalado; abri no navegador."] = "Discord isn't installed; opened it in the browser.",
        ["Não consegui abrir o Discord: {0}"] = "Couldn't open Discord: {0}",

        // -------------------------------------------------------- buscar
        ["Buscar música"] = "Search music",
        ["Escreva o nome e escolha na lista, em vez de aceitar o primeiro resultado. O Music devolve música catalogada e demora um pouco mais; o YouTube devolve tudo o que foi postado. O Alfredo precisa estar ligado: quem procura é ele."] =
            "Type the name and pick from the list instead of taking the first result. Music returns catalogued songs and takes a little longer; YouTube returns everything that was posted. Alfredo needs to be running: he does the searching.",
        ["Procura no Spotify pelo navegador do painel. Clique com o botão direito numa música para pôr na fila."] =
            "Searches Spotify in the panel's browser. Right-click a song to queue it.",
        ["Clique com o botão direito numa música para pôr na fila."] = "Right-click a song to queue it.",
        ["Nome da música ou do artista"] = "Song or artist name",
        ["Resultados"] = "Results",
        ["Pôr na fila"] = "Queue",
        ["Procure uma música"] = "Search for a song",
        ["O que você escrever aí em cima vira uma lista aqui, com o nome do canal e a duração."] =
            "What you type above turns into a list here, with the channel name and duration.",
        ["Quem procura é ele: o painel só mostra o que ele achar."] = "He does the searching: the panel only shows what he finds.",
        ["Nada encontrado"] = "Nothing found",
        ["Tente outras palavras."] = "Try other words.",
        ["Busca “{0}”: {1} resultado(s)."] = "Search “{0}”: {1} result(s).",

        // ----------------------------------------------------- histórico
        ["Já tocou"] = "Already played",
        ["Nada tocou ainda"] = "Nothing played yet",
        ["Cada música que o Alfredo toca entra aqui, e fica mesmo depois de desligar."] =
            "Every song Alfredo plays lands here, and stays even after he's turned off.",
        ["O Alfredo está desligado"] = "Alfredo is off",
        ["A lista mora com ele: ligue para ver o que já tocou."] = "The list lives with him: start him to see what's been played.",
        ["há algum tempo"] = "a while ago",
        ["agora há pouco"] = "just now",
        ["há {0} min"] = "{0} min ago",
        ["há {0} h"] = "{0} h ago",
        ["há {0} d"] = "{0} d ago",
        ["Apagar tudo o que já tocou? Não dá para voltar atrás."] = "Delete everything that's been played? This can't be undone.",
        ["Limpar histórico"] = "Clear history",
        ["Não limpei o histórico: {0}"] = "Didn't clear the history: {0}",
        ["Histórico limpo."] = "History cleared.",

        // ------------------------------------------------------ navegador
        ["Voltar"] = "Back",
        ["Recarregar"] = "Reload",
        ["O som vem do YouTube; do Spotify vem só a lista de nomes."] = "The sound comes from YouTube; Spotify only provides the list of names.",
        ["Som do navegador"] = "Browser sound",
        ["Põe o que está aberto na fila do Alfredo"] = "Puts what's open into Alfredo's queue",
        ["Adicionar à fila"] = "Add to queue",
        ["Adicionar esta página à fila do Alfredo"] = "Add this page to Alfredo's queue",
        ["Adicionar à fila do Alfredo"] = "Add to Alfredo's queue",
        ["Abrindo o navegador..."] = "Opening the browser...",
        ["Abra um vídeo ou uma playlist e clique em “Adicionar à fila”. Você precisa estar num canal de voz da casa, e o Alfredo precisa estar ligado."] =
            "Open a video or a playlist and click “Add to queue”. You need to be in one of the server's voice channels, and Alfredo needs to be running.",
        ["O navegador está mudo. Clique para ouvir aqui."] = "The browser is muted. Click to listen here.",
        ["Som ligado. Clique para silenciar."] = "Sound on. Click to mute.",
        ["Não consegui abrir o navegador embutido. Ele depende do WebView2 Runtime, que o Windows 11 já traz; se foi removido, dá para reinstalar em go.microsoft.com/fwlink/p/?LinkId=2124703."] =
            "Couldn't open the built-in browser. It needs the WebView2 Runtime, which Windows 11 already includes; if it was removed, you can reinstall it from go.microsoft.com/fwlink/p/?LinkId=2124703.",
        ["WebView2: {0}"] = "WebView2: {0}",

        // ------------------------------------------------------- ajustes
        ["Token do bot"] = "Bot token",
        ["Guardado criptografado pelo Windows (DPAPI), amarrado à sua conta de usuário. Nem outra pessoa neste PC consegue ler o arquivo."] =
            "Stored encrypted by Windows (DPAPI), tied to your user account. Not even another person on this PC can read the file.",
        ["Trocar"] = "Change",
        ["Esquecer"] = "Forget",
        ["Guardar"] = "Save",
        ["Nenhum token guardado."] = "No token saved.",
        ["Como conseguir o token? Abrir o passo a passo"] = "How do I get the token? Open the walkthrough",
        ["Guardado e criptografado nesta máquina."] = "Saved and encrypted on this machine.",
        ["Nenhum token guardado. Pegue em discord.com/developers/applications → Bot → Reset Token."] =
            "No token saved. Get one at discord.com/developers/applications → Bot → Reset Token.",
        ["Cole o novo token. O atual continua valendo até você guardar."] = "Paste the new token. The current one stays valid until you save.",
        ["Cole o token no campo antes de guardar."] = "Paste the token in the field before saving.",
        ["Isso não parece um token de bot — eles têm três partes separadas por ponto.\n\nGuardar assim mesmo?"] =
            "That doesn't look like a bot token — they have three parts separated by dots.\n\nSave it anyway?",
        ["Confere o token"] = "Check the token",
        ["Token guardado, criptografado pelo Windows."] = "Token saved, encrypted by Windows.",
        ["Não consegui guardar"] = "Couldn't save",
        ["Não consegui guardar: {0}"] = "Couldn't save: {0}",
        ["Apagar o token guardado? O Alfredo não vai conseguir ligar até você colar outro.\n\nSe o token vazou em algum lugar, apagar aqui não basta: gere um novo no Discord Developer Portal, em Bot → Reset Token."] =
            "Delete the saved token? Alfredo won't be able to start until you paste another one.\n\nIf the token leaked somewhere, deleting it here isn't enough: generate a new one in the Discord Developer Portal, under Bot → Reset Token.",
        ["Esquecer o token"] = "Forget the token",
        ["Token apagado do cofre."] = "Token removed from the vault.",
        ["Preciso do token do bot antes de chamar o Alfredo.\n\nPegue em discord.com/developers/applications → aba Bot → Reset Token, e cole na aba Ajustes, que vou abrir agora."] =
            "I need the bot token before calling Alfredo.\n\nGet it at discord.com/developers/applications → Bot tab → Reset Token, and paste it in Settings, which I'll open now.",
        ["Falta o token"] = "Token missing",
        ["Falha ao ligar: {0}"] = "Failed to start: {0}",
        ["Não consegui ligar o Alfredo"] = "Couldn't start Alfredo",
        ["O Alfredo foi ligado fora deste painel; posso dispensa-lo mesmo assim."] = "Alfredo was started outside this panel; I can dismiss him anyway.",

        ["Comandos no chat"] = "Chat commands",
        ["Desligado, o Alfredo atende só pelos comandos de barra — e nem pede permissão para ler mensagem. Ligado, ele também responde a mensagens que comecem com o prefixo."] =
            "When off, Alfredo only answers slash commands — and doesn't even ask for permission to read messages. When on, he also answers messages that start with the prefix.",
        ["Atender comandos de texto com prefixo"] = "Answer text commands with a prefix",
        ["Aplicar"] = "Apply",
        ["No chat: {0}play 50 cent"] = "In chat: {0}play 50 cent",
        ["Comandos de texto ligados."] = "Text commands on.",
        ["Comandos de texto desligados."] = "Text commands off.",
        ["Religue o bot para isso valer: a permissão de ler mensagens só é pedida ao entrar no ar. E ela precisa estar ligada no Portal do Discord, em Bot → Message Content Intent."] =
            "Restart the bot for this to take effect: permission to read messages is only requested when going online. It also has to be enabled in the Discord Portal, under Bot → Message Content Intent.",
        ["O prefixo tem de 1 a 5 caracteres, sem espaços. Por exemplo: !  ou  ->"] = "The prefix must be 1 to 5 characters, no spaces. For example: !  or  ->",
        ["Prefixo inválido"] = "Invalid prefix",
        ["Prefixo do chat agora é \"{0}\"."] = "Chat prefix is now \"{0}\".",

        ["Quem pode pedir música"] = "Who can request music",
        ["Vale para os dois caminhos, barra e texto. Você, como dono, passa sempre."] = "Applies to both slash and text commands. You, as the owner, always get through.",
        ["Todos"] = "Everyone",
        ["Por cargo"] = "By role",
        ["Só você"] = "Only you",
        ["Acesso agora é \"{0}\"."] = "Access is now \"{0}\".",
        ["Só você, os IDs de USUARIOS_PERMITIDOS e quem tiver um cargo listado em CARGOS_PERMITIDOS, no .env do bot."] =
            "Only you, the IDs in USUARIOS_PERMITIDOS and anyone with a role listed in CARGOS_PERMITIDOS, in the bot's .env.",
        ["Só você e os IDs listados em USUARIOS_PERMITIDOS, no .env do bot."] = "Only you and the IDs listed in USUARIOS_PERMITIDOS, in the bot's .env.",
        ["Qualquer pessoa do servidor pode pedir música."] = "Anyone on the server can request music.",

        ["Aparência"] = "Appearance",
        ["Em \"Sistema\" o painel acompanha o tema do Windows."] = "With \"System\" the panel follows the Windows theme.",
        ["Idioma"] = "Language",
        ["Vale para o painel e para o que o Alfredo escreve no Discord. Em \"Sistema\", segue o idioma do Windows."] =
            "Applies to the panel and to what Alfredo writes in Discord. With \"System\", it follows the Windows language.",

        ["Comportamento"] = "Behavior",
        ["Fechar para a bandeja, em vez de sair"] = "Close to the tray instead of exiting",
        ["Ligar o Alfredo ao abrir o painel"] = "Start Alfredo when the panel opens",
        ["Abrir o painel junto com o Windows, minimizado"] = "Open the panel with Windows, minimized",
        ["Avisar na bandeja quando a música trocar"] = "Notify in the tray when the song changes",
        ["Só quando o painel não está na sua frente — olhando para ele, você já viu a troca."] = "Only when the panel isn't in front of you — if you're looking at it, you've already seen the change.",
        ["Teclas de mídia do teclado controlam o Alfredo"] = "Keyboard media keys control Alfredo",
        ["Valem com o painel aberto, mesmo na bandeja. Enquanto estiverem ligadas, o Spotify e o navegador não respondem a elas."] =
            "They work while the panel is open, even in the tray. While on, Spotify and the browser won't respond to them.",
        ["O painel vai abrir junto com o Windows, minimizado."] = "The panel will open with Windows, minimized.",
        ["O painel não abre mais junto com o Windows."] = "The panel no longer opens with Windows.",
        ["Não consegui mexer na inicialização"] = "Couldn't change the startup setting",
        ["Teclas de mídia devolvidas ao Windows."] = "Media keys handed back to Windows.",
        ["Não consegui reservar nenhuma tecla de mídia: outro programa já as tem."] = "Couldn't reserve any media key: another program already has them.",
        ["Reservei {0} de 4 teclas de mídia; as outras já eram de outro programa."] = "Reserved {0} of 4 media keys; the others already belonged to another program.",
        ["Teclas de mídia agora mandam no Alfredo."] = "Media keys now control Alfredo.",
        ["Tecla de mídia: {0}"] = "Media key: {0}",

        ["Atualizações"] = "Updates",
        ["O painel procura versões novas na página de versões do Alfredo no GitHub. O instalador só roda se a assinatura dele conferir com a chave que vem embutida aqui."] =
            "The panel looks for new versions on Alfredo's releases page on GitHub. The installer only runs if its signature matches the key built into this panel.",
        ["Procurar atualizações ao abrir o painel"] = "Check for updates when the panel opens",
        ["Procurar agora"] = "Check now",
        ["Ver as versões"] = "See releases",

        ["Pasta do bot"] = "Bot folder",
        ["Escolher outra..."] = "Choose another...",
        ["Abrir no Explorador"] = "Open in Explorer",
        ["Não encontrei. Procuro uma pasta com index.js ao lado do painel. Aponte a pasta na mão aqui embaixo."] =
            "Not found. I look for a folder with index.js next to the panel. Point to the folder by hand below.",
        ["Onde está o index.js do Alfredo?"] = "Where is Alfredo's index.js?",
        ["Não tem um index.js nessa pasta. Escolha a pasta do bot, não a de cima."] = "There's no index.js in that folder. Pick the bot's folder, not the one above it.",
        ["Pasta errada"] = "Wrong folder",
        ["Pasta do bot: {0}"] = "Bot folder: {0}",

        // ---------------------------------------------------------- bandeja
        ["Abrir o painel"] = "Open the panel",
        ["Sair"] = "Exit",
        ["Continuo em serviço aqui na bandeja."] = "Still on duty down here in the tray.",

        // ------------------------------------------------------ atualização
        ["Procurando…"] = "Checking…",
        ["Você está na versão mais recente ({0}). Conferido às {1:HH:mm}."] = "You're on the latest version ({0}). Checked at {1:t}.",
        ["Atualizar para {0}"] = "Update to {0}",
        ["Versão nova publicada. Clique para ver o que mudou e instalar."] = "New version published. Click to see what changed and install.",
        ["A versão {0} está disponível. Use o botão azul na barra de título."] = "Version {0} is available. Use the blue button in the title bar.",
        ["Versão nova do Alfredo disponível: {0}."] = "New Alfredo version available: {0}.",
        ["A versão {0} do Alfredo está disponível."] = "Alfredo version {0} is available.",
        ["Não deu para conferir agora: {0}"] = "Couldn't check right now: {0}",
        ["Atualização: {0}"] = "Update: {0}",
        ["\n\nO que mudou:\n{0}"] = "\n\nWhat changed:\n{0}",
        ["\n\nO Alfredo vai sair do canal de voz durante a atualização e volta quando você ligá-lo de novo."] =
            "\n\nAlfredo will leave the voice channel during the update and come back when you start him again.",
        ["Instalar o Alfredo {0}? Você está na {1}.{2}{3}\n\nO Windows vai pedir permissão de administrador. O token e as configurações ficam como estão."] =
            "Install Alfredo {0}? You're on {1}.{2}{3}\n\nWindows will ask for administrator permission. Your token and settings stay as they are.",
        ["Atualizar o Alfredo"] = "Update Alfredo",
        ["Atualizar agora"] = "Update now",
        ["Depois"] = "Later",
        ["Baixando {0:P0}"] = "Downloading {0:P0}",
        ["Abrindo o instalador…"] = "Opening the installer…",
        ["Atualização cancelada: o Windows não recebeu permissão de administrador."] = "Update canceled: Windows didn't get administrator permission.",
        ["Instalando o Alfredo {0}. O painel fecha e volta sozinho."] = "Installing Alfredo {0}. The panel will close and come back on its own.",
        ["A atualização não deu certo"] = "The update didn't work",
        ["Esta cópia do painel foi compilada sem a chave de publicação."] = "This copy of the panel was built without the publishing key.",
        ["Ainda não há versão publicada na página do Alfredo."] = "There's no version published on Alfredo's page yet.",
        ["O aviso de versão nova não tem uma assinatura válida e foi ignorado."] = "The new-version notice doesn't have a valid signature and was ignored.",
        ["Endereço de download inesperado; a atualização foi recusada."] = "Unexpected download address; the update was refused.",
        ["O arquivo baixado não confere com a assinatura da versão e foi apagado."] = "The downloaded file doesn't match the version's signature and was deleted.",

        // -------------------------------------------------------- tutorial
        ["Primeiros passos"] = "Getting started",
        ["Bem-vindo à casa"] = "Welcome to the house",
        ["O Alfredo toca música no seu servidor do Discord, mas ele precisa de uma conta de bot que seja sua. Criar essa conta leva uns três minutos, é de graça, e você só faz uma vez.\n\nNo fim deste passo a passo você vai ter o token guardado com segurança neste computador e o Alfredo convidado para o seu servidor."] =
            "Alfredo plays music on your Discord server, but he needs a bot account of your own. Creating it takes about three minutes, it's free, and you only do it once.\n\nBy the end of this walkthrough you'll have the token safely stored on this computer and Alfredo invited to your server.",
        ["Crie o aplicativo"] = "Create the application",
        ["Tudo começa no Portal do Desenvolvedor do Discord, entrando com a sua conta de sempre."] = "It all starts at the Discord Developer Portal, signing in with your usual account.",
        ["Clique em “Abrir o Portal do Desenvolvedor” aqui embaixo."] = "Click “Open the Developer Portal” below.",
        ["No canto de cima, clique em New Application."] = "In the top corner, click New Application.",
        ["Dê o nome Alfredo (ou o que preferir), aceite os termos e clique em Create."] = "Name it Alfredo (or whatever you like), accept the terms and click Create.",
        ["Abrir o Portal do Desenvolvedor"] = "Open the Developer Portal",
        ["Copie o token"] = "Copy the token",
        ["O token é a chave que deixa o painel ligar o bot no seu nome."] = "The token is the key that lets the panel run the bot on your behalf.",
        ["No menu da esquerda do aplicativo, abra a aba Bot."] = "In the application's left menu, open the Bot tab.",
        ["Clique em Reset Token e confirme (o Discord pode pedir a sua senha ou o código de dois fatores)."] =
            "Click Reset Token and confirm (Discord may ask for your password or two-factor code).",
        ["Clique em Copy. O token só aparece uma vez — se fechar a página, é só gerar outro."] =
            "Click Copy. The token only shows once — if you close the page, just generate another.",
        ["O token é a senha do bot. Não mande em conversa, não poste em lugar nenhum e não envie para ninguém que peça — nem para quem diz ser do suporte. Quem tem o token controla o bot. Se ele vazar, volte aqui e clique em Reset Token: o antigo para de valer na hora."] =
            "The token is the bot's password. Don't send it in chats, don't post it anywhere and don't give it to anyone who asks — not even someone claiming to be support. Whoever has the token controls the bot. If it leaks, come back here and click Reset Token: the old one stops working immediately.",
        ["Tranque a porta"] = "Lock the door",
        ["Ainda na aba Bot, dois ajustes que deixam o Alfredo só seu."] = "Still on the Bot tab, two settings that keep Alfredo yours alone.",
        ["Desligue Public Bot. Assim só você consegue convidar o Alfredo para um servidor."] = "Turn off Public Bot. That way only you can invite Alfredo to a server.",
        ["Se quiser pedir música escrevendo no chat (!play), ligue Message Content Intent. Sem isso ele atende só pelos comandos de barra (/play), que é o recomendado."] =
            "If you want to request music by typing in chat (!play), turn on Message Content Intent. Without it he only answers slash commands (/play), which is recommended.",
        ["Clique em Save Changes no rodapé da página."] = "Click Save Changes at the bottom of the page.",
        ["Cole o token aqui"] = "Paste the token here",
        ["Cole o token no campo abaixo e clique em Guardar. Ele é criptografado pelo Windows e amarrado à sua conta deste computador: nem outra pessoa neste PC consegue ler o arquivo, e o painel nunca mostra o token inteiro de volta."] =
            "Paste the token in the field below and click Save. It's encrypted by Windows and tied to your account on this computer: not even another person on this PC can read the file, and the panel never shows the full token back.",
        ["Convide o Alfredo para o seu servidor"] = "Invite Alfredo to your server",
        ["Falta só pôr o Alfredo dentro de casa. O convite já vai com as permissões certas — ver canais, mandar mensagens, conectar e falar em canal de voz — e nada além disso."] =
            "All that's left is letting Alfredo into the house. The invite already carries the right permissions — view channels, send messages, connect and speak in voice channels — and nothing more.",
        ["Clique em “Abrir o convite”."] = "Click “Open the invite”.",
        ["Escolha o seu servidor e clique em Autorizar."] = "Pick your server and click Authorize.",
        ["Volte aqui, ligue o Alfredo e entre num canal de voz. Peça a primeira com /play."] = "Come back here, start Alfredo and join a voice channel. Request the first song with /play.",
        ["Abrir o convite"] = "Open the invite",
        ["Passo {0} de {1}"] = "Step {0} of {1}",
        ["Apoie o projeto"] = "Support the project",
        ["Gostou do Alfredo?"] = "Enjoying Alfredo?",
        ["O Alfredo é feito com carinho e distribuído de graça: sem anúncios, sem plano pago e sem limite de músicas. Se ele já animou as noites do seu servidor, considere apoiar o projeto. Qualquer valor ajuda a manter o mordomo em serviço e a trazer novidades para todo mundo."] = "Alfredo is made with care and given away for free: no ads, no paid plan and no song limits. If he has already livened up your server's nights, consider supporting the project. Any amount helps keep the butler on duty and bring new features to everyone.",
        ["QR code da página de doação"] = "QR code for the donation page",
        ["Doe pelo celular"] = "Donate from your phone",
        ["Aponte a câmera para o código, ou abra a página aqui no computador. A doação é pelo PayPal, com cartão ou saldo, e você escolhe o valor."] = "Point your camera at the code, or open the page here on the computer. Donations go through PayPal, by card or balance, and you choose the amount.",
        ["Quem não doar continua com o Alfredo inteiro, do mesmo jeito."] = "If you don't donate, you still get all of Alfredo, just the same.",
        ["Agora não"] = "Not now",
        ["Copiar link"] = "Copy link",
        ["Doar pelo PayPal"] = "Donate with PayPal",
        ["Link de doação copiado."] = "Donation link copied.",
        ["Não consegui copiar agora. Tente de novo."] = "Couldn't copy right now. Try again.",
        ["Começar"] = "Start",
        ["Concluir"] = "Finish",
        ["Próximo"] = "Next",
        ["Pular por agora"] = "Skip for now",
        ["Dê um rosto ao Alfredo"] = "Give Alfredo a face",
        ["Opcional: use o retrato do Alfredo como foto do bot. É ela que aparece para todo mundo no Discord."] = "Optional: use Alfredo's portrait as the bot's picture. That's what everyone sees on Discord.",
        ["Clique em “Salvar a imagem do Alfredo” aqui embaixo e escolha onde guardar."] = "Click “Save Alfredo's picture” below and choose where to keep it.",
        ["No Portal, abra a aba Bot, clique no ícone redondo ao lado do nome e envie a imagem."] = "In the Portal, open the Bot tab, click the round icon next to the name and upload the picture.",
        ["Se quiser, faça o mesmo em General Information, no campo App Icon. Depois clique em Save Changes."] = "If you like, do the same in General Information, in the App Icon field. Then click Save Changes.",
        ["Salvar a imagem do Alfredo"] = "Save Alfredo's picture",
        ["Imagem PNG"] = "PNG image",
        ["Imagem salva em {0}."] = "Picture saved as {0}.",
        ["Não consegui salvar a imagem: {0}"] = "Couldn't save the picture: {0}",
        ["Para usar como foto do bot no Discord"] = "To use as the bot's picture on Discord",
        ["Token guardado ({0}). Pode seguir."] = "Token saved ({0}). You can go on.",
        ["Cole com Ctrl+V. O campo esconde o que você colou."] = "Paste with Ctrl+V. The field hides what you pasted.",
        ["O campo está vazio. Copie o token no Portal (botão Copy) e cole aqui."] = "The field is empty. Copy the token in the Portal (Copy button) and paste it here.",
        ["Isso não parece um token de bot. Confira se copiou o da aba Bot (Reset Token → Copy), e não o Client Secret nem o Application ID."] =
            "That doesn't look like a bot token. Make sure you copied the one from the Bot tab (Reset Token → Copy), not the Client Secret or the Application ID.",

        // ---------------------------------------------------------- serviços
        ["Não descobri o caminho do próprio executável."] = "Couldn't find the panel's own executable path.",
        ["O Windows Script Host não está disponível nesta máquina."] = "Windows Script Host isn't available on this machine.",
        ["Token vazio."] = "Empty token.",
        ["DPAPI falhou (erro {0})."] = "DPAPI failed (error {0}).",
        ["Não encontrei a pasta do bot (a que tem o index.js). Aponte-a nas configurações do painel."] =
            "Couldn't find the bot folder (the one with index.js). Point to it in the panel's settings.",
        ["— O Alfredo saiu de serviço. —"] = "— Alfredo is off duty. —",
        ["Chamando o Alfredo em {0}"] = "Calling Alfredo in {0}",
        ["Dispensando o Alfredo..."] = "Dismissing Alfredo...",
        ["Não respondeu a tempo; encerrando à força."] = "Didn't answer in time; forcing it to close.",
        // --------------------------------------------------------- 2.3
        ["Procurando..."] = "Searching...",
        ["“{0}” no YouTube Music"] = "“{0}” on YouTube Music",
        ["“{0}” no YouTube"] = "“{0}” on YouTube",
        ["O Alfredo saiu de serviço sem avisar. O registro, nos Ajustes, tem os detalhes."] =
            "Alfredo went off duty without warning. The log, in Settings, has the details.",
        ["O Alfredo saiu de serviço: {0}"] = "Alfredo went off duty: {0}",
        ["Procurando a música…"] = "Looking for the song…",
    };
}
