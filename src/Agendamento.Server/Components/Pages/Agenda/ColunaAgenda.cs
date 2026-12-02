namespace AgendamentoLocal.Server.Components.Pages.Agenda;

/// <summary>Uma coluna da grade: um dia, opcionalmente de um profissional só.</summary>
public sealed record ColunaAgenda(string Titulo, DateOnly Data, Guid? ProfissionalId, string? Cor = null);
