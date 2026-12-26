using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AlfredoPainel.Servicos;
using Brush = System.Windows.Media.Brush;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AlfredoPainel;

/// <summary>
/// Primeiros passos: leva quem nunca criou um bot do Developer Portal até o
/// Alfredo no ar, com o token guardado e o convite aceito.
///
/// O token nunca passa por conversa, e-mail nem arquivo de texto: é colado
/// num campo de senha daqui e vai direto para o cofre (DPAPI).
/// </summary>
public partial class MainWindow
{
    private sealed record ItemDoPasso(int Numero, string Texto);

    private sealed record PassoDoTutorial(
        string Titulo,
        string Texto,
        string Icone,
        string[]? Itens = null,
        string? Aviso = null,
        string? Acao = null,
        Action? AoAgir = null,
        bool PedeToken = false);

    private PassoDoTutorial[] _passos = [];
    private int _passo;

    private PassoDoTutorial[] MontarPassos() =>
    [
        new(T("Bem-vindo à casa"),
            T("O Alfredo toca música no seu servidor do Discord, mas ele precisa de uma conta de bot que seja sua. Criar essa conta leva uns três minutos, é de graça, e você só faz uma vez.\n\nNo fim deste passo a passo você vai ter o token guardado com segurança neste computador e o Alfredo convidado para o seu servidor."),
            "GeoCasa"),

        new(T("Crie o aplicativo"),
            T("Tudo começa no Portal do Desenvolvedor do Discord, entrando com a sua conta de sempre."),
            "GeoGlobo",
            Itens:
            [
                T("Clique em “Abrir o Portal do Desenvolvedor” aqui embaixo."),
                T("No canto de cima, clique em New Application."),
                T("Dê o nome Alfredo (ou o que preferir), aceite os termos e clique em Create."),
            ],
            Acao: T("Abrir o Portal do Desenvolvedor"),
            AoAgir: () => AbrirNoNavegador(Links.PortalDoDiscord)),

        new(T("Dê um rosto ao Alfredo"),
            T("Opcional: use o retrato do Alfredo como foto do bot. É ela que aparece para todo mundo no Discord."),
            "GeoBaixar",
            Itens:
            [
                T("Clique em “Salvar a imagem do Alfredo” aqui embaixo e escolha onde guardar."),
                T("No Portal, abra a aba Bot, clique no ícone redondo ao lado do nome e envie a imagem."),
                T("Se quiser, faça o mesmo em General Information, no campo App Icon. Depois clique em Save Changes."),
            ],
            Acao: T("Salvar a imagem do Alfredo"),
            AoAgir: SalvarImagemDoAlfredo),

        new(T("Copie o token"),
            T("O token é a chave que deixa o painel ligar o bot no seu nome."),
            "GeoChave",
            Itens:
            [
                T("No menu da esquerda do aplicativo, abra a aba Bot."),
                T("Clique em Reset Token e confirme (o Discord pode pedir a sua senha ou o código de dois fatores)."),
                T("Clique em Copy. O token só aparece uma vez — se fechar a página, é só gerar outro."),
            ],
            Aviso: T("O token é a senha do bot. Não mande em conversa, não poste em lugar nenhum e não envie para ninguém que peça — nem para quem diz ser do suporte. Quem tem o token controla o bot. Se ele vazar, volte aqui e clique em Reset Token: o antigo para de valer na hora.")),

        new(T("Tranque a porta"),
            T("Ainda na aba Bot, dois ajustes que deixam o Alfredo só seu."),
            "GeoEngrenagem",
            Itens:
            [
                T("Desligue Public Bot. Assim só você consegue convidar o Alfredo para um servidor."),
                T("Se quiser pedir música escrevendo no chat (!play), ligue Message Content Intent. Sem isso ele atende só pelos comandos de barra (/play), que é o recomendado."),
                T("Clique em Save Changes no rodapé da página."),
            ]),

        new(T("Cole o token aqui"),
            T("Cole o token no campo abaixo e clique em Guardar. Ele é criptografado pelo Windows e amarrado à sua conta deste computador: nem outra pessoa neste PC consegue ler o arquivo, e o painel nunca mostra o token inteiro de volta."),
            "GeoChave",
            PedeToken: true),

        new(T("Convide o Alfredo para o seu servidor"),
            T("Falta só pôr o Alfredo dentro de casa. O convite já vai com as permissões certas — ver canais, mandar mensagens, conectar e falar em canal de voz — e nada além disso."),
            "GeoMais",
            Itens:
            [
                T("Clique em “Abrir o convite”."),
                T("Escolha o seu servidor e clique em Autorizar."),
                T("Volte aqui, ligue o Alfredo e entre num canal de voz. Peça a primeira com /play."),
            ],
            Acao: T("Abrir o convite"),
            AoAgir: AbrirConvite),
    ];

