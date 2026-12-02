using AgendamentoLocal.Shared.Comum;
using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Dispositivo : EntidadeRastreavel
{
    public required string DeviceId { get; set; }
    public required string Nome { get; set; }
    public string? Modelo { get; set; }

    [Sensivel]
    public required string TokenHash { get; set; }

    public Guid UsuarioId { get; set; }
    public DateTime? UltimaSincronizacao { get; set; }
    public bool Bloqueado { get; set; }
}
