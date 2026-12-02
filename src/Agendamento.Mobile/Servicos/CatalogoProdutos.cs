using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Contratos.Produtos;

namespace AgendamentoLocal.Mobile.Servicos;

public sealed class CatalogoProdutos(FabricaBanco fabrica)
{
    public async Task<List<ProdutoDto>> ListarAsync()
    {
        await using var banco = fabrica.Criar();

        return await banco.Produtos.AsNoTracking().Where(p => p.Ativo).OrderBy(p => p.Nome).Select(p => new ProdutoDto(p.Id, p.Nome, p.Preco, p.Ativo)).ToListAsync();
    }
}
