using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Profissionais;

public sealed record SalvarProfissional(
    [Required(ErrorMessage = "Informe o nome do profissional.")]
    [StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [StringLength(20, ErrorMessage = "Telefone inválido.")] string? Telefone,
    [Required(ErrorMessage = "Informe a cor na agenda.")]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "A cor deve estar no formato #RRGGBB.")]
    string Cor,
    [Range(0, 100, ErrorMessage = "A comissão deve estar entre 0% e 100%.")] decimal ComissaoPercentual,
    List<Guid> ServicoIds,
    bool Ativo = true,
    Guid? Id = null);
