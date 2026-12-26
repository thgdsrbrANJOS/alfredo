using System.IO;
using Microsoft.Win32;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// Faz o Alfredo aparecer em "Aplicativos instalados" do Windows, com botao
/// de desinstalar que funciona.
///
/// Um programa que se copia para Arquivos de Programas e nao se registra e
/// um programa que a pessoa nao consegue tirar depois. Essa chave e o
/// contrato com o sistema.
/// </summary>
public static class Registro
{
    public const string Id = "AlfredoPainel";

    private const string Caminho =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + Id;

    public const string NomeDoDesinstalador = "Desinstalar Alfredo.exe";

    /// <summary>Onde o Alfredo esta instalado, se estiver. Null se nao.</summary>
    public static string? PastaInstalada()
    {
        using var chave = Registry.LocalMachine.OpenSubKey(Caminho);
        var pasta = chave?.GetValue("InstallLocation") as string;

        return string.IsNullOrWhiteSpace(pasta) ? null : pasta;
    }

    public static string? VersaoInstalada()
    {
        using var chave = Registry.LocalMachine.OpenSubKey(Caminho);
        return chave?.GetValue("DisplayVersion") as string;
    }

    public static void Registrar(string pasta, string versao, long tamanhoEmKb)
    {
        var desinstalador = Path.Combine(pasta, NomeDoDesinstalador);
        var painel = Path.Combine(pasta, "painel", "AlfredoPainel.exe");

        using var chave = Registry.LocalMachine.CreateSubKey(Caminho, writable: true)
            ?? throw new InvalidOperationException(
                T("Não consegui escrever no registro. Rode o instalador como administrador."));

        chave.SetValue("DisplayName", "Painel do Alfredo");
        chave.SetValue("DisplayVersion", versao);
        chave.SetValue("Publisher", "Mansão do Alfredo");
        chave.SetValue("DisplayIcon", painel);
        chave.SetValue("InstallLocation", pasta);
        chave.SetValue("UninstallString", $"\"{desinstalador}\"");
        chave.SetValue("QuietUninstallString", $"\"{desinstalador}\" /silencioso");
        chave.SetValue("EstimatedSize", (int)Math.Max(1, tamanhoEmKb), RegistryValueKind.DWord);
        chave.SetValue("NoModify", 1, RegistryValueKind.DWord);
        chave.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        chave.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
        chave.SetValue("Comments", T("Bot de música para Discord e o painel que o comanda."));
    }

    public static void Esquecer()
    {
        try
        {
            Registry.LocalMachine.DeleteSubKeyTree(Caminho, throwOnMissingSubKey: false);
        }
        catch { /* chave ja nao existe, ou registro travado: nao e fatal */ }
    }
}
