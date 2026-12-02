using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.ListaEspera;

namespace AgendamentoLocal.Server.Features.ListaEspera;

public static class ListaEsperaEndpoints
{
    public static void MapListaEspera(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/lista-espera").WithTags("Lista de espera").RequireAuthorization();

        grupo.MapGet("/", (ListaEsperaService service, DateOnly? data, StatusListaEspera? status) => service.ListarAsync(data, status));
        grupo.MapGet("/sugestoes", (ListaEsperaService service, Guid profissionalId, DateTime inicio, DateTime fim) => service.SugestoesAsync(profissionalId, inicio, fim));
        grupo.MapPost("/", async (NovaEspera dados, ListaEsperaService service) => (await service.CriarAsync(dados)).Criado(e => $"/api/lista-espera/{e.Id}"));
        grupo.MapPost("/{id:guid}/encaixar", async (Guid id, Encaixar dados, ListaEsperaService service) => (await service.EncaixarAsync(id, dados)).ParaHttp());
        grupo.MapPost("/{id:guid}/cancelar", async (Guid id, ListaEsperaService service) => (await service.CancelarAsync(id)).ParaHttp(_ => Results.NoContent()));
        grupo.MapExclusao<Shared.Entidades.ListaEspera>();
    }
}
