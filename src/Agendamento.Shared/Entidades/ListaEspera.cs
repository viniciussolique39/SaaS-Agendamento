using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class ListaEspera : EntidadeSincronizavel
{
    public Guid ClienteId { get; set; }
    public Guid ServicoId { get; set; }

    // Nulo aceita qualquer profissional.
    public Guid? ProfissionalId { get; set; }
    public DateOnly Data { get; set; }
    public TimeOnly FaixaInicio { get; set; }
    public TimeOnly FaixaFim { get; set; }
    public StatusListaEspera Status { get; set; }
    public string? Observacao { get; set; }
}
