namespace AgendamentoLocal.Server.Auditoria;

/// <summary>Quem está gravando na requisição atual. Preenchido pela autenticação; sem ela, a origem é Sistema.</summary>
public sealed class ContextoAuditoria
{
    public Guid? UsuarioId { get; set; }
    public string? UsuarioNome { get; set; }
    public Guid? DispositivoId { get; set; }
    public OrigemAuditoria Origem { get; set; } = OrigemAuditoria.Sistema;
    public string? Ip { get; set; }
}
