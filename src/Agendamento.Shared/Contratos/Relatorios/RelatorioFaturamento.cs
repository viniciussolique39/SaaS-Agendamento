namespace AgendamentoLocal.Shared.Contratos.Relatorios;

public sealed record RelatorioFaturamento(
    decimal Total, int Atendimentos, decimal TicketMedio, decimal Descontos,
    List<ValorPorChave> PorDia, List<ValorPorChave> PorServico, List<ValorPorChave> PorProduto, List<ValorPorChave> PorForma);
