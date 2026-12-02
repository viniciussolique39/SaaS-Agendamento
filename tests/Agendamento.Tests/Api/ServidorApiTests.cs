using System.Net;
using AgendamentoLocal.Server.Features.Backups;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Contratos.Negocio;
using AgendamentoLocal.Shared.Contratos.Sync;
using AgendamentoLocal.Tests.Infra;

namespace AgendamentoLocal.Tests.Api;

public sealed class ServidorApiTests(ApiDeTeste api) : IClassFixture<ApiDeTeste>
{
    [Fact]
    public async Task Ping_RespondeSemLoginComOServerId()
    {
        var ping = await api.NovoCliente().ObterAsync<PingResposta>("/api/sync/ping");

        Assert.Equal("Agendamento", ping.Servidor);
        Assert.NotEqual(Guid.Empty, ping.ServerId);
    }

    [Fact]
    public async Task Configuracoes_RecusaFusoDesconhecido()
    {
        var admin = await api.AdminAsync();

        var invalido = await admin.PutAsync("/api/negocio", Json(new SalvarNegocio("Barbearia", null, null, "Marte/Olympus", 5)), TestContext.Current.CancellationToken);
        var valido = await (await admin.PutAsync("/api/negocio", Json(new SalvarNegocio("Barbearia Teste", null, null, "America/Sao_Paulo", 10)), TestContext.Current.CancellationToken)).LerAsync<NegocioDto>();

        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal(10, valido.IntervaloSincronizacaoMinutos);
    }

    [Fact]
    public async Task Backup_RestauraODadoExcluidoDepois()
    {
        var admin = await api.AdminAsync();
        var cliente = await (await admin.PostarAsync("/api/clientes", new SalvarCliente("Antes do Backup", null, null, null, null))).LerAsync<ClienteDto>();
        var backup = await (await admin.PostAsync("/api/backups", null, TestContext.Current.CancellationToken)).LerAsync<BackupDto>();

        await admin.DeleteAsync($"/api/clientes/{cliente.Id}", TestContext.Current.CancellationToken);
        var semCliente = await admin.GetAsync($"/api/clientes/{cliente.Id}", TestContext.Current.CancellationToken);

        var restauracao = await admin.PostAsync($"/api/backups/{backup.Arquivo}/restaurar", null, TestContext.Current.CancellationToken);
        var depois = await admin.ObterAsync<ClienteDto>($"/api/clientes/{cliente.Id}");

        Assert.Equal(HttpStatusCode.NotFound, semCliente.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, restauracao.StatusCode);
        Assert.Equal("Antes do Backup", depois.Nome);
    }

    [Fact]
    public async Task RestaurarArquivoForaDaPasta_NaoEPermitido()
    {
        var admin = await api.AdminAsync();

        var resposta = await admin.PostAsync("/api/backups/..%2F..%2Fdata%2Fagendamento.db/restaurar", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    static StringContent Json<T>(T dados) =>
        new(System.Text.Json.JsonSerializer.Serialize(dados, ApiDeTeste.Json), System.Text.Encoding.UTF8, "application/json");
}
