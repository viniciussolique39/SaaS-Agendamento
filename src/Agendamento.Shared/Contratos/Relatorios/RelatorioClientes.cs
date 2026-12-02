namespace AgendamentoLocal.Shared.Contratos.Relatorios;

/// <summary>Taxas em porcentagem (0 a 100) sobre os agendamentos do período.</summary>
public sealed record RelatorioClientes(
    int Agendamentos, decimal TaxaFaltas, decimal TaxaCancelamentos, int Novos, int Recorrentes, int DiasSumido, List<ClienteSumido> Sumidos);
