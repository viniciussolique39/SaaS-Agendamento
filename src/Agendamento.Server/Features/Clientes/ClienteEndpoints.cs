using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Server.Features.Clientes;

public static class ClienteEndpoints
{
    public static void MapClientes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes").WithTags("Clientes").RequireAuthorization();

        grupo.MapGet("/", (ClienteService service, string? busca, int limite = 50) => service.ListarAsync(busca, limite));
        grupo.MapGet("/{id:guid}", Obter);
        grupo.MapGet("/{id:guid}/historico", Historico);
        grupo.MapPost("/", Criar);
        grupo.MapPut("/{id:guid}", Atualizar);
        grupo.MapPost("/{id:guid}/observacoes", AdicionarObservacao);
        grupo.MapExclusao<Cliente>();
    }

    static async Task<IResult> Obter(Guid id, ClienteService service) =>
        await service.ObterAsync(id) is { } cliente ? Results.Ok(cliente) : Results.NotFound();

    static async Task<IResult> Historico(Guid id, HistoricoClienteService service) =>
        await service.ObterAsync(id) is { } historico ? Results.Ok(historico) : Results.NotFound();

    static async Task<IResult> Criar(SalvarCliente dados, ClienteService service) =>
        (await service.CriarAsync(dados)).Criado(c => $"/api/clientes/{c.Id}");

    static async Task<IResult> Atualizar(Guid id, SalvarCliente dados, ClienteService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();

    static async Task<IResult> AdicionarObservacao(Guid id, NovaObservacao dados, ClienteService service) =>
        (await service.AdicionarObservacaoAsync(id, dados)).ParaHttp(o => Results.Created($"/api/clientes/{id}/historico", o));
}
