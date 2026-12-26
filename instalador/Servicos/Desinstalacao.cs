using System.Diagnostics;
using System.IO;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// Desfaz a instalacao. O mesmo exe, chamado com /desinstalar.
///
/// Um detalhe chato: o desinstalador vive dentro da pasta que precisa
/// apagar, e um processo no Windows nao apaga o proprio arquivo. Ele apaga
/// tudo o que pode e deixa um comando agendado para varrer o resto depois
/// que ele sair.
/// </summary>
public static class Desinstalacao
{
    public static string PastaDeDados => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Alfredo");

    public static async Task ExecutarAsync(
        bool apagarDados,
        Action<string, double> passo,
        Action<string> log,
        CancellationToken parar)
    {
        var pasta = Registro.PastaInstalada()
            ?? Path.GetDirectoryName(Environment.ProcessPath!)!;

        passo(T("Fechando o Alfredo"), 0.05);
        await Instalacao.FecharParaDesinstalarAsync(log, parar);

        passo(T("Removendo os atalhos"), 0.20);
        Atalhos.RemoverTodos();
        log(T("Atalhos removidos."));

        passo(T("Tirando do registro do Windows"), 0.30);
        Registro.Esquecer();
        log(T("Saiu da lista de aplicativos instalados."));

        passo(T("Apagando os arquivos do programa"), 0.45);

        var eu = Environment.ProcessPath!;

        // Trava de segurança: sem o registro (ou com ele estragado), a pasta
        // vinha de onde este exe está — e um instalador rodado de Downloads
        // com /desinstalar apagaria a pasta Downloads inteira. Só sai o que
        // tem cara de instalação do Alfredo.
        var podeApagar = PareceInstalacao(pasta);
        var sobrou = false;

        if (podeApagar)
        {
            sobrou = ApagarMenosEu(pasta, eu, log);
        }
        else
        {
            log(T("Não apaguei {0}: não parece uma instalação do Alfredo.", pasta));
        }

        passo(T("Quase lá"), 0.85);

        if (apagarDados)
        {
            try
            {
                if (Directory.Exists(PastaDeDados))
                {
                    Directory.Delete(PastaDeDados, recursive: true);
                    log(T("Token, configuração e perfil do navegador apagados."));
                }
            }
            catch (Exception e)
            {
                log(T("Não apaguei {0}: {1}", PastaDeDados, e.Message));
            }
        }
        else
        {
            log(T("Seus dados ficaram em {0}, como você pediu.", PastaDeDados));
        }

        if (sobrou && podeApagar) AgendarVarreduraFinal(pasta, eu);

        passo(T("Pronto"), 1);
    }

    /// <summary>
    /// Uma pasta que o instalador criou: tem o painel ou o desinstalador
    /// dentro, e não é a raiz de um disco nem uma pasta do sistema ou do
    /// usuário.
    /// </summary>
    internal static bool PareceInstalacao(string pasta)
    {
        try
        {
            var cheia = Path.GetFullPath(pasta).TrimEnd(Path.DirectorySeparatorChar);

            if (cheia.Length <= 3) return false;   // "C:" ou "C:\"

            var proibidas = new[]
            {
                Environment.SpecialFolder.Windows,
                Environment.SpecialFolder.System,
                Environment.SpecialFolder.ProgramFiles,
                Environment.SpecialFolder.ProgramFilesX86,
                Environment.SpecialFolder.UserProfile,
                Environment.SpecialFolder.Desktop,
                Environment.SpecialFolder.MyDocuments,
                Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolder.LocalApplicationData,
            }
            .Select(Environment.GetFolderPath)
            .Where(p => !string.IsNullOrEmpty(p))
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));

            if (proibidas.Any(p => string.Equals(
                    p.TrimEnd(Path.DirectorySeparatorChar), cheia, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            return File.Exists(Path.Combine(cheia, "painel", "AlfredoPainel.exe"))
                || File.Exists(Path.Combine(cheia, Registro.NomeDoDesinstalador));
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Apaga a pasta toda menos o executavel que esta rodando.</summary>
    private static bool ApagarMenosEu(string pasta, string eu, Action<string> log)
    {
        var sobrou = false;

        if (!Directory.Exists(pasta)) return false;

        foreach (var arquivo in Directory.EnumerateFiles(pasta, "*", SearchOption.AllDirectories))
        {
            if (string.Equals(arquivo, eu, StringComparison.OrdinalIgnoreCase))
            {
                sobrou = true;
                continue;
            }

            try
            {
                File.SetAttributes(arquivo, FileAttributes.Normal);
                File.Delete(arquivo);
            }
            catch
            {
                sobrou = true;
            }
        }

        foreach (var sub in Directory.EnumerateDirectories(pasta))
        {
            try { Directory.Delete(sub, recursive: true); } catch { sobrou = true; }
        }

        log(sobrou
            ? T("Arquivos removidos. O resto sai sozinho em alguns segundos.")
            : T("Arquivos removidos."));

        return sobrou;
    }

    /// <summary>
    /// Deixa o cmd.exe esperando a nossa saida para apagar o que faltou.
    /// O ping e o jeito de esperar que existe em todo Windows.
    /// </summary>
    private static void AgendarVarreduraFinal(string pasta, string eu)
    {
        var comando =
            $"/d /c ping -n 4 127.0.0.1 >nul & del /f /q \"{eu}\" & rmdir /s /q \"{pasta}\"";

        try
        {
            Process.Start(new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"), comando)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            });
        }
        catch { /* sobra uma pasta vazia; nao vale travar a desinstalacao */ }
    }
}
