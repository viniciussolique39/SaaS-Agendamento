namespace AgendamentoLocal.Shared.Contratos.Auditoria;

public sealed record ItemExcluido(string Tipo, Guid Id, string Descricao, DateTime ExcluidoEm);
