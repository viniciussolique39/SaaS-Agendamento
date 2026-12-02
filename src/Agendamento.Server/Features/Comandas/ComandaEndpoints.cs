using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Recibos;

namespace AgendamentoLocal.Server.Features.Comandas;

public static class ComandaEndpoints
{
    public static void MapComandas(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/comandas").WithTags("Comandas").RequireAuthorization();

        grupo.MapGet("/", (ComandaService service, StatusComanda? status, DateTime? de, DateTime? ate) => service.ListarAsync(status, de, ate));
        grupo.MapGet("/{id:guid}", async (Guid id, ComandaService service) => await service.ObterAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
        grupo.MapPost("/", async (NovaComanda dados, ComandaService service) => (await service.AbrirAsync(dados)).Criado(c => $"/api/comandas/{c.Id}"));
        grupo.MapPost("/{id:guid}/itens", async (Guid id, NovoItemComanda dados, ComandaService service) => (await service.AdicionarItemAsync(id, dados)).ParaHttp());
        grupo.MapDelete("/{id:guid}/itens/{itemId:guid}", async (Guid id, Guid itemId, ComandaService service) => (await service.RemoverItemAsync(id, itemId)).ParaHttp());
        grupo.MapPost("/{id:guid}/fechar", async (Guid id, FecharComanda dados, ComandaService service) => (await service.FecharAsync(id, dados)).ParaHttp());
        grupo.MapDelete("/{id:guid}", async (Guid id, ComandaService service) => (await service.CancelarAsync(id)).ParaHttp());
        grupo.MapGet("/{id:guid}/recibo.pdf", Recibo);
    }

    static async Task<IResult> Recibo(Guid id, ReciboService service, FormatoRecibo formato = FormatoRecibo.A4) =>
        (await service.GerarPdfAsync(id, formato)).ParaHttp(pdf => Results.File(pdf, "application/pdf", $"recibo-{id.ToString()[..8]}.pdf"));
}
