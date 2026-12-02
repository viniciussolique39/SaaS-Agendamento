using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class ProfissionalServico : EntidadeSincronizavel
{
    public Guid ProfissionalId { get; set; }
    public Guid ServicoId { get; set; }
}
