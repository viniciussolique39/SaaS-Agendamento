using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record SalvarCliente(
    [property: Required(ErrorMessage = "Informe o nome do cliente.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: StringLength(20, ErrorMessage = "Telefone inválido.")] string? Telefone,
    [property: EmailAddress(ErrorMessage = "E-mail inválido.")]
    [property: StringLength(200, ErrorMessage = "O e-mail pode ter no máximo 200 caracteres.")]
    string? Email,
    DateOnly? Nascimento,
    [property: StringLength(2000, ErrorMessage = "As observações podem ter no máximo 2000 caracteres.")] string? Observacoes,
    Guid? Id = null);