    private void BtnTutorial_Click(object sender, RoutedEventArgs e) => AbrirTutorial();

    private void AbrirTutorial()
    {
        // O navegador embutido é uma janela do Windows por cima do WPF e
        // ficaria na frente do tutorial. Saindo da página dele, ele some.
        if (Abas.SelectedIndex == 2) Abas.SelectedIndex = 1;

        _passos = MontarPassos();
        // Sempre do começo: quem clica no "?" quer ver o caminho inteiro,
        // mesmo já tendo um token guardado.
        _passo = 0;

        PainelTutorial.Visibility = Visibility.Visible;
        MostrarPasso();
    }

    private void FecharTutorial()
    {
        ProcessoBot.TutorialVisto = true;
        CaixaTokenTutorial.Clear();
        PainelTutorial.Visibility = Visibility.Collapsed;
    }

    private void MostrarPasso()
    {
        var p = _passos[_passo];

        TxtPassoContagem.Text = T("Passo {0} de {1}", _passo + 1, _passos.Length);
        TxtPassoTitulo.Text = p.Titulo;
        TxtPassoTexto.Text = p.Texto;
        IconePasso.Data = (Geometry)FindResource(p.Icone);

        ListaPasso.ItemsSource = p.Itens?.Select((t, i) => new ItemDoPasso(i + 1, t)).ToList();
        ListaPasso.Visibility = p.Itens is { Length: > 0 } ? Visibility.Visible : Visibility.Collapsed;

        CaixaAvisoPasso.Visibility = p.Aviso is null ? Visibility.Collapsed : Visibility.Visible;
        TxtAvisoPasso.Text = p.Aviso ?? "";

        BtnPassoAcao.Visibility = p.Acao is null ? Visibility.Collapsed : Visibility.Visible;
        BtnPassoAcao.Content = p.Acao;

        PainelTokenTutorial.Visibility = p.PedeToken && !Cofre.TemToken ? Visibility.Visible : Visibility.Collapsed;
        TxtTokenTutorial.Visibility = p.PedeToken ? Visibility.Visible : Visibility.Collapsed;
        if (p.PedeToken) AtualizarTextoDoTokenNoTutorial();

        BtnVoltarTutorial.Visibility = _passo == 0 ? Visibility.Collapsed : Visibility.Visible;

        var ultimo = _passo == _passos.Length - 1;
        BtnSeguirTutorial.Content = _passo == 0 ? T("Começar") : ultimo ? (_botOnline || _bot.EstaRodando ? T("Concluir") : T("Ligar o Alfredo")) : T("Próximo");

        // No passo do token, só se avança com ele guardado.
        BtnSeguirTutorial.IsEnabled = !p.PedeToken || Cofre.TemToken;
        BtnPularTutorial.Content = ultimo ? T("Fechar") : T("Pular por agora");

        PintarPontos();

        if (p.PedeToken && !Cofre.TemToken) Dispatcher.BeginInvoke(() => CaixaTokenTutorial.Focus());
    }

    private void PintarPontos()
    {
        PontosTutorial.Children.Clear();

        for (var i = 0; i < _passos.Length; i++)
        {
            PontosTutorial.Children.Add(new Border
            {
                Width = i == _passo ? 18 : 6,
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(3, 0, 3, 0),
                Background = (Brush)FindResource(i <= _passo ? "PincelDestaque" : "PincelBordaForte"),
            });
        }
    }

    private void AtualizarTextoDoTokenNoTutorial()
    {
        TxtTokenTutorial.Text = Cofre.TemToken
            ? T("Token guardado ({0}). Pode seguir.", Cofre.Mascarar(Cofre.Ler()))
            : T("Cole com Ctrl+V. O campo esconde o que você colou.");

        TxtTokenTutorial.Foreground = (Brush)FindResource(Cofre.TemToken ? "PincelVerde" : "PincelTextoFraco");
    }

    private void BtnSeguirTutorial_Click(object sender, RoutedEventArgs e)
    {
        if (_passo < _passos.Length - 1)
        {
            _passo++;
            MostrarPasso();
            return;
        }

        FecharTutorial();
        if (!_bot.EstaRodando && !_botOnline && Cofre.TemToken) LigarBot();
    }

    private void BtnVoltarTutorial_Click(object sender, RoutedEventArgs e)
    {
        if (_passo == 0) return;
        _passo--;
        MostrarPasso();
    }

