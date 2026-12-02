using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class Pagamento : EntidadeSincronizavel
{
    public Guid ComandaId { get; set; }
    public decimal Valor { get; set; }
    public FormaPagamento Forma { get; set; }
    public DateTime Data { get; set; }
}
