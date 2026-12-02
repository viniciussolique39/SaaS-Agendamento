using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Recibo : EntidadeSincronizavel
{
    public Guid ComandaId { get; set; }
    public long Numero { get; set; }
    public DateTime EmitidoEm { get; set; }
}
