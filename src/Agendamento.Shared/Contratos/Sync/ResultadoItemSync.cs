namespace AgendamentoLocal.Shared.Contratos.Sync;

public sealed record ResultadoItemSync(string Entidade, Guid Id, StatusItemSync Status, string? Mensagem = null);
