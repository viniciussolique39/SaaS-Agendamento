using System.Text.Json;

namespace AgendamentoLocal.Shared.Contratos.Sync;

public sealed record RegistroSync(string Entidade, Guid Id, long SyncVersion, JsonElement Dados);
