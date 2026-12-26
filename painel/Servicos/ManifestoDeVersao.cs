using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AlfredoPainel.Servicos;

/// <summary>
/// A descrição de uma versão publicada: o <c>latest.json</c> do release.
///
/// O conteúdo vem assinado (ECDSA P-256 com SHA-256) pela chave de
/// publicação do Alfredo, que só existe na máquina de quem publica. O painel
/// confere a assinatura com a chave pública embutida (<see cref="ChavePublica"/>)
/// e só baixa e executa um instalador cujo SHA-256 venha de um manifesto
/// válido. Se alguém tomar a conta do GitHub e trocar o instalador, o
/// painel recusa: a pessoa teria de ter também a chave privada.
///
/// Este arquivo é compilado também pela ferramenta de publicação, que é
/// quem assina. Não depende de nada do WPF.
/// </summary>
public sealed record ManifestoDeVersao(
    [property: JsonPropertyName("produto")] string Produto,
    [property: JsonPropertyName("versao")] string Versao,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("tamanho")] long Tamanho,
    [property: JsonPropertyName("notas")] string Notas,
    [property: JsonPropertyName("publicado")] DateTime Publicado)
{
    public const string IdDoProduto = "alfredo";

    private sealed record Envelope(
        [property: JsonPropertyName("conteudo")] string Conteudo,
        [property: JsonPropertyName("assinatura")] string Assinatura);

    private static readonly JsonSerializerOptions Recuado = new() { WriteIndented = true };

    public Version VersaoLida => System.Version.Parse(Versao.TrimStart('v', 'V'));

    /// <summary>Assina e devolve o texto do <c>latest.json</c>.</summary>
    public string Assinar(ECDsa chavePrivada)
    {
        var conteudo = JsonSerializer.SerializeToUtf8Bytes(this);
        var assinatura = chavePrivada.SignData(conteudo, HashAlgorithmName.SHA256);

        return JsonSerializer.Serialize(
            new Envelope(Convert.ToBase64String(conteudo), Convert.ToBase64String(assinatura)), Recuado);
    }

    /// <summary>Lê e confere; null se a assinatura ou o produto não conferirem.</summary>
    public static ManifestoDeVersao? Conferir(string json) => Conferir(json, ChavePublica.Criar());

    public static ManifestoDeVersao? Conferir(string json, ECDsa? chavePublica)
    {
        if (chavePublica is null) return null;

        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(json);
            if (envelope is null) return null;

            var conteudo = Convert.FromBase64String(envelope.Conteudo);
            var assinatura = Convert.FromBase64String(envelope.Assinatura);

            if (!chavePublica.VerifyData(conteudo, assinatura, HashAlgorithmName.SHA256)) return null;

            var manifesto = JsonSerializer.Deserialize<ManifestoDeVersao>(conteudo);
            return manifesto?.Produto == IdDoProduto ? manifesto : null;
        }
        catch
        {
            return null;
        }
    }

    public static string Hash(string caminho)
    {
        using var fluxo = File.OpenRead(caminho);
        return Convert.ToHexString(SHA256.HashData(fluxo)).ToLowerInvariant();
    }
}
