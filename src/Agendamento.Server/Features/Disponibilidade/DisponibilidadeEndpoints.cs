using AgendamentoLocal.Server.Features.Comum;

namespace AgendamentoLocal.Server.Features.Disponibilidade;

public static class DisponibilidadeEndpoints
{
    public static void MapDisponibilidade(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/disponibilidade", HorariosLivres).WithTags("Agendamentos").RequireAuthorization();

    // Aceita servicoIds=a,b e também servicoIds=a&servicoIds=b.
    static async Task<IResult> HorariosLivres(Guid profissionalId, string? servicoIds, DateOnly data, DisponibilidadeService service) =>
        (await service.HorariosLivresAsync(profissionalId, LerIds(servicoIds), data)).ParaHttp();

    static Guid[] LerIds(string? ids) =>
        [.. (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => Guid.TryParse(id, out var guid) ? guid : Guid.Empty)];
}
