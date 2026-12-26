using AlfredoPainel.Modelos;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using AlfredoPainel.Interop;
using AlfredoPainel.Servicos;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;

namespace AlfredoPainel;

/// <summary>A barra de título própria: botões do sistema, GitHub, versões e a moldura.</summary>
public partial class MainWindow
{
    private static readonly string[] NomesDasPaginas = [T("Início"), T("Ajustes"), T("Navegador"), T("Buscar"), T("Histórico")];

    /// <summary>Chamado no construtor, logo depois do InitializeComponent.</summary>
    private void MontarMoldura()
    {
        MolduraPropria.Vigiar(this, Raiz);

        TxtVersaoBarra.Text = ObterVersao();

        try
        {
            PincelRetratoBarra.ImageSource = RetratoEm(22);
        }
        catch { /* sem a arte, o quadradinho fica vazio */ }

        StateChanged += (_, _) => AtualizarBotaoMaximizar();
        AtualizarBotaoMaximizar();
    }

    /// <summary>A cor do fundo da janela e da borda, para o DWM, a cada troca de tema.</summary>
    private void PintarMoldura(bool escuro)
    {
        var fundo = Application.Current.Resources["CorFundo"] is Color f ? f : Colors.Black;
        var borda = Application.Current.Resources["CorBordaJanela"] is Color b ? b : fundo;

        MolduraPropria.Pintar(this, fundo, borda, escuro);
    }

    private void AtualizarBotaoMaximizar()
    {
        var maximizada = WindowState == WindowState.Maximized;

        IconeMaximizar.Data = (Geometry)FindResource(maximizada ? "GeoRestaurar" : "GeoMaximizar");
        BtnMaximizar.ToolTip = maximizada ? T("Restaurar") : T("Maximizar");
    }

    private void AtualizarTituloDaPagina()
    {
        if (TxtTituloPagina is null || Abas is null) return;

        var i = Abas.SelectedIndex;
        TxtTituloPagina.Text = i >= 0 && i < NomesDasPaginas.Length ? NomesDasPaginas[i] : "";
    }

    private void BtnMinimizar_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void BtnMaximizar_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    /// <summary>Igual ao X do Windows: passa pelo OnClosing, que decide entre bandeja e sair.</summary>
    private void BtnFecharJanela_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnGitHub_Click(object sender, RoutedEventArgs e) => AbrirNoNavegador(Links.PaginaGitHub);

    private void BtnVersoes_Click(object sender, RoutedEventArgs e) => AbrirNoNavegador(Links.PaginaDeVersoes);

    private static void AbrirNoNavegador(string endereco)
    {
        try
        {
            Process.Start(new ProcessStartInfo(endereco) { UseShellExecute = true });
        }
        catch { /* sem navegador padrão: não há o que fazer */ }
    }

