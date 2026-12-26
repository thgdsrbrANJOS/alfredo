using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using AlfredoPainel.Interop;
using AlfredoPainel.Servicos;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;

namespace AlfredoPainel;

public enum Tema { Sistema, Claro, Escuro }

public partial class App : Application
{
    private static Mutex? _instanciaUnica;

    /// <summary>
    /// Só quem criou o mutex pode liberá-lo. A segunda cópia abre o mesmo
    /// nome mas não é dona dele; chamar ReleaseMutex ali levanta exceção e
    /// transforma uma saída limpa numa morte feia.
    /// </summary>
    private static bool _souODono;

    public static Tema TemaAtual { get; private set; } = Tema.Sistema;

    /// <summary>Dispara quando o tema efetivo muda, para as janelas se ajustarem.</summary>
    public static event Action<bool>? TemaMudou;

    public static bool EstaEscuro =>
        TemaAtual switch
        {
            Tema.Claro => false,
            Tema.Escuro => true,
            _ => JanelaModerna.SistemaEstaEscuro(),
        };

    /// <summary>
    /// Só no Debug, com --foto=arquivo.png: o painel se desenha numa imagem
    /// longe da tela e fecha. Não aparece, não pega o foco, não liga o bot e
    /// não chama o painel que estiver aberto — serve para conferir telas sem
    /// atrapalhar quem está usando o computador.
    /// </summary>
    public static string? ModoFoto { get; private set; }

    /// <summary>
    /// Só no Debug: --testar-abertura=arquivo.png roda a abertura e o
    /// pré-carregamento inteiros fora da tela, mede e fotografa, sem ligar o
    /// bot nem pôr ícone na bandeja.
    /// </summary>
    public static string? TesteAbertura { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Antes de qualquer janela: todo texto passa pelo T() do idioma.
        Idioma.Registrar(Servicos.Ingles.Frases);
        var idiomaPedido = e.Args.FirstOrDefault(a => a.StartsWith("--idioma="))?[9..];
        Idioma.Inicializar(idiomaPedido ?? ProcessoBot.IdiomaEscolhido);

#if DEBUG
        ModoFoto = e.Args.FirstOrDefault(a => a.StartsWith("--foto="))?[7..];
        TesteAbertura = e.Args.FirstOrDefault(a => a.StartsWith("--testar-abertura="))?[18..];

        if (TesteAbertura is not null)
        {
            base.OnStartup(e);
            AplicarTema(LerTemaSalvo(), salvar: false);
            _ = TestarAberturaAsync(TesteAbertura);
            return;
        }

        if (ModoFoto is not null)
        {
            base.OnStartup(e);
            AplicarTema(LerTemaSalvo(), salvar: false);

            if (e.Args.Contains("--abertura"))
            {
                if (e.Args.Contains("--tema=claro")) AplicarTema(Tema.Claro, salvar: false);
                if (e.Args.Contains("--tema=escuro")) AplicarTema(Tema.Escuro, salvar: false);
                _ = FotografarAberturaAsync(ModoFoto);
                return;
            }

            var foto = new MainWindow
            {
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                WindowState = WindowState.Normal,
                Left = -30000,
                Top = -30000,
                Width = 1040,
                Height = 820,
            };

            var tamanho = e.Args.FirstOrDefault(a => a.StartsWith("--tamanho="))?[10..].Split('x');
            if (tamanho is [var l, var a] && double.TryParse(l, out var largura) && double.TryParse(a, out var altura))
            {
                foto.Width = largura;
                foto.Height = altura;
            }

            MainWindow = foto;
            foto.Show();
            return;
        }
#endif

        // Dois painéis abertos brigariam pelo mesmo bot e pelo mesmo ícone de
        // bandeja. O segundo avisa e sai.
        _instanciaUnica = new Mutex(true, @"Local\AlfredoPainel.InstanciaUnica", out var souOPrimeiro);
        // Reaberto pelo próprio painel (troca de idioma): o antigo ainda está
        // saindo. Espera ele largar o mutex em vez de chamá-lo para a frente.
        if (!souOPrimeiro && e.Args.Contains("--reabrir"))
        {
            try { souOPrimeiro = _instanciaUnica.WaitOne(TimeSpan.FromSeconds(20)); }
            catch (AbandonedMutexException) { souOPrimeiro = true; }
        }

        _souODono = souOPrimeiro;

        if (!souOPrimeiro)
        {
            // Já tem um painel de pé. Em vez de avisar e sumir — que é o que
            // ele fazia antes, e que deixava a pessoa caçando o ícone na
            // bandeja — pedimos ao primeiro que apareça, e saímos calados.
            //
            // O AllowSetForegroundWindow é a parte que não dá para pular: o
            // Windows só deixa quem está na frente entregar a frente a
            // outro. Quem está na frente, neste instante, somos nós — o
            // clique que nos abriu foi o último. Sem esta linha a janela do
            // outro processo só piscaria na barra de tarefas.
            try
            {
                using var chamar = EventWaitHandle.OpenExisting(SinalDeMostrar);

                AllowSetForegroundWindow(QUALQUER_PROCESSO);
                chamar.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // O outro painel está morrendo neste instante e já largou o
                // sinal. Avisar seria pior do que não fazer nada.
            }

            Shutdown();
            return;
        }

        AbrirOuvidoDaSegundaCopia();

        // A roda do mouse rola a página, nunca a caixinha sob o cursor.
        RodaDoMouse.SempreRolarAPagina();

        base.OnStartup(e);

        AplicarTema(LerTemaSalvo(), salvar: false);

        // Aberto junto com o Windows (atalho minimizado): sobe calado, como
        // sempre. A tela de abertura ali só atrapalharia — e roubaria do
        // painel o "minimizado" que o Windows entrega à primeira janela.
        if (AbertoMinimizado())
        {
            var calado = new MainWindow();
            MainWindow = calado;
            calado.Show();
            return;
        }

        _ = AbrirComPreCarregamentoAsync();
    }

