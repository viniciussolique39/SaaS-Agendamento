using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Auth;

public sealed record Login(
    [property: Required(ErrorMessage = "Informe o usuário.")] string Usuario,
    [property: Required(ErrorMessage = "Informe a senha.")] string Senha);