    /// <summary>
    /// Diagnóstico do maximizar: com <c>--medir-moldura</c> o painel maximiza,
    /// mede a janela contra a área útil do monitor e escreve no console.
    /// </summary>
    private void MedirMolduraSePedido()
    {
#if DEBUG
        // Só no Debug: enche a fila de mentira e mostra o aviso, para tirar
        // print da tela sem ligar o bot.
        var argumentos = Environment.GetCommandLineArgs();

        // --pagina=N, --tema=claro|escuro e --tutorial: para tirar print de
        // cada tela sem clicar em nada.
        foreach (var a in argumentos)
        {
            if (a.StartsWith("--pagina=") && int.TryParse(a[9..], out var pg))
                Dispatcher.BeginInvoke(() => Abas.SelectedIndex = pg, DispatcherPriority.ApplicationIdle);
            if (a == "--tema=claro") App.AplicarTema(Tema.Claro, salvar: false);
            if (a == "--tema=escuro") App.AplicarTema(Tema.Escuro, salvar: false);
            if (a == "--tutorial") Dispatcher.BeginInvoke(AbrirTutorial, DispatcherPriority.ApplicationIdle);
            if (a == "--apoio") Dispatcher.BeginInvoke(AbrirApoio, DispatcherPriority.ApplicationIdle);
            if (a.StartsWith("--altura=") && int.TryParse(a[9..], out var alt)) Height = alt;
            if (a.StartsWith("--tutorial=") && int.TryParse(a[11..], out var ps))
                Dispatcher.BeginInvoke(() => { AbrirTutorial(); _passo = Math.Clamp(ps, 0, _passos.Length - 1); MostrarPasso(); }, DispatcherPriority.ApplicationIdle);
        }

        var demo = argumentos
            .FirstOrDefault(a => a.StartsWith("--demo", StringComparison.OrdinalIgnoreCase));
        if (demo is not null)
        {
            Dispatcher.BeginInvoke(async () =>
            {
                _modoDemo = true;
                await Task.Delay(1500);
                _fila.Clear();
                _fila.Add(new ItemFila(0, "Daft Punk - Get Lucky (Official Audio) ft. Pharrell Williams", "6:09", "youtube"));
                _fila.Add(new ItemFila(1, "Blinding Lights", "3:20", "spotify"));
                _fila.Add(new ItemFila(2, "Bohemian Rhapsody (Remastered 2011)", "5:55", "music"));
                _fila.Add(new ItemFila(3, "Lofi Hip Hop Radio", "--:--", "soundcloud"));
                PainelFilaVazia.Visibility = Visibility.Collapsed;
                BtnLimparFila.IsEnabled = true;
                TxtDicaArrastar.Visibility = Visibility.Visible;

                if (demo.Equals("--demo-completo", StringComparison.OrdinalIgnoreCase))
                    MontarDemoCompleta();

                if (demo.Equals("--demo-erro", StringComparison.OrdinalIgnoreCase))
                    Avisar(T("Não entrou na fila. Entre num canal de voz da casa antes de pedir."), TipoAviso.Erro);
                else if (demo.Equals("--demo-caixa", StringComparison.OrdinalIgnoreCase))
                    Caixa.Mostrar(this, T("Apagar tudo o que já tocou? Não dá para voltar atrás."),
                        T("Limpar histórico"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                else if (App.ModoFoto is null)
                    Avisar("Na fila: Blinding Lights");
            });
        }

        if (App.ModoFoto is { } arquivo)
        {
            Dispatcher.BeginInvoke(async () =>
            {
                // Tempo para a fila de mentira entrar e o layout assentar.
                await Task.Delay(2200);
                await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);

                var largura = (int)Math.Ceiling(Raiz.ActualWidth);
                var altura = (int)Math.Ceiling(Raiz.ActualHeight);

                var quadro = new RenderTargetBitmap(largura, altura, 96, 96, PixelFormats.Pbgra32);

                // Fundo da janela por baixo: a raiz é transparente nas bordas.
                var fundo = new DrawingVisual();
                using (var dc = fundo.RenderOpen())
                    dc.DrawRectangle((System.Windows.Media.Brush)FindResource("PincelFundo"), null, new Rect(0, 0, largura, altura));
                quadro.Render(fundo);
                quadro.Render(Raiz);

                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(quadro));
                using (var saida = System.IO.File.Create(arquivo)) png.Save(saida);

                _saindoDeVerdade = true;
                Application.Current.Shutdown();
            });
        }
#endif

        if (!Environment.GetCommandLineArgs().Any(a => a.Equals("--medir-moldura", StringComparison.OrdinalIgnoreCase)))
            return;

        WindowState = WindowState.Maximized;

        Dispatcher.BeginInvoke(() =>
        {
            if (MolduraPropria.Medir(this) is not { } m) return;

            AnotarNoLog($"Moldura: janela {m.Janela}, área útil {m.AreaUtil}, sobra {m.Sobra.Left},{m.Sobra.Top},{m.Sobra.Right},{m.Sobra.Bottom}, margem da raiz {Raiz.Margin}");
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

#if DEBUG
    /// <summary>
    /// --demo-completo: o Alfredo "ligado", tocando, com fila, busca e
    /// histórico de mentira, para as fotos do README. Só peças em domínio
    /// público, sem capa de vídeo de ninguém.
    /// </summary>
    private void MontarDemoCompleta()
    {
        var fila = new List<Faixa>
        {
            new() { Titulo = "Vivaldi — The Four Seasons: Spring", Duracao = 612, Fonte = "youtube", PedidoPor = "Ana" },
            new() { Titulo = "Beethoven — Symphony No. 5 in C minor", Duracao = 1854, Fonte = "music", PedidoPor = "Leo" },
            new() { Titulo = "Bach — Cello Suite No. 1: Prelude", Duracao = 158, Fonte = "spotify", PedidoPor = "Bia" },
            new() { Titulo = "Satie — Gymnopédie No. 1", Duracao = 205, Fonte = "soundcloud", PedidoPor = "Ana" },
        };

        PintarLigado(new StatusBot
        {
            Online = true,
            Bot = new InfoBot { Nome = "Alfredo" },
            Servidor = new InfoServidor { Nome = EhIngles ? "Alfredo's House" : "Casa do Alfredo", Membros = 12 },
            Acesso = "todos",
            Ping = 42,
            UptimeMs = 3 * 3600_000 + 17 * 60_000,
            CanalVoz = EhIngles ? "Music room" : "Sala de música",
            Tocando = true,
            Atual = new Faixa { Titulo = "Clair de Lune", Duracao = 302, Decorrido = 118, Fonte = "youtube", PedidoPor = "Ana" },
            Fila = fila,
            TotalNaFila = fila.Count,
            Historico = 5,
        });

        _botOnline = true;
        AtualizarBotaoLigar();
        foreach (var linha in new[]
        {
            T("Teclas de mídia agora mandam no Alfredo."),
            T("Busca “{0}”: {1} resultado(s).", "clair de lune", 5),
            T("Tecla de mídia: {0}", T("Tocando")),
        })
            AnotarNoLog(linha);

        _resultados.Clear();
        foreach (var (titulo, canal, duracao) in new[]
        {
            ("Clair de Lune", "Claude Debussy", "5:02"),
            ("Clair de Lune (Piano)", "Classical Piano", "4:48"),
            ("Suite bergamasque: III. Clair de lune", "Claude Debussy", "5:15"),
            ("Clair de Lune — Orchestral", "Symphony Orchestra", "5:40"),
            ("Arabesque No. 1", "Claude Debussy", "4:21"),
        })
            _resultados.Add(new ItemResultado(titulo, canal, duracao, ""));
        PainelBuscaVazia.Visibility = Visibility.Collapsed;
        TxtBusca.Text = "clair de lune";

        _historico.Clear();
        foreach (var (titulo, detalhe, duracao) in new[]
        {
            ("Mozart — Eine kleine Nachtmusik", "Ana  •  " + T("há {0} min", 12), "5:48"),
            ("Chopin — Nocturne Op. 9 No. 2", "Leo  •  " + T("há {0} min", 25), "4:33"),
            ("Tchaikovsky — Swan Lake Suite", "Bia  •  " + T("há {0} h", 1), "3:21"),
            ("Grieg — In the Hall of the Mountain King", "Ana  •  " + T("há {0} h", 2), "2:36"),
            ("Pachelbel — Canon in D", "Leo  •  " + T("há {0} h", 3), "5:12"),
        })
            _historico.Add(new ItemHistorico(titulo, detalhe, duracao, ""));
        PainelHistoricoVazio.Visibility = Visibility.Collapsed;
    }
#endif
}
