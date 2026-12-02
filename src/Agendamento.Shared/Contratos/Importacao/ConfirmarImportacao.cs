namespace AgendamentoLocal.Shared.Contratos.Importacao;

public sealed record ConfirmarImportacao(Guid Id, Dictionary<string, int?> Mapeamento);
