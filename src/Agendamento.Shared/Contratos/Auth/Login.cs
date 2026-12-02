using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Auth;

public sealed record Login(
    [Required(ErrorMessage = "Informe o usuário.")] string Usuario,
    [Required(ErrorMessage = "Informe a senha.")] string Senha);
