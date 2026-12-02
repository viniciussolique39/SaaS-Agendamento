using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace AgendamentoLocal.Server.Features.Auth;

public static class AutenticacaoExtensions
{
    public static IServiceCollection AddAutenticacao(this IServiceCollection services)
    {
        services.AddScoped<UsuarioAtual>();
        services.AddAuthentication(Esquemas.Automatico)
            .AddPolicyScheme(Esquemas.Automatico, null, o => o.ForwardDefaultSelector = EscolherEsquema)
            .AddCookie(Esquemas.Cookie, ConfigurarCookie)
            .AddScheme<AuthenticationSchemeOptions, DispositivoAuthenticationHandler>(Esquemas.Dispositivo, null);

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(SenhaEmDia).Build())
            .AddPolicy(Politicas.Autenticado, p => p.RequireAuthenticatedUser())
            .AddPolicy(Politicas.Gestao, p => p.RequireAssertion(SenhaEmDia).RequireRole(nameof(PerfilUsuario.Administrador), nameof(PerfilUsuario.Recepcao)))
            .AddPolicy(Politicas.Administrador, p => p.RequireAssertion(SenhaEmDia).RequireRole(nameof(PerfilUsuario.Administrador)))
            .AddPolicy(Politicas.Dispositivo, p => p.AddAuthenticationSchemes(Esquemas.Dispositivo).RequireClaim(TiposClaim.DispositivoId));

        return services;
    }

    public static IApplicationBuilder UseAutenticacao(this IApplicationBuilder app) =>
        app.UseAuthentication().UseAuthorization().UseMiddleware<IdentidadeMiddleware>();

    // Com troca de senha pendente, só login, logout e troca de senha funcionam.
    static bool SenhaEmDia(AuthorizationHandlerContext contexto) => !contexto.User.HasClaim(c => c.Type == TiposClaim.TrocarSenha);

    static string EscolherEsquema(HttpContext contexto) =>
        contexto.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? Esquemas.Dispositivo
            : Esquemas.Cookie;

    static void ConfigurarCookie(CookieAuthenticationOptions opcoes)
    {
        opcoes.Cookie.Name = "agendamento.sessao";
        opcoes.Cookie.HttpOnly = true;
        opcoes.Cookie.SameSite = SameSiteMode.Strict;
        opcoes.LoginPath = "/login";
        opcoes.AccessDeniedPath = "/acesso-negado";
        opcoes.ExpireTimeSpan = TimeSpan.FromHours(12);
        opcoes.SlidingExpiration = true;
        opcoes.Events.OnRedirectToLogin = contexto => ResponderApi(contexto, StatusCodes.Status401Unauthorized);
        opcoes.Events.OnRedirectToAccessDenied = contexto => ResponderApi(contexto, StatusCodes.Status403Forbidden);
    }

    // A API responde 401/403; só as páginas do portal são redirecionadas para o login.
    static Task ResponderApi(RedirectContext<CookieAuthenticationOptions> contexto, int status)
    {
        if (contexto.Request.Path.StartsWithSegments("/api"))
            contexto.Response.StatusCode = status;
        else
            contexto.Response.Redirect(contexto.RedirectUri);

        return Task.CompletedTask;
    }
}
