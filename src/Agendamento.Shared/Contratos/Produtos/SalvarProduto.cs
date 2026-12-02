using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Produtos;

public sealed record SalvarProduto(
    [property: Required(ErrorMessage = "Informe o nome do produto.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: Range(0, 100_000, ErrorMessage = "O preço deve estar entre R$ 0 e R$ 100.000.")] decimal Preco,
    bool Ativo = true,
    Guid? Id = null);
