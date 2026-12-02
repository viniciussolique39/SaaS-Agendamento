using AgendamentoLocal.Server.Features.Auth;

namespace AgendamentoLocal.Server.Features.Comum;

public static class ExclusaoEndpoints
{
    public static RouteGroupBuilder MapExclusao<T>(this RouteGroupBuilder grupo) where T : EntidadeRastreavel
    {
        grupo.MapDelete("/{id:guid}", async (Guid id, ExclusaoService service) =>
            (await service.ExcluirAsync<T>(id)).ParaHttp(_ => Results.NoContent()))
            .RequireAuthorization(Politicas.Gestao);

        grupo.MapPost("/{id:guid}/restaurar", async (Guid id, ExclusaoService service) =>
            (await service.RestaurarAsync<T>(id)).ParaHttp(_ => Results.NoContent()))
            .RequireAuthorization(Politicas.Administrador);

        return grupo;
    }
}
