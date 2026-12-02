using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Profissionais;

namespace AgendamentoLocal.Server.Features.Profissionais;

public static class ProfissionalEndpoints
{
    public static void MapProfissionais(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/profissionais").WithTags("Profissionais").RequireAuthorization();

        grupo.MapGet("/", (ProfissionalService service, bool incluirInativos = false) => service.ListarAsync(incluirInativos));
        grupo.MapGet("/{id:guid}", Obter);
        grupo.MapPost("/", Criar).RequireAuthorization(Politicas.Gestao);
        grupo.MapPut("/{id:guid}", Atualizar).RequireAuthorization(Politicas.Gestao);
        grupo.MapExclusao<Profissional>();
    }

    static async Task<IResult> Obter(Guid id, ProfissionalService service) =>
        await service.ObterAsync(id) is { } profissional ? Results.Ok(profissional) : Results.NotFound();

    static async Task<IResult> Criar(SalvarProfissional dados, ProfissionalService service) =>
        (await service.CriarAsync(dados)).Criado(p => $"/api/profissionais/{p.Id}");

    static async Task<IResult> Atualizar(Guid id, SalvarProfissional dados, ProfissionalService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();
}
