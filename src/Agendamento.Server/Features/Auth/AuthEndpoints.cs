using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Auth;
using Microsoft.AspNetCore.Authentication;

namespace AgendamentoLocal.Server.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/auth").WithTags("Autenticação");

        grupo.MapPost("/login", Entrar).AllowAnonymous();
        grupo.MapPost("/logout", Sair).RequireAuthorization(Politicas.Autenticado);
        grupo.MapPost("/trocar-senha", TrocarSenha).RequireAuthorization(Politicas.Autenticado);
        grupo.MapGet("/eu", Eu).RequireAuthorization(Politicas.Autenticado);
    }

    static async Task<IResult> Entrar(Login dados, AuthService service, HttpContext contexto)
    {
        var resultado = await service.EntrarAsync(dados);

        if (!resultado.Sucesso)
            return resultado.ParaHttp();

        await contexto.SignInAsync(Esquemas.Cookie, PrincipalUsuario.Criar(resultado.Valor, Esquemas.Cookie));
        return Results.Ok(new { resultado.Valor.Nome, resultado.Valor.TrocarSenha });
    }

    static async Task<IResult> Sair(AuthService service, HttpContext contexto)
    {
        await service.RegistrarSaidaAsync();
        await contexto.SignOutAsync(Esquemas.Cookie);

        return Results.NoContent();
    }

    static async Task<IResult> TrocarSenha(TrocarSenha dados, AuthService service, HttpContext contexto)
    {
        var resultado = await service.TrocarSenhaAsync(dados);

        if (resultado.Sucesso)
            await contexto.SignInAsync(Esquemas.Cookie, PrincipalUsuario.Criar(resultado.Valor, Esquemas.Cookie));

        return resultado.ParaHttp(_ => Results.NoContent());
    }

    static async Task<IResult> Eu(AuthService service) =>
        await service.ObterLogadoAsync() is { } usuario ? Results.Ok(usuario) : Results.Unauthorized();
}
