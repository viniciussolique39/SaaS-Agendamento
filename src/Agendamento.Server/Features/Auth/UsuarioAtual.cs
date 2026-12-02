using System.Security.Claims;

namespace AgendamentoLocal.Server.Features.Auth;

/// <summary>Quem está usando o sistema neste escopo (requisição da API ou operação do portal).</summary>
public sealed class UsuarioAtual
{
    public Guid? Id { get; private set; }
    public string? Nome { get; private set; }
    public PerfilUsuario? Perfil { get; private set; }
    public Guid? ProfissionalId { get; private set; }
    public Guid? DispositivoId { get; private set; }

    public bool EhAdministrador => Perfil == PerfilUsuario.Administrador;

    public bool VeSomenteAPropriaAgenda => Perfil == PerfilUsuario.Profissional;

    public void Definir(ClaimsPrincipal principal)
    {
        Id = LerGuid(principal, ClaimTypes.NameIdentifier);
        Nome = principal.Identity?.Name;
        Perfil = Enum.TryParse<PerfilUsuario>(principal.FindFirstValue(ClaimTypes.Role), out var perfil) ? perfil : null;
        ProfissionalId = LerGuid(principal, TiposClaim.ProfissionalId);
        DispositivoId = LerGuid(principal, TiposClaim.DispositivoId);
    }

    static Guid? LerGuid(ClaimsPrincipal principal, string tipo) =>
        Guid.TryParse(principal.FindFirstValue(tipo), out var valor) ? valor : null;
}
