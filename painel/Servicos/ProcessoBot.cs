using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Liga e desliga o bot, e repassa o que ele escreve no console.
///
/// O token nunca vai parar em arquivo de texto: sai do cofre (DPAPI) direto
/// para uma variável de ambiente do processo filho, que morre junto com ele.
/// </summary>
public sealed class ProcessoBot : IDisposable
{
    private Process? _processo;
    private readonly object _trava = new();

    public event Action<string>? Registrou;
    public event Action<bool>? MudouEstado;

    /// <summary>
    /// O bot saiu sem ninguém pedir: token recusado, erro, queda. Leva a
    /// última linha de erro que ele escreveu, que costuma dizer o porquê.
    /// </summary>
    public event Action<string?>? CaiuSozinho;

    private bool _dispensado;
    private string? _ultimoErro;

    /// <summary>
    /// Amarra o bot (e o yt-dlp e o ffmpeg que ele abre) a este painel: se o
    /// painel morrer de qualquer jeito, o Windows encerra o bot junto, em vez
    /// de deixá-lo rodando órfão, no canal de voz, sem quem o controle.
    /// </summary>
    private readonly Interop.TrabalhoAmarrado _amarra = new();

    public bool EstaRodando
    {
        get
        {
            lock (_trava)
            {
                return _processo is { HasExited: false };
            }
        }
    }

    public string? PastaDoBot { get; private set; }

    // ------------------------------------------------------- configuração

    private static readonly string PastaConfig = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Alfredo");

    private static readonly string ArquivoConfig = Path.Combine(PastaConfig, "config.json");

    private sealed class Config
    {
        public string? CaminhoBot { get; set; }
        public string? Tema { get; set; }
        public bool FecharParaBandeja { get; set; } = true;
        public bool LigarAoAbrir { get; set; }
        public string? Prefixo { get; set; }
        public bool PrefixoLigado { get; set; }
        public string? Acesso { get; set; }
        public bool? TeclasDeMidia { get; set; }
        public bool? AvisarMusica { get; set; }
        public double[]? Janela { get; set; }
        public bool JanelaMaximizada { get; set; }
        public bool TutorialVisto { get; set; }
        public bool? AtualizarSozinho { get; set; }
        public string? Idioma { get; set; }
    }

    /// <summary>O passo a passo do token já foi visto (ou pulado) uma vez.</summary>
    public static bool TutorialVisto
    {
        get => LerConfig().TutorialVisto;
        set { var c = LerConfig(); c.TutorialVisto = value; GravarConfig(c); }
    }

    /// <summary>Procurar versão nova ao abrir. Ligado por padrão.</summary>
    public static bool AtualizarSozinho
    {
        get => LerConfig().AtualizarSozinho ?? true;
        set { var c = LerConfig(); c.AtualizarSozinho = value; GravarConfig(c); }
    }

    /// <summary>
    /// "pt", "en" ou null para seguir o Windows. Sem escolha nos Ajustes,
    /// vale a do instalador (idioma.txt ao lado do painel).
    /// </summary>
    public static string? IdiomaEscolhido
    {
        get
        {
            var escolha = LerConfig().Idioma;
            if (escolha is not null) return escolha;
            try
            {
                var arquivo = Path.Combine(AppContext.BaseDirectory, "idioma.txt");
                return File.Exists(arquivo) ? File.ReadAllText(arquivo).Trim() : null;
            }
            catch { return null; }
        }
        set { var c = LerConfig(); c.Idioma = value; GravarConfig(c); }
    }

    private static Config LerConfig()
    {
        try
        {
            if (File.Exists(ArquivoConfig))
                return JsonSerializer.Deserialize<Config>(File.ReadAllText(ArquivoConfig)) ?? new();
        }
        catch { /* configuração corrompida volta ao padrão */ }
        return new Config();
    }

