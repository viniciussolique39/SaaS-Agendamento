using System.Text.Encodings.Web;
using AgendamentoLocal.Server.Dados;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace AgendamentoLocal.Server.Features.Auth;

/// <summary>Autentica o app pelo token permanente recebido no pareamento (Authorization: Bearer).</summary>
public sealed class DispositivoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> opcoes, ILoggerFactory logger, UrlEncoder encoder, AgendamentoDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opcoes, logger, encoder)
{
    const string Prefixo = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var cabecalho = Request.Headers.Authorization.ToString();

        if (!cabecalho.StartsWith(Prefixo, StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var hash = HashToken.Calcular(cabecalho[Prefixo.Length..].Trim());
        var acesso = await BuscarAcessoAsync(hash);

        return acesso is var (dispositivo, usuario)
            ? AuthenticateResult.Success(new AuthenticationTicket(PrincipalUsuario.Criar(usuario, Scheme.Name, dispositivo.Id), Scheme.Name))
            : AuthenticateResult.Fail("Dispositivo não autorizado.");
    }

    async Task<(Dispositivo, Usuario)?> BuscarAcessoAsync(string hash)
    {
        var acesso = await (
            from dispositivo in db.Dispositivos.AsNoTracking()
            join usuario in db.Usuarios.AsNoTracking() on dispositivo.UsuarioId equals usuario.Id
            where dispositivo.TokenHash == hash && !dispositivo.Bloqueado && usuario.Ativo
            select new { dispositivo, usuario }).FirstOrDefaultAsync();

        return acesso is null ? null : (acesso.dispositivo, acesso.usuario);
    }
}
