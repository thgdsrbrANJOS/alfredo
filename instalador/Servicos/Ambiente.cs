using Microsoft.Win32;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// Relê o PATH do registro para dentro do nosso processo.
///
/// Sem isto, o npm que o winget acabou de instalar nao existe para nos: o
/// PATH de um processo e uma foto tirada quando ele nasceu. O Windows avisa
/// as janelas da mudanca, mas quem nao escuta continua com a foto velha.
/// </summary>
public static class Ambiente
{
    public static void RecarregarCaminho()
    {
        var maquina = Ler(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment");
        var usuario = Ler(Registry.CurrentUser, "Environment");

        var pedacos = (maquina + ";" + usuario)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        Environment.SetEnvironmentVariable("PATH", string.Join(';', pedacos));
    }

    private static string Ler(RegistryKey raiz, string caminho)
    {
        using var chave = raiz.OpenSubKey(caminho);

        // DoNotExpandEnvironmentNames evitaria expandir %SystemRoot%, e e
        // justamente a expansao que queremos aqui.
        return chave?.GetValue("Path") as string ?? "";
    }
}
