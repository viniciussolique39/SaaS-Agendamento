using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgendamentoLocal.Shared.Contratos.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgendamentoLocal.Tests.Infra;

/// <summary>Servidor completo em memória, com banco SQLite próprio numa pasta temporária.</summary>
public sealed class ApiDeTeste : WebApplicationFactory<Program>
{
    public const string SenhaAdmin = "senha-de-teste";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    readonly string _pasta = Path.Combine(Path.GetTempPath(), "agendamento-testes", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Agendamento:PastaDados", _pasta);
    }

    public HttpClient NovoCliente() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    public async Task<HttpClient> AdminAsync()
    {
        var cliente = NovoCliente();
        var login = await cliente.PostAsJsonAsync("/api/auth/login", new Login("admin", SenhaAdmin));

        if (login.IsSuccessStatusCode)
            return cliente;

        await cliente.PostAsJsonAsync("/api/auth/login", new Login("admin", "admin"));
        var troca = await cliente.PostAsJsonAsync("/api/auth/trocar-senha", new TrocarSenha("admin", SenhaAdmin));
        troca.EnsureSuccessStatusCode();

        return cliente;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();

        if (Directory.Exists(_pasta))
            Directory.Delete(_pasta, recursive: true);
    }
}
