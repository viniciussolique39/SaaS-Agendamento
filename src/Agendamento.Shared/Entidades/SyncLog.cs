namespace AgendamentoLocal.Shared.Entidades;

public class SyncLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid DispositivoId { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime? Fim { get; set; }
    public int Enviados { get; set; }
    public int Recebidos { get; set; }
    public int Conflitos { get; set; }
    public string? Erro { get; set; }
}
