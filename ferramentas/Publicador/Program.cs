using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AlfredoPainel.Servicos;

namespace AlfredoPublicador;

/// <summary>
/// Publicador do Alfredo.
///
///   Publicador chave              gera a chave de assinatura (uma vez só)
///   Publicador assinar ...        escreve o latest.json assinado
///   Publicador exportar ARQUIVO   cópia de segurança da chave, com senha
///   Publicador importar ARQUIVO   traz a chave de volta (PC novo/formatado)
///   Publicador publica            mostra a chave pública
///
/// A chave privada mora em %LOCALAPPDATA%\AlfredoPublicacao\chave.dpapi,
/// cifrada pelo DPAPI: só abre nesta conta do Windows. Formatou sem ter
/// exportado? As versões instaladas nunca mais aceitam atualização — quem
/// tem o Alfredo teria de baixar o instalador novo à mão.
/// </summary>
internal static class Program
{
    // Na pasta do usuário, e não no AppData: programas empacotados (como o
    // app do Claude) enxergam uma cópia própria do AppData, e a chave criada
    // por um não apareceria para o terminal do outro.
    private static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".alfredo-publicacao");

    private static readonly string ArquivoDaChave = Path.Combine(Pasta, "chave.dpapi");

    // Amarra o cofre a este uso: outro programa da mesma conta que tente
    // abrir o arquivo com DPAPI puro não consegue sem saber isto.
    private static readonly byte[] Entropia = "Alfredo.Publicacao.v1"u8.ToArray();

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            return args.FirstOrDefault()?.ToLowerInvariant() switch
            {
                "chave" => GerarChave(args.Contains("--forcar")),
                "assinar" => Assinar(Opcoes(args)),
                "exportar" when args.Length > 1 => Exportar(args[1]),
                "importar" when args.Length > 1 => Importar(args[1]),
                "publica" => MostrarPublica(),
                _ => Ajuda(),
            };
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"ERRO: {e.Message}");
            return 1;
        }
    }

    private static int Ajuda()
    {
        Console.WriteLine("""
            Publicador do Alfredo

              chave [--forcar]     gera a chave de assinatura e grava a pública no painel
              assinar --instalador ARQ --notas ARQ.md --saida latest.json [--nome-no-release NOME]
              exportar ARQUIVO     cópia da chave privada, cifrada com uma senha sua
              importar ARQUIVO     restaura a chave a partir dessa cópia
              publica              mostra a chave pública em base64
            """);
        return 2;
    }

    // ------------------------------------------------------------- chave

    private static int GerarChave(bool forcar)
    {
        if (File.Exists(ArquivoDaChave) && !forcar)
        {
            Console.Error.WriteLine(
                "Já existe uma chave em " + ArquivoDaChave + ".\n" +
                "Trocar a chave faz as versões instaladas recusarem as próximas atualizações.\n" +
                "Se é isso mesmo que você quer, rode de novo com --forcar.");
            return 1;
        }

        using var chave = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Guardar(chave);

        var publica = Convert.ToBase64String(chave.ExportSubjectPublicKeyInfo());
        var arquivo = GravarPublicaNoPainel(publica);

        Console.WriteLine($"Chave privada guardada em {ArquivoDaChave} (DPAPI, só esta conta).");
        Console.WriteLine($"Chave pública gravada em {arquivo}.");
        Console.WriteLine();
        Console.WriteLine("Faça agora uma cópia de segurança, fora deste PC:");
        Console.WriteLine("  Publicador exportar D:\\algum-lugar\\alfredo-chave.pem");
        return 0;
    }

    private static void Guardar(ECDsa chave)
    {
        Directory.CreateDirectory(Pasta);
        var cifrada = System.Security.Cryptography.ProtectedData.Protect(
            chave.ExportPkcs8PrivateKey(), Entropia, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(ArquivoDaChave, cifrada);
    }

    private static ECDsa Abrir()
    {
        if (!File.Exists(ArquivoDaChave))
            throw new InvalidOperationException(
                $"Não há chave em {ArquivoDaChave}. Rode \"Publicador chave\" ou \"Publicador importar\".");

        var pkcs8 = System.Security.Cryptography.ProtectedData.Unprotect(
            File.ReadAllBytes(ArquivoDaChave), Entropia, DataProtectionScope.CurrentUser);

        var chave = ECDsa.Create();
        chave.ImportPkcs8PrivateKey(pkcs8, out _);
        CryptographicOperations.ZeroMemory(pkcs8);
        return chave;
    }

    private static string GravarPublicaNoPainel(string publica)
    {
        var arquivo = Path.Combine(Raiz(), "painel", "Servicos", "ChavePublica.cs");
        var texto = File.ReadAllText(arquivo);

        var novo = Regex.Replace(texto,
            @"public const string Valor = ""[^""]*"";",
            $"public const string Valor = \"{publica}\";");

        if (novo == texto && !texto.Contains(publica))
            throw new InvalidOperationException($"Não achei a linha \"Valor\" em {arquivo}.");

        File.WriteAllText(arquivo, novo, new UTF8Encoding(false));
        return arquivo;
    }

    private static int MostrarPublica()
    {
        using var chave = Abrir();
        Console.WriteLine(Convert.ToBase64String(chave.ExportSubjectPublicKeyInfo()));
        return 0;
    }

    // ----------------------------------------------------------- assinar

    private static int Assinar(Dictionary<string, string> o)
    {
        var instalador = o.GetValueOrDefault("instalador") ?? throw new ArgumentException("Falta --instalador.");
        var notas = o.GetValueOrDefault("notas");
        var saida = o.GetValueOrDefault("saida") ?? "latest.json";

        if (!File.Exists(instalador)) throw new FileNotFoundException("Instalador não encontrado.", instalador);

        var versao = File.ReadAllText(Path.Combine(Raiz(), "VERSION.txt")).Trim();

        // O GitHub troca espaço por ponto no nome dos anexos: por isso o
        // Publicar.ps1 manda um nome sem espaço, e o link tem de bater.
        var nome = o.GetValueOrDefault("nome-no-release") ?? Path.GetFileName(instalador);
        if (nome.Contains(' ')) throw new ArgumentException("O nome do anexo não pode ter espaço (o GitHub troca por ponto).");

        var url = $"{Links.PrefixoDeDownload}v{versao}/{Uri.EscapeDataString(nome)}";

        var manifesto = new ManifestoDeVersao(
            Produto: ManifestoDeVersao.IdDoProduto,
            Versao: versao,
            Url: url,
            Sha256: ManifestoDeVersao.Hash(instalador),
            Tamanho: new FileInfo(instalador).Length,
            Notas: notas is not null && File.Exists(notas) ? File.ReadAllText(notas).Trim() : "",
            Publicado: DateTime.UtcNow);

        using var chave = Abrir();
        var json = manifesto.Assinar(chave);

        // Confere do jeito que o painel vai conferir: com a chave pública
        // que está compilada nele. Se não bater, o painel recusaria tudo.
        var embutida = ChavePublica.Criar()
            ?? throw new InvalidOperationException(
                "ChavePublica.Valor está vazio nesta compilação. Rode \"Publicador chave\" e recompile.");

        if (ManifestoDeVersao.Conferir(json, embutida) is null)
            throw new InvalidOperationException(
                "A assinatura não confere com a chave pública do painel. A chave guardada mudou? " +
                "Recompile depois de \"Publicador chave\", ou importe a chave certa.");

        File.WriteAllText(saida, json, new UTF8Encoding(false));

        Console.WriteLine($"latest.json  → {Path.GetFullPath(saida)}");
        Console.WriteLine($"versão       {manifesto.Versao}");
        Console.WriteLine($"url          {manifesto.Url}");
        Console.WriteLine($"sha256       {manifesto.Sha256}");
        Console.WriteLine($"tamanho      {manifesto.Tamanho:N0} bytes");
        return 0;
    }

    // --------------------------------------------------------- backup

    private static int Exportar(string arquivo)
    {
        using var chave = Abrir();

        var senha = LerSenha("Senha para a cópia (mín. 12 caracteres): ");
        if (senha.Length < 12) throw new ArgumentException("Senha curta demais.");
        if (LerSenha("Repita a senha: ") != senha) throw new ArgumentException("As senhas não batem.");

        var pem = chave.ExportEncryptedPkcs8PrivateKeyPem(senha,
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000));

        File.WriteAllText(arquivo, pem);
        Console.WriteLine($"Cópia cifrada em {Path.GetFullPath(arquivo)}. Guarde fora deste PC, longe da senha.");
        return 0;
    }

    private static int Importar(string arquivo)
    {
        if (File.Exists(ArquivoDaChave))
        {
            Console.Error.WriteLine($"Já existe uma chave em {ArquivoDaChave}. Apague à mão se quer mesmo trocar.");
            return 1;
        }

        var senha = LerSenha("Senha da cópia: ");

        using var chave = ECDsa.Create();
        chave.ImportFromEncryptedPem(File.ReadAllText(arquivo), senha);
        Guardar(chave);

        var publica = Convert.ToBase64String(chave.ExportSubjectPublicKeyInfo());
        Console.WriteLine($"Chave restaurada em {ArquivoDaChave}.");
        Console.WriteLine(publica == ChavePublica.Valor
            ? "Ela bate com a chave pública do painel."
            : "ATENÇÃO: ela NÃO bate com ChavePublica.cs. As versões instaladas não aceitariam o que ela assinar.");
        return 0;
    }

    private static string LerSenha(string pergunta)
    {
        if (Console.IsInputRedirected)
            throw new InvalidOperationException("Rode num terminal de verdade: a senha é digitada, não passada.");

        Console.Write(pergunta);
        var senha = new StringBuilder();

        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter) break;
            if (tecla.Key == ConsoleKey.Backspace) { if (senha.Length > 0) senha.Length--; continue; }
            if (!char.IsControl(tecla.KeyChar)) senha.Append(tecla.KeyChar);
        }

        Console.WriteLine();
        return senha.ToString();
    }

    // ------------------------------------------------------- utilidades

    private static Dictionary<string, string> Opcoes(string[] args)
    {
        var o = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < args.Length - 1; i++)
            if (args[i].StartsWith("--")) o[args[i][2..]] = args[++i];
        return o;
    }

    /// <summary>A raiz do projeto: a pasta que tem o VERSION.txt.</summary>
    private static string Raiz()
    {
        foreach (var inicio in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            for (var d = new DirectoryInfo(inicio); d is not null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "VERSION.txt"))) return d.FullName;
        }

        throw new InvalidOperationException("Não achei o VERSION.txt. Rode de dentro da pasta do projeto.");
    }
}
