namespace AgendamentoLocal.Shared.Contratos.Recorrencias;

/// <summary>Uma data da série: se está livre (será agendada) ou ocupada, e por quê.</summary>
public sealed record OcorrenciaVerificada(DateOnly Data, DateTime Inicio, bool Livre, string? Motivo, Guid? AgendamentoId = null);
