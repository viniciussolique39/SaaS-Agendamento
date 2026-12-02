using AgendamentoLocal.Shared.Entidades;

namespace AgendamentoLocal.Shared.Regras;

public static class CalculoComanda
{
    public static decimal TotalItem(ComandaItem item) => Math.Max(0, Math.Round(item.Quantidade * item.PrecoUnitario - item.Desconto, 2));

    public static decimal Subtotal(IEnumerable<ComandaItem> itens) => itens.Sum(TotalItem);

    public static decimal Total(IEnumerable<ComandaItem> itens, decimal desconto) => Math.Max(0, Subtotal(itens) - desconto);

    /// <summary>Devolve o erro, ou null se os pagamentos fecham a comanda. Pagar a mais em dinheiro é permitido (troco).</summary>
    public static string? ValidarFechamento(decimal total, IReadOnlyCollection<(decimal Valor, Enums.FormaPagamento Forma)> pagamentos)
    {
        if (pagamentos.Count == 0 || pagamentos.Any(p => p.Valor <= 0))
            return "Informe pelo menos um pagamento com valor maior que zero.";

        var pago = pagamentos.Sum(p => p.Valor);

        if (pago < total)
            return $"Faltam {Comum.FormatoBrasil.Moeda(total - pago)} para fechar a comanda.";

        var dinheiro = pagamentos.Where(p => p.Forma == Enums.FormaPagamento.Dinheiro).Sum(p => p.Valor);

        return pago - total > dinheiro ? "Só pagamento em dinheiro pode passar do total (troco)." : null;
    }
}
