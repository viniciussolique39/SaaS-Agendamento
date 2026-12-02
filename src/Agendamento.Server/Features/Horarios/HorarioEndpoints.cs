using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Horarios;

namespace AgendamentoLocal.Server.Features.Horarios;

public static class HorarioEndpoints
{
    public static void MapHorarios(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/horarios").WithTags("Horários de trabalho").RequireAuthorization();

        grupo.MapGet("/", (HorarioService service, Guid? profissionalId) => service.ListarAsync(profissionalId));
        grupo.MapPost("/", Criar).RequireAuthorization(Politicas.Gestao);
        grupo.MapPut("/{id:guid}", Atualizar).RequireAuthorization(Politicas.Gestao);
        grupo.MapExclusao<HorarioTrabalho>();
    }

    static async Task<IResult> Criar(SalvarHorarioTrabalho dados, HorarioService service) =>
        (await service.CriarAsync(dados)).Criado(h => $"/api/horarios/{h.Id}");

    static async Task<IResult> Atualizar(Guid id, SalvarHorarioTrabalho dados, HorarioService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();
}
