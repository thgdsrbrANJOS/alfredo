using System.IO;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Liga e desliga "abrir junto com o Windows".
///
/// Um atalho na pasta Inicializar, não uma chave de registro: aparece em
/// Configurações → Aplicativos → Inicializar, onde a pessoa pode desligar
/// sem depender de nós, e some junto se ela apagar o arquivo na mão.
///
/// O atalho é criado pelo WScript.Shell via COM tardio, que já vem no
/// Windows — evita arrastar um pacote só para escrever um .lnk.
/// </summary>
public static class AtalhoDeInicializacao
{
    private const string Nome = "Painel do Alfredo.lnk";

    private static string Caminho => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup), Nome);

    public static bool Existe => File.Exists(Caminho);

    public static void Criar()
    {
        var exe = Environment.ProcessPath
            ?? throw new InvalidOperationException(T("Não descobri o caminho do próprio executável."));

        var tipo = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException(T("O Windows Script Host não está disponível nesta máquina."));

        dynamic shell = Activator.CreateInstance(tipo)!;
        dynamic atalho = shell.CreateShortcut(Caminho);

        atalho.TargetPath = exe;
        atalho.WorkingDirectory = Path.GetDirectoryName(exe);
        atalho.IconLocation = exe;
        atalho.Description = T("Painel do Alfredo");
        atalho.WindowStyle = 7; // minimizado
        atalho.Save();
    }

    public static void Remover()
    {
        if (File.Exists(Caminho)) File.Delete(Caminho);
    }
}
