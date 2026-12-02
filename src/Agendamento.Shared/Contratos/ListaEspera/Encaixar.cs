namespace AgendamentoLocal.Shared.Contratos.ListaEspera;

/// <summary>Encaixa quem está na lista de espera no horário que ficou livre.</summary>
public sealed record Encaixar(Guid ProfissionalId, DateTime Inicio);
