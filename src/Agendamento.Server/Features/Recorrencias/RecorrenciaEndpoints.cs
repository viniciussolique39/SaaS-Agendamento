using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Recorrencias;

namespace AgendamentoLocal.Server.Features.Recorrencias;

public static class RecorrenciaEndpoints
{
    public static void MapRecorrencias(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/recorrencias").WithTags("Agendamentos recorrentes").RequireAuthorization();

        grupo.MapPost("/verificar", async (NovaRecorrencia dados, RecorrenciaService service) => (await service.VerificarAsync(dados)).ParaHttp());
        grupo.MapPost("/", async (NovaRecorrencia dados, RecorrenciaService service) => (await service.CriarAsync(dados)).ParaHttp());
        grupo.MapPost("/{id:guid}/verificar", async (Guid id, RecorrenciaService service) => (await service.SituacaoAsync(id)).ParaHttp());
        grupo.MapPut("/{id:guid}", async (Guid id, AlterarRecorrencia dados, RecorrenciaService service) => (await service.AlterarAsync(id, dados)).ParaHttp());
        grupo.MapDelete("/{id:guid}", async (Guid id, DateOnly aPartirDe, RecorrenciaService service) => (await service.EncerrarAsync(id, aPartirDe)).ParaHttp(n => Results.Ok(new { Canceladas = n })));
    }
}
