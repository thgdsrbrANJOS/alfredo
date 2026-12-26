using System.Globalization;
using System.Windows.Markup;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Português ou inglês.
///
/// O texto em português é a fonte: é ele que está escrito no código e no
/// XAML, e é a chave do dicionário de inglês. Assim o código continua legível
/// em português, e uma frase que ainda não tem tradução aparece em português
/// em vez de sumir ou virar um código como "Tela.Botao.Tocar".
///
/// O idioma é decidido ao abrir: o escolhido nos Ajustes, ou o do Windows —
/// português se o Windows estiver em português, inglês em qualquer outro.
/// Trocar pede reabrir a janela.
///
/// Este arquivo é compartilhado com o instalador.
/// </summary>
public static class Idioma
{
    public const string Portugues = "pt";
    public const string Ingles = "en";

    public static string Atual { get; private set; } = Portugues;

    public static bool EhIngles => Atual == Ingles;

    /// <summary>A cultura das datas e números, casando com o idioma.</summary>
    public static CultureInfo Cultura { get; private set; } = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>O que o painel e o instalador usam em comum (caixas de mensagem).</summary>
    private static readonly Dictionary<string, string> Comuns = new()
    {
        ["Sim"] = "Yes",
        ["Não"] = "No",
        ["Cancelar"] = "Cancel",
        ["OK"] = "OK",
        ["Fechar"] = "Close",
        ["Clique para fechar"] = "Click to close",
        ["Sistema"] = "System",
        ["Claro"] = "Light",
        ["Escuro"] = "Dark",
    };

    private static readonly Dictionary<string, string> EmIngles = new(Comuns, StringComparer.Ordinal);

    /// <summary>"pt", "en", ou null/"sistema" para seguir o Windows.</summary>
    public static void Inicializar(string? escolha)
    {
        Atual = escolha switch
        {
            Portugues => Portugues,
            Ingles => Ingles,
            _ => DoSistema(),
        };

        Cultura = EhIngles
            ? (CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "en"
                ? CultureInfo.CurrentCulture
                : CultureInfo.GetCultureInfo("en-US"))
            : CultureInfo.GetCultureInfo("pt-BR");

        CultureInfo.CurrentUICulture = Cultura;
        CultureInfo.DefaultThreadCurrentUICulture = Cultura;
    }

    /// <summary>O idioma que o Windows usa na interface.</summary>
    public static string DoSistema() =>
        CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "pt" ||
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt"
            ? Portugues
            : Ingles;

    /// <summary>Junta as frases de um programa (painel ou instalador).</summary>
    public static void Registrar(IReadOnlyDictionary<string, string> frases)
    {
        foreach (var (pt, en) in frases) EmIngles[pt] = en;
    }

    /// <summary>A frase no idioma atual.</summary>
    public static string T(string pt)
    {
        if (!EhIngles || string.IsNullOrEmpty(pt)) return pt;

        if (EmIngles.TryGetValue(pt, out var en)) return en;

#if DEBUG
        lock (Faltando) Faltando.Add(pt);
#endif
        return pt;
    }

    /// <summary>A frase com {0}, {1}... preenchidos, no idioma atual.</summary>
    public static string T(string pt, params object?[] valores) =>
        string.Format(Cultura, T(pt), valores);

#if DEBUG
    /// <summary>Frases pedidas em inglês que não têm tradução (só no Debug).</summary>
    public static readonly HashSet<string> Faltando = new(StringComparer.Ordinal);
#endif

}

/// <summary>
/// No XAML: <c>Text="{l:T 'Texto em português'}"</c>. Resolve uma vez, ao
/// montar a tela — por isso trocar o idioma pede reabrir a janela.
/// </summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TExtension : MarkupExtension
{
    public TExtension(string texto) => Texto = texto;

    [ConstructorArgument("texto")]
    public string Texto { get; set; }

    public override object ProvideValue(IServiceProvider servicos) => Idioma.T(Texto);
}
