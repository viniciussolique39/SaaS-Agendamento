using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Auth;

public sealed record UsuarioLogado(Guid Id, string Nome, string Login, PerfilUsuario Perfil, Guid? ProfissionalId, bool TrocarSenha);
