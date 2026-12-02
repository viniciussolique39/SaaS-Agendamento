using System.ComponentModel.DataAnnotations;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

/// <summary>O preço vem do cadastro do serviço/produto no momento da venda.</summary>
public sealed record NovoItemComanda(
    TipoItemComanda Tipo,
    Guid ItemId,
    [property: Range(0.01, 1000, ErrorMessage = "A quantidade deve ser maior que zero.")] decimal Quantidade = 1,
    [property: Range(0, 100_000, ErrorMessage = "O desconto não pode ser negativo.")] decimal Desconto = 0);
