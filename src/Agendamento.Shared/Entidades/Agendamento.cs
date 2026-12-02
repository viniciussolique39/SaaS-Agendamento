using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class Agendamento : EntidadeSincronizavel
{
    public Guid ClienteId { get; set; }
    public Guid ProfissionalId { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }
    public StatusAgendamento Status { get; set; }
    public decimal ValorTotal { get; set; }
    public string? MotivoCancelamento { get; set; }

    // Dois agendamentos criados offline no mesmo horário: o servidor aceita ambos e marca para a recepção resolver.
    public bool EmConflito { get; set; }

    // Encaixe manual fora dos horários livres.
    public bool Encaixe { get; set; }

    public Guid? RecorrenciaId { get; set; }
}
