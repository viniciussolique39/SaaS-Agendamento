namespace AgendamentoLocal.Shared.Contratos.Produtos;

public sealed record ProdutoDto(Guid Id, string Nome, decimal Preco, bool Ativo);
