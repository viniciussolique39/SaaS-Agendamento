using AgendamentoLocal.Server.Features.Auth;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Produtos;

namespace AgendamentoLocal.Server.Features.Produtos;

public static class ProdutoEndpoints
{
    public static void MapProdutos(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/produtos").WithTags("Produtos").RequireAuthorization();

        grupo.MapGet("/", (ProdutoService service, bool incluirInativos = false) => service.ListarAsync(incluirInativos));
        grupo.MapPost("/", async (SalvarProduto dados, ProdutoService service) =>
            (await service.SalvarAsync(null, dados)).Criado(p => $"/api/produtos/{p.Id}")).RequireAuthorization(Politicas.Gestao);
        grupo.MapPut("/{id:guid}", async (Guid id, SalvarProduto dados, ProdutoService service) =>
            (await service.SalvarAsync(id, dados)).ParaHttp()).RequireAuthorization(Politicas.Gestao);
        grupo.MapExclusao<Produto>();
    }
}
