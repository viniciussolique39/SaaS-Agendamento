namespace AgendamentoLocal.Server.Components.Pages.Agenda;

/// <summary>Dados já escolhidos ao abrir o novo agendamento (ex.: clicando num horário da grade).</summary>
public sealed record SugestaoAgendamento(DateOnly Data, TimeOnly? Hora, Guid? ProfissionalId);
