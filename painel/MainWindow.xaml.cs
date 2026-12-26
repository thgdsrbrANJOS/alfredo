using System.Diagnostics;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AlfredoPainel.Interop;
using AlfredoPainel.Modelos;
using AlfredoPainel.Servicos;
using Forms = System.Windows.Forms;
using Menu = System.Windows.Controls;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;
using Brush = System.Windows.Media.Brush;
using Style = System.Windows.Style;
using Point = System.Windows.Point;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using MouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using DragEventArgs = System.Windows.DragEventArgs;
using DragDropEffects = System.Windows.DragDropEffects;
using DragDrop = System.Windows.DragDrop;
using Cursors = System.Windows.Input.Cursors;
using GiveFeedbackEventHandler = System.Windows.GiveFeedbackEventHandler;

namespace AlfredoPainel;

public partial class MainWindow : Window
{
    private readonly ProcessoBot _bot = new();
    private readonly ClienteStatus _cliente = new();
    private readonly DispatcherTimer _relogio = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly StringBuilder _log = new();
    private readonly ObservableCollection<ItemFila> _fila = new();

    private Forms::NotifyIcon? _bandeja;
    private bool _saindoDeVerdade;
    private bool _jaAvisouBandeja;
    private bool _jaSaindo;
    private bool _pausado;
    private bool _botOnline;   // no ar, seja filho deste painel ou nao
    private string? _capaCarregada;
    private int _linhasDeLog;

    /// <summary>
    /// Uma linha da fila. Classe com notificação, e não record, porque dois
    /// campos mudam durante o arraste e a lista precisa repintar na hora.
    /// </summary>
    public sealed class ItemFila : INotifyPropertyChanged
    {
        public ItemFila(int indice, string titulo, string tempo, string? fonte = null)
        {
            Indice = indice;
            Posicao = $"{indice + 1}.";
            Titulo = titulo;
            Tempo = tempo;

            Origem = Origens.Nome(fonte);
            OrigemDica = Origens.Dica(fonte);
            var cor = new SolidColorBrush(Origens.Cor(fonte));
            cor.Freeze();
            CorOrigem = cor;
        }

        /// <summary>"Spotify", "YouTube", "YouTube Music"... null se o bot não disse.</summary>
        public string? Origem { get; }
        public string? OrigemDica { get; }
        public Brush CorOrigem { get; }
        public Visibility VisibilidadeOrigem => Origem is null ? Visibility.Collapsed : Visibility.Visible;

        /// <summary>Posição na fila de espera, contada do zero — é o que o bot entende.</summary>
        public int Indice { get; }

        public string Posicao { get; }
        public string Titulo { get; }
        public string Tempo { get; }

        private bool _alvoDaSolta;
        public bool AlvoDaSolta
        {
            get => _alvoDaSolta;
            set { if (_alvoDaSolta != value) { _alvoDaSolta = value; Avisar(nameof(AlvoDaSolta)); } }
        }

