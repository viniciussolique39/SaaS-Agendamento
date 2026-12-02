using AgendamentoLocal.Server.Components;
using AgendamentoLocal.Server.Features.Auth;
using Microsoft.AspNetCore.Authentication;

namespace AgendamentoLocal.Server.Portal;

public static class PortalExtensions
{
    public static IServiceCollection AddPortal(this IServiceCollection services)
    {
        services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddCascadingAuthenticationState();
        services.AddScoped<Operacoes>();

        return services;
    }

    public static WebApplication MapPortal(this WebApplication app)
    {
        app.MapStaticAssets();
        app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
        app.MapPost("/conta/sair", SairAsync);

        return app;
    }

    static async Task<IResult> SairAsync(HttpContext contexto, AuthService service)
    {
        if (contexto.User.Identity?.IsAuthenticated == true)
            await service.RegistrarSaidaAsync();

        await contexto.SignOutAsync(Esquemas.Cookie);

        return Results.Redirect("/login");
    }
}
