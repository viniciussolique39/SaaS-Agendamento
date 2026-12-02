using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Auth;

public sealed record TrocarSenha(
    [Required(ErrorMessage = "Informe a senha atual.")] string SenhaAtual,
    [Required(ErrorMessage = "Informe a nova senha.")]
    [MinLength(6, ErrorMessage = "A nova senha precisa ter pelo menos 6 caracteres.")]
    string NovaSenha);
