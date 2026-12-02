using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class ClienteObservacao : EntidadeSincronizavel
{
    public Guid ClienteId { get; set; }
    public required string Texto { get; set; }
    public Guid? AutorId { get; set; }
    public DateTime Data { get; set; }
}
