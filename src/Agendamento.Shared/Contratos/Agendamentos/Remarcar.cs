namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

public sealed record Remarcar(DateTime NovoInicio, Guid? ProfissionalId = null, bool Encaixe = false);
