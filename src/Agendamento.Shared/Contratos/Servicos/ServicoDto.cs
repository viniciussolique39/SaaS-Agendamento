namespace AgendamentoLocal.Shared.Contratos.Servicos;

public sealed record ServicoDto(Guid Id, string Nome, string? Descricao, decimal Preco, int DuracaoMinutos, bool Ativo);
