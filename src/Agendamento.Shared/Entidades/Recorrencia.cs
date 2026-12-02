using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class Recorrencia : EntidadeSincronizavel
{
    public Guid ClienteId { get; set; }
    public Guid ServicoId { get; set; }
    public Guid ProfissionalId { get; set; }
    public FrequenciaRecorrencia Frequencia { get; set; }
    public TimeOnly Hora { get; set; }
    public DateOnly DataInicio { get; set; }

    // Termina na DataFim ou após N ocorrências; um dos dois é informado.
    public DateOnly? DataFim { get; set; }
    public int? Ocorrencias { get; set; }
}
