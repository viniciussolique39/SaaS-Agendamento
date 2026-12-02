using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>Pedido do portal para parear um aparelho: de qual usuário ele será e em qual endereço o app encontra o servidor.</summary>
public sealed record NovoConvite(
    Guid UsuarioId,
    [property: Required(ErrorMessage = "Informe o endereço do servidor.")] [property: Url(ErrorMessage = "Endereço do servidor inválido.")] string Url);
