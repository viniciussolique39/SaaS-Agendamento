using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

/// <summary>Somente inclusão: nenhum registro de auditoria pode ser alterado ou apagado.</summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public DateTime DataHora { get; set; }
    public Guid? UsuarioId { get; set; }
    public string? UsuarioNome { get; set; }
    public Guid? DispositivoId { get; set; }
    public OrigemAuditoria Origem { get; set; }
    public required string Entidade { get; set; }
    public string? RegistroId { get; set; }
    public AcaoAuditoria Acao { get; set; }
    public string? Antes { get; set; }
    public string? Depois { get; set; }
    public string? Ip { get; set; }
}
