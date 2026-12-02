using AgendamentoLocal.Shared.Comum;
using AgendamentoLocal.Shared.Entidades.Base;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Entidades;

public class Usuario : EntidadeRastreavel
{
    public required string Nome { get; set; }
    public required string Login { get; set; }

    [Sensivel]
    public required string SenhaHash { get; set; }

    public PerfilUsuario Perfil { get; set; }
    public Guid? ProfissionalId { get; set; }
    public bool Ativo { get; set; } = true;
    public bool TrocarSenha { get; set; }
}
