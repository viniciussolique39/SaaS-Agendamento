namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>Resposta do GET /api/sync/ping: o app confere o ServerId antes de sincronizar.</summary>
public sealed record PingResposta(string Servidor, string Negocio, Guid ServerId, string Versao, DateTime HoraServidorUtc);
