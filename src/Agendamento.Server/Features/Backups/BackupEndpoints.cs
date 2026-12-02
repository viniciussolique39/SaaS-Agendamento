using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;

namespace AgendamentoLocal.Server.Features.Backups;

public static class BackupEndpoints
{
    public static void MapBackups(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/backups").WithTags("Backup").RequireAuthorization(Politicas.Administrador);

        grupo.MapGet("/", (BackupService service) => service.Listar());
        grupo.MapPost("/", async (BackupService service) => Results.Ok(await service.CriarAsync()));
        grupo.MapPost("/{arquivo}/restaurar", async (string arquivo, BackupService service) =>
            (await service.RestaurarAsync(arquivo)).ParaHttp(_ => Results.NoContent()));
    }
}
