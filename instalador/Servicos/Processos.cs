using System.Diagnostics;
using System.Text;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// Roda um programa e devolve as linhas dele enquanto elas saem.
///
/// Instalar e, no fundo, chamar winget e npm e contar para a pessoa o que
/// eles responderam. Esconder isso atras de uma barra sem texto e o que faz
/// instalador parecer travado.
/// </summary>
public static class Processos
{
    /// <summary>Roda e devolve o codigo de saida. Cada linha vai para <paramref name="linha"/>.</summary>
    public static async Task<int> RodarAsync(
        string programa,
        string argumentos,
        Action<string> linha,
        CancellationToken parar,
        string? pastaDeTrabalho = null)
    {
        var inicio = new ProcessStartInfo(programa, argumentos)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        if (pastaDeTrabalho is not null) inicio.WorkingDirectory = pastaDeTrabalho;

        // O npm e o winget leem variaveis de cor e desenham barrinhas com
        // escape ANSI, que viram lixo no nosso console. Pedimos texto puro.
        inicio.Environment["NO_COLOR"] = "1";
        inicio.Environment["FORCE_COLOR"] = "0";
        inicio.Environment["TERM"] = "dumb";

        using var p = new Process { StartInfo = inicio };

        void Despejar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            linha(Limpar(texto));
        }

        p.OutputDataReceived += (_, e) => Despejar(e.Data);
        p.ErrorDataReceived += (_, e) => Despejar(e.Data);

        if (!p.Start())
            throw new InvalidOperationException(T("Não consegui iniciar {0}.", programa));

        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        try
        {
            await p.WaitForExitAsync(parar);
        }
        catch (OperationCanceledException)
        {
            try { if (!p.HasExited) p.Kill(entireProcessTree: true); } catch { }
            throw;
        }

        return p.ExitCode;
    }

    /// <summary>Tira escapes ANSI e o retorno de carro das barras de progresso.</summary>
    private static string Limpar(string texto)
    {
        var pronto = new StringBuilder(texto.Length);

        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];

            if (c == '\u001b')
            {
                // Pula ESC [ ... <letra>, a sequencia de cor e de cursor.
                while (i < texto.Length && !char.IsLetter(texto[i])) i++;
                continue;
            }

            if (c == '\r') continue;
            if (char.IsControl(c) && c != '\t') continue;

            pronto.Append(c);
        }

        return pronto.ToString().TrimEnd();
    }

    /// <summary>O programa existe no PATH? Pergunta ao proprio Windows.</summary>
    public static bool NoCaminho(string programa)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("where.exe", programa)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });

            if (p is null) return false;

            // Sem resposta em 5 s, conta como ausente (e não deixa o where
            // pendurado).
            if (!p.WaitForExit(5000))
            {
                try { p.Kill(); } catch { }
                return false;
            }

            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
