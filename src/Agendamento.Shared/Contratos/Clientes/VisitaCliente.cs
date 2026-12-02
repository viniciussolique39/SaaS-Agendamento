using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record VisitaCliente(
    Guid AgendamentoId, DateTime Inicio, string Servicos, string Profissional, decimal Valor, string? FormasPagamento, StatusAgendamento Status);