    /// <summary>
    /// Tela de abertura na frente, painel se montando por trás. A abertura
    /// fica pelo menos um instante, para não piscar numa máquina rápida.
    /// </summary>
    private async Task AbrirComPreCarregamentoAsync()
    {
        var relogio = Stopwatch.StartNew();

        var abertura = new TelaAbertura();
        abertura.Show();
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);

        abertura.Passo(T("Preparando a interface…"), 0.12);
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);

        var janela = new MainWindow();
        MainWindow = janela;

        try
        {
            await janela.PreCarregarAsync(abertura.Passo);
        }
        catch
        {
            // Pré-carregar é luxo: se algo falhar, o painel abre do jeito antigo.
        }

        var falta = TimeSpan.FromMilliseconds(1400) - relogio.Elapsed;
        if (falta > TimeSpan.Zero) await Task.Delay(falta);

        // A abertura fica por cima enquanto o painel aparece e some por último.
        abertura.Topmost = true;
        janela.Show();
        janela.Activate();
        await abertura.SumirAsync();
    }

    // Os textos ficam como ponteiros crus: são do Windows. Declarados como
    // string, o .NET tentava liberá-los na volta e corrompia a memória — o
    // painel 2.3.2 morria ao abrir por causa disso.
    [StructLayout(LayoutKind.Sequential)]
    private struct InfoDeInicio
    {
        public int cb;
        public IntPtr lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [DllImport("kernel32.dll", EntryPoint = "GetStartupInfoW")]
    private static extern void GetStartupInfo(out InfoDeInicio info);

    /// <summary>O atalho que abriu o painel pediu janela minimizada?</summary>
    private static bool AbertoMinimizado()
    {
        try
        {
            GetStartupInfo(out var info);

            const int USA_SHOWWINDOW = 0x1;
            // SW_SHOWMINIMIZED, SW_MINIMIZE, SW_SHOWMINNOACTIVE
            return (info.dwFlags & USA_SHOWWINDOW) != 0 && info.wShowWindow is 2 or 6 or 7;
        }
        catch
        {
            return false;
        }
    }

#if DEBUG
    /// <summary>--foto=... --abertura: a tela de abertura parada num passo, em PNG.</summary>
    private async Task FotografarAberturaAsync(string arquivo)
    {
        var abertura = new TelaAbertura
        {
            ShowActivated = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -30000,
            Top = -30000,
        };
        abertura.Show();
        abertura.Passo(T("Abrindo o navegador de música…"), 0.55);
        await Task.Delay(1200);

        var raiz = (FrameworkElement)abertura.Content;
        var largura = (int)abertura.ActualWidth;
        var altura = (int)abertura.ActualHeight;
        var quadro = new System.Windows.Media.Imaging.RenderTargetBitmap(
            largura, altura, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);

        // Um fundo de área de trabalho por baixo, para a sombra aparecer.
        var fundo = new System.Windows.Media.DrawingVisual();
        using (var dc = fundo.RenderOpen())
            dc.DrawRectangle(new System.Windows.Media.LinearGradientBrush(
                System.Windows.Media.Color.FromRgb(0x3a, 0x4a, 0x6b),
                System.Windows.Media.Color.FromRgb(0x1b, 0x22, 0x33), 45), null,
                new Rect(0, 0, largura, altura));
        quadro.Render(fundo);
        quadro.Render(raiz);

        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(quadro));
        using (var saida = System.IO.File.Create(arquivo)) png.Save(saida);

        Shutdown();
    }
