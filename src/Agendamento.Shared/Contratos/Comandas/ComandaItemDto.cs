using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Comandas;

public sealed record ComandaItemDto(Guid Id, TipoItemComanda Tipo, Guid ItemId, string Descricao, decimal Quantidade, decimal PrecoUnitario, decimal Desconto, decimal Total);
