namespace AgendamentoLocal.Shared.Contratos.Auditoria;

public sealed record PaginaAuditoria(int Total, int Pagina, int TamanhoPagina, List<AuditLogDto> Itens);
