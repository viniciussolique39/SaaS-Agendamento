namespace AgendamentoLocal.Shared.Contratos.Relatorios;

public sealed record LinhaProfissional(
    Guid Id, string Nome, int Atendimentos, decimal Faturamento, decimal ComissaoPercentual, decimal Comissao, int Faltas, int Cancelamentos);
