using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AlfredoPainel.Modelos;

namespace AlfredoPainel.Servicos;

/// <summary>
/// Conversa com o servidor local que o bot publica. Tudo em 127.0.0.1: nada
/// deste tráfego sai da máquina.
/// </summary>
public sealed class ClienteStatus : IDisposable
{
    public const int Porta = 49731;
    private static readonly Uri Base = new($"http://127.0.0.1:{Porta}/");

    private readonly HttpClient _http = new()
    {
        BaseAddress = Base,
        // O prazo vai por chamada, não aqui: ler o status tem que ser rápido
        // (se o bot caiu, a interface não pode travar), mas pedir uma música
        // leva o tempo do yt-dlp resolver a busca.
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private static readonly JsonSerializerOptions Opcoes = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Lê o status, ou null se o bot não estiver no ar.</summary>
    public async Task<StatusBot?> LerAsync(CancellationToken ct = default)
    {
        try
        {
            using var relogio = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            using var juntos = CancellationTokenSource.CreateLinkedTokenSource(ct, relogio.Token);

            return await _http.GetFromJsonAsync<StatusBot>("status", Opcoes, juntos.Token);
        }
        catch
        {
            return null; // bot desligado é estado normal, não erro
        }
    }

    public Task<RespostaAcao> EnviarAsync(string acao, CancellationToken ct = default) =>
        EnviarAsync(acao, null, ct);

    /// <param name="valor">
    /// Dado que acompanha a ação: o pedido de "tocar", o novo prefixo.
    /// </param>
    public async Task<RespostaAcao> EnviarAsync(
        string acao, string? valor, CancellationToken ct = default)
    {
        try
        {
            var corpo = new StringContent(
                JsonSerializer.Serialize(new { acao, valor }), Encoding.UTF8, "application/json");

            // Pedir música demora mais que apertar pausa: o yt-dlp precisa
            // resolver a busca antes de responder.
            using var relogio = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            using var juntos = CancellationTokenSource.CreateLinkedTokenSource(ct, relogio.Token);

            var resposta = await _http.PostAsync("acao", corpo, juntos.Token);
            var texto = await resposta.Content.ReadAsStringAsync(CancellationToken.None);

            return JsonSerializer.Deserialize<RespostaAcao>(texto, Opcoes)
                   ?? new RespostaAcao { Ok = resposta.IsSuccessStatusCode };
        }
        catch (Exception e)
        {
            return new RespostaAcao { Ok = false, Mensagem = e.Message };
        }
    }

    public Task<RespostaAcao> PausarAsync()  => EnviarAsync("pausar");
    public Task<RespostaAcao> RetomarAsync() => EnviarAsync("retomar");
    public Task<RespostaAcao> PularAsync()   => EnviarAsync("pular");
    public Task<RespostaAcao> VoltarAsync()  => EnviarAsync("voltar");
    public Task<RespostaAcao> PararAsync()   => EnviarAsync("parar");

    public void Dispose() => _http.Dispose();
}
