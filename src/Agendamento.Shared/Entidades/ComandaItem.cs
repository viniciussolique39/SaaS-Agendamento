using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class ComandaItem : EntidadeSincronizavel
{
    public Guid ComandaId { get; set; }
    public TipoItemComanda Tipo { get; set; }

    // Id do serviço ou do produto, conforme o Tipo.
    public Guid ItemId { get; set; }
    public required string Descricao { get; set; }
    public decimal Quantidade { get; set; } = 1;
    public decimal PrecoUnitario { get; set; }
    public decimal Desconto { get; set; }
    public Guid? ProfissionalId { get; set; }
}
