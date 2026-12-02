using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Usuarios;

public sealed record UsuarioDto(Guid Id, string Nome, string Login, PerfilUsuario Perfil, Guid? ProfissionalId, bool Ativo, bool TrocarSenha);
