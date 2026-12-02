using System.ComponentModel.DataAnnotations;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Usuarios;

public sealed record NovoUsuario(
    [property: Required(ErrorMessage = "Informe o nome.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    [property: Required(ErrorMessage = "Informe o login.")]
    [property: RegularExpression("^[a-zA-Z0-9._-]{3,60}$", ErrorMessage = "O login deve ter de 3 a 60 letras, números, ponto, hífen ou sublinhado.")]
    string Login,
    [property: Required(ErrorMessage = "Informe a senha inicial.")]
    [property: MinLength(6, ErrorMessage = "A senha precisa ter pelo menos 6 caracteres.")]
    string Senha,
    PerfilUsuario Perfil,
    Guid? ProfissionalId);