    private static void GravarConfig(Config c)
    {
        Directory.CreateDirectory(PastaConfig);
        File.WriteAllText(ArquivoConfig,
            JsonSerializer.Serialize(c, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Onde e de que tamanho a janela estava ao fechar.</summary>
    /// <param name="Esquerda">Canto esquerdo, em unidades do WPF.</param>
    /// <param name="Topo">Canto de cima.</param>
    /// <param name="Largura">Largura restaurada, não a de maximizada.</param>
    /// <param name="Altura">Altura restaurada.</param>
    /// <param name="Maximizada">Estava maximizada ao fechar.</param>
    public sealed record Geometria(
        double Esquerda, double Topo, double Largura, double Altura, bool Maximizada);

    /// <summary>
    /// O tamanho e o lugar da janela, guardados entre sessões. Null quando
    /// é a primeira abertura, e aí vale o tamanho posto no XAML.
    /// </summary>
    public static Geometria? JanelaSalva
    {
        get
        {
            var c = LerConfig();

            return c.Janela is { Length: 4 } j
                ? new Geometria(j[0], j[1], j[2], j[3], c.JanelaMaximizada)
                : null;
        }
        set
        {
            var c = LerConfig();

            c.Janela = value is null
                ? null
                : [value.Esquerda, value.Topo, value.Largura, value.Altura];

            c.JanelaMaximizada = value?.Maximizada ?? false;
            GravarConfig(c);
        }
    }

    public static string? TemaSalvo
    {
        get => LerConfig().Tema;
        set { var c = LerConfig(); c.Tema = value; GravarConfig(c); }
    }

    public static bool FecharParaBandeja
    {
        get => LerConfig().FecharParaBandeja;
        set { var c = LerConfig(); c.FecharParaBandeja = value; GravarConfig(c); }
    }

    /// <summary>
    /// Avisar na bandeja quando a música troca. Só dispara com o painel
    /// fora do foco: quem está olhando para ele já viu a troca.
    /// </summary>
    public static bool AvisarMusica
    {
        get => LerConfig().AvisarMusica ?? true;
        set { var c = LerConfig(); c.AvisarMusica = value; GravarConfig(c); }
    }

    /// <summary>
    /// As teclas de mídia do teclado mandando no Alfredo. Ligado por
    /// padrão, porque é para isso que elas servem — mas reservar uma tecla
    /// no Windows é exclusivo, então enquanto o painel estiver aberto o
    /// Spotify e o navegador deixam de responder a elas.
    /// </summary>
    public static bool TeclasDeMidia
    {
        get => LerConfig().TeclasDeMidia ?? true;
        set { var c = LerConfig(); c.TeclasDeMidia = value; GravarConfig(c); }
    }

    public static bool LigarAoAbrir
    {
        get => LerConfig().LigarAoAbrir;
        set { var c = LerConfig(); c.LigarAoAbrir = value; GravarConfig(c); }
    }

    /// <summary>
    /// O prefixo dos comandos de texto no chat. O bot recebe este valor pela
    /// variável de ambiente ao ligar, e pela API local se já estiver no ar.
    /// </summary>
    public static string Prefixo
    {
        get
        {
            var p = LerConfig().Prefixo;
            return string.IsNullOrWhiteSpace(p) ? "!" : p;
        }
        set { var c = LerConfig(); c.Prefixo = value; GravarConfig(c); }
    }

    /// <summary>
    /// Os comandos de texto (<c>!play</c>) ligados ou desligados.
    ///
    /// Desligado por padrão: dois caminhos para a mesma coisa confundem, e
    /// desligado o bot nem pede permissão para ler mensagem. Ligar de volta
    /// exige religar o bot, porque os intents só se pedem no login.
    /// </summary>
    public static bool PrefixoLigado
    {
        get => LerConfig().PrefixoLigado;
        set { var c = LerConfig(); c.PrefixoLigado = value; GravarConfig(c); }
    }

    /// <summary>Quem pode pedir música: <c>todos</c>, <c>cargo</c> ou <c>dono</c>.</summary>
    public static string Acesso
    {
        get
        {
            var a = LerConfig().Acesso;
            return a is "todos" or "cargo" or "dono" ? a : "todos";
        }
        set { var c = LerConfig(); c.Acesso = value; GravarConfig(c); }
    }

    public static string? CaminhoSalvo
    {
        get => LerConfig().CaminhoBot;
        set { var c = LerConfig(); c.CaminhoBot = value; GravarConfig(c); }
    }

    // ------------------------------------------------------ onde está o bot

    /// <summary>
    /// Procura a pasta do bot: primeiro a salva na configuração, depois subindo
    /// a partir do executável. Devolve null se não achar.
    /// </summary>
    public static string? AcharPastaDoBot()
    {
        var salvo = CaminhoSalvo;
        if (!string.IsNullOrWhiteSpace(salvo) && EhPastaDoBot(salvo)) return salvo;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);

        for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
        {
            if (EhPastaDoBot(dir.FullName)) return dir.FullName;

            // Nomes que a pasta do bot já teve, em ordem de preferência.
            foreach (var nome in new[] { "bot", "alfredo-bot" })
            {
                var irmao = Path.Combine(dir.FullName, nome);
                if (EhPastaDoBot(irmao)) return irmao;
            }
        }

        return null;
    }

    public static bool EhPastaDoBot(string? caminho) =>
        !string.IsNullOrWhiteSpace(caminho) && File.Exists(Path.Combine(caminho, "index.js"));

    private static string AcharNode()
    {
        // O PATH resolve na maioria das vezes; o caminho fixo cobre o caso de
        // o app ter sido aberto antes de o PATH do sistema atualizar.
        var padrao = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "nodejs", "node.exe");

        return File.Exists(padrao) ? padrao : "node";
    }

    // --------------------------------------------------------- ligar/desligar

    public void Ligar(string token)
    {
        lock (_trava)
        {
            if (_processo is { HasExited: false }) return;

            var pasta = AcharPastaDoBot()
                ?? throw new DirectoryNotFoundException(
                    T("Não encontrei a pasta do bot (a que tem o index.js). Aponte-a nas configurações do painel."));

            PastaDoBot = pasta;

            var inicio = new ProcessStartInfo
            {
                FileName = AcharNode(),
                WorkingDirectory = pasta,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
            };

            inicio.ArgumentList.Add("index.js");

            // Daqui o token não sai: vive só na memória do processo filho.
            inicio.Environment["TOKEN"] = token;

            inicio.Environment["PREFIXO"] = Prefixo;
            inicio.Environment["PREFIXO_LIGADO"] = PrefixoLigado ? "1" : "0";
            inicio.Environment["ACESSO"] = Acesso;
            inicio.Environment["IDIOMA"] = Servicos.Idioma.Atual;

            _processo = new Process { StartInfo = inicio, EnableRaisingEvents = true };

            _processo.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null) Registrou?.Invoke(e.Data);
            };
            _processo.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is null) return;
                if (!string.IsNullOrWhiteSpace(e.Data)) _ultimoErro = e.Data.Trim();
                Registrou?.Invoke(e.Data);
            };

            _dispensado = false;
            _ultimoErro = null;

            var este = _processo;
            _processo.Exited += (_, _) =>
            {
                Registrou?.Invoke(T("— O Alfredo saiu de serviço. —"));
                MudouEstado?.Invoke(false);

                int codigo;
                try { codigo = este.ExitCode; } catch { codigo = -1; }

                // Pedido (Dispensar, sair do painel) ou saída limpa: nada a avisar.
                if (!_dispensado && codigo != 0) CaiuSozinho?.Invoke(_ultimoErro);
            };

            _processo.Start();
            _amarra.Amarrar(_processo);
            _processo.BeginOutputReadLine();
            _processo.BeginErrorReadLine();

            Registrou?.Invoke(T("Chamando o Alfredo em {0}", pasta));
            MudouEstado?.Invoke(true);
        }
    }

    /// <summary>
    /// Pede educadamente pelo servidor local (o bot sai do canal de voz e
    /// recolhe os painéis). Se não obedecer em 4 segundos, encerra à força.
    /// </summary>
    public async Task DesligarAsync()
    {
        Process? proc;
        lock (_trava) { proc = _processo; }
        if (proc is null || proc.HasExited) return;

        _dispensado = true;
        Registrou?.Invoke(T("Dispensando o Alfredo..."));

        try
        {
            using var cliente = new ClienteStatus();
            await cliente.EnviarAsync("desligar");
        }
        catch { /* se o servidor local não responder, vai à força abaixo */ }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            await proc.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            Registrou?.Invoke(T("Não respondeu a tempo; encerrando à força."));
            try { proc.Kill(entireProcessTree: true); } catch { }
        }

        lock (_trava) { _processo = null; }
        MudouEstado?.Invoke(false);
    }

    public void Dispose()
    {
        try
        {
            lock (_trava)
            {
                _dispensado = true;
                if (_processo is { HasExited: false })
                    _processo.Kill(entireProcessTree: true);
                _processo?.Dispose();
                _processo = null;
            }
        }
        catch { }
    }
}
