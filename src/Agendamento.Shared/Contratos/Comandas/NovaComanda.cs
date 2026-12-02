namespace AgendamentoLocal.Shared.Contratos.Comandas;

/// <summary>Comanda avulsa (venda de balcão) ou do agendamento (já vem com os serviços agendados).</summary>
public sealed record NovaComanda(Guid ClienteId, Guid ProfissionalId, Guid? AgendamentoId = null, Guid? Id = null);
