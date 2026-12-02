using AgendamentoLocal.Shared.Contratos.Clientes;

namespace AgendamentoLocal.Server.Features.Clientes;

public sealed record VisitaDetalhada(VisitaCliente Visita, List<string> Servicos, decimal Pago);
