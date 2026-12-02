using System.ComponentModel.DataAnnotations;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Agendamentos;

public sealed record RegistrarPagamento(
    [property: Range(0.01, 100_000, ErrorMessage = "O valor do pagamento deve ser maior que zero.")] decimal Valor,
    FormaPagamento Forma);
