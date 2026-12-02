namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

/// <summary>Um passo da trilha do agendamento (criado, remarcado, status, pagamento...).</summary>
public sealed record EventoAgendamento(DateTime DataHora, string? Usuario, string Descricao);
