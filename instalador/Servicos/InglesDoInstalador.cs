namespace AlfredoInstalador.Servicos;

/// <summary>
/// O instalador em inglês. Mesma regra do painel: a chave é o texto exato em
/// português, e os {0}, {1}... continuam na tradução.
/// </summary>
public static class InglesDoInstalador
{
    public static readonly IReadOnlyDictionary<string, string> Frases = new Dictionary<string, string>
    {
        // ---------------------------------------------------- cabeçalho
        ["Instalar o Alfredo"] = "Install Alfredo",
        ["Passo 1 de 4 — boas-vindas"] = "Step 1 of 4 — welcome",
        ["Passo {0} de {1} — {2}"] = "Step {0} of {1} — {2}",
        ["boas-vindas"] = "welcome",
        ["o que vai sair"] = "what will be removed",
        ["termos e privacidade"] = "terms and privacy",
        ["opções"] = "options",
        ["instalando"] = "installing",
        ["desinstalando"] = "uninstalling",
        ["fim"] = "done",
        ["Tema: segue o Windows"] = "Theme: follows Windows",
        ["Tema: claro"] = "Theme: light",
        ["Tema: escuro"] = "Theme: dark",

        // ---------------------------------------------------- boas-vindas
        ["O mordomo chegou"] = "The butler has arrived",
        ["Este instalador coloca nesta máquina o painel do Alfredo e o bot de música que ele comanda. Leva um ou dois minutos."] =
            "This installer puts the Alfredo panel and the music bot it controls on this machine. It takes a minute or two.",
        ["O QUE VEM JUNTO"] = "WHAT'S INCLUDED",
        ["Painel do Alfredo — a janela que liga e comanda o bot"] = "Alfredo Panel — the window that starts and controls the bot",
        ["O bot de música, com o código inteiro em texto"] = "The music bot, with all of its code as plain text",
        ["Atalho no menu Iniciar e desinstalador registrado"] = "Start menu shortcut and a registered uninstaller",
        ["Node.js, yt-dlp, FFmpeg e WebView2, se faltarem, pelo winget"] = "Node.js, yt-dlp, FFmpeg and WebView2, if missing, through winget",
        ["{0} MB a copiar"] = "{0} MB to copy",
        ["sem carga embutida"] = "no embedded payload",
        ["Versão {0} · {1}"] = "Version {0} · {1}",
        ["Versão instalada: {0}"] = "Installed version: {0}",

        // ------------------------------------------------- desinstalação
        ["Desinstalar o Alfredo"] = "Uninstall Alfredo",
        ["Até a próxima"] = "Until next time",
        ["esta máquina"] = "this machine",
        ["Isto remove o painel e o bot de {0}, junto com os atalhos. O seu bot no Discord continua existindo: ele vive no Portal do Desenvolvedor, não aqui."] =
            "This removes the panel and the bot from {0}, along with the shortcuts. Your bot on Discord keeps existing: it lives in the Developer Portal, not here.",
        ["Arquivos do painel e do bot"] = "Panel and bot files",
        ["Atalhos do menu Iniciar e da área de trabalho"] = "Start menu and desktop shortcuts",
        ["Registro em Aplicativos instalados"] = "Entry in Installed apps",
        ["Node.js, yt-dlp e FFmpeg ficam — outros programas podem usá-los"] = "Node.js, yt-dlp and FFmpeg stay — other programs may use them",
        ["Apagar também o token, as configurações e o login do navegador"] = "Also delete the token, the settings and the browser login",
        ["Remover o Alfredo desta máquina?"] = "Remove Alfredo from this machine?",
        ["Desinstalar"] = "Uninstall",
        ["Desinstalando o Alfredo…"] = "Uninstalling Alfredo…",
        ["Alfredo removido"] = "Alfredo removed",
        ["Saiu tudo, inclusive o token e as configurações. Obrigado pela companhia."] = "Everything is gone, including the token and the settings. Thanks for the company.",
        ["Sobrou coisa"] = "Something was left behind",
        ["A desinstalação parou: {0}"] = "The uninstall stopped: {0}",
        ["Fechando o Alfredo"] = "Closing Alfredo",
        ["Removendo os atalhos"] = "Removing the shortcuts",
        ["Atalhos removidos."] = "Shortcuts removed.",
        ["Tirando do registro do Windows"] = "Removing from the Windows registry",
        ["Saiu da lista de aplicativos instalados."] = "Removed from the installed apps list.",
        ["Apagando os arquivos do programa"] = "Deleting the program files",
        ["Quase lá"] = "Almost there",
        ["Token, configuração e perfil do navegador apagados."] = "Token, settings and browser profile deleted.",
        ["Não apaguei {0}: {1}"] = "Didn't delete {0}: {1}",
        ["Seus dados ficaram em {0}, como você pediu."] = "Your data stayed in {0}, as you asked.",
        ["Arquivos removidos. O resto sai sozinho em alguns segundos."] = "Files removed. The rest goes away on its own in a few seconds.",
        ["Arquivos removidos."] = "Files removed.",

        // ---------------------------------------------------------- termos
        ["Termos de uso"] = "Terms of use",
        ["Política de privacidade"] = "Privacy policy",
        ["Eu li e aceito os termos de uso e a política de privacidade"] = "I have read and accept the terms of use and the privacy policy",
        ["(texto não encontrado neste instalador)"] = "(text not found in this installer)",
        ["Marque a caixa para continuar."] = "Check the box to continue.",
        ["Nenhum dado seu sai desta máquina."] = "None of your data leaves this machine.",

        // ---------------------------------------------------------- opções
        ["ONDE INSTALAR"] = "WHERE TO INSTALL",
        ["Procurar…"] = "Browse…",
        ["Onde instalar o Alfredo"] = "Where to install Alfredo",
        ["Esse caminho não parece válido."] = "That path doesn't look valid.",
        ["Atenção: {0} livres em {1}, e a instalação pede cerca de {2}."] = "Warning: {0} free on {1}, and the installation needs about {2}.",
        ["{0} livres em {1}. A instalação ocupa cerca de {2}."] = "{0} free on {1}. The installation takes about {2}.",
        ["Não consegui medir o espaço desse caminho."] = "Couldn't measure the space on that path.",
        ["PROGRAMAS DE APOIO"] = "SUPPORT PROGRAMS",
        ["O Alfredo depende destes. O instalador busca pelo winget, dos repositórios oficiais, o que faltar."] =
            "Alfredo depends on these. The installer fetches whatever is missing through winget, from the official repositories.",
        ["{0} — já está aqui"] = "{0} — already here",
        ["{0} — vai ser instalado ({1})"] = "{0} — will be installed ({1})",
        ["O winget não existe nesta máquina. O que falta terá de ser instalado à mão depois."] = "winget isn't on this machine. Whatever is missing will have to be installed by hand later.",
        ["executa o bot"] = "runs the bot",
        ["lê as fontes de áudio"] = "reads the audio sources",
        ["converte o áudio para o Discord"] = "converts the audio for Discord",
        ["desenha o navegador embutido do painel"] = "draws the panel's built-in browser",
        ["Instalar o que estiver faltando"] = "Install whatever is missing",
        ["ATALHOS"] = "SHORTCUTS",
        ["Criar atalho na área de trabalho"] = "Create a desktop shortcut",
        ["Abrir o painel junto com o Windows, minimizado na bandeja"] = "Open the panel with Windows, minimized to the tray",
        ["Abrir o painel quando terminar"] = "Open the panel when finished",
        ["Caminho inválido"] = "Invalid path",
        ["Não instalo na raiz de um disco: o desinstalador apaga a pasta que instalou, e aqui isso levaria o disco inteiro. Escolha uma subpasta."] =
            "I won't install at the root of a drive: the uninstaller deletes the folder it installed to, and here that would take the whole drive. Pick a subfolder.",
        ["Escolha uma subpasta"] = "Pick a subfolder",
        ["A pasta {0} já tem arquivos e não parece ser uma instalação do Alfredo. Os arquivos com o mesmo nome vão ser sobrescritos, e o desinstalador apaga essa pasta inteira depois. Continuar?"] =
            "The folder {0} already has files and doesn't look like an Alfredo installation. Files with the same name will be overwritten, and the uninstaller deletes that whole folder later. Continue?",
        ["A pasta não está vazia"] = "The folder isn't empty",

        // ------------------------------------------------------ botões
        ["Voltar"] = "Back",
        ["Continuar"] = "Continue",
        ["Instalar"] = "Install",
        ["Abrir o painel"] = "Open the panel",

        // ------------------------------------------------------ instalando
        ["Preparando…"] = "Preparing…",
        ["Instalador do Alfredo {0}"] = "Alfredo installer {0}",
        ["Destino: {0}"] = "Destination: {0}",
        ["Fechando o Alfredo, se estiver aberto"] = "Closing Alfredo, if it's open",
        ["Pedi ao bot que se desligasse."] = "Asked the bot to shut down.",
        ["Fechei {0}."] = "Closed {0}.",
        ["Instalando em {0}"] = "Installing to {0}",
        ["Copiando os arquivos"] = "Copying the files",
        ["{0} arquivos copiados."] = "{0} files copied.",
        ["Caminho suspeito na carga: {0}"] = "Suspicious path in the payload: {0}",
        ["Desinstalador em {0}"] = "Uninstaller at {0}",
        ["O winget não está nesta máquina. Instale à mão: "] = "winget isn't on this machine. Install by hand: ",
        ["Instalando {0}"] = "Installing {0}",
        ["Instalando {0} pelo winget…"] = "Installing {0} through winget…",
        ["{0}: o pacote não aceita instalação para a máquina. Tentando para este usuário…"] = "{0}: the package doesn't support a machine-wide install. Trying for this user…",
        ["O winget devolveu {0} ao instalar {1}."] = "winget returned {0} while installing {1}.",
        ["{0}: pronto."] = "{0}: done.",
        ["Não instalei {0}: {1}"] = "Didn't install {0}: {1}",
        ["Instale depois com: winget install --id {0}"] = "Install it later with: winget install --id {0}",
        ["Baixando as bibliotecas do bot"] = "Downloading the bot's libraries",
        ["npm install (isso leva um minuto na primeira vez)…"] = "npm install (this takes a minute the first time)…",
        ["O npm devolveu {0}. Rode \"npm install\" na pasta do bot para ver o motivo com calma."] =
            "npm returned {0}. Run \"npm install\" in the bot folder to see why.",
        ["Bibliotecas do bot instaladas."] = "Bot libraries installed.",
        ["Sem npm no caminho: as bibliotecas do bot ficam para depois. Abra a pasta do bot e rode \"npm install\"."] =
            "No npm on PATH: the bot's libraries are left for later. Open the bot folder and run \"npm install\".",
        ["Criando os atalhos"] = "Creating the shortcuts",
        ["Atalho no menu Iniciar."] = "Start menu shortcut.",
        ["Atalho na área de trabalho."] = "Desktop shortcut.",
        ["Vai abrir junto com o Windows, minimizado na bandeja."] = "Will open with Windows, minimized to the tray.",
        ["Registrando no Windows"] = "Registering with Windows",
        ["Aparece agora em Configurações → Aplicativos instalados."] = "Now shows up in Settings → Installed apps.",
        ["Pronto"] = "Done",
        ["Não consegui iniciar {0}."] = "Couldn't start {0}.",
        ["Não consegui escrever no registro. Rode o instalador como administrador."] = "Couldn't write to the registry. Run the installer as administrator.",
        ["Bot de música para Discord e o painel que o comanda."] = "Discord music bot and the panel that controls it.",
        ["O Windows Script Host não está disponível nesta máquina."] = "Windows Script Host isn't available on this machine.",
        ["Este instalador saiu sem a carga dentro. Gere-o de novo com empacotar.ps1."] = "This installer was built without its payload. Build it again with empacotar.ps1.",
        ["Este instalador saiu sem a carga dentro — não há o que instalar. Gere-o de novo com empacotar.ps1."] =
            "This installer was built without its payload — there's nothing to install. Build it again with empacotar.ps1.",
        ["Instalador incompleto"] = "Incomplete installer",

        // --------------------------------------------------------------- fim
        ["Alfredo instalado"] = "Alfredo installed",
        ["Alfredo {0} instalado"] = "Alfredo {0} installed",
        ["O painel está no menu Iniciar. Na primeira vez ele vai pedir o token do seu bot: cole na janela do painel, nunca em conversa. O painel guarda cifrado e não mostra de volta."] =
            "The panel is in the Start menu. The first time, it will ask for your bot's token: paste it into the panel window, never into a chat. The panel stores it encrypted and never shows it back.",
        ["Instalação cancelada"] = "Installation canceled",
        ["Parei no meio. O que já foi para {0} ficou lá; apague a pasta à mão, ou rode o instalador de novo para terminar."] =
            "I stopped halfway. What already went to {0} stayed there; delete the folder by hand, or run the installer again to finish.",
        ["Cancelado por você."] = "Canceled by you.",
        ["A instalação parou: {0}"] = "The installation stopped: {0}",
        ["Não deu"] = "It didn't work",
        ["ERRO: {0}"] = "ERROR: {0}",
        ["Atualizando o Alfredo"] = "Updating Alfredo",
        ["Atualizando de {0} para {1}"] = "Updating from {0} to {1}",
        ["Abrindo o painel de novo…"] = "Opening the panel again…",
        ["Fechar agora deixa a instalação pela metade. Fechar mesmo?"] = "Closing now leaves the installation half done. Close anyway?",
        ["Ainda estou trabalhando"] = "Still working",

        // ---------------------------------------------------- avisos e caixas
        ["Escreva um caminho completo, como C:\\Program Files\\Alfredo."] =
            "Type a full path, like C:\\Program Files\\Alfredo.",
        ["Saiu tudo. Suas configurações ficaram em %APPDATA%\\Alfredo, esperando uma próxima instalação."] =
            "Everything is gone. Your settings stayed in %APPDATA%\\Alfredo, waiting for a future install.",
        ["Fechar agora deixa a desinstalação pela metade. Fechar mesmo?"] =
            "Closing now leaves the uninstall half done. Close anyway?",
        ["Ver o que aconteceu"] = "See what happened",
        ["O QUE VAI SAIR"] = "WHAT WILL BE REMOVED",
        ["Da versão {0} para a {1}"] = "From version {0} to {1}",
        ["Não apaguei {0}: não parece uma instalação do Alfredo."] =
            "Didn't delete {0}: it doesn't look like an Alfredo installation.",
    };
}
