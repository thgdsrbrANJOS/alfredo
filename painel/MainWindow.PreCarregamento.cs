using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace AlfredoPainel;

/// <summary>
/// Pré-carregamento: enquanto a tela de abertura mostra o progresso, o
/// painel é montado fora da tela e passa por todas as páginas, o navegador
/// de música incluído. Quando ele aparece, nada mais precisa ser criado na
/// primeira visita — trocar de página é só trocar.
/// </summary>
public partial class MainWindow
{
    /// <summary>Quanto o navegador pode segurar a abertura, no máximo.</summary>
    private static readonly TimeSpan PrazoDoNavegador = TimeSpan.FromSeconds(8);

    /// <param name="passo">Texto e fração (0 a 1) para a tela de abertura.</param>
    internal async Task PreCarregarAsync(Action<string, double> passo)
    {
        // Onde a janela vai ficar de verdade (o construtor já leu o que foi
        // salvo). Até lá, ela trabalha longe de vista.
        var estado = WindowState;
        var esquerda = Left;
        var topo = Top;

        SemTransicao = true;
        ShowActivated = false;
        ShowInTaskbar = false;
        WindowState = WindowState.Normal;
        Left = -32000;
        Top = -32000;
        Show();
        await Respirar();

        passo(T("Montando as páginas…"), 0.30);
        foreach (var pagina in new[] { 3, 4, 1 })
        {
            Abas.SelectedIndex = pagina;
            await Respirar();
        }

        // Os cartões que só aparecem por clique também já nascem prontos.
        AbrirApoio();
        await Respirar();
        FecharApoio();

        passo(T("Abrindo o navegador de música…"), 0.55);
        Abas.SelectedIndex = 2;
        await Respirar();
        try
        {
            await Task.WhenAny(GarantirNavegadorAsync(), Task.Delay(PrazoDoNavegador));
        }
        catch (Exception ex)
        {
            AnotarNoLog(T("O navegador não abriu agora: {0}", ex.Message));
        }

        passo(T("Conferindo o Alfredo…"), 0.85);
        Abas.SelectedIndex = 0;
        await Respirar();
        // Bot desligado não responde: meio segundo basta, o relógio confere depois.
        try { await Task.WhenAny(AtualizarAsync(), Task.Delay(500)); } catch { }

        passo(T("Tudo pronto"), 1.0);

        // De volta ao lugar dele, já montado.
        Hide();
        ShowInTaskbar = true;
        ShowActivated = true;
        Left = esquerda;
        Top = topo;
        WindowState = estado;
        SemTransicao = false;
    }

    internal bool NavegadorPronto => _siteAtual is not null;

#if DEBUG
    internal void SairDeVerdade()
    {
        _saindoDeVerdade = true;
        System.Windows.Application.Current.Shutdown();
    }
#endif

    /// <summary>Deixa o WPF medir, desenhar e terminar o que ficou na fila.</summary>
    private Task Respirar() =>
        Dispatcher.InvokeAsync(UpdateLayout, DispatcherPriority.ContextIdle).Task;
}
