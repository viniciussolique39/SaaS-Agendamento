using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Bloqueios;

/// <summary>ProfissionalId nulo bloqueia o negócio inteiro.</summary>
public sealed record SalvarBloqueio(
    Guid? ProfissionalId,
    DateTime Inicio,
    DateTime Fim,
    [property: Required(ErrorMessage = "Informe o motivo do bloqueio.")]
    [property: StringLength(200, ErrorMessage = "O motivo pode ter no máximo 200 caracteres.")]
    string Motivo,
    Guid? Id = null);
