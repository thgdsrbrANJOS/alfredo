using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace AlfredoInstalador.Servicos;

/// <summary>
/// A carga: o painel publicado e o codigo do bot, num zip dentro do proprio
/// exe do instalador.
///
/// E por isso que da para levar um arquivo so para outra maquina. O zip e
/// montado pelo empacotar.ps1 e colado aqui como recurso embutido.
/// </summary>
public static class Carga
{
    private const string Nome = "Alfredo.carga.zip";

    private static Stream? Abrir() =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(Nome);

    public static bool Existe
    {
        get
        {
            using var s = Abrir();
            return s is not null;
        }
    }

    public static long Tamanho
    {
        get
        {
            using var s = Abrir();
            return s?.Length ?? 0;
        }
    }

    /// <summary>
    /// Descompacta tudo em <paramref name="destino"/>, sobrescrevendo.
    /// Avisa o progresso de 0 a 1 e o nome de cada arquivo grande.
    /// </summary>
    public static async Task ExtrairAsync(
        string destino, Action<double> progresso, Action<string> log, CancellationToken parar)
    {
        await using var fluxo = Abrir()
            ?? throw new InvalidOperationException(
                T("Este instalador saiu sem a carga dentro. Gere-o de novo com empacotar.ps1."));

        // ZipArchive quer um fluxo que saiba procurar; o de recurso embutido
        // em exe de arquivo unico as vezes nao sabe. Copiamos para a memoria.
        var memoria = new MemoryStream();
        await fluxo.CopyToAsync(memoria, parar);
        memoria.Position = 0;

        using var zip = new ZipArchive(memoria, ZipArchiveMode.Read);

        var total = zip.Entries.Count;
        var feitos = 0;

        Directory.CreateDirectory(destino);

        foreach (var item in zip.Entries)
        {
            parar.ThrowIfCancellationRequested();

            var alvo = Path.GetFullPath(Path.Combine(destino, item.FullName));

            // Um zip pode trazer "..\..\windows\system32\algo". O nosso nao
            // traz, mas conferir e barato e a alternativa e grave.
            // Com a barra no fim: senão "C:\Alfredo2" passaria por "C:\Alfredo".
            var base_ = Path.GetFullPath(destino).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!alvo.StartsWith(base_, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(T("Caminho suspeito na carga: {0}", item.FullName));

            // Um zip usa barra normal para pasta, sempre; e uma entrada de
            // pasta vem com nome vazio alem da barra.
            if (item.Name.Length == 0)
            {
                Directory.CreateDirectory(alvo);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(alvo)!);

                await using var entrada = item.Open();
                await using var saida = new FileStream(
                    alvo, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);

                await entrada.CopyToAsync(saida, parar);
            }

            feitos++;
            progresso((double)feitos / total);
        }

        log(T("{0} arquivos copiados.", total));
    }
}
