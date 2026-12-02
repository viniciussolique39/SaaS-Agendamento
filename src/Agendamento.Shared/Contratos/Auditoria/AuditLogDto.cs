namespace AgendamentoLocal.Shared.Contratos.Auditoria;

public sealed record AuditLogDto(
    Guid Id, DateTime DataHora, string? Usuario, Guid? DispositivoId, string Origem, string Entidade, string? RegistroId, string Acao, string? Antes, string? Depois, string? Ip);
