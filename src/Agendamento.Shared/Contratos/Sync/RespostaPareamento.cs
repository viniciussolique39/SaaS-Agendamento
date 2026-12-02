using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>O Token só aparece aqui, uma vez: o servidor guarda apenas o hash.</summary>
public sealed record RespostaPareamento(
    Guid DispositivoId, string Token, Guid ServerId, string Negocio, Guid UsuarioId, string UsuarioNome, PerfilUsuario Perfil, Guid? ProfissionalId);
