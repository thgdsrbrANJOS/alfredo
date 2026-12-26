using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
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

    protected override void OnStartup(StartupEventArgs e)
    {
        // Antes de qualquer janela: todo texto passa pelo T() do idioma.
        Idioma.Registrar(Servicos.Ingles.Frases);
        var idiomaPedido = e.Args.FirstOrDefault(a => a.StartsWith("--idioma="))?[9..];
        Idioma.Inicializar(idiomaPedido ?? ProcessoBot.IdiomaEscolhido);

#if DEBUG
        ModoFoto = e.Args.FirstOrDefault(a => a.StartsWith("--foto="))?[7..];

        if (ModoFoto is not null)
        {
            base.OnStartup(e);
            AplicarTema(LerTemaSalvo(), salvar: false);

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

        var janela = new MainWindow();
        MainWindow = janela;
        janela.Show();
    }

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
