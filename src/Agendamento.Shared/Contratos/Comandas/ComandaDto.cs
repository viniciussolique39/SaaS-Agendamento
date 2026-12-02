using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

public sealed record ComandaDto(
    Guid Id, Guid? AgendamentoId, Guid ClienteId, string ClienteNome, Guid ProfissionalId, string ProfissionalNome,
    StatusComanda Status, decimal Subtotal, decimal Desconto, decimal Total, decimal Pago, long? ReciboNumero,
    DateTime CriadaEm, List<ComandaItemDto> Itens, List<PagamentoDto> Pagamentos);
