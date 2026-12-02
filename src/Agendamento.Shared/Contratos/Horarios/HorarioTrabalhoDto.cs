namespace AgendamentoLocal.Shared.Contratos.Horarios;

public sealed record HorarioTrabalhoDto(
    Guid Id, Guid ProfissionalId, DayOfWeek DiaSemana, TimeOnly Inicio, TimeOnly Fim, TimeOnly? IntervaloInicio, TimeOnly? IntervaloFim);
