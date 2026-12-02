using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Shared.Regras;

public sealed record VisitaDetalhada(VisitaCliente Visita, List<string> Servicos, decimal Pago);
