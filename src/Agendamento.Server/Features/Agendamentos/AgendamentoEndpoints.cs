using AgendamentoLocal.Server.Features.Comandas;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Server.Features.Agendamentos;

public static class AgendamentoEndpoints
{
    public static void MapAgendamentos(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/agendamentos").WithTags("Agendamentos").RequireAuthorization();

        grupo.MapGet("/", (AgendamentoService service, DateTime de, DateTime ate, Guid? profissionalId) =>
            service.ListarAsync(de, ate, profissionalId));
        grupo.MapGet("/{id:guid}", Obter);
        grupo.MapGet("/{id:guid}/historico", (Guid id, TrilhaAgendamentoService service) => service.ObterAsync(id));
        grupo.MapPost("/", Criar);
        grupo.MapPatch("/{id:guid}/status", AlterarStatus);
        grupo.MapPost("/{id:guid}/remarcar", Remarcar);
        grupo.MapPost("/{id:guid}/pagamentos", RegistrarPagamento);
        grupo.MapExclusao<Agendamento>();
    }

    static async Task<IResult> Obter(Guid id, AgendamentoService service) =>
        (await service.ObterAsync(id)).ParaHttp();

    static async Task<IResult> Criar(NovoAgendamento dados, AgendamentoService service) =>
        (await service.CriarAsync(dados)).Criado(a => $"/api/agendamentos/{a.Id}");

    static async Task<IResult> AlterarStatus(Guid id, AlterarStatus dados, AgendamentoService service) =>
        (await service.AlterarStatusAsync(id, dados)).ParaHttp();

    static async Task<IResult> Remarcar(Guid id, Remarcar dados, AgendamentoService service) =>
        (await service.RemarcarAsync(id, dados)).ParaHttp();

    static async Task<IResult> RegistrarPagamento(Guid id, RegistrarPagamento dados, ComandaService service) =>
        (await service.RegistrarPagamentoDoAgendamentoAsync(id, dados)).ParaHttp();
}
