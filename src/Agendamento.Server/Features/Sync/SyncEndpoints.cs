using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Sync;

namespace AgendamentoLocal.Server.Features.Sync;

public static class SyncEndpoints
{
    public static void MapSincronizacao(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/sync").WithTags("Sincronização");

        grupo.MapPost("/parear", Parear).AllowAnonymous();
        grupo.MapPost("/push", (PedidoPush pedido, SincronizacaoService service) => service.ReceberAsync(pedido)).RequireAuthorization(Politicas.Dispositivo);
        grupo.MapGet("/pull", (SincronizacaoService service, long desde = 0, int limite = SincronizacaoService.LimitePadrao) =>
            service.EnviarAsync(desde, limite)).RequireAuthorization(Politicas.Dispositivo);

        var dispositivos = app.MapGroup("/api/dispositivos").WithTags("Dispositivos").RequireAuthorization(Politicas.Administrador);
        dispositivos.MapGet("/", (DispositivoService service) => service.ListarAsync());
        dispositivos.MapPost("/convite", async (NovoConvite dados, PareamentoService service) => (await service.GerarConviteAsync(dados.UsuarioId, dados.Url)).ParaHttp());
        dispositivos.MapPost("/{id:guid}/bloquear", async (Guid id, DispositivoService service) => (await service.DefinirBloqueioAsync(id, true)).ParaHttp(_ => Results.NoContent()));
        dispositivos.MapPost("/{id:guid}/desbloquear", async (Guid id, DispositivoService service) => (await service.DefinirBloqueioAsync(id, false)).ParaHttp(_ => Results.NoContent()));
        dispositivos.MapExclusao<Dispositivo>();
    }

    static async Task<IResult> Parear(PedidoPareamento pedido, PareamentoService service) =>
        (await service.ParearAsync(pedido)).ParaHttp();
}
