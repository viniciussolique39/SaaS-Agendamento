using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Sync;

public sealed record PedidoPareamento(
    [property: Required(ErrorMessage = "Informe o código de pareamento.")] string Codigo,
    [property: Required(ErrorMessage = "Identificação do aparelho ausente.")] [property: StringLength(100)] string DeviceId,
    [property: Required(ErrorMessage = "Informe o nome do aparelho.")] [property: StringLength(120)] string Nome,
    [property: StringLength(120)] string? Modelo);
