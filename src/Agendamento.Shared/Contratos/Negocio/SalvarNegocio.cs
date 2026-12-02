using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Negocio;

public sealed record SalvarNegocio(
    [property: Required(ErrorMessage = "Informe o nome do negócio.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: StringLength(20, ErrorMessage = "Telefone inválido.")] string? Telefone,
    [property: StringLength(300, ErrorMessage = "O endereço pode ter no máximo 300 caracteres.")] string? Endereco,
    [property: Required(ErrorMessage = "Informe o fuso horário.")] string FusoHorario,
    [property: Range(1, 240, ErrorMessage = "O intervalo de sincronização deve estar entre 1 e 240 minutos.")] int IntervaloSincronizacaoMinutos);
