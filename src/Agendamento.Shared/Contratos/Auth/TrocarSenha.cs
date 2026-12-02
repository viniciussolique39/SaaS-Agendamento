using System.ComponentModel.DataAnnotations;

namespace AgendamentoLocal.Shared.Contratos.Auth;

public sealed record TrocarSenha(
    [property: Required(ErrorMessage = "Informe a senha atual.")] string SenhaAtual,
    [property: Required(ErrorMessage = "Informe a nova senha.")]
    [property: MinLength(6, ErrorMessage = "A nova senha precisa ter pelo menos 6 caracteres.")]
    string NovaSenha);
