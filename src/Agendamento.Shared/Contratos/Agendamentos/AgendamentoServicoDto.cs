namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

public sealed record AgendamentoServicoDto(Guid ServicoId, string Nome, decimal Preco, int DuracaoMinutos);
