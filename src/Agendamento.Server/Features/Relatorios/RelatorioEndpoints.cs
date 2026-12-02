using AgendamentoLocal.Server.Features.Auth;

namespace AgendamentoLocal.Server.Features.Relatorios;

public static class RelatorioEndpoints
{
    public static void MapRelatorios(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/relatorios").WithTags("Relatórios").RequireAuthorization(Politicas.Gestao);

        grupo.MapGet("/faturamento", (RelatorioService service, DateOnly de, DateOnly ate) => service.FaturamentoAsync(de, ate));
        grupo.MapGet("/profissionais", (RelatorioService service, DateOnly de, DateOnly ate) => service.ProfissionaisAsync(de, ate));
        grupo.MapGet("/clientes", (RelatorioService service, DateOnly de, DateOnly ate, int diasSumido = 60) => service.ClientesAsync(de, ate, diasSumido));
    }
}
