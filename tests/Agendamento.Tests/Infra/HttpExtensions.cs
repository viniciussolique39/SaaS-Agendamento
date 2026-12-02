using System.Net.Http.Json;

namespace AgendamentoLocal.Tests.Infra;

public static class HttpExtensions
{
    public static async Task<T> LerAsync<T>(this HttpResponseMessage resposta)
    {
        if (!resposta.IsSuccessStatusCode)
            Assert.Fail($"{(int)resposta.StatusCode}: {await resposta.Content.ReadAsStringAsync()}");

        return (await resposta.Content.ReadFromJsonAsync<T>(ApiDeTeste.Json))!;
    }

    public static Task<HttpResponseMessage> PostarAsync<T>(this HttpClient cliente, string url, T dados) =>
        cliente.PostAsJsonAsync(url, dados, ApiDeTeste.Json);

    public static Task<HttpResponseMessage> PatchAsync<T>(this HttpClient cliente, string url, T dados) =>
        cliente.PatchAsJsonAsync(url, dados, ApiDeTeste.Json);

    public static async Task<T> ObterAsync<T>(this HttpClient cliente, string url) =>
        await (await cliente.GetAsync(url)).LerAsync<T>();
}
