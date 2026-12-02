using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Profissionais;

public sealed record SalvarProfissional(
    [property: Required(ErrorMessage = "Informe o nome do profissional.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: StringLength(20, ErrorMessage = "Telefone inválido.")] string? Telefone,
    [property: Required(ErrorMessage = "Informe a cor na agenda.")]
    [property: RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "A cor deve estar no formato #RRGGBB.")]
    string Cor,
    [property: Range(0, 100, ErrorMessage = "A comissão deve estar entre 0% e 100%.")] decimal ComissaoPercentual,
    List<Guid> ServicoIds,
    bool Ativo = true,
    Guid? Id = null);
