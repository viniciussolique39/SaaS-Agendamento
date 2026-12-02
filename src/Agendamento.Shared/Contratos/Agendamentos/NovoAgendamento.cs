using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

/// <summary>Encaixe dispensa a grade de horários livres, mas nunca sobrepõe outro agendamento.</summary>
public sealed record NovoAgendamento(
    Guid ClienteId,
    Guid ProfissionalId,
    DateTime Inicio,
    [property: MinLength(1, ErrorMessage = "Escolha pelo menos um serviço.")] List<Guid> ServicoIds,
    bool Encaixe = false,
    Guid? Id = null);
