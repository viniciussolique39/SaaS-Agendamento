using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

public sealed record PagamentoParcial(decimal Valor, FormaPagamento Forma);
