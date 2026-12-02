namespace AgendamentoLocal.Shared.Contratos.Auditoria;

public sealed record FiltroAuditoria(DateTime? De, DateTime? Ate, string? Usuario, Guid? DispositivoId, string? Entidade, string? Acao);
