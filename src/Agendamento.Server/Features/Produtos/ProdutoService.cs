using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Produtos;

namespace AgendamentoLocal.Server.Features.Produtos;

/// <summary>Cadastro simples de produtos vendidos na comanda (sem controle de estoque por enquanto).</summary>
public sealed class ProdutoService(AgendamentoDbContext db)
{
    public async Task<List<ProdutoDto>> ListarAsync(bool incluirInativos = false) =>
        await db.Produtos.AsNoTracking().Where(p => incluirInativos || p.Ativo).OrderBy(p => p.Nome)
            .Select(p => new ProdutoDto(p.Id, p.Nome, p.Preco, p.Ativo)).ToListAsync();

    public async Task<Resultado<ProdutoDto>> SalvarAsync(Guid? id, SalvarProduto dados)
    {
        var produto = id is { } existente ? await db.Produtos.FindAsync(existente) : null;

        if (id is not null && produto is null)
            return Erro.NaoEncontrado("Produto não encontrado.");

        if (produto is null && dados.Id is { } novoId && await db.IdEmUsoAsync<Produto>(novoId))
            return DbContextExtensions.IdRepetido();

        produto ??= db.Produtos.Add(new Produto { Id = dados.Id ?? Guid.CreateVersion7(), Nome = "" }).Entity;
        (produto.Nome, produto.Preco, produto.Ativo) = (dados.Nome.Trim(), dados.Preco, dados.Ativo);
        await db.SaveChangesAsync();

        return new ProdutoDto(produto.Id, produto.Nome, produto.Preco, produto.Ativo);
    }
}
