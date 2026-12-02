using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class HorarioTrabalho : EntidadeSincronizavel
{
    public Guid ProfissionalId { get; set; }
    public DayOfWeek DiaSemana { get; set; }
    public TimeOnly Inicio { get; set; }
    public TimeOnly Fim { get; set; }
    public TimeOnly? IntervaloInicio { get; set; }
    public TimeOnly? IntervaloFim { get; set; }
}