#endif

#if DEBUG
    private async Task TestarAberturaAsync(string arquivo)
    {
        var log = new System.Text.StringBuilder();
        var relogio = Stopwatch.StartNew();
        log.AppendLine($"aberto minimizado: {AbertoMinimizado()}");

        var abertura = new TelaAbertura
        {
            ShowActivated = false, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -30000, Top = -30000,
        };
        abertura.Show();
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
        log.AppendLine($"abertura visivel: {relogio.ElapsedMilliseconds} ms");

        var janela = new MainWindow();
        MainWindow = janela;
        log.AppendLine($"janela construida: {relogio.ElapsedMilliseconds} ms");

        await janela.PreCarregarAsync((texto, f) => log.AppendLine($"  passo {f:0.00} '{texto}' em {relogio.ElapsedMilliseconds} ms"));
        log.AppendLine($"pre-carregamento: {relogio.ElapsedMilliseconds} ms; navegador pronto: {janela.NavegadorPronto}");

        // Mostra longe de vista e mede trocas de página já pré-carregadas.
        janela.ShowActivated = false;
        janela.Left = -30000; janela.Top = -30000;
        janela.WindowState = WindowState.Normal;
        janela.Show();
        foreach (var pagina in new[] { 3, 4, 1, 0 })
        {
            var t = Stopwatch.StartNew();
            janela.Abas.SelectedIndex = pagina;
            await Dispatcher.InvokeAsync(janela.UpdateLayout, DispatcherPriority.ContextIdle);
            log.AppendLine($"troca para pagina {pagina}: {t.ElapsedMilliseconds} ms");
        }

        await abertura.SumirAsync();
        await Task.Delay(400);

        var raiz = (FrameworkElement)janela.Content;
        var quadro = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)raiz.ActualWidth, (int)raiz.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        quadro.Render(raiz);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(quadro));
        using (var saida = System.IO.File.Create(arquivo)) png.Save(saida);

        System.IO.File.WriteAllText(arquivo + ".txt", log.ToString());
        janela.SairDeVerdade();
    }
#endif

    private static Tema LerTemaSalvo() =>
        ProcessoBot.TemaSalvo switch
        {
            "claro" => Tema.Claro,
            "escuro" => Tema.Escuro,
            _ => Tema.Sistema,
        };

    public static void AplicarTema(Tema tema, bool salvar = true)
    {
        TemaAtual = tema;

        if (salvar)
        {
            ProcessoBot.TemaSalvo = tema switch
            {
                Tema.Claro => "claro",
                Tema.Escuro => "escuro",
                _ => "sistema",
            };
        }

        var escuro = EstaEscuro;
        var caminho = escuro ? "Temas/Escuro.xaml" : "Temas/Claro.xaml";

        var novo = new ResourceDictionary
        {
            Source = new Uri(caminho, UriKind.Relative),
        };

        // Posição 0 é sempre o dicionário de cores (ver App.xaml).
        Current.Resources.MergedDictionaries[0] = novo;

        TemaMudou?.Invoke(escuro);
    }

    // ============================== a segunda cópia que vira um "apareça"

    private const string SinalDeMostrar = @"Local\AlfredoPainel.Mostrar";

    /// <summary>ASFW_ANY: qualquer processo pode tomar a frente de nós.</summary>
    private const int QUALQUER_PROCESSO = -1;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(int processo);

    private EventWaitHandle? _ouvido;
    private RegisteredWaitHandle? _espera;

    private void AbrirOuvidoDaSegundaCopia()
    {
        _ouvido = new EventWaitHandle(false, EventResetMode.AutoReset, SinalDeMostrar);

        // Espera sem thread parada: o pool só acorda alguém quando o sinal
        // toca. executeOnlyOnce: false para atender da segunda vez em diante.
        _espera = ThreadPool.RegisterWaitForSingleObject(
            _ouvido,
            (_, _) => Dispatcher.BeginInvoke(() => (MainWindow as MainWindow)?.MostrarJanela()),
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _espera?.Unregister(_ouvido);
        _ouvido?.Dispose();

        if (_souODono) _instanciaUnica?.ReleaseMutex();
        _instanciaUnica?.Dispose();
        base.OnExit(e);
    }
}
