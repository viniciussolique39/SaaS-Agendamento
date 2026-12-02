namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record ClienteDto(Guid Id, string Nome, string? Telefone, string? Email, DateOnly? Nascimento, string? Observacoes);
