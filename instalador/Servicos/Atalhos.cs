using System.IO;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// Escreve os .lnk pelo WScript.Shell, que ja vem no Windows. Sem pacote,
/// sem COM registrado por nos, sem DLL nativa na carga.
/// </summary>
public static class Atalhos
{
    public const string NomeDoAtalho = "Painel do Alfredo.lnk";

    public static string MenuIniciar => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), NomeDoAtalho);

    public static string AreaDeTrabalho => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), NomeDoAtalho);

    /// <summary>
    /// A pasta Inicializar e do usuario, nao da maquina: a elevacao do UAC
    /// mantem o mesmo perfil, entao isto cai no usuario que clicou.
    /// </summary>
    public static string ComOWindows => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), NomeDoAtalho);

    public static void Criar(
        string caminho, string alvo, string descricao, bool minimizado = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);

        var tipo = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException(
                T("O Windows Script Host não está disponível nesta máquina."));

        dynamic shell = Activator.CreateInstance(tipo)!;
        dynamic atalho = shell.CreateShortcut(caminho);

        atalho.TargetPath = alvo;
        atalho.WorkingDirectory = Path.GetDirectoryName(alvo);
        atalho.IconLocation = alvo;
        atalho.Description = descricao;
        atalho.WindowStyle = minimizado ? 7 : 1;
        atalho.Save();
    }

    public static void Remover(string caminho)
    {
        try { if (File.Exists(caminho)) File.Delete(caminho); } catch { }
    }

    public static void RemoverTodos()
    {
        Remover(MenuIniciar);
        Remover(AreaDeTrabalho);
        Remover(ComOWindows);
    }
}
