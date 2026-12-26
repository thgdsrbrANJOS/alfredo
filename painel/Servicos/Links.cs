namespace AlfredoPainel.Servicos;

/// <summary>
/// Onde o Alfredo mora no GitHub.
///
/// São dois repositórios: o do código, aberto (MIT), e o de versões, que só
/// recebe o instalador, o <c>latest.json</c> assinado e as notas. É do de
/// versões que o painel baixa as atualizações.
/// </summary>
public static class Links
{
    public const string Dono = "thgdsrbrANJOS";
    public const string RepoDeVersoes = Dono + "/alfredo-releases";
    public const string RepoDoCodigo = Dono + "/alfredo";

    public const string PaginaGitHub = "https://github.com/" + RepoDoCodigo;
    public const string PaginaDeVersoes = "https://github.com/" + RepoDeVersoes + "/releases";

    /// <summary>O manifesto da versão mais recente, assinado.</summary>
    public const string Manifesto = "https://github.com/" + RepoDeVersoes + "/releases/latest/download/latest.json";

    /// <summary>Só se baixa instalador que comece com este endereço.</summary>
    public const string PrefixoDeDownload = "https://github.com/" + RepoDeVersoes + "/releases/download/";

    /// <summary>Página de doação do PayPal ("Apoie o projeto").</summary>
    public const string Doacao = "https://www.paypal.com/donate/?business=5VSCNP5YATGR2&no_recurring=0&item_name=O+Alfredo+%C3%A9+gr%C3%A1tis%2C+sem+an%C3%BAncios+e+sem+limites.+Se+ele+anima+o+seu+servidor%2C+apoie+o+projeto%21+%F0%9F%92%99&currency_code=BRL";

    public const string PortalDoDiscord = "https://discord.com/developers/applications";
}
