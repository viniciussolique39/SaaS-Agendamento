using System.Net.Http.Json;
using System.Text.Json;

namespace AgendamentoLocal.Instalacao;

public static class TesteServidor
{
    /// <summary>Espera o servidor responder no ping (a primeira inicialização cria o banco e pode demorar).</summary>
    public static async Task<string?> AguardarPingAsync(int porta, TimeSpan limite)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var fim = DateTime.UtcNow + limite;

        while (DateTime.UtcNow < fim)
        {
            try
            {
                var resposta = await http.GetFromJsonAsync<JsonElement>($"http://localhost:{porta}/api/sync/ping");
                return resposta.GetProperty("versao").GetString();
            }
            catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or JsonException)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        return null;
    }
}
