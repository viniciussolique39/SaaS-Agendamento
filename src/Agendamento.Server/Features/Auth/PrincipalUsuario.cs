using System.Security.Claims;

namespace AgendamentoLocal.Server.Features.Auth;

public static class PrincipalUsuario
{
    public static ClaimsPrincipal Criar(Usuario usuario, string esquema, Guid? dispositivoId = null)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Role, usuario.Perfil.ToString())
        ];

        if (usuario.ProfissionalId is { } profissionalId)
            claims.Add(new(TiposClaim.ProfissionalId, profissionalId.ToString()));

        if (dispositivoId is { } dispositivo)
            claims.Add(new(TiposClaim.DispositivoId, dispositivo.ToString()));

        if (usuario.TrocarSenha)
            claims.Add(new(TiposClaim.TrocarSenha, "true"));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, esquema));
    }
}
