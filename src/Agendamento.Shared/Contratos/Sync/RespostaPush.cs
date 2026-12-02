namespace AgendamentoLocal.Shared.Contratos.Sync;

public sealed record RespostaPush(Guid LoteId, List<ResultadoItemSync> Itens);
