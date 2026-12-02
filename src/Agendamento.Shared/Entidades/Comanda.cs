using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class Comanda : EntidadeSincronizavel
{
    public Guid? AgendamentoId { get; set; }
    public Guid ClienteId { get; set; }
    public Guid ProfissionalId { get; set; }
    public StatusComanda Status { get; set; }
    public decimal Desconto { get; set; }
    public decimal Total { get; set; }
}
