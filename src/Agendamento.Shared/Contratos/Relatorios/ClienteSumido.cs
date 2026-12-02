namespace AgendamentoLocal.Shared.Contratos.Relatorios;

public sealed record ClienteSumido(Guid Id, string Nome, string? Telefone, DateTime UltimaVisita, int DiasSemVir);
