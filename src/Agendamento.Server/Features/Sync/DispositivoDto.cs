namespace AgendamentoLocal.Server.Features.Sync;

public sealed record DispositivoDto(Guid Id, string Nome, string? Modelo, string Usuario, DateTime? UltimaSincronizacao, bool Bloqueado);
