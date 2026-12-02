namespace AgendamentoLocal.Shared.Contratos.Profissionais;

public sealed record ProfissionalDto(
    Guid Id, string Nome, string? Telefone, string Cor, decimal ComissaoPercentual, bool Ativo, List<Guid> ServicoIds);
