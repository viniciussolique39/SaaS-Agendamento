using System.Net.Http.Headers;
using System.Net.Http.Json;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Shared.Sincronizacao;

namespace AgendamentoLocal.Mobile.Sincronizacao;

/// <summary>As chamadas HTTP do app ao servidor local (endereço completo vem da configuração).</summary>
public sealed class ApiServidor(HttpClient http)
{
    public async Task<PingResposta?> PingAsync(string url, CancellationToken parar = default)
    {
        if (!EnderecoLocal.EhRedeLocal(url))
            return null;

        try
        {
            using var tempo = CancellationTokenSource.CreateLinkedTokenSource(parar);
            tempo.CancelAfter(TimeSpan.FromSeconds(4));

            return await http.GetFromJsonAsync<PingResposta>($"{url}/api/sync/ping", JsonSync.Opcoes, tempo.Token);
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            return null;
        }
    }

    public async Task<Resultado<RespostaPareamento>> ParearAsync(string url, PedidoPareamento pedido)
    {
        if (!EnderecoLocal.EhRedeLocal(url))
            return Erro.Validacao("O servidor precisa estar na rede local (Wi-Fi).");

        var resposta = await http.PostAsJsonAsync($"{url}/api/sync/parear", pedido, JsonSync.Opcoes);

        return resposta.IsSuccessStatusCode
            ? (await resposta.Content.ReadFromJsonAsync<RespostaPareamento>(JsonSync.Opcoes))!
            : Erro.Validacao(await MensagemDeErroAsync(resposta));
    }

    public async Task<RespostaPush> EnviarAsync(string url, string token, PedidoPush pedido, CancellationToken parar)
    {
        using var mensagem = new HttpRequestMessage(HttpMethod.Post, $"{url}/api/sync/push") { Content = JsonContent.Create(pedido, options: JsonSync.Opcoes) };
        return await EnviarAutenticadoAsync<RespostaPush>(mensagem, token, parar);
    }

    public async Task<RespostaPull> ReceberAsync(string url, string token, long desde, CancellationToken parar)
    {
        using var mensagem = new HttpRequestMessage(HttpMethod.Get, $"{url}/api/sync/pull?desde={desde}");
        return await EnviarAutenticadoAsync<RespostaPull>(mensagem, token, parar);
    }

    async Task<T> EnviarAutenticadoAsync<T>(HttpRequestMessage mensagem, string token, CancellationToken parar)
    {
        if (!EnderecoLocal.EhRedeLocal(mensagem.RequestUri!.ToString()))
            throw new HttpRequestException("Endereço fora da rede local.");

        mensagem.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var resposta = await http.SendAsync(mensagem, parar);

        if (resposta.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            throw new AcessoRevogadoException();

        resposta.EnsureSuccessStatusCode();
        return (await resposta.Content.ReadFromJsonAsync<T>(JsonSync.Opcoes, parar))!;
    }

    static async Task<string> MensagemDeErroAsync(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();

        try
        {
            using var json = System.Text.Json.JsonDocument.Parse(corpo);
            return json.RootElement.TryGetProperty("detail", out var detalhe) ? detalhe.GetString() ?? corpo : corpo;
        }
        catch (System.Text.Json.JsonException)
        {
            return $"O servidor respondeu {(int)resposta.StatusCode}.";
        }
    }
}
