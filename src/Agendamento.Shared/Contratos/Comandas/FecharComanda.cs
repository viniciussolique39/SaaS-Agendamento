using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

/// <summary>Fecha com um ou mais pagamentos (ex.: parte no Pix, parte em dinheiro).</summary>
public sealed record FecharComanda(
    [property: Range(0, 100_000, ErrorMessage = "O desconto não pode ser negativo.")] decimal Desconto,
    [property: MinLength(1, ErrorMessage = "Informe pelo menos uma forma de pagamento.")] List<PagamentoParcial> Pagamentos);
