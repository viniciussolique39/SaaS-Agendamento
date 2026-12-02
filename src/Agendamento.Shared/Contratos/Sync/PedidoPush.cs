namespace AgendamentoLocal.Shared.Contratos.Sync;

public sealed record PedidoPush(Guid LoteId, List<AlteracaoSync> Alteracoes);