        private bool _sendoArrastada;
        public bool SendoArrastada
        {
            get => _sendoArrastada;
            set { if (_sendoArrastada != value) { _sendoArrastada = value; Avisar(nameof(SendoArrastada)); } }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void Avisar(string nome) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nome));
    }

    public MainWindow()
    {
        InitializeComponent();
        MontarMoldura();

        RestaurarGeometria();
        MarcarItemDaLateral();

        ListaFila.ItemsSource = _fila;
        ListaResultados.ItemsSource = _resultados;
        ListaHistorico.ItemsSource = _historico;
        TxtRodape.Text = T("Painel do Alfredo {0}  •  o mordomo da casa desde 2020", ObterVersao());

        CarregarRetrato();
        SizeChanged += (_, _) => AjustarRetratoAAltura();
        if (App.ModoFoto is null && App.TesteAbertura is null) MontarBandeja();

        _bot.Registrou += AnotarNoLog;
        _bot.MudouEstado += _ => Dispatcher.BeginInvoke(AtualizarBotaoLigar);
        _bot.CaiuSozinho += motivo => Dispatcher.BeginInvoke(() => AvisarQueda(motivo));

        // Escondido na bandeja ninguém olha a barra de progresso: o status
        // passa a ser lido com menos pressa. O aviso de troca de música
        // continua chegando, só um pouco depois.
        IsVisibleChanged += (_, _) => AjustarRitmo();
        StateChanged += (_, _) => AjustarRitmo();

        App.TemaMudou += escuro =>
        {
            PintarMoldura(escuro);
            MarcarBotaoDeTema();
        };

        CarregarConfiguracoes();
        MarcarBotaoDeTema();
        MarcarBotaoDeIdioma();

        Abas.SelectionChanged += async (_, e) =>
        {
            if (e.OriginalSource != Abas) return;

            // O código também troca de página sozinho — ao enfileirar pelo
            // navegador, por exemplo. A lateral tem de acompanhar.
            MarcarItemDaLateral();
            AnimarTrocaDePagina();

            // No pré-carregamento quem abre o navegador é o próprio
            // pré-carregamento, que espera por ele com prazo.
            if (Abas.SelectedIndex == 2 && !SemTransicao) await GarantirNavegadorAsync();
        };

        _relogio.Tick += async (_, _) => await AtualizarAsync();
        if (App.ModoFoto is null) _relogio.Start();

        Loaded += async (_, _) =>
        {
            MedirMolduraSePedido();

            // Primeira vez, sem token: o passo a passo abre sozinho. Quem já
            // viu e pulou não é incomodado de novo — o botão de ajuda da
            // barra de título reabre quando quiser.
            if (!Cofre.TemToken && !ProcessoBot.TutorialVisto) AbrirTutorial();

            if (App.ModoFoto is not null || App.TesteAbertura is not null) return;

            // --religar: o painel reabriu sozinho (troca de idioma) e o bot
            // estava ligado antes — volta ligado, agora no idioma novo.
            var religar = Environment.GetCommandLineArgs().Contains("--religar");
            if ((ProcessoBot.LigarAoAbrir || religar) && Cofre.TemToken) LigarBot();
            await AtualizarAsync();

            if (ProcessoBot.AtualizarSozinho) _ = ProcurarAtualizacaoAsync(silencioso: true);
        };
    }

    // =================================================== busca

    /// <summary>Uma linha da busca, já pronta para a tela.</summary>
    private sealed record ItemResultado(string Titulo, string Canal, string Duracao, string Url);

    private readonly ObservableCollection<ItemResultado> _resultados = [];

    /// <summary>Conta as buscas, para detalhes atrasados não pintarem a lista errada.</summary>
    private int _buscaAtual;

    private async Task CompletarResultadosAsync(int busca)
    {
        var ids = _resultados
            .Select(r => System.Text.RegularExpressions.Regex.Match(r.Url, @"[?&]v=([A-Za-z0-9_-]{11})"))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .ToList();

        if (ids.Count == 0) return;

        try
        {
            var r = await _cliente.EnviarAsync("detalhes", string.Join(",", ids));
            if (busca != _buscaAtual || !r.Ok || r.Resultados is null) return;

            foreach (var d in r.Resultados)
            {
                var i = _resultados.ToList().FindIndex(x => x.Url == d.Url);
                if (i < 0) continue;

                var velho = _resultados[i];
                _resultados[i] = velho with
                {
                    Canal = string.IsNullOrWhiteSpace(d.Canal) ? velho.Canal : d.Canal,
                    Duracao = d.Duracao > 0 ? EmMinutos(d.Duracao) : velho.Duracao,
                };
            }
        }
        catch
        {
            // Sem detalhes a lista continua servindo.
        }
    }

    /// <summary>Onde procurar: o que estiver marcado acima do campo.</summary>
    private string FonteEscolhida() => FonteMusic.IsChecked == true ? "music" : "youtube";

    private void TxtBusca_Tecla(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter) BtnBuscar_Click(sender, e);
    }

    private async void BtnBuscar_Click(object sender, RoutedEventArgs e)
    {
        var texto = TxtBusca.Text.Trim();
        if (texto.Length < 2) return;

        if (FonteSpotify.IsChecked == true)
        {
            await BuscarNoSpotifyAsync(texto);
            return;
        }

        if (!_bot.EstaRodando && !_botOnline)
        {
            MostrarEstadoDaBusca(T("Ligue o Alfredo primeiro"),
                T("Quem procura é ele: o painel só mostra o que ele achar."));
            return;
        }

        BtnBuscar.IsEnabled = false;
        TxtBusca.IsEnabled = false;

        _buscaAtual++;
        _resultados.Clear();
        MostrarEstadoDaBusca(T("Procurando..."),
            FonteEscolhida() == "music"
                ? T("“{0}” no YouTube Music", texto)
                : T("“{0}” no YouTube", texto));

        try
        {
            var r = await _cliente.EnviarAsync("buscar", $"{FonteEscolhida()}|{texto}");

            if (!r.Ok || r.Resultados is not { Count: > 0 })
            {
                MostrarEstadoDaBusca(T("Nada encontrado"),
                    r.Mensagem ?? T("Tente outras palavras."));
                return;
            }

            foreach (var achada in r.Resultados)
            {
                if (string.IsNullOrWhiteSpace(achada.Url)) continue;

                _resultados.Add(new ItemResultado(
                    achada.Titulo ?? achada.Url,
                    string.IsNullOrWhiteSpace(achada.Canal) ? "—" : achada.Canal,
                    EmMinutos(achada.Duracao),
                    achada.Url));
            }

            PainelBuscaVazia.Visibility = _resultados.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;

            AnotarNoLog(T("Busca “{0}”: {1} resultado(s).", texto, _resultados.Count));

            // O Music devolve só título e link; duração e artista chegam numa
            // segunda ida, sem segurar a lista na tela.
            if (FonteEscolhida() == "music")
            {
                _ = CompletarResultadosAsync(++_buscaAtual);
            }
        }
        finally
        {
            BtnBuscar.IsEnabled = true;
            TxtBusca.IsEnabled = true;
        }
    }

    private void MostrarEstadoDaBusca(string titulo, string dica)
    {
        TxtBuscaVaziaTitulo.Text = titulo;
        TxtBuscaVaziaDica.Text = dica;
        PainelBuscaVazia.Visibility = Visibility.Visible;
    }

    /// <summary>Segundos em m:ss, ou um traço quando o yt-dlp não soube.</summary>
    private static string EmMinutos(int segundos) =>
        segundos <= 0
            ? "--:--"
            : TimeSpan.FromSeconds(segundos).ToString(segundos >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    private async void BtnPorNaFila_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button { Tag: string url }
            && !string.IsNullOrWhiteSpace(url))
        {
            await PedirAsync(url);
        }
    }

    // =============================================== histórico

    /// <summary>Uma linha do que já tocou, pronta para a tela.</summary>
    private sealed record ItemHistorico(string Titulo, string Detalhe, string Duracao, string Url);

    private readonly ObservableCollection<ItemHistorico> _historico = [];

    private void BtnAtualizarHistorico_Click(object sender, RoutedEventArgs e) =>
        _ = AtualizarHistoricoAsync();

    private async Task AtualizarHistoricoAsync()
    {
        if (!_bot.EstaRodando && !_botOnline)
        {
            _historico.Clear();
            MostrarEstadoDoHistorico(T("O Alfredo está desligado"),
                T("A lista mora com ele: ligue para ver o que já tocou."));
            return;
        }

        var r = await _cliente.EnviarAsync("historico");

        _historico.Clear();

        foreach (var h in r.Resultados ?? [])
        {
            _historico.Add(new ItemHistorico(
                h.Titulo ?? "—",
                Juntar(h.Canal, Desde(h.Quando)),
                EmMinutos(h.Duracao),
                h.Url ?? ""));
        }

        if (_historico.Count == 0)
        {
            MostrarEstadoDoHistorico(T("Nada tocou ainda"),
                T("Cada música que o Alfredo toca entra aqui, e fica mesmo depois de desligar."));
        }
        else
        {
            PainelHistoricoVazio.Visibility = Visibility.Collapsed;
        }
    }

    private void MostrarEstadoDoHistorico(string titulo, string dica)
    {
        TxtHistoricoVazioTitulo.Text = titulo;
        TxtHistoricoVazioDica.Text = dica;
        PainelHistoricoVazio.Visibility = Visibility.Visible;
    }

    private static string Juntar(string? quem, string quando) =>
        string.IsNullOrWhiteSpace(quem) ? quando : $"{quem} • {quando}";

    /// <summary>Há quanto tempo, em palavras — a hora exata não ajuda aqui.</summary>
    private static string Desde(long milissegundos)
    {
        if (milissegundos <= 0) return T("há algum tempo");

        var quando = DateTimeOffset.FromUnixTimeMilliseconds(milissegundos).LocalDateTime;
        var faz = DateTime.Now - quando;

        return faz switch
        {
            { TotalMinutes: < 1 } => T("agora há pouco"),
            { TotalMinutes: < 60 } => T("há {0} min", (int)faz.TotalMinutes),
            { TotalHours: < 24 } => T("há {0} h", (int)faz.TotalHours),
            { TotalDays: < 7 } => T("há {0} d", (int)faz.TotalDays),
            _ => quando.ToString("dd/MM/yyyy"),
        };
    }

    private async void BtnLimparHistorico_Click(object sender, RoutedEventArgs e)
    {
        if (_historico.Count == 0) return;

        var certeza = Caixa.Mostrar(this,
            T("Apagar tudo o que já tocou? Não dá para voltar atrás."),
            T("Limpar histórico"), MessageBoxButton.YesNo, MessageBoxImage.Warning);

        if (certeza != MessageBoxResult.Yes) return;

        var r = await _cliente.EnviarAsync("limpar_historico");

        if (!r.Ok)
        {
            AnotarNoLog(T("Não limpei o histórico: {0}", r.Mensagem));
            return;
        }

        _historico.Clear();
        MostrarEstadoDoHistorico(T("Nada tocou ainda"),
            T("Cada música que o Alfredo toca entra aqui, e fica mesmo depois de desligar."));
        AnotarNoLog(T("Histórico limpo."));
    }

    // ========================================== lateral de navegação

    private IEnumerable<System.Windows.Controls.RadioButton> ItensDaLateral() =>
        [NavInicio, NavBusca, NavHistorico, NavAjustes, NavNavegador];

    /// <summary>A lateral mandou: muda de página.</summary>
    private void Nav_Escolhido(object sender, RoutedEventArgs e)
    {
        // Pode chegar aqui antes da janela montar inteira.
        if (Abas is null) return;

        if (sender is System.Windows.Controls.RadioButton { Tag: string marca } && int.TryParse(marca, out var pagina))
        {
            Abas.SelectedIndex = pagina;

            // O histórico muda sozinho enquanto a música toca; vale reler
            // toda vez que a página aparece, em vez de ficar perguntando.
            if (pagina == 4) _ = AtualizarHistoricoAsync();
        }
    }

    /// <summary>A página mudou por outro caminho: acerta a marca na lateral.</summary>
    private void MarcarItemDaLateral()
    {
        foreach (var item in ItensDaLateral())
        {
            var meu = item.Tag is string marca
                && int.TryParse(marca, out var pagina)
                && pagina == Abas.SelectedIndex;

            // IsChecked dispara Checked, que volta aqui pelo Nav_Escolhido e
            // reescreve o mesmo índice: inofensivo, mas só mexo se mudou.
            if (item.IsChecked != meu) item.IsChecked = meu;
        }

        AtualizarTituloDaPagina();
    }

    internal static string ObterVersao() =>
        typeof(MainWindow).Assembly.GetName().Version is { } v ? $"v{v.Major}.{v.Minor}.{v.Build}" : "";

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        PintarMoldura(App.EstaEscuro);

        // Só agora a janela tem identificador, que é o que o Windows usa
        // para entregar a tecla reservada.
        _teclas = new TeclasDeMidia(this);
        _teclas.Apertou += TeclaDeMidia;

        if (ProcessoBot.TeclasDeMidia && App.ModoFoto is null) AplicarTeclasDeMidia(true, avisar: false);
    }

    // ============================================= teclas de mídia

    private TeclasDeMidia? _teclas;

    private void ChkTeclasDeMidia_Click(object sender, RoutedEventArgs e)
    {
        var ligar = ChkTeclasDeMidia.IsChecked == true;

        ProcessoBot.TeclasDeMidia = ligar;
        AplicarTeclasDeMidia(ligar, avisar: true);
    }

    private void AplicarTeclasDeMidia(bool ligar, bool avisar)
    {
        if (_teclas is null) return;

        if (!ligar)
        {
            _teclas.Desligar();
            if (avisar) AnotarNoLog(T("Teclas de mídia devolvidas ao Windows."));
            return;
        }

        var quantas = _teclas.Ligar();

        // Reservar tecla é exclusivo: outro programa pode ter chegado antes,
        // e o Windows recusa sem explicar. Melhor dizer do que fingir.
        if (quantas == 0)
        {
            AnotarNoLog(T("Não consegui reservar nenhuma tecla de mídia: outro programa já as tem."));
        }
        else if (quantas < 4)
        {
            AnotarNoLog(T("Reservei {0} de 4 teclas de mídia; as outras já eram de outro programa.", quantas));
        }
        else if (avisar)
        {
            AnotarNoLog(T("Teclas de mídia agora mandam no Alfredo."));
        }
    }

    private async void TeclaDeMidia(TeclasDeMidia.Tecla tecla)
    {
        if (!_bot.EstaRodando && !_botOnline) return;

        var r = tecla switch
        {
            TeclasDeMidia.Tecla.Proxima => await _cliente.EnviarAsync("pular"),
            TeclasDeMidia.Tecla.Anterior => await _cliente.EnviarAsync("voltar"),
            TeclasDeMidia.Tecla.Parar => await _cliente.EnviarAsync("parar"),
            _ => await _cliente.EnviarAsync(_pausado ? "retomar" : "pausar"),
        };

        if (!r.Ok && !string.IsNullOrWhiteSpace(r.Mensagem)) AnotarNoLog(T("Tecla de mídia: {0}", r.Mensagem));

        await AtualizarAsync();
    }

    // ============================================ tamanho e lugar da janela

    /// <summary>
    /// Devolve a janela ao tamanho e ao lugar da última vez.
    ///
    /// Só aceita se o retângulo ainda cair dentro de alguma tela. Sem essa
    /// checagem, quem salvou a janela num segundo monitor e depois o
    /// desligou abriria o painel fora da área visível, sem jeito de trazer
    /// de volta pelo mouse.
    /// </summary>
    private void RestaurarGeometria()
    {
        if (ProcessoBot.JanelaSalva is not { } g) return;

        if (g.Largura < MinWidth || g.Altura < MinHeight) return;

        var telas = new Rect(
            SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);

        var minha = new Rect(g.Esquerda, g.Topo, g.Largura, g.Altura);

        // Um pedaço de cabeçalho visível já basta para ela ser arrastável.
        if (!telas.IntersectsWith(minha)) return;

        WindowStartupLocation = WindowStartupLocation.Manual;

        Left = g.Esquerda;
        Top = g.Topo;
        Width = g.Largura;
        Height = g.Altura;

        if (g.Maximizada) WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// Anota onde a janela está. Maximizada, guarda o tamanho restaurado —
    /// senão, ao voltar do maximizado, ela viria do tamanho da tela inteira.
    /// </summary>
    private void GravarGeometria()
    {
        try
        {
            var maximizada = WindowState == WindowState.Maximized;

            var r = maximizada || WindowState == WindowState.Minimized
                ? RestoreBounds
                : new Rect(Left, Top, Width, Height);

            if (r.Width < MinWidth || r.Height < MinHeight) return;

            ProcessoBot.JanelaSalva =
                new ProcessoBot.Geometria(r.Left, r.Top, r.Width, r.Height, maximizada);
        }
        catch
        {
            // gravar o tamanho da janela nunca vale derrubar o fechamento
        }
    }

    // ===================================================== retrato / ícone

/// <summary>
    /// O retrato já reduzido para <paramref name="lado"/> px (o dobro, para
    /// telas com escala de 200%). Quem reduz é o decodificador do Windows,
    /// com filtro de qualidade; deixar o WPF encolher 768 px para 22 ou 48
    /// na hora pega pixels soltos e o rosto fica serrilhado.
    /// </summary>
    private static BitmapImage RetratoEm(int lado)
    {
        var imagem = new BitmapImage();
        imagem.BeginInit();
        imagem.UriSource = new Uri("pack://application:,,,/Recursos/alfredo.png", UriKind.Absolute);
        imagem.DecodePixelWidth = lado * 2;
        imagem.CacheOption = BitmapCacheOption.OnLoad;
        imagem.EndInit();
        imagem.Freeze();
        return imagem;
    }

    /// <summary>
    /// O retrato da lateral cresce e encolhe com a altura da janela: grande
    /// quando sobra espaço, menor (e sem a frase de baixo) numa janela baixa,
    /// para o menu nunca ficar escondido atrás dos botões do rodapé.
    /// </summary>
    private void AjustarRetratoAAltura()
    {
        var altura = ActualHeight;
        var lado = altura >= 780 ? 112 : altura >= 700 ? 84 : 64;

        MolduraRetrato.Width = MolduraRetrato.Height = lado;
        MolduraRetrato.CornerRadius = new CornerRadius(lado * 0.23);
        TxtSubtitulo.Visibility = altura >= 700 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CarregarRetrato()
    {
        try
        {
            PincelRetrato.ImageSource = RetratoEm(112);
        }
        catch
        {
            // sem a arte, o círculo fica vazio: não vale derrubar o painel por isso
        }
    }

    private Menu::MenuItem? _itemAlternar;

    private void MontarBandeja()
    {
        _bandeja = new Forms::NotifyIcon
        {
            Text = T("Alfredo — desligado"),
            Visible = true,
            Icon = CarregarIcone(),
        };

        _bandeja.DoubleClick += (_, _) => MostrarJanela();

        // Sem ContextMenuStrip: o menu cinza do WinForms não acompanha o
        // tema. Abrimos um ContextMenu do WPF na mão, no botão direito.
        _bandeja.MouseUp += (_, e) =>
        {
            if (e.Button != Forms::MouseButtons.Right) return;
            Dispatcher.Invoke(() => MenuFlutuante.Mostrar(MontarMenuDaBandeja()));
        };
    }

    private Menu::ContextMenu MontarMenuDaBandeja()
    {
        var estiloItem = (Style)FindResource("ItemDeMenu");

        var menu = new Menu::ContextMenu
        {
            Style = (Style)FindResource("MenuDaBandeja"),
        };

        Menu::MenuItem Item(string texto, string? geometria, RoutedEventHandler aoClicar)
        {
            var item = new Menu::MenuItem { Header = texto, Style = estiloItem };

            if (geometria is not null)
            {
                item.Icon = new System.Windows.Shapes.Path
                {
                    Data = (Geometry)FindResource(geometria),
                    Fill = (Brush)FindResource("PincelTextoSuave"),
                    Stretch = Stretch.Uniform,
                    Width = 14,
                    Height = 14,
                    VerticalAlignment = VerticalAlignment.Center,
                };
            }

            item.Click += aoClicar;
            menu.Items.Add(item);
            return item;
        }

        Item(T("Abrir o painel"), "GeoCasa", (_, _) => MostrarJanela());

        var ligado = _bot.EstaRodando || _botOnline;

        _itemAlternar = Item(
            ligado ? T("Dispensar o Alfredo") : T("Ligar o Alfredo"),
            ligado ? "GeoParar" : "GeoTocar",
            async (_, _) =>
            {
                if (_bot.EstaRodando) await DesligarBotAsync();
                else if (_botOnline) await _cliente.EnviarAsync("desligar");
                else LigarBot();
            });

        Item(T("Abrir o Discord"), "GeoDiscord", (s, e) => BtnDiscord_Click(s, e));

        menu.Items.Add(new Menu::Separator { Style = (Style)FindResource("SeparadorMenu") });

        Item(T("Sair"), null, async (_, _) => await SairDeVerdadeAsync());

        return menu;
    }

    private static System.Drawing.Icon CarregarIcone()
    {
        try
        {
            var fluxo = Application.GetResourceStream(
                new Uri("pack://application:,,,/Recursos/alfredo.ico", UriKind.Absolute))?.Stream;

            if (fluxo is not null) return new System.Drawing.Icon(fluxo);
        }
        catch { }

        return System.Drawing.SystemIcons.Application;
    }

    /// <summary>
    /// Traz a janela para a frente, venha de onde vier: da bandeja, do menu
    /// ou de uma segunda cópia do painel que alguém tentou abrir.
    /// </summary>
    internal void MostrarJanela()
    {
        Show();

        // Só desminimiza. Forçar Normal aqui, que era o que eu fazia,
        // desmaximizava a janela de quem a usa maximizada toda vez que ela
        // voltava da bandeja.
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;

        Activate();
        Topmost = true;
        Topmost = false;
    }

    // ============================================================ ligar

    private void LigarBot()
    {
        var token = Cofre.Ler();

        if (string.IsNullOrWhiteSpace(token))
        {
            Caixa.Mostrar(
                T("Preciso do token do bot antes de chamar o Alfredo.\n\nPegue em discord.com/developers/applications → aba Bot → Reset Token, e cole na aba Ajustes, que vou abrir agora."),
                T("Falta o token"), MessageBoxButton.OK, MessageBoxImage.Information);

            IrParaAjustes(focarToken: true);
            return;
        }

        try
        {
            _bot.Ligar(token);
        }
        catch (Exception e)
        {
            AnotarNoLog(T("Falha ao ligar: {0}", e.Message));
            Caixa.Mostrar(e.Message, T("Não consegui ligar o Alfredo"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        AtualizarBotaoLigar();
    }

    private async Task DesligarBotAsync()
    {
        BtnLigar.IsEnabled = false;
        try { await _bot.DesligarAsync(); }
        finally { BtnLigar.IsEnabled = true; AtualizarBotaoLigar(); }
    }

    private void AtualizarBotaoLigar()
    {
        // O bot pode ter sido ligado por fora (pelo atalho de inicializacao do
        // Windows, por exemplo). Nesse caso o painel ainda manda nele, pelo
        // servidor local: so nao e dono do processo.
        var noAr = _bot.EstaRodando || _botOnline;

        BtnLigar.Content = noAr ? T("Dispensar") : T("Ligar o Alfredo");
        BtnLigar.Style = (Style)FindResource(noAr ? "BotaoPerigo" : "BotaoDestaque");
        BtnLigar.ToolTip = _botOnline && !_bot.EstaRodando
            ? T("O Alfredo foi ligado fora deste painel; posso dispensa-lo mesmo assim.")
            : null;
    }

    private async void BtnLigar_Click(object sender, RoutedEventArgs e)
    {
        if (_bot.EstaRodando)
        {
            await DesligarBotAsync();
        }
        else if (_botOnline)
        {
            // Nao e processo nosso: pede para ele mesmo se encerrar.
            BtnLigar.IsEnabled = false;
            await _cliente.EnviarAsync("desligar");
            await Task.Delay(600);
            BtnLigar.IsEnabled = true;
            await AtualizarAsync();
        }
        else
        {
            LigarBot();
        }
    }

    // ========================================================= atualizar

    /// <summary>Só no Debug, com --demo: a tela fica com a fila de mentira.</summary>
    private bool _modoDemo = false;

    private bool _lendoStatus;

    private void AjustarRitmo()
    {
        var visivel = IsVisible && WindowState != WindowState.Minimized;
        _relogio.Interval = TimeSpan.FromSeconds(visivel ? 1 : 3);
    }

    /// <summary>O bot caiu sem ninguém mandar: diz o porquê, com a última linha dele.</summary>
    private void AvisarQueda(string? motivo)
    {
        var texto = string.IsNullOrWhiteSpace(motivo)
            ? T("O Alfredo saiu de serviço sem avisar. O registro, nos Ajustes, tem os detalhes.")
            : T("O Alfredo saiu de serviço: {0}", motivo);

        Avisar(texto, TipoAviso.Erro);

        if (_bandeja is not null && !IsActive)
            _bandeja.ShowBalloonTip(6000, "Alfredo", texto, Forms::ToolTipIcon.Warning);
    }

    private async Task AtualizarAsync()
    {
        if (_modoDemo) return;

        // Um status lento (o bot ocupado resolvendo um pedido) não pode
        // empilhar leituras: o relógio bate de novo e esta ainda não voltou.
        if (_lendoStatus) return;
        _lendoStatus = true;

        StatusBot? status;
        try { status = await _cliente.LerAsync(); }
        finally { _lendoStatus = false; }

        if (_modoDemo) return;

        if (status is null || !status.Online)
        {
            _botOnline = false;
            PintarDesligado();
            AtualizarBotaoLigar();
            return;
        }

        _botOnline = true;
        PintarLigado(status);
        AtualizarBotaoLigar();
    }

    private void PintarDesligado()
    {
        BolinhaEstado.Fill = (Brush)FindResource("PincelCinza");
        TxtEstado.Text = T("Desligado");
        TxtSubtitulo.Text = T("O mordomo da casa. Ligue para ele entrar em serviço.");

        TxtMusica.Text = T("Nada tocando");
        TxtPedidoPor.Text = T("A casa está em silêncio.");
        TxtDecorrido.Text = "--:--";
        TxtDuracao.Text = "--:--";
        BarraProgresso.Width = 0;
        ImgCapa.Source = null;
        _capaCarregada = null;

        TxtServidor.Text = "—";
        TxtUptime.Text = "—";
        TxtPing.Text = "—";
        TxtTotalFila.Text = "—";

        _fila.Clear();
        _assinaturaDaFila = null;
        PainelFilaVazia.Visibility = Visibility.Visible;
        TxtMaisNaFila.Visibility = Visibility.Collapsed;
        BtnLimparFila.IsEnabled = false;
        TxtDicaArrastar.Visibility = Visibility.Collapsed;

        DesabilitarTransporte();

        if (_bandeja is not null) _bandeja.Text = T("Alfredo — desligado");
    }

    private void PintarLigado(StatusBot s)
    {
        var tocando = s.Tocando;
        _pausado = s.Pausado;

        BolinhaEstado.Fill = (Brush)FindResource(
            tocando && !s.Pausado ? "PincelVerde" : "PincelOuro");
        TxtEstado.Text = tocando ? (s.Pausado ? T("Pausado") : T("Tocando")) : T("De prontidão");

        TxtNome.Text = s.Bot?.Nome ?? "Alfredo";
        TxtSubtitulo.Text = s.CanalVoz is not null
            ? T("Na voz em {0}  •  acesso: {1}", s.CanalVoz, NomeDoAcesso(s.Acesso))
            : T("Em serviço  •  acesso: {0}", NomeDoAcesso(s.Acesso));

        TxtServidor.Text = s.Servidor is not null
            ? T("{0}\n{1} membros", s.Servidor.Nome, s.Servidor.Membros)
            : "—";
        TxtUptime.Text = s.UptimeTexto;
        TxtPing.Text = T("{0} ms", s.Ping);
        TxtTotalFila.Text = s.TotalNaFila.ToString();

        if (s.Atual is { } faixa)
        {
            TxtMusica.Text = faixa.Titulo ?? "—";
            TxtPedidoPor.Text = string.Join("  •  ", new[]
            {
                faixa.PedidoPor is not null ? T("pedido por {0}", faixa.PedidoPor) : null,
                faixa.FonteTexto,
            }.Where(x => !string.IsNullOrWhiteSpace(x))!);

            TxtDecorrido.Text = faixa.DecorridoTexto;
            TxtDuracao.Text = faixa.DuracaoTexto;
            PintarProgresso(faixa.Progresso);
            AjustarAreaDeSalto(faixa.Duracao);

            CarregarCapa(faixa.Url);
        }
        else
        {
            TxtMusica.Text = T("Nada tocando");
            TxtPedidoPor.Text = T("De prontidão, aguardando um pedido.");
            TxtDecorrido.Text = "--:--";
            TxtDuracao.Text = "--:--";
            PintarProgresso(0);
            AjustarAreaDeSalto(0);
            ImgCapa.Source = null;
            _capaCarregada = null;
        }

        AtualizarFila(s);

        // Troca o desenho do botao central entre "tocar" e "pausar".
        IconePausar.Data = (Geometry)FindResource(s.Pausado ? "GeoTocar" : "GeoPausar");
        BtnPausar.IsEnabled = tocando;
        BtnPular.IsEnabled = tocando;
        BtnParar.IsEnabled = tocando;
        BtnVoltar.IsEnabled = s.Historico > 0;

        if (_bandeja is not null)
        {
            var texto = tocando ? T("Alfredo — {0}", s.Atual?.Titulo) : T("Alfredo — de prontidão");
            // O Windows corta o tooltip da bandeja em 127 caracteres.
            _bandeja.Text = texto.Length > 127 ? texto[..124] + "..." : texto;
        }

        AvisarTrocaSePreciso(s, tocando);
    }

    // ======================================== aviso de troca de música

    /// <summary>A que já foi anunciada, para não anunciar duas vezes.</summary>
    private string? _ultimaAvisada;
    private bool _jaViUmStatus;

    private void ChkAvisarMusica_Click(object sender, RoutedEventArgs e) =>
        ProcessoBot.AvisarMusica = ChkAvisarMusica.IsChecked == true;

    private void AvisarTrocaSePreciso(StatusBot s, bool tocando)
    {
        // A url distingue duas faixas de mesmo nome; sem ela, o título serve.
        var agora = tocando ? s.Atual?.Url ?? s.Atual?.Titulo : null;

        // Primeira leitura depois de abrir o painel: só memoriza. Encontrar
        // música já tocando não é uma troca.
        if (!_jaViUmStatus)
        {
            _jaViUmStatus = true;
            _ultimaAvisada = agora;
            return;
        }

        if (agora is null || agora == _ultimaAvisada)
        {
            _ultimaAvisada = agora;
            return;
        }

        _ultimaAvisada = agora;

        if (!ProcessoBot.AvisarMusica || _bandeja is null) return;

        // Com o painel na frente, o aviso só atrapalharia: a barra de baixo
        // já mostrou a troca.
        if (IsActive) return;

        var quem = s.Atual?.PedidoPor;

        _bandeja.ShowBalloonTip(
            4000,
            T("Tocando agora"),
            quem is null ? s.Atual?.Titulo ?? "—" : T("{0}\npedido por {1}", s.Atual?.Titulo, quem),
            Forms::ToolTipIcon.None);
    }

    /// <summary>A fila que está desenhada, para não redesenhar a mesma.</summary>
    private string? _assinaturaDaFila;

    private void AtualizarFila(StatusBot s)
    {
        // Mexer na lista no meio de um arraste faz o item sumir da mão.
        if (_arrastando is not null) return;

        // O status chega a cada segundo, e quase sempre com a mesma fila.
        // Refazer a lista toda vez recriava cada linha: piscava, perdia o
        // realce do mouse e gastava processador à toa.
        var assinatura = s.TotalNaFila + "\u001f" + string.Join("\u001f",
            s.Fila.Select(f => $"{f.Titulo}\u001e{f.Duracao}\u001e{f.Fonte}"));

        if (assinatura == _assinaturaDaFila && _fila.Count == s.Fila.Count) return;
        _assinaturaDaFila = assinatura;

        _fila.Clear();

        for (var i = 0; i < s.Fila.Count; i++)
        {
            var f = s.Fila[i];
            _fila.Add(new ItemFila(i, f.Titulo ?? "—", f.DuracaoTexto, f.Fonte));
        }

        BtnLimparFila.IsEnabled = s.TotalNaFila > 0;
        TxtDicaArrastar.Visibility = s.TotalNaFila > 1 ? Visibility.Visible : Visibility.Collapsed;

        // Dois papéis separados: o estado vazio desenhado, e a linha que
        // conta o que não coube na lista. Antes era o mesmo TextBlock, e um
        // apagava a mensagem do outro.
        var vazia = _fila.Count == 0;
        PainelFilaVazia.Visibility = vazia ? Visibility.Visible : Visibility.Collapsed;

        var sobrando = !vazia && s.TotalNaFila > s.Fila.Count;
        TxtMaisNaFila.Visibility = sobrando ? Visibility.Visible : Visibility.Collapsed;

        if (sobrando) TxtMaisNaFila.Text = T("...e mais {0}.", s.TotalNaFila - s.Fila.Count);
    }

    /// <summary>Capa do vídeo, quando dá para deduzir pelo link do YouTube.</summary>
    private void CarregarCapa(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;

        var achou = Regex.Match(url, @"(?:v=|youtu\.be/|shorts/)([A-Za-z0-9_-]{11})");
        if (!achou.Success) return;

        var endereco = $"https://img.youtube.com/vi/{achou.Groups[1].Value}/mqdefault.jpg";
        if (endereco == _capaCarregada) return; // já é essa: não baixa de novo

        try
        {
            var imagem = new BitmapImage();
            imagem.BeginInit();
            imagem.UriSource = new Uri(endereco);
            imagem.CacheOption = BitmapCacheOption.OnLoad;
            imagem.EndInit();

            ImgCapa.Source = imagem;
            _capaCarregada = endereco;
        }
        catch
        {
            ImgCapa.Source = null;
        }
    }

    private void DesabilitarTransporte()
    {
        BtnVoltar.IsEnabled = false;
        BtnPausar.IsEnabled = false;
        BtnPular.IsEnabled = false;
        BtnParar.IsEnabled = false;
    }

    // ========================================================= transporte

    private async void BtnVoltar_Click(object s, RoutedEventArgs e) => await ComandarAsync("voltar");
    private async void BtnPular_Click(object s, RoutedEventArgs e) => await ComandarAsync("pular");
    private async void BtnParar_Click(object s, RoutedEventArgs e) => await ComandarAsync("parar");

    private async void BtnPausar_Click(object s, RoutedEventArgs e) =>
        await ComandarAsync(_pausado ? "retomar" : "pausar");

    private async Task ComandarAsync(string acao)
    {
        var r = await _cliente.EnviarAsync(acao);
        if (!r.Ok && !string.IsNullOrWhiteSpace(r.Mensagem)) AnotarNoLog($"[{acao}] {r.Mensagem}");
        await AtualizarAsync();
    }

    // ============================================================== log

    private void AnotarNoLog(string linha)
    {
        // BeginInvoke: quem chama pode ser a thread que lê o console do bot,
        // e ela não deve ficar parada esperando a tela.
        Dispatcher.BeginInvoke(() =>
        {
            // Um log que cresce sem limite come memória e deixa a rolagem lenta.
            if (_linhasDeLog > 400)
            {
                var texto = _log.ToString();
                var corte = texto.IndexOf('\n', texto.Length / 2);
                _log.Clear().Append(corte > 0 ? texto[(corte + 1)..] : "");
                _linhasDeLog = 200;
            }

            _log.Append($"{DateTime.Now:HH:mm:ss}  {linha}\n");
            _linhasDeLog++;

            TxtLog.Text = _log.ToString();
        });
    }

    /// <summary>Se a pessoa não rolou para cima, o console fica grudado no fim.</summary>
    private bool _logNoFim = true;

    /// <summary>
    /// Mantém a última linha à vista. Chamar ScrollToEnd ao escrever não
    /// bastava: o texto novo ainda não tinha sido medido, e quando a caixa
    /// encolhia (a fila crescendo em cima) a rolagem ficava parada no meio,
    /// escondendo justamente as linhas novas.
    /// </summary>
    private void RolagemLog_ScrollChanged(object sender, System.Windows.Controls.ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange == 0 && e.ViewportHeightChange == 0)
        {
            // Rolagem da própria pessoa: anota se ela parou no fim.
            _logNoFim = RolagemLog.VerticalOffset >= RolagemLog.ScrollableHeight - 2;
            return;
        }

        if (_logNoFim) RolagemLog.ScrollToEnd();
    }

    /// <summary>
    /// Desenha a barra de progresso.
    ///
    /// A largura vem do trilho de fundo, que ocupa a linha inteira. Antes eu
    /// media o título da música, que é mais estreito e muda de tamanho a cada
    /// faixa — a barra nunca chegava ao fim.
    /// </summary>
    // =============================== barra de progresso clicável

    /// <summary>
    /// Quanto dura a faixa de agora, em segundos. É o que transforma um
    /// clique em um segundo; 0 quer dizer que não dá para saltar — faixa ao
    /// vivo, ou duração que o yt-dlp não soube.
    /// </summary>
    private int _duracaoDaAtual;

    /// <summary>
    /// Só promete o salto quando ele existe: sem duração conhecida, a barra
    /// deixa de ser mãozinha e perde a dica, em vez de convidar para um
    /// clique que só vai render uma recusa no console.
    /// </summary>
    private void AjustarAreaDeSalto(int duracao)
    {
        _duracaoDaAtual = duracao;

        var da = duracao > 0;

        AreaProgresso.Cursor = da ? Cursors.Hand : Cursors.Arrow;
        AreaProgresso.ToolTip = da ? T("Clique para saltar") : null;

        if (!da) FantasmaProgresso.Visibility = Visibility.Collapsed;
    }

    /// <summary>De 0 a 1, onde na barra o ponteiro está.</summary>
    private double FracaoEm(MouseEventArgs e)
    {
        var largura = AreaProgresso.ActualWidth;
        if (largura <= 0) return 0;

        return Math.Clamp(e.GetPosition(AreaProgresso).X / largura, 0, 1);
    }

    /// <summary>A sombra do ponto para onde o clique levaria.</summary>
    private void Progresso_Movendo(object sender, MouseEventArgs e)
    {
        if (_duracaoDaAtual <= 0)
        {
            FantasmaProgresso.Visibility = Visibility.Collapsed;
            return;
        }

        FantasmaProgresso.Width = AreaProgresso.ActualWidth * FracaoEm(e);
        FantasmaProgresso.Visibility = Visibility.Visible;

        AreaProgresso.ToolTip =
            T("Saltar para {0}", EmMinutos((int)(_duracaoDaAtual * FracaoEm(e))));
    }

    private void Progresso_Saiu(object sender, MouseEventArgs e)
    {
        FantasmaProgresso.Visibility = Visibility.Collapsed;
        AreaProgresso.ToolTip = T("Clique para saltar");
    }

    private async void Progresso_Clique(object sender, MouseButtonEventArgs e)
    {
        if (_duracaoDaAtual <= 0)
        {
            AnotarNoLog(T("Esta faixa não aceita salto: duração desconhecida."));
            return;
        }

        var segundo = (int)(_duracaoDaAtual * FracaoEm(e));

        // Pinta na hora: esperar o bot responder e o próximo status chegar
        // faria a barra voltar ao ponto antigo por um instante.
        PintarProgresso(FracaoEm(e) * 100);
        TxtDecorrido.Text = EmMinutos(segundo);

        var r = await _cliente.EnviarAsync("saltar", segundo.ToString());

        if (!r.Ok) AnotarNoLog(T("Não saltei: {0}", r.Mensagem));

        await AtualizarAsync();
    }

    private void PintarProgresso(double porcento)
    {
        var trilho = TrilhoProgresso.ActualWidth;
        if (trilho <= 0) return;

        BarraProgresso.Width = Math.Clamp(trilho * porcento / 100.0, 0, trilho);
    }

    private void BtnLimparLog_Click(object sender, RoutedEventArgs e)
    {
        _log.Clear();
        _linhasDeLog = 0;
        TxtLog.Text = "";
        _logNoFim = true;
    }

    // ======================================================== Discord

    /// <summary>
    /// Abre o Discord. Primeiro o aplicativo instalado; se não houver, o
    /// Discord no navegador.
    ///
    /// Vale lembrar: o Alfredo não precisa do Discord aberto aqui para
    /// funcionar. Ele fala com os servidores do Discord pela rede, sozinho.
    /// Este botão é só para VOCÊ entrar no canal e pedir música.
    /// </summary>
    private void BtnDiscord_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var atualizador = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Discord", "Update.exe");

            if (File.Exists(atualizador))
            {
                // É assim que o próprio atalho do Discord abre o programa: o
                // Update.exe resolve qual versão (app-1.0.xxxx) está instalada.
                Process.Start(new ProcessStartInfo(atualizador, "--processStart Discord.exe")
                {
                    UseShellExecute = true,
                });

                AnotarNoLog(T("Abrindo o Discord."));
                return;
            }

            Process.Start(new ProcessStartInfo("https://discord.com/app")
            {
                UseShellExecute = true,
            });

            AnotarNoLog(T("Discord não está instalado; abri no navegador."));
        }
        catch (Exception ex)
        {
            AnotarNoLog(T("Não consegui abrir o Discord: {0}", ex.Message));
        }
    }

    // ============================================== reordenar a fila

    private Point _ondeComecou;
    private ItemFila? _arrastando;

    private void ListaFila_MouseDown(object sender, MouseButtonEventArgs e)
    {
        _ondeComecou = e.GetPosition(null);
    }

    private void ListaFila_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _arrastando is not null) return;

        // Só vira arraste depois de andar o bastante: senão um clique trêmulo
        // no botão de tirar da fila viraria um arraste.
        var andou = e.GetPosition(null) - _ondeComecou;
        if (Math.Abs(andou.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(andou.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (AchaItem(e.OriginalSource) is not { } item) return;
        if (LinhaDe(e.OriginalSource) is not { } linha) return;

        _arrastando = item;
        item.SendoArrastada = true;

        MostrarFantasma(linha, e.GetPosition(linha));

        try
        {
            DragDrop.DoDragDrop(ListaFila, item, DragDropEffects.Move);
        }
        finally
        {
            EsconderFantasma();
            item.SendoArrastada = false;
            _arrastando = null;
            LimparRealce();
        }
    }

    // -------------------------------------------- a faixa no cursor

    private FantasmaDeArraste? _fantasma;

    private void MostrarFantasma(FrameworkElement linha, Point pega)
    {
        if (Content is not UIElement raiz) return;

        var camada = AdornerLayer.GetAdornerLayer(raiz);
        if (camada is null) return;

        _fantasma = new FantasmaDeArraste(raiz, linha, (Vector)pega);
        camada.Add(_fantasma);

        // O WPF só avisa da posição do mouse dentro de quem recebe o arraste.
        // O GiveFeedback, esse sim, chega a cada movimento, de ponta a ponta.
        GiveFeedbackEventHandler seguir = (_, args) =>
        {
            args.UseDefaultCursors = false;
            Mouse.SetCursor(Cursors.Hand);
            args.Handled = true;

            _fantasma?.SeguirOCursor();
        };

        ListaFila.GiveFeedback += seguir;
        _largarFantasma = () => ListaFila.GiveFeedback -= seguir;

        _fantasma.SeguirOCursor();
    }

    private Action? _largarFantasma;

    private void EsconderFantasma()
    {
        _largarFantasma?.Invoke();
        _largarFantasma = null;

        if (_fantasma is null) return;

        if (Content is UIElement raiz)
            AdornerLayer.GetAdornerLayer(raiz)?.Remove(_fantasma);

        _fantasma = null;
    }

    /// <summary>O elemento visual da linha, para copiar o desenho dela.</summary>
    private static FrameworkElement? LinhaDe(object? origem)
    {
        var no = origem as DependencyObject;

        while (no is not null)
        {
            if (no is System.Windows.Controls.ListBoxItem linha) return linha;
            no = VisualTreeHelper.GetParent(no) ?? LogicalTreeHelper.GetParent(no);
        }

        return null;
    }

    private void ListaFila_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = _arrastando is null ? DragDropEffects.None : DragDropEffects.Move;
        e.Handled = true;

        LimparRealce();

        if (AlvoDe(e) is { } alvo && alvo != _arrastando) alvo.AlvoDaSolta = true;
    }

    private void ListaFila_DragLeave(object sender, DragEventArgs e) => LimparRealce();

    private async void ListaFila_Drop(object sender, DragEventArgs e)
    {
        LimparRealce();

        var movida = _arrastando;
        var alvo = AlvoDe(e);

        if (movida is null || alvo is null || alvo == movida) return;

        var de = movida.Indice;
        var para = alvo.Indice;

        // Reordena na tela já, para a lista não "pular de volta" enquanto a
        // resposta do bot não chega.
        _fila.Move(_fila.IndexOf(movida), _fila.IndexOf(alvo));
        _assinaturaDaFila = null; // os índices das linhas mudaram

        var r = await _cliente.EnviarAsync("mover", $"{de},{para}");

        if (!r.Ok) AnotarNoLog(T("Não movi: {0}", r.Mensagem));
        await AtualizarAsync();
    }

    private async void BtnTirarDaFila_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.Tag is not int indice) return;

        var r = await _cliente.EnviarAsync("remover", indice.ToString());

        if (!r.Ok) AnotarNoLog(T("Não tirei: {0}", r.Mensagem));
        else AnotarNoLog(r.Mensagem ?? T("Faixa tirada da fila."));

        await AtualizarAsync();
    }

    private void LimparRealce()
    {
        foreach (var item in _fila) item.AlvoDaSolta = false;
    }

    /// <summary>A linha sob o ponteiro, subindo a árvore visual até achá-la.</summary>
    private ItemFila? AlvoDe(DragEventArgs e)
    {
        var ponto = e.GetPosition(ListaFila);
        var acertou = ListaFila.InputHitTest(ponto) as DependencyObject;
        return AchaItem(acertou);
    }

    private static ItemFila? AchaItem(object? origem)
    {
        var no = origem as DependencyObject;

        while (no is not null)
        {
            if (no is FrameworkElement { DataContext: ItemFila item }) return item;
            no = VisualTreeHelper.GetParent(no) ?? LogicalTreeHelper.GetParent(no);
        }

        return null;
    }

    // ============================================== reordenar a fila (fim)

    // ======================================================= pedir daqui

    private void CaixaPedido_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter) BtnPedir_Click(sender, e);
    }

    private async void BtnPedir_Click(object sender, RoutedEventArgs e)
    {
        var pedido = CaixaPedido.Text.Trim();
        if (string.IsNullOrEmpty(pedido)) return;

        await PedirAsync(pedido, () => CaixaPedido.Clear());
    }

    /// <summary>
    /// Manda o pedido para o bot. Quem decide em qual canal tocar é ele: usa
    /// o canal de voz onde o dono está. Por isso o aviso quando dá erro fala
    /// em entrar no canal.
    /// </summary>
    private async Task PedirAsync(string pedido, Action? aoDarCerto = null)
    {
        if (!_bot.EstaRodando && !_botOnline)
        {
            Avisar(T("Ligue o Alfredo primeiro."), TipoAviso.Erro);
            return;
        }

        BtnPedir.IsEnabled = false;
        BtnAdicionarFila.IsEnabled = false;
        AnotarNoLog(T("Pedindo: {0}", pedido));

        // Resolver um link leva alguns segundos; sem isto parecia que o
        // clique não tinha pegado.
        Avisar(T("Procurando a música…"), TipoAviso.Info);

        try
        {
            var r = await _cliente.EnviarAsync("tocar", pedido);

            // Resposta num aviso curto, sem sair da tela onde a pessoa está:
            // dá para seguir enchendo a fila pelo navegador ou pela busca.
            if (r.Ok)
            {
                AnotarNoLog(r.Mensagem ?? T("Pedido aceito."));
                Avisar(Primeira(r.Mensagem) ?? T("Adicionada à fila."));
                aoDarCerto?.Invoke();
            }
            else
            {
                AnotarNoLog(T("Recusado: {0}", r.Mensagem));
                Avisar(
                    T("Não entrou na fila. {0}", Primeira(r.Mensagem) ?? T("O Alfredo não aceitou o pedido.")),
                    TipoAviso.Erro);
            }
        }
        finally
        {
            BtnPedir.IsEnabled = true;
            AvaliarEndereco();
        }
    }

    // ================================================ navegador embutido

    /// <summary>Um dos sites do navegador, com a vista que é só dele.</summary>
    private sealed class SiteDoNavegador
    {
        public required string Id { get; init; }
        public required Microsoft.Web.WebView2.Wpf.WebView2 Vista { get; init; }
        public required string Casa { get; init; }
        public required System.Windows.Controls.Primitives.ToggleButton Botao { get; init; }

        /// <summary>Já tem um CoreWebView2 de pé e uma página carregada.</summary>
        public bool Pronto { get; set; }
    }

    private List<SiteDoNavegador>? _sites;
    private SiteDoNavegador? _siteAtual;
    private Microsoft.Web.WebView2.Core.CoreWebView2Environment? _ambiente;

    /// <summary>A vista em uso, ou null se o navegador nem abriu ainda.</summary>
    private Microsoft.Web.WebView2.Core.CoreWebView2? Nucleo => _siteAtual?.Vista.CoreWebView2;

    private List<SiteDoNavegador> Sites => _sites ??=
    [
        new() { Id = "spotify", Vista = NavSpotify, Casa = "https://open.spotify.com", Botao = BtnSiteSpotify },
        new() { Id = "music",   Vista = NavMusic,   Casa = "https://music.youtube.com", Botao = BtnSiteMusic },
        new() { Id = "youtube", Vista = NavYouTube, Casa = "https://www.youtube.com",  Botao = BtnSiteYouTube },
    ];

    /// <summary>
    /// Prepara o navegador na primeira vez que a aba aparece. Fazer isso no
    /// construtor custaria meio segundo de abertura para quem nunca usa.
    /// </summary>
    /// <summary>
    /// A busca do Spotify. Ele não oferece busca aberta (a API pede chave de
    /// desenvolvedor e conta Premium), então a procura acontece no próprio
    /// site, no navegador do painel, onde a pessoa já está logada. Dali o
    /// botão direito numa faixa põe na fila, como em qualquer página dele.
    /// </summary>
    private async Task BuscarNoSpotifyAsync(string texto)
    {
        Abas.SelectedIndex = 2;
        await AbrirSiteAsync("spotify");

        Nucleo?.Navigate($"https://open.spotify.com/search/{Uri.EscapeDataString(texto)}");

        Avisar(T("Clique com o botão direito numa música para pôr na fila."), TipoAviso.Info);
    }

    private async Task GarantirNavegadorAsync()
    {
        if (_siteAtual is not null) return;

        // O primeiro da barra, que é onde ele mais procura música.
        await AbrirSiteAsync("spotify");
    }

    /// <summary>
    /// Mostra um dos sites, criando a vista dele se for a primeira vez.
    ///
    /// Cada site tem a sua própria vista, e elas ficam empilhadas: trocar é
    /// só mudar qual está visível. A de trás continua viva, na página e na
    /// rolagem onde você a deixou — por isso a volta é instantânea, em vez
    /// de recarregar o site do zero como fazia o botão antigo.
    ///
    /// O preço é memória: cada vista é um renderizador próprio. Por isso
    /// elas nascem só quando você entra no site pela primeira vez.
    /// </summary>
    private async Task AbrirSiteAsync(string id)
    {
        var site = Sites.FirstOrDefault(x => x.Id == id) ?? Sites[0];

        if (!site.Pronto)
        {
            if (!await PrepararSiteAsync(site)) return;
        }

        _siteAtual = site;

        foreach (var outro in Sites)
        {
            var ehEle = outro == site;

            outro.Vista.Visibility = ehEle && outro.Pronto
                ? Visibility.Visible
                : Visibility.Collapsed;

            // Só a marca muda: a aba ativa não cresce nem empurra as vizinhas.
            outro.Botao.IsChecked = ehEle;
        }

        AtualizarBotaoDeSom();
        AvaliarEndereco();
    }

    private async Task<bool> PrepararSiteAsync(SiteDoNavegador site)
    {
        try
        {
            // Perfil único para os três, em %APPDATA%\Alfredo: o login que
            // você faz num deles vale no outro, e nada encosta no perfil do
            // Edge do usuário.
            if (_ambiente is null)
            {
                var pasta = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Alfredo", "navegador");

                Directory.CreateDirectory(pasta);

                // Os sites (YouTube, Spotify) abrem no idioma do painel, não no
                // português fixo de antes: quem usa em inglês vê os sites em inglês.
                var opcoes = new Microsoft.Web.WebView2.Core.CoreWebView2EnvironmentOptions
                {
                    Language = Idioma.Cultura.Name,
                };

                _ambiente = await Microsoft.Web.WebView2.Core.CoreWebView2Environment
                    .CreateAsync(null, pasta, opcoes);
            }

            await site.Vista.EnsureCoreWebView2Async(_ambiente);

            var nucleo = site.Vista.CoreWebView2;

            // Mudo por padrão, por dois motivos. Primeiro, o áudio daqui
            // brigaria com o que o Alfredo toca no Discord. Segundo, é o que
            // punha uma entrada "Microsoft Edge WebView2" no mixer de volume
            // do Windows, com o ícone do Edge — dava para confundir com o
            // próprio painel.
            nucleo.IsMuted = true;

            nucleo.Settings.AreDefaultContextMenusEnabled = true;
            nucleo.Settings.IsStatusBarEnabled = false;
            nucleo.Settings.AreDevToolsEnabled = false;

            // Links de "abrir em nova janela" ficam na mesma vista: não quero
            // janelas soltas do WebView aparecendo por cima do painel.
            nucleo.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                nucleo.Navigate(args.Uri);
            };

            // Só a vista visível manda no que a barra mostra: a de trás pode
            // terminar de carregar a qualquer momento e não deve reescrever
            // o endereço de quem está na frente.
            nucleo.SourceChanged += (_, _) => SeForOAtual(site, AvaliarEndereco);
            nucleo.HistoryChanged += (_, _) => SeForOAtual(site, AvaliarEndereco);

            nucleo.ContextMenuRequested += Navegador_MenuDeContexto;

            await nucleo.AddScriptToExecuteOnDocumentCreatedAsync(GuiaoDasFaixas);

            // O WebView2 e uma janela do Windows por cima do WPF: o canto
            // arredondado tem de ser pedido ao Windows, senao o quadrado
            // dele aparece por baixo da moldura.
            CantosRedondos.Vigiar(site.Vista, 10);

            site.Pronto = true;
            TxtNavegadorAviso.Visibility = Visibility.Collapsed;

            nucleo.Navigate(site.Casa);
            return true;
        }
        catch (Exception e)
        {
            site.Vista.Visibility = Visibility.Collapsed;
            TxtNavegadorAviso.Visibility = Visibility.Visible;
            TxtNavegadorAviso.Text =
                T("Não consegui abrir o navegador embutido. Ele depende do WebView2 Runtime, que o Windows 11 já traz; se foi removido, dá para reinstalar em go.microsoft.com/fwlink/p/?LinkId=2124703.") +
                Environment.NewLine + Environment.NewLine + e.Message;

            AnotarNoLog(T("WebView2: {0}", e.Message));
            return false;
        }
    }

    private void SeForOAtual(SiteDoNavegador site, Action fazer)
    {
        if (_siteAtual == site) fazer();
    }

    /// <summary>
    /// Olha o endereço aberto e decide se dá para enfileirar. Só libera o
    /// botão em páginas que o yt-dlp sabe resolver: faixa ou coleção.
    /// </summary>
    private void AvaliarEndereco()
    {
        var url = Nucleo?.Source ?? "";
        TxtEndereco.Text = url;

        BtnNavVoltar.IsEnabled = Nucleo?.CanGoBack == true;

        // A mesma regra do menu do botão direito: um endereço só vale a pena
        // se parecer faixa ou coleção. Vale para YouTube, YouTube Music e
        // Spotify — deste último sai a lista de nomes, não o áudio.
        var dava = EhEnderecoDeMusica(url);

        BtnAdicionarFila.IsEnabled = dava && (_bot.EstaRodando || _botOnline);
    }

    private void BtnNavVoltar_Click(object sender, RoutedEventArgs e)
    {
        if (Nucleo?.CanGoBack == true) Nucleo.GoBack();
    }

    private void BtnNavRecarregar_Click(object sender, RoutedEventArgs e) =>
        Nucleo?.Reload();

    private async void BtnSite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Primitives.ToggleButton b
            || b.Tag is not string id) return;

        // Clicar no site onde você já está volta para a página inicial dele:
        // é o atalho de "me tira daqui" sem precisar do botão de voltar. O
        // clique desmarcou a aba sozinho, então remarco: ela continua sendo
        // a aberta.
        if (_siteAtual?.Id == id)
        {
            b.IsChecked = true;
            Nucleo?.Navigate(_siteAtual.Casa);
            return;
        }

        await AbrirSiteAsync(id);
    }

    private void AtualizarBotaoDeSom()
    {
        var mudo = Nucleo?.IsMuted != false;

        IconeSomNavegador.Data = (Geometry)FindResource(mudo ? "GeoSomMudo" : "GeoSomLigado");

        BtnSomNavegador.ToolTip = mudo
            ? T("O navegador está mudo. Clique para ouvir aqui.")
            : T("Som ligado. Clique para silenciar.");
    }

    private void BtnSomNavegador_Click(object sender, RoutedEventArgs e)
    {
        if (Nucleo is not { } nucleo) return;

        nucleo.IsMuted = !nucleo.IsMuted;
        AtualizarBotaoDeSom();
    }

    private async void BtnAdicionarFila_Click(object sender, RoutedEventArgs e)
    {
        var url = Nucleo?.Source;
        if (string.IsNullOrWhiteSpace(url)) return;

        await PedirAsync(url);
    }

    /// <summary>
    /// Devolve o clique direito em cima de uma faixa, e deixa anotado qual
    /// faixa era. Vale para o Spotify e para o YouTube Music.
    ///
    /// Duas coisas atrapalham, e eu só descobri a segunda testando nas
    /// páginas de verdade. A primeira: os dois sites chamam
    /// <c>preventDefault</c> no evento e desenham um menu próprio, então o
    /// WebView2 nunca pede o menu dele. A segunda: nas listas, a capa da
    /// música costuma ser uma caixa sem link nenhum acima — no Spotify, um
    /// <c>div role=gridcell</c>, com o link da faixa como irmão, mais
    /// adiante na mesma linha. Procurar só pelo elo acima do cursor, que é
    /// o que eu tinha feito, não acha nada.
    ///
    /// Por isso o alvo é procurado em três tentativas: o link sob o cursor;
    /// o primeiro link útil dentro da linha ou do cartão que contém o
    /// clique; e, se nem isso, o <c>spotify:tipo:id</c> que os cartões do
    /// Spotify carregam nos atributos. Cartão de artista não resolve nada
    /// de propósito: não dá para pôr um artista na fila.
    ///
    /// Achando alvo, paramos a propagação — não o padrão: os handlers deles
    /// não rodam, ninguém cancela o evento, e o navegador mostra o menu
    /// normal, com o nosso item. Sem alvo, o menu do site fica intacto.
    ///
    /// O tocador de vídeo fica de fora: o menu dele é do próprio YouTube e
    /// tem coisa que só ele sabe fazer, como repetir o vídeo.
    /// </summary>
    private const string GuiaoDasFaixas = """
        (() => {
          const SITES = [
            {
              casa: 'spotify.com',
              bom: 'a[href*="/track/"], a[href*="/album/"], a[href*="/playlist/"]',
              caixas: '[data-testid="tracklist-row"], [role="row"], [data-encore-id="card"], '
                    + '[data-testid="card-click-handler"], li, article',
            },
            {
              casa: 'youtube.com',
              bom: 'a[href*="watch?v="], a[href*="playlist?list="], a[href*="/watch?v="]',
              caixas: 'ytmusic-two-row-item-renderer, ytmusic-responsive-list-item-renderer, '
                    + 'ytmusic-card-shelf-renderer, ytd-rich-item-renderer, ytd-video-renderer, '
                    + 'ytd-compact-video-renderer, ytd-playlist-renderer, li, article',
            },
          ];

          const SITE = SITES.find((s) => location.hostname.endsWith(s.casa));
          if (!SITE) return;

          const TOCADOR = '#movie_player, .html5-video-player, [data-testid="now-playing-widget"]';

          function alvoDe(elemento) {
            if (!(elemento instanceof Element)) return null;
            if (elemento.closest(TOCADOR)) return null;

            const direto = elemento.closest(SITE.bom);
            if (direto) return direto.href;

            const caixa = elemento.closest(SITE.caixas);
            if (!caixa) return null;

            const dentro = caixa.querySelector(SITE.bom);
            if (dentro) return dentro.href;

            const texto = caixa.getAttribute('aria-labelledby') || caixa.outerHTML.slice(0, 4000);
            const uri = texto.match(/spotify:(track|album|playlist):([A-Za-z0-9]+)/);

            return uri ? 'https://open.spotify.com/' + uri[1] + '/' + uri[2] : null;
          }

          window.addEventListener('contextmenu', (e) => {
            const url = alvoDe(e.target);

            window.__alfredoAlvo = url;

            if (url) e.stopImmediatePropagation();
          }, true);
        })();
        """;

    /// <summary>A página é uma das que recebem o guião das faixas?</summary>
    private static bool EhSiteComGuiao(string url) =>
        url.Contains("spotify.com", StringComparison.OrdinalIgnoreCase) ||
        url.Contains("youtube.com", StringComparison.OrdinalIgnoreCase);

    /// <summary>O que o guião anotou no último clique direito, se houver.</summary>
    private static async Task<string?> AlvoAnotadoAsync(
        Microsoft.Web.WebView2.Core.CoreWebView2 nucleo)
    {
        try
        {
            var cru = await nucleo.ExecuteScriptAsync("window.__alfredoAlvo || null");

            if (string.IsNullOrWhiteSpace(cru) || cru == "null") return null;

            return System.Text.Json.JsonSerializer.Deserialize<string>(cru);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Põe "Adicionar à fila" no menu do botão direito.
    ///
    /// Em cima de um link — a miniatura de um resultado do YouTube, por
    /// exemplo — ele usa o endereço do link: dá para encher a fila sem
    /// abrir vídeo nenhum. Fora de um link, usa o que o guião do Spotify
    /// anotou; e fora disso, a página aberta.
    /// </summary>
    private async void Navegador_MenuDeContexto(
        object? remetente,
        Microsoft.Web.WebView2.Core.CoreWebView2ContextMenuRequestedEventArgs e)
    {
        // A vista que pediu o menu, não a que está visível: assim o item
        // sai certo mesmo se outra estiver carregando por trás.
        if (remetente is not Microsoft.Web.WebView2.Core.CoreWebView2 nucleo) return;

        var alvo = e.ContextMenuTarget;
        var daPagina = false;

        var url = alvo.HasLinkUri && !string.IsNullOrWhiteSpace(alvo.LinkUri)
            ? alvo.LinkUri
            : null;

        // Perguntar à página é assíncrono, e o menu não pode abrir antes da
        // resposta: o adiamento é justamente para segurar essa porta.
        Microsoft.Web.WebView2.Core.CoreWebView2Deferral? adiar = null;

        try
        {
            if (url is null && EhSiteComGuiao(nucleo.Source))
            {
                adiar = e.GetDeferral();
                url = await AlvoAnotadoAsync(nucleo);
            }

            if (url is null)
            {
                url = nucleo.Source;
                daPagina = true;
            }

            if (string.IsNullOrWhiteSpace(url) || !EhEnderecoDeMusica(url)) return;

            var escolhida = url;

            var item = nucleo.Environment.CreateContextMenuItem(
                daPagina ? T("Adicionar esta página à fila do Alfredo") : T("Adicionar à fila do Alfredo"),
                null,
                Microsoft.Web.WebView2.Core.CoreWebView2ContextMenuItemKind.Command);

            item.CustomItemSelected += async (_, _) =>
            {
                // O evento chega na thread do WebView2; a UI é nossa.
                // Fica no navegador: quem está garimpando música quer
                // seguir garimpando. O aviso do rodapé diz se entrou.
                await Dispatcher.InvokeAsync(async () => await PedirAsync(escolhida));
            };

            // No topo: é o motivo de o botão direito existir nesta aba.
            e.MenuItems.Insert(0, item);

            e.MenuItems.Insert(1, nucleo.Environment.CreateContextMenuItem(
                string.Empty, null,
                Microsoft.Web.WebView2.Core.CoreWebView2ContextMenuItemKind.Separator));
        }
        finally
        {
            adiar?.Complete();
        }
    }

    /// <summary>
    /// Vale a pena oferecer a fila para este endereço?
    ///
    /// Qualquer link serve para o yt-dlp tentar, mas oferecer "adicionar à
    /// fila" em cima do botão de login do YouTube seria ruído. Filtramos
    /// pelo que costuma ser faixa ou coleção.
    /// </summary>
    private static bool EhEnderecoDeMusica(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) return false;

        var host = u.Host.ToLowerInvariant();
        var caminho = u.AbsolutePath.ToLowerInvariant();
        var consulta = u.Query.ToLowerInvariant();

        if (host.Contains("youtu.be")) return true;

        if (host.Contains("youtube.com"))
        {
            return caminho.StartsWith("/watch")
                || caminho.StartsWith("/shorts/")
                || caminho.StartsWith("/playlist")
                || consulta.Contains("v=")
                || consulta.Contains("list=");
        }

        // No Spotify só vale o que tem conteúdo: a página inicial e a de
        // busca passariam no teste de domínio e falhariam no bot.
        if (host.Contains("spotify.com"))
        {
            return caminho.Contains("/track/")
                || caminho.Contains("/album/")
                || caminho.Contains("/playlist/");
        }

        return host.Contains("soundcloud.com") || host.Contains("bandcamp.com");
    }

    // ==================================================== configurações

    /// <summary>Leva para a aba de ajustes; opcionalmente já no campo do token.</summary>
    private void IrParaAjustes(bool focarToken = false)
    {
        Abas.SelectedIndex = 1;
        if (focarToken) Dispatcher.BeginInvoke(() => CaixaToken.Focus());
    }

    private void CarregarConfiguracoes()
    {
        ChkBandeja.IsChecked = ProcessoBot.FecharParaBandeja;
        ChkLigarAoAbrir.IsChecked = ProcessoBot.LigarAoAbrir;
        ChkComWindows.IsChecked = AtalhoDeInicializacao.Existe;
        ChkTeclasDeMidia.IsChecked = ProcessoBot.TeclasDeMidia;
        ChkAvisarMusica.IsChecked = ProcessoBot.AvisarMusica;
        ChkAtualizarSozinho.IsChecked = ProcessoBot.AtualizarSozinho;

        CaixaPrefixo.Text = ProcessoBot.Prefixo;
        ChkPrefixoLigado.IsChecked = ProcessoBot.PrefixoLigado;
        AtualizarExemploDePrefixo();
        MarcarBotaoDeAcesso();

        var v = typeof(MainWindow).Assembly.GetName().Version;
        TxtVersao.Text = T("Painel do Alfredo {0}", v?.ToString(3));

        AtualizarRotuloToken();
        AtualizarPastaDoBot();
    }

    // ----------------------------------------------------------- token

    /// <summary>Alterna entre "já tenho um token" e "cole um aqui".</summary>
    private void AtualizarRotuloToken(bool trocando = false)
    {
        var tem = Cofre.TemToken;
        var mostrarCaixa = !tem || trocando;

        PainelTokenSalvo.Visibility = mostrarCaixa ? Visibility.Collapsed : Visibility.Visible;
        PainelColarToken.Visibility = mostrarCaixa ? Visibility.Visible : Visibility.Collapsed;
        BtnCancelarToken.Visibility = trocando ? Visibility.Visible : Visibility.Collapsed;

        TxtTokenMascarado.Text = tem ? Cofre.Mascarar(Cofre.Ler()) : "";

        TxtTokenGuardado.Text = tem
            ? (trocando
                ? T("Cole o novo token. O atual continua valendo até você guardar.")
                : T("Guardado e criptografado nesta máquina."))
            : T("Nenhum token guardado. Pegue em discord.com/developers/applications → Bot → Reset Token.");

        if (!mostrarCaixa) CaixaToken.Clear();
    }

    private void BtnTrocarToken_Click(object sender, RoutedEventArgs e)
    {
        AtualizarRotuloToken(trocando: true);
        CaixaToken.Focus();
    }

    private void BtnCancelarToken_Click(object sender, RoutedEventArgs e) =>
        AtualizarRotuloToken();

    private void BtnGuardarToken_Click(object sender, RoutedEventArgs e)
    {
        var token = CaixaToken.Password;

        if (string.IsNullOrWhiteSpace(token))
        {
            Caixa.Mostrar(this, T("Cole o token no campo antes de guardar."), "Alfredo",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // Um token de bot tem três partes separadas por ponto. Não é validação
        // de verdade — só pega o erro comum de colar outra coisa.
        if (token.Count(c => c == '.') < 2)
        {
            var r = Caixa.Mostrar(this,
                T("Isso não parece um token de bot — eles têm três partes separadas por ponto.\n\nGuardar assim mesmo?"),
                T("Confere o token"), MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (r != MessageBoxResult.Yes) return;
        }

        try
        {
            Cofre.Guardar(token);
            CaixaToken.Clear();
            AtualizarRotuloToken();
            AnotarNoLog(T("Token guardado, criptografado pelo Windows."));
        }
        catch (Exception ex)
        {
            Caixa.Mostrar(this, ex.Message, T("Não consegui guardar"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnEsquecerToken_Click(object sender, RoutedEventArgs e)
    {
        if (!Cofre.TemToken) return;

        var r = Caixa.Mostrar(this,
            T("Apagar o token guardado? O Alfredo não vai conseguir ligar até você colar outro.\n\nSe o token vazou em algum lugar, apagar aqui não basta: gere um novo no Discord Developer Portal, em Bot → Reset Token."),
            T("Esquecer o token"), MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (r != MessageBoxResult.Yes) return;

        Cofre.Esquecer();
        AtualizarRotuloToken();
        AnotarNoLog(T("Token apagado do cofre."));
    }

    // --------------------------------------------------------- prefixo

    private void AtualizarExemploDePrefixo()
    {
        var ligado = ProcessoBot.PrefixoLigado;

        TxtExemploPrefixo.Text = T("No chat: {0}play 50 cent", ProcessoBot.Prefixo);
        PainelPrefixo.IsEnabled = ligado;
        PainelPrefixo.Opacity = ligado ? 1 : 0.45;
    }

    /// <summary>
    /// Liga e desliga os comandos de texto.
    ///
    /// Desligar vale na hora. Ligar pode não valer: os intents do Discord
    /// só se pedem no login, então um bot que subiu sem eles precisa
    /// religar. O bot responde dizendo qual dos dois casos é.
    /// </summary>
    private async void ChkPrefixoLigado_Mudou(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;

        var ligar = ChkPrefixoLigado.IsChecked == true;

        ProcessoBot.PrefixoLigado = ligar;
        AtualizarExemploDePrefixo();
        AnotarNoLog(ligar ? T("Comandos de texto ligados.") : T("Comandos de texto desligados."));

        var resposta = await _cliente.EnviarAsync("prefixo_ligado", ligar ? "1" : "0");

        var precisaReligar = ligar && resposta?.PrecisaReligar == true;

        TxtAvisoPrefixo.Text = precisaReligar
            ? T("Religue o bot para isso valer: a permissão de ler mensagens só é pedida ao entrar no ar. E ela precisa estar ligada no Portal do Discord, em Bot → Message Content Intent.")
            : "";

        TxtAvisoPrefixo.Visibility = precisaReligar ? Visibility.Visible : Visibility.Collapsed;
    }

    // ----------------------------------------------------------- acesso

    /// <summary>O nome que a pessoa vê nos botões, não o código que o bot usa.</summary>
    private static string NomeDoAcesso(string? codigo) => codigo switch
    {
        "cargo" => T("Por cargo"),
        "dono" => T("Só você"),
        _ => T("Todos"),
    };

    private async void BtnAcesso_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.Tag is not string tag) return;

        ProcessoBot.Acesso = tag;
        MarcarBotaoDeAcesso();
        AnotarNoLog(T("Acesso agora é \"{0}\".", NomeDoAcesso(tag)));

        await _cliente.EnviarAsync("acesso", tag);
    }

    private void MarcarBotaoDeAcesso()
    {
        var normal = (Style)FindResource("BotaoBase");
        var ativo = (Style)FindResource("BotaoDestaque");
        var qual = ProcessoBot.Acesso;

        BtnAcessoTodos.Style = qual == "todos" ? ativo : normal;
        BtnAcessoCargo.Style = qual == "cargo" ? ativo : normal;
        BtnAcessoDono.Style = qual == "dono" ? ativo : normal;

        TxtAcesso.Text = qual switch
        {
            "cargo" => T("Só você, os IDs de USUARIOS_PERMITIDOS e quem tiver um cargo listado em CARGOS_PERMITIDOS, no .env do bot."),
            "dono" => T("Só você e os IDs listados em USUARIOS_PERMITIDOS, no .env do bot."),
            _ => T("Qualquer pessoa do servidor pode pedir música."),
        };
    }

    private async void BtnPrefixo_Click(object sender, RoutedEventArgs e)
    {
        var novo = CaixaPrefixo.Text.Trim();

        if (string.IsNullOrEmpty(novo) || novo.Length > 5 || novo.Any(char.IsWhiteSpace))
        {
            Caixa.Mostrar(this,
                T("O prefixo tem de 1 a 5 caracteres, sem espaços. Por exemplo: !  ou  ->"),
                T("Prefixo inválido"), MessageBoxButton.OK, MessageBoxImage.Warning);

            CaixaPrefixo.Text = ProcessoBot.Prefixo;
            return;
        }

        ProcessoBot.Prefixo = novo;
        AtualizarExemploDePrefixo();
        AnotarNoLog(T("Prefixo do chat agora é \"{0}\".", novo));

        // Se o bot está no ar, ele troca na hora; senão pega ao ligar.
        await _cliente.EnviarAsync("prefixo", novo);
    }

    // ------------------------------------------------------------ tema

    private void BtnTema_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.Tag is not string tag) return;

        App.AplicarTema(tag switch
        {
            "claro" => Tema.Claro,
            "escuro" => Tema.Escuro,
            _ => Tema.Sistema,
        });
    }

    private void MarcarBotaoDeTema()
    {
        var normal = (Style)FindResource("BotaoBase");
        var ativo = (Style)FindResource("BotaoDestaque");

        BtnTemaSistema.Style = App.TemaAtual == Tema.Sistema ? ativo : normal;
        BtnTemaClaro.Style = App.TemaAtual == Tema.Claro ? ativo : normal;
        BtnTemaEscuro.Style = App.TemaAtual == Tema.Escuro ? ativo : normal;
    }

    // ---------------------------------------------------------- idioma

    private async void BtnIdioma_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.Tag is not string tag) return;

        string? escolha = tag == "sistema" ? null : tag;
        var efetivo = escolha ?? Idioma.DoSistema();

        // Gravado antes da pergunta: quem disser "depois" leva o idioma novo
        // na próxima vez que abrir o painel.
        ProcessoBot.IdiomaEscolhido = escolha ?? "sistema";
        MarcarBotaoDeIdioma(tag);

        if (efetivo == Idioma.Atual) return;

        var ligado = _bot.EstaRodando || _botOnline;
        var pergunta = efetivo == Idioma.Ingles
            ? "The panel needs to reopen to switch to English." +
              (ligado ? " Alfredo will leave the voice channel and come back." : "") + "\n\nReopen now?"
            : "O painel precisa reabrir para ficar em português." +
              (ligado ? " O Alfredo sai do canal de voz e volta." : "") + "\n\nReabrir agora?";

        if (Caixa.Mostrar(this, pergunta, efetivo == Idioma.Ingles ? "Language" : "Idioma",
                MessageBoxButton.YesNo, MessageBoxImage.Question,
                textoSim: efetivo == Idioma.Ingles ? "Reopen" : "Reabrir",
                textoNao: efetivo == Idioma.Ingles ? "Later" : "Depois") != MessageBoxResult.Yes)
        {
            return;
        }

        await SairDeVerdadeAsync(reabrir: true);
    }

    private void MarcarBotaoDeIdioma(string? tag = null)
    {
        tag ??= ProcessoBot.IdiomaEscolhido switch
        {
            Idioma.Portugues => Idioma.Portugues,
            Idioma.Ingles => Idioma.Ingles,
            _ => "sistema",
        };

        var normal = (Style)FindResource("BotaoBase");
        var ativo = (Style)FindResource("BotaoDestaque");

        BtnIdiomaSistema.Style = tag == "sistema" ? ativo : normal;
        BtnIdiomaPortugues.Style = tag == Idioma.Portugues ? ativo : normal;
        BtnIdiomaIngles.Style = tag == Idioma.Ingles ? ativo : normal;
    }

    // --------------------------------------------------- comportamento

    private void ChkBandeja_Click(object sender, RoutedEventArgs e) =>
        ProcessoBot.FecharParaBandeja = ChkBandeja.IsChecked == true;

    private void ChkLigarAoAbrir_Click(object sender, RoutedEventArgs e) =>
        ProcessoBot.LigarAoAbrir = ChkLigarAoAbrir.IsChecked == true;

    private void ChkComWindows_Click(object sender, RoutedEventArgs e)
    {
        var ligar = ChkComWindows.IsChecked == true;

        try
        {
            if (ligar) AtalhoDeInicializacao.Criar();
            else AtalhoDeInicializacao.Remover();

            AnotarNoLog(ligar
                ? T("O painel vai abrir junto com o Windows, minimizado.")
                : T("O painel não abre mais junto com o Windows."));
        }
        catch (Exception ex)
        {
            ChkComWindows.IsChecked = AtalhoDeInicializacao.Existe;
            Caixa.Mostrar(this, ex.Message, T("Não consegui mexer na inicialização"),
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ----------------------------------------------------- pasta do bot

    private void AtualizarPastaDoBot()
    {
        var pasta = ProcessoBot.AcharPastaDoBot();

        TxtPastaBot.Text = pasta
            ?? T("Não encontrei. Procuro uma pasta com index.js ao lado do painel. Aponte a pasta na mão aqui embaixo.");
    }

    private void BtnEscolherPasta_Click(object sender, RoutedEventArgs e)
    {
        using var dialogo = new Forms::FolderBrowserDialog
        {
            Description = T("Onde está o index.js do Alfredo?"),
            UseDescriptionForTitle = true,
            SelectedPath = ProcessoBot.AcharPastaDoBot() ?? "",
        };

        if (dialogo.ShowDialog() != Forms::DialogResult.OK) return;

        if (!ProcessoBot.EhPastaDoBot(dialogo.SelectedPath))
        {
            Caixa.Mostrar(this,
                T("Não tem um index.js nessa pasta. Escolha a pasta do bot, não a de cima."),
                T("Pasta errada"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ProcessoBot.CaminhoSalvo = dialogo.SelectedPath;
        AtualizarPastaDoBot();
        AnotarNoLog(T("Pasta do bot: {0}", dialogo.SelectedPath));
    }

    private void BtnAbrirPasta_Click(object sender, RoutedEventArgs e)
    {
        var pasta = ProcessoBot.AcharPastaDoBot();
        if (pasta is null || !Directory.Exists(pasta)) return;

        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{pasta}\"") { UseShellExecute = true });
    }

    // ============================================================= sair

    protected override void OnClosing(CancelEventArgs e)
    {
        // Antes do desvio para a bandeja: fechando para lá ou saindo de
        // vez, o tamanho é o mesmo e tem de ficar guardado nos dois casos.
        if (App.ModoFoto is null) GravarGeometria();

        if (!_saindoDeVerdade && ProcessoBot.FecharParaBandeja)
        {
            e.Cancel = true;
            Hide();

            if (_bandeja is not null && _bot.EstaRodando && !_jaAvisouBandeja)
            {
                // Uma vez por sessão basta: repetido a cada fechar, cansa.
                _jaAvisouBandeja = true;
                _bandeja.ShowBalloonTip(3000, "Alfredo",
                    T("Continuo em serviço aqui na bandeja."), Forms::ToolTipIcon.None);
            }
            return;
        }

        // Fechando de vez pelo X: o bot sai junto, com educação. Antes ele
        // ficava rodando sozinho, no canal de voz, sem painel nenhum.
        if (!_saindoDeVerdade && App.ModoFoto is null)
        {
            e.Cancel = true;
            _ = SairDeVerdadeAsync();
            return;
        }

        base.OnClosing(e);
    }

    /// <param name="reabrir">Abre um painel novo ao sair (troca de idioma).</param>
    private async Task SairDeVerdadeAsync(bool reabrir = false)
    {
        if (_jaSaindo) return;
        _jaSaindo = true;
        _saindoDeVerdade = true;
        Hide();
        _relogio.Stop();

        var estavaLigado = _bot.EstaRodando;
        if (_bot.EstaRodando) await DesligarBotAsync();

        if (reabrir && Environment.ProcessPath is { } exe)
        {
            // O novo espera este largar o mutex (--reabrir) e religa o bot
            // se ele estava ligado (--religar).
            Process.Start(new ProcessStartInfo(exe, estavaLigado ? "--reabrir --religar" : "--reabrir")
            {
                UseShellExecute = false,
            });
        }

        if (_bandeja is not null)
        {
            _bandeja.Visible = false;
            _bandeja.Dispose();
            _bandeja = null;
        }

        _teclas?.Dispose();
        _bot.Dispose();
        _cliente.Dispose();

        Application.Current.Shutdown();
    }
}
