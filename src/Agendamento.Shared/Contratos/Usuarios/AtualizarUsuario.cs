using System.ComponentModel.DataAnnotations;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Usuarios;

/// <summary>NovaSenha preenchida redefine a senha e obriga a troca no próximo login.</summary>
public sealed record AtualizarUsuario(
    [property: Required(ErrorMessage = "Informe o nome.")]
    [property: StringLength(120, ErrorMessage = "O nome pode ter no máximo 120 caracteres.")]
    string Nome,
    PerfilUsuario Perfil,
    Guid? ProfissionalId,
    bool Ativo,
    [property: MinLength(6, ErrorMessage = "A senha precisa ter pelo menos 6 caracteres.")] string? NovaSenha);
