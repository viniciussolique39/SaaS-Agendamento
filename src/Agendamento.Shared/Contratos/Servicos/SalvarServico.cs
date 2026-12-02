using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Servicos;

public sealed record SalvarServico(
    [Required(ErrorMessage = "Informe o nome do serviço.")]
    [StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [StringLength(1000, ErrorMessage = "A descrição pode ter no máximo 1000 caracteres.")] string? Descricao,
    [Range(0, 100_000, ErrorMessage = "O preço deve estar entre R$ 0 e R$ 100.000.")] decimal Preco,
    [Range(5, 720, ErrorMessage = "A duração deve estar entre 5 e 720 minutos.")] int DuracaoMinutos,
    bool Ativo = true,
    Guid? Id = null);
