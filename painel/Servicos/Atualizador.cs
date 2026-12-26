using System.Diagnostics;
using System.IO;
using System.Net.Http;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Atualizações automáticas a partir da página de versões do GitHub.
///
/// O caminho é o mesmo do Veenna Core: lê o <c>latest.json</c> assinado,
/// compara a versão, baixa o instalador, confere tamanho e SHA-256 contra o
/// manifesto e só então abre o instalador no modo <c>/atualizar</c> — que
/// pula as telas, reaproveita a pasta e as escolhas da instalação anterior
/// e reabre o painel no fim.
/// </summary>
public static class Atualizador
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(10),
        DefaultRequestHeaders = { { "User-Agent", "AlfredoPainel" } },
    };

    public static Version VersaoAtual
    {
        get
        {
            var v = typeof(Atualizador).Assembly.GetName().Version ?? new Version(0, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    /// <summary>
    /// O manifesto de uma versão mais nova, ou null se não houver. Lança
    /// exceção quando não deu para saber (sem internet, sem release ainda,
    /// assinatura que não confere) — quem chama decide se avisa.
    /// </summary>
    public static async Task<ManifestoDeVersao?> ProcurarAsync(CancellationToken parar = default)
    {
        if (ChavePublica.Criar() is null)
            throw new InvalidOperationException(T("Esta cópia do painel foi compilada sem a chave de publicação."));

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(parar);
        cts.CancelAfter(TimeSpan.FromSeconds(15));

        using var resposta = await Http.GetAsync(Links.Manifesto, cts.Token);

        if (resposta.StatusCode == System.Net.HttpStatusCode.NotFound)
            throw new InvalidOperationException(T("Ainda não há versão publicada na página do Alfredo."));

        resposta.EnsureSuccessStatusCode();

        var json = await resposta.Content.ReadAsStringAsync(cts.Token);

        var manifesto = ManifestoDeVersao.Conferir(json)
            ?? throw new InvalidOperationException(
                T("O aviso de versão nova não tem uma assinatura válida e foi ignorado."));

        return manifesto.VersaoLida > VersaoAtual ? manifesto : null;
    }

    /// <summary>Baixa o instalador e confere com o manifesto assinado.</summary>
    public static async Task<string> BaixarAsync(
        ManifestoDeVersao m, IProgress<double>? progresso, CancellationToken parar = default)
    {
        if (!m.Url.StartsWith(Links.PrefixoDeDownload, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(T("Endereço de download inesperado; a atualização foi recusada."));

        var pasta = Path.Combine(Path.GetTempPath(), "Alfredo-Atualizacao");
        Directory.CreateDirectory(pasta);

        var arquivo = Path.Combine(pasta, $"Instalar Alfredo {m.Versao}.exe");

        using (var resposta = await Http.GetAsync(m.Url, HttpCompletionOption.ResponseHeadersRead, parar))
        {
            resposta.EnsureSuccessStatusCode();

            var total = resposta.Content.Headers.ContentLength ?? m.Tamanho;

            await using var entrada = await resposta.Content.ReadAsStreamAsync(parar);
            await using var saida = new FileStream(arquivo, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

            var buffer = new byte[81920];
            long lidos = 0;
            int n;

            while ((n = await entrada.ReadAsync(buffer, parar)) > 0)
            {
                await saida.WriteAsync(buffer.AsMemory(0, n), parar);
                lidos += n;
                if (total > 0) progresso?.Report((double)lidos / total);
            }
        }

        // O SHA-256 de 130 MB leva meio segundo: fora da thread da tela.
        var hash = await Task.Run(() => ManifestoDeVersao.Hash(arquivo), parar);

        if (new FileInfo(arquivo).Length != m.Tamanho ||
            !hash.Equals(m.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(arquivo);
            throw new InvalidOperationException(
                T("O arquivo baixado não confere com a assinatura da versão e foi apagado."));
        }

        return arquivo;
    }

    /// <summary>
    /// Abre o instalador no modo de atualização. O Windows pede permissão de
    /// administrador (Arquivos de Programas). False se a pessoa recusou.
    /// </summary>
    public static bool AbrirInstalador(string instalador)
    {
        try
        {
            Process.Start(new ProcessStartInfo(instalador, "/atualizar") { UseShellExecute = true, Verb = "runas" });
            return true;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
