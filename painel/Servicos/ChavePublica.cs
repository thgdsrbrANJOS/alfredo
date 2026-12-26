using System.Security.Cryptography;

namespace AlfredoPainel.Servicos;

/// <summary>
/// A metade pública da chave de publicação do Alfredo. Gerada e escrita aqui
/// pela ferramenta <c>ferramentas/Publicador</c> (comando <c>chave</c>).
///
/// Trocar esta chave faz as versões já instaladas recusarem as próximas
/// atualizações: elas só confiam na chave com que foram compiladas.
/// </summary>
public static class ChavePublica
{
    /// <summary>SubjectPublicKeyInfo em base64 (ECDSA P-256).</summary>
    public const string Valor = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEnoX5OqcsyVOQzbiNJdRl7WzZ8SJ05iWc36+fsxg0tZr9VfYG2seoHFiQjV8qLhulYgW2a7U5cMmj4ru0mGhiEw==";

    public static ECDsa? Criar()
    {
        if (string.IsNullOrWhiteSpace(Valor)) return null;

        var chave = ECDsa.Create();
        chave.ImportSubjectPublicKeyInfo(Convert.FromBase64String(Valor), out _);
        return chave;
    }
}
