using System.Text;
using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Auditoria;

namespace AgendamentoLocal.Server.Features.AuditoriaConsulta;

public static class AuditoriaEndpoints
{
    public static void MapAuditoria(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auditoria").WithTags("Auditoria").RequireAuthorization(Politicas.Administrador);

        grupo.MapGet("/", (AuditoriaService service, DateTime? de, DateTime? ate, string? usuario, Guid? dispositivo, string? entidade, string? acao, int pagina = 1) =>
            service.ListarAsync(new FiltroAuditoria(de, ate, usuario, dispositivo, entidade, acao), pagina));
        grupo.MapGet("/csv", ExportarCsv);
        grupo.MapGet("/lixeira", (LixeiraService service) => service.ListarAsync());
        grupo.MapPost("/lixeira/{tipo}/{id:guid}/restaurar", async (string tipo, Guid id, LixeiraService service) =>
            (await service.RestaurarAsync(tipo, id)).ParaHttp(_ => Results.NoContent()));
    }

    static async Task<IResult> ExportarCsv(AuditoriaService service, DateTime? de, DateTime? ate, string? usuario, Guid? dispositivo, string? entidade, string? acao)
    {
        var csv = await service.ExportarCsvAsync(new FiltroAuditoria(de, ate, usuario, dispositivo, entidade, acao));

        // BOM para o Excel abrir os acentos corretamente.
        return Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv", $"auditoria-{DateTime.Now:yyyyMMdd-HHmm}.csv");
    }
}
