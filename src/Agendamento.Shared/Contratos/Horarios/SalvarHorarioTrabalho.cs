namespace AgendamentoLocal.Shared.Contratos.Horarios;

public sealed record SalvarHorarioTrabalho(
    Guid ProfissionalId,
    DayOfWeek DiaSemana,
    TimeOnly Inicio,
    TimeOnly Fim,
    TimeOnly? IntervaloInicio,
    TimeOnly? IntervaloFim,
    Guid? Id = null);
