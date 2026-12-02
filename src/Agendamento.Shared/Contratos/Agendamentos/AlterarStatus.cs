using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

public sealed record AlterarStatus(StatusAgendamento Status, string? Motivo = null);
