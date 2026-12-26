namespace AlfredoPainel.Servicos;

/// <summary>
/// Onde o Alfredo mora no GitHub.
///
/// São dois repositórios, como no Veenna Core: o do código é privado (código
/// fechado), e o de versões é público e só recebe o instalador, o
/// <c>latest.json</c> assinado e as notas. É dele que o painel baixa as
/// atualizações, e é para ele que apontam os botões da barra de título.
/// </summary>
public static class Links
{
    public const string Dono = "thgdsrbrANJOS";
    public const string RepoDeVersoes = Dono + "/alfredo-releases";

    public const string PaginaGitHub = "https://github.com/" + RepoDeVersoes;
    public const string PaginaDeVersoes = "https://github.com/" + RepoDeVersoes + "/releases";

    /// <summary>O manifesto da versão mais recente, assinado.</summary>
    public const string Manifesto = "https://github.com/" + RepoDeVersoes + "/releases/latest/download/latest.json";

    /// <summary>Só se baixa instalador que comece com este endereço.</summary>
    public const string PrefixoDeDownload = "https://github.com/" + RepoDeVersoes + "/releases/download/";

    public const string PortalDoDiscord = "https://discord.com/developers/applications";
}
