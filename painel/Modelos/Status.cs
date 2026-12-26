using System.Text.Json.Serialization;

namespace AlfredoPainel.Modelos;

/// <summary>Espelho do JSON que o bot publica em http://127.0.0.1:49731/status.</summary>
public sealed class StatusBot
{
    [JsonPropertyName("versao")]   public string? Versao { get; set; }
    [JsonPropertyName("online")]   public bool Online { get; set; }
    [JsonPropertyName("bot")]      public InfoBot? Bot { get; set; }
    [JsonPropertyName("servidor")] public InfoServidor? Servidor { get; set; }
    [JsonPropertyName("acesso")]   public string? Acesso { get; set; }
    [JsonPropertyName("ping")]     public int Ping { get; set; }
    [JsonPropertyName("uptimeMs")] public long UptimeMs { get; set; }
    [JsonPropertyName("canalVoz")] public string? CanalVoz { get; set; }
    [JsonPropertyName("tocando")]  public bool Tocando { get; set; }
    [JsonPropertyName("pausado")]  public bool Pausado { get; set; }
    [JsonPropertyName("atual")]    public Faixa? Atual { get; set; }
    [JsonPropertyName("fila")]     public List<Faixa> Fila { get; set; } = new();
    [JsonPropertyName("totalNaFila")] public int TotalNaFila { get; set; }
    [JsonPropertyName("historico")]   public int Historico { get; set; }

    public string UptimeTexto
    {
        get
        {
            var t = TimeSpan.FromMilliseconds(UptimeMs);
            if (t.TotalDays >= 1) return T("{0}d {1}h {2}min", (int)t.TotalDays, t.Hours, t.Minutes);
            if (t.TotalHours >= 1) return T("{0}h {1}min", (int)t.TotalHours, t.Minutes);
            if (t.TotalMinutes >= 1) return T("{0}min", (int)t.TotalMinutes);
            return T("{0}s", (int)t.TotalSeconds);
        }
    }
}

public sealed class InfoBot
{
    [JsonPropertyName("tag")]    public string? Tag { get; set; }
    [JsonPropertyName("nome")]   public string? Nome { get; set; }
    [JsonPropertyName("id")]     public string? Id { get; set; }
    [JsonPropertyName("avatar")] public string? Avatar { get; set; }
}

public sealed class InfoServidor
{
    [JsonPropertyName("nome")]    public string? Nome { get; set; }
    [JsonPropertyName("id")]      public string? Id { get; set; }
    [JsonPropertyName("membros")] public int Membros { get; set; }
}

public sealed class Faixa
{
    [JsonPropertyName("titulo")]    public string? Titulo { get; set; }
    [JsonPropertyName("url")]       public string? Url { get; set; }
    [JsonPropertyName("duracao")]   public int Duracao { get; set; }
    [JsonPropertyName("decorrido")] public int Decorrido { get; set; }
    [JsonPropertyName("pedidoPor")] public string? PedidoPor { get; set; }
    [JsonPropertyName("fonte")]     public string? Fonte { get; set; }

    public static string Tempo(int segundos)
    {
        if (segundos <= 0) return "--:--";
        var t = TimeSpan.FromSeconds(segundos);
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes}:{t.Seconds:00}";
    }

    /// <summary>"Spotify", "YouTube Music"... ou null se o bot não disse.</summary>
    public string? FonteTexto => Origens.Nome(Fonte);

    public string DuracaoTexto  => Tempo(Duracao);
    public string DecorridoTexto => Tempo(Decorrido);
    public double Progresso => Duracao > 0 ? Math.Clamp(Decorrido * 100.0 / Duracao, 0, 100) : 0;
}

/// <summary>De onde veio uma faixa, do jeito que a pessoa reconhece.</summary>
public static class Origens
{
    public static string? Nome(string? fonte) => fonte switch
    {
        null or "" => null,
        "youtube"    => "YouTube",
        "music"      => "YouTube Music",
        "spotify"    => "Spotify",
        "soundcloud" => "SoundCloud",
        "bandcamp"   => "Bandcamp",
        _            => fonte,
    };

    /// <summary>A cor de cada casa, para o pontinho da etiqueta.</summary>
    public static System.Windows.Media.Color Cor(string? fonte) => fonte switch
    {
        "spotify"    => System.Windows.Media.Color.FromRgb(0x1E, 0xD7, 0x60),
        "youtube"    => System.Windows.Media.Color.FromRgb(0xFF, 0x33, 0x33),
        "music"      => System.Windows.Media.Color.FromRgb(0xFF, 0x7A, 0x45),
        "soundcloud" => System.Windows.Media.Color.FromRgb(0xFF, 0x88, 0x00),
        "bandcamp"   => System.Windows.Media.Color.FromRgb(0x4E, 0xB6, 0xD8),
        _            => System.Windows.Media.Color.FromRgb(0x9A, 0x9C, 0xA6),
    };

    /// <summary>O Spotify só dá o nome: o áudio vem do YouTube. Vale avisar.</summary>
    public static string? Dica(string? fonte) => fonte switch
    {
        "spotify" => T("Pedida pelo Spotify; o áudio toca pelo YouTube"),
        "music"   => T("Pedida pelo YouTube Music"),
        "youtube" => T("Pedida pelo YouTube"),
        _         => Nome(fonte),
    };
}

public sealed class RespostaAcao
{
    [JsonPropertyName("ok")]       public bool Ok { get; set; }
    [JsonPropertyName("mensagem")] public string? Mensagem { get; set; }

    /// <summary>
    /// O bot aceitou, mas a mudança só vale no próximo login — é o caso de
    /// ligar os comandos de texto, que dependem de intents pedidos na
    /// conexão.
    /// </summary>
    [JsonPropertyName("precisaReligar")] public bool PrecisaReligar { get; set; }

    /// <summary>O que a busca achou. Vazio em todas as outras ações.</summary>
    [JsonPropertyName("resultados")] public List<ResultadoBusca>? Resultados { get; set; }
}

/// <summary>Uma linha do que a busca achou. Nada entrou na fila ainda.</summary>
public sealed class ResultadoBusca
{
    [JsonPropertyName("titulo")]  public string? Titulo { get; set; }
    [JsonPropertyName("url")]     public string? Url { get; set; }
    [JsonPropertyName("canal")]   public string? Canal { get; set; }

    /// <summary>Em segundos; 0 quando o yt-dlp não soube dizer.</summary>
    [JsonPropertyName("duracao")] public int Duracao { get; set; }

    /// <summary>
    /// Quando tocou, em milissegundos desde 1970. Só o histórico preenche;
    /// na busca vem 0.
    /// </summary>
    [JsonPropertyName("quando")] public long Quando { get; set; }
}
