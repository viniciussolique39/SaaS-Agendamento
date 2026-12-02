using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

public sealed record PagamentoDto(Guid Id, decimal Valor, FormaPagamento Forma, DateTime Data);
