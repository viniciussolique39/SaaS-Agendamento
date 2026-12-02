using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record NovaObservacao(
    [property: Required(ErrorMessage = "Escreva a observação.")]
    [property: StringLength(2000, ErrorMessage = "A observação pode ter no máximo 2000 caracteres.")]
    string Texto);
