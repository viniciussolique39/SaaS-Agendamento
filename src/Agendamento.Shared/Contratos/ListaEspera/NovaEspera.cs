using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.ListaEspera;

public sealed record NovaEspera(
    Guid ClienteId,
    Guid ServicoId,
    Guid? ProfissionalId,
    DateOnly Data,
    TimeOnly FaixaInicio,
    TimeOnly FaixaFim,
    [property: StringLength(1000, ErrorMessage = "A observação pode ter no máximo 1000 caracteres.")] string? Observacao,
    Guid? Id = null);
