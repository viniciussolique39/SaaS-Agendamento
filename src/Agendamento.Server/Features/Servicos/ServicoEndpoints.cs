using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Servicos;

namespace AgendamentoLocal.Server.Features.Servicos;

public static class ServicoEndpoints
{
    public static void MapServicos(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/servicos").WithTags("Serviços").RequireAuthorization();

        grupo.MapGet("/", (ServicoService service, bool incluirInativos = false) => service.ListarAsync(incluirInativos));
        grupo.MapGet("/{id:guid}", Obter);
        grupo.MapPost("/", Criar).RequireAuthorization(Politicas.Gestao);
        grupo.MapPut("/{id:guid}", Atualizar).RequireAuthorization(Politicas.Gestao);
        grupo.MapExclusao<Servico>();
    }

    static async Task<IResult> Obter(Guid id, ServicoService service) =>
        await service.ObterAsync(id) is { } servico ? Results.Ok(servico) : Results.NotFound();

    static async Task<IResult> Criar(SalvarServico dados, ServicoService service) =>
        (await service.CriarAsync(dados)).Criado(s => $"/api/servicos/{s.Id}");

    static async Task<IResult> Atualizar(Guid id, SalvarServico dados, ServicoService service) =>
        (await service.AtualizarAsync(id, dados)).ParaHttp();
}
