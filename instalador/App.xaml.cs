using System.IO;
using System.Windows;
using AlfredoInstalador.Servicos;
using AlfredoPainel.Interop;
using Application = System.Windows.Application;

namespace AlfredoInstalador;

public enum Tema { Sistema, Claro, Escuro }

public partial class App : Application
{
    public static Tema TemaAtual { get; private set; } = Tema.Sistema;

    public static event Action<bool>? TemaMudou;

    public static bool EstaEscuro => TemaAtual switch
    {
        Tema.Claro => false,
        Tema.Escuro => true,
        _ => JanelaModerna.SistemaEstaEscuro(),
    };

    /// <summary>
    /// Instalando ou desinstalando?
    ///
    /// Decide a linha de comando; e, na falta dela, a propria carga. O
    /// desinstalador e este mesmo programa compilado sem nada dentro: sem
    /// carga nao existe o que instalar, entao ele so sabe desfazer.
    /// </summary>
    public static bool Desinstalando { get; private set; }

    public static bool Silencioso { get; private set; }

    /// <summary>
    /// Chamado pelo painel, com /atualizar: sem telas de boas-vindas, termos
    /// e opções. Instala por cima na mesma pasta, mantém os atalhos que a
    /// pessoa já tinha e reabre o painel no fim.
    /// </summary>
    public static bool Atualizando { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        foreach (var arg in e.Args)
        {
            var limpo = arg.TrimStart('-', '/').ToLowerInvariant();

            if (limpo is "desinstalar" or "uninstall" or "u") Desinstalando = true;
            if (limpo is "silencioso" or "silent" or "s") Silencioso = true;
            if (limpo is "instalar" or "install" or "i") Desinstalando = false;
            if (limpo is "atualizar" or "update")
            {
                Atualizando = true;
                Desinstalando = false;
            }
        }

        // Sem argumento, quem decide e o nome do arquivo: a copia que mora
        // na pasta instalada se chama "Desinstalar Alfredo.exe". E, se nao
        // houver carga dentro, nao existe o que instalar de todo jeito.
        if (e.Args.Length == 0)
        {
            var eu = Path.GetFileName(Environment.ProcessPath ?? "");

            if (eu.StartsWith("Desinstalar", StringComparison.OrdinalIgnoreCase) ||
                !Carga.Existe)
            {
                Desinstalando = true;
            }
        }

        AlfredoPainel.Servicos.Idioma.Registrar(InglesDoInstalador.Frases);
        AlfredoPainel.Servicos.Idioma.Inicializar(IdiomaInicial(e.Args));

        // Mesma regra do painel: a roda rola a página, não a caixa de texto
        // dos termos embaixo do cursor.
        RodaDoMouse.SempreRolarAPagina();

        AplicarTema(Tema.Sistema);

        var janela = new JanelaInstalador();
        MainWindow = janela;

#if DEBUG
        // Só no Debug, com --foto=arquivo.png: desenha a janela longe da tela,
        // grava a imagem e sai. --pagina=N escolhe a tela (0 a 2).
        var foto = e.Args.FirstOrDefault(a => a.StartsWith("--foto="))?[7..];
        if (foto is not null)
        {
            var pagina = e.Args.FirstOrDefault(a => a.StartsWith("--pagina="))?[9..];
            janela.ShowActivated = false;
            janela.ShowInTaskbar = false;
            janela.WindowStartupLocation = WindowStartupLocation.Manual;
            janela.Left = janela.Top = -30000;
            janela.Show();
            janela.Fotografar(foto, int.TryParse(pagina, out var n) ? n : 0);
            return;
        }
#endif

        janela.Show();
    }

    /// <summary>
    /// "pt" ou "en" quando a pessoa trocou o idioma no botão do instalador;
    /// null se ficou no do Windows. Vai para o idioma.txt da instalação.
    /// </summary>
    public static string? IdiomaEscolhido { get; set; }

    /// <summary>
    /// --idioma=en na linha de comando; senão o que o painel instalado usa
    /// (Ajustes, ou o idioma.txt ao lado deste exe, no caso do
    /// desinstalador); senão o do Windows.
    /// </summary>
    private static string? IdiomaInicial(string[] args)
    {
        var pedido = args.FirstOrDefault(a => a.StartsWith("--idioma="))?[9..];
        if (pedido is not null) return pedido;

        try
        {
            var config = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Alfredo", "config.json");

            if (File.Exists(config))
            {
                using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(config));
                if (json.RootElement.TryGetProperty("Idioma", out var i) && i.GetString() is { } salvo)
                    return salvo;
            }

            var arquivo = Path.Combine(AppContext.BaseDirectory, "idioma.txt");
            if (File.Exists(arquivo)) return File.ReadAllText(arquivo).Trim();
        }
        catch
        {
            // sem preferência legível: vale o Windows
        }

        return null;
    }

    public static void AplicarTema(Tema tema)
    {
        TemaAtual = tema;

        var escuro = EstaEscuro;

        Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri(escuro ? "Temas/Escuro.xaml" : "Temas/Claro.xaml", UriKind.Relative),
        };

        TemaMudou?.Invoke(escuro);
    }

    /// <summary>Sistema → Claro → Escuro → Sistema.</summary>
    public static Tema Proximo() => TemaAtual switch
    {
        Tema.Sistema => Tema.Claro,
        Tema.Claro => Tema.Escuro,
        _ => Tema.Sistema,
    };
}
