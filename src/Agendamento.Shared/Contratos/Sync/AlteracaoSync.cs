using System.Text.Json;

namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>Um registro criado, alterado ou excluído no app. Dados é a entidade inteira em JSON.</summary>
public sealed record AlteracaoSync(string Entidade, Guid Id, JsonElement Dados);
