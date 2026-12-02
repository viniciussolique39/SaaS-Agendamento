using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

public sealed record AgendamentoDto(
    Guid Id,
    Guid ClienteId,
    string ClienteNome,
    Guid ProfissionalId,
    string ProfissionalNome,
    string ProfissionalCor,
    DateTime Inicio,
    DateTime Fim,
    StatusAgendamento Status,
    decimal ValorTotal,
    string? MotivoCancelamento,
    bool EmConflito,
    bool Encaixe,
    List<AgendamentoServicoDto> Servicos,
    Guid? RecorrenciaId = null);
