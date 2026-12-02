namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record ClienteObservacaoDto(Guid Id, string Texto, string? Autor, DateTime Data);
