using Microsoft.Win32;

namespace AlfredoInstalador.Servicos;

/// <summary>Um programa de apoio que o Alfredo precisa para funcionar.</summary>
public sealed class Requisito
{
    public required string Nome { get; init; }
    public required string Para { get; init; }

    /// <summary>Id no winget, o gerenciador de pacotes do proprio Windows.</summary>
    public required string Pacote { get; init; }

    /// <summary>Como saber se ja esta instalado.</summary>
    public required Func<bool> Instalado { get; init; }

    public bool Presente => Instalado();
}

/// <summary>
/// Os pre-requisitos do Alfredo e como consegui-los.
///
/// Nao embutimos instalador de terceiro na nossa carga: isso envelhece em
/// semanas e nos poe a distribuir binario que nao e nosso. O winget baixa a
/// versao atual dos repositorios oficiais, e e o que a pessoa faria a mao.
/// </summary>
public static class Requisitos
{
    public static readonly Requisito Node = new()
    {
        Nome = "Node.js",
        Para = T("executa o bot"),
        Pacote = "OpenJS.NodeJS.LTS",
        Instalado = () => Processos.NoCaminho("node"),
    };

    public static readonly Requisito YtDlp = new()
    {
        Nome = "yt-dlp",
        Para = T("lê as fontes de áudio"),
        Pacote = "yt-dlp.yt-dlp",
        Instalado = () => Processos.NoCaminho("yt-dlp"),
    };

    public static readonly Requisito FFmpeg = new()
    {
        Nome = "FFmpeg",
        Para = T("converte o áudio para o Discord"),
        Pacote = "Gyan.FFmpeg",
        Instalado = () => Processos.NoCaminho("ffmpeg"),
    };

    public static readonly Requisito WebView2 = new()
    {
        Nome = "WebView2",
        Para = T("desenha o navegador embutido do painel"),
        Pacote = "Microsoft.EdgeWebView2Runtime",
        Instalado = WebView2Presente,
    };

    public static IReadOnlyList<Requisito> Todos { get; } =
        [Node, YtDlp, FFmpeg, WebView2];

    public static IReadOnlyList<Requisito> Faltando() =>
        Todos.Where(r => !r.Presente).ToList();

    /// <summary>
    /// O winget existe? No Windows 11 sim; em Windows 10 antigo, as vezes nao.
    /// </summary>
    public static bool WingetDisponivel() => Processos.NoCaminho("winget");

    public static async Task InstalarAsync(
        Requisito requisito, Action<string> log, CancellationToken parar)
    {
        log(T("Instalando {0} pelo winget…", requisito.Nome));

        var codigo = await Processos.RodarAsync(
            "winget",
            "install --exact --id " + requisito.Pacote +
            " --source winget --accept-package-agreements --accept-source-agreements --disable-interactivity --scope machine",
            log, parar);

        // 0 = instalou. -1978335189 = ja esta instalado, e nao e erro.
        // Alguns pacotes nao aceitam --scope machine; nesses, repetimos sem.
        if (codigo == -1978335216 || codigo == -1978335215)
        {
            log(T("{0}: o pacote não aceita instalação para a máquina. Tentando para este usuário…", requisito.Nome));

            codigo = await Processos.RodarAsync(
                "winget",
                "install --exact --id " + requisito.Pacote +
                " --source winget --accept-package-agreements --accept-source-agreements --disable-interactivity",
                log, parar);
        }

        if (codigo != 0 && codigo != -1978335189)
            throw new InvalidOperationException(
                T("O winget devolveu {0} ao instalar {1}.", codigo, requisito.Nome));

        log(T("{0}: pronto.", requisito.Nome));
    }

    /// <summary>
    /// O runtime do WebView2 se anuncia no registro, nao no PATH. A chave de
    /// 32 bits e a que vale: o instalador dele escreve sempre lá.
    /// </summary>
    private static bool WebView2Presente()
    {
        const string Cliente = "{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";

        string[] lugares =
        [
            @"SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\" + Cliente,
            @"SOFTWARE\Microsoft\EdgeUpdate\Clients\" + Cliente,
        ];

        foreach (var raiz in new[] { Registry.LocalMachine, Registry.CurrentUser })
        {
            foreach (var lugar in lugares)
            {
                using var chave = raiz.OpenSubKey(lugar);
                var versao = chave?.GetValue("pv") as string;

                if (!string.IsNullOrWhiteSpace(versao) && versao != "0.0.0.0") return true;
            }
        }

        return false;
    }
}
