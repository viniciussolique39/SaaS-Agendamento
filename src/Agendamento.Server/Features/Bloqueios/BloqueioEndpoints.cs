using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Bloqueios;

namespace AgendamentoLocal.Server.Features.Bloqueios;

public static class BloqueioEndpoints
{
    public static void MapBloqueios(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/bloqueios").WithTags("Bloqueios").RequireAuthorization();

        grupo.MapGet("/", (BloqueioService service, DateTime de, DateTime ate, Guid? profissionalId) =>
            service.ListarAsync(de, ate, profissionalId));
        grupo.MapPost("/", Criar).RequireAuthorization(Politicas.Gestao);
        grupo.MapPut("/{id:guid}", Atualizar).RequireAuthorization(Politicas.Gestao);
        grupo.MapExclusao<Bloqueio>();
    }

    static async Task<IResult> Criar(SalvarBloqueio dados, BloqueioService service) =>
        (await service.CriarAsync(dados)).Criado(b => $"/api/bloqueios/{b.Id}");

    static async Task<IResult> Atualizar(Guid id, SalvarBloqueio dados, BloqueioService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();
}
