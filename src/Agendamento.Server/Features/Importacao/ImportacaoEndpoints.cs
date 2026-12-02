using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Importacao;

namespace AgendamentoLocal.Server.Features.Importacao;

public static class ImportacaoEndpoints
{
    const long TamanhoMaximo = 10 * 1024 * 1024;

    public static void MapImportacao(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clientes/importar").WithTags("Clientes").RequireAuthorization(Politicas.Gestao);

        // A API usa cookie SameSite=Strict ou token Bearer; o antiforgery dos formulários Blazor não se aplica aqui.
        grupo.MapPost("/previa", Previa).DisableAntiforgery();
        grupo.MapPost("/confirmar", async (ConfirmarImportacao pedido, ImportacaoClientesService service) => (await service.ConfirmarAsync(pedido)).ParaHttp());
    }

    static IResult Previa(IFormFile arquivo, ImportacaoClientesService service)
    {
        if (arquivo.Length is 0 or > TamanhoMaximo)
            return ResultadoHttp.Problema(Erro.Validacao("Envie uma planilha de até 10 MB."));

        using var conteudo = arquivo.OpenReadStream();
        return service.Previa(conteudo, arquivo.FileName).ParaHttp();
    }
}
