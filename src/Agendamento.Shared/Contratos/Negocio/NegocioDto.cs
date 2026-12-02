namespace AgendamentoLocal.Shared.Contratos.Negocio;

public sealed record NegocioDto(string Nome, string? Telefone, string? Endereco, string FusoHorario, int IntervaloSincronizacaoMinutos, Guid ServerId);
