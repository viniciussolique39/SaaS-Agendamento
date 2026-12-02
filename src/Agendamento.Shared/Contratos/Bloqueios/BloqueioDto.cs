namespace AgendamentoLocal.Shared.Contratos.Bloqueios;

public sealed record BloqueioDto(Guid Id, Guid? ProfissionalId, DateTime Inicio, DateTime Fim, string Motivo);
