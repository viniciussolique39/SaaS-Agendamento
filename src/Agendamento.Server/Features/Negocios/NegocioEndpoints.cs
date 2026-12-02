using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Negocio;

namespace AgendamentoLocal.Server.Features.Negocios;

public static class NegocioEndpoints
{
    public static void MapNegocio(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/negocio").WithTags("Configurações").RequireAuthorization();

        grupo.MapGet("/", (NegocioService service) => service.ObterAsync());
        grupo.MapPut("/", async (SalvarNegocio dados, NegocioService service) => (await service.AtualizarAsync(dados)).ParaHttp())
            .RequireAuthorization(Politicas.Administrador);
    }
}