    private void BtnPularTutorial_Click(object sender, RoutedEventArgs e) => FecharTutorial();

    private void BtnPassoAcao_Click(object sender, RoutedEventArgs e) => _passos[_passo].AoAgir?.Invoke();

    private void CaixaTokenTutorial_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) GuardarTokenDoTutorial();
    }

    private void BtnGuardarTokenTutorial_Click(object sender, RoutedEventArgs e) => GuardarTokenDoTutorial();

    private void GuardarTokenDoTutorial()
    {
        var token = CaixaTokenTutorial.Password.Trim();

        if (token.Length == 0)
        {
            TxtTokenTutorial.Text = T("O campo está vazio. Copie o token no Portal (botão Copy) e cole aqui.");
            TxtTokenTutorial.Foreground = (Brush)FindResource("PincelOuro");
            return;
        }

        // Um token de bot tem três partes separadas por ponto, e a primeira
        // é o ID do bot em base64. Pega o erro comum de colar o Client
        // Secret ou o Application ID no lugar.
        if (token.Count(c => c == '.') < 2 || IdDoToken(token) is null)
        {
            TxtTokenTutorial.Text = T("Isso não parece um token de bot. Confira se copiou o da aba Bot (Reset Token → Copy), e não o Client Secret nem o Application ID.");
            TxtTokenTutorial.Foreground = (Brush)FindResource("PincelOuro");
            return;
        }

        try
        {
            Cofre.Guardar(token);
            CaixaTokenTutorial.Clear();
            AtualizarRotuloToken();
            AnotarNoLog(T("Token guardado, criptografado pelo Windows."));
            MostrarPasso();
        }
        catch (Exception ex)
        {
            TxtTokenTutorial.Text = T("Não consegui guardar: {0}", ex.Message);
            TxtTokenTutorial.Foreground = (Brush)FindResource("PincelVermelho");
        }
    }

    /// <summary>
    /// O ID do bot mora na primeira parte do token, em base64. É o mesmo
    /// Application ID que o convite pede — assim ninguém precisa copiar dois
    /// números diferentes do Portal.
    /// </summary>
    internal static string? IdDoToken(string? token)
    {
        var parte = (token ?? "").Split('.')[0].Replace('-', '+').Replace('_', '/');
        if (parte.Length == 0) return null;

        parte = parte.PadRight(parte.Length + (4 - parte.Length % 4) % 4, '=');

        try
        {
            var id = Encoding.UTF8.GetString(Convert.FromBase64String(parte));
            return Regex.IsMatch(id, @"^\d{17,20}$") ? id : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Ver canal, mandar mensagem, embutir link, conectar e falar — igual ao env-file.js do bot.</summary>
    private const long PermissoesDoConvite = 1024 + 2048 + 16384 + 1048576 + 2097152;

    private void AbrirConvite()
    {
        var id = Cofre.TemToken ? IdDoToken(Cofre.Ler()) : null;

        if (id is null)
        {
            AbrirNoNavegador(Links.PortalDoDiscord);
            return;
        }

        AbrirNoNavegador(
            $"https://discord.com/oauth2/authorize?client_id={id}&permissions={PermissoesDoConvite}&scope=bot%20applications.commands");
    }

    private void BtnSalvarImagem_Click(object sender, RoutedEventArgs e) => SalvarImagemDoAlfredo();

    /// <summary>
    /// Guarda o retrato que vem dentro do painel onde a pessoa escolher, para
    /// ela enviar como foto do bot no Portal do Desenvolvedor.
    /// </summary>
    private void SalvarImagemDoAlfredo()
    {
        var dialogo = new Microsoft.Win32.SaveFileDialog
        {
            Title = T("Salvar a imagem do Alfredo"),
            FileName = "Alfredo.png",
            DefaultExt = ".png",
            Filter = T("Imagem PNG") + " (*.png)|*.png",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        };

        if (dialogo.ShowDialog(this) != true) return;

        try
        {
            var recurso = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/Recursos/alfredo.png", UriKind.Absolute))
                ?? throw new InvalidOperationException();

            using (recurso.Stream)
            using (var arquivo = System.IO.File.Create(dialogo.FileName))
                recurso.Stream.CopyTo(arquivo);

            Avisar(T("Imagem salva em {0}.", System.IO.Path.GetFileName(dialogo.FileName)));
        }
        catch (Exception ex)
        {
            Avisar(T("Não consegui salvar a imagem: {0}", ex.Message), AlfredoPainel.Interop.TipoAviso.Erro);
        }
    }
}
