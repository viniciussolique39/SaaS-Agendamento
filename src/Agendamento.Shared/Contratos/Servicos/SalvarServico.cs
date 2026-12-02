using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Servicos;

public sealed record SalvarServico(
    [property: Required(ErrorMessage = "Informe o nome do serviço.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: StringLength(1000, ErrorMessage = "A descrição pode ter no máximo 1000 caracteres.")] string? Descricao,
    [property: Range(0, 100_000, ErrorMessage = "O preço deve estar entre R$ 0 e R$ 100.000.")] decimal Preco,
    [property: Range(5, 720, ErrorMessage = "A duração deve estar entre 5 e 720 minutos.")] int DuracaoMinutos,
    bool Ativo = true,
    Guid? Id = null);
