using System.Text.Json.Serialization;
using AgendamentoLocal.Server.Features.Auth;

namespace AgendamentoLocal.Server.Features.Comum;

public static class ApiExtensions
{
    const string TituloValidacao = "Dados inválidos";

    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddValidation();
        services.AddOpenApi();
        services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddProblemDetails(o => o.CustomizeProblemDetails = contexto =>
        {
            // Os títulos padrão do ASP.NET vêm em inglês.
            if (contexto.ProblemDetails.Status == StatusCodes.Status400BadRequest)
                contexto.ProblemDetails.Title = TituloValidacao;
        });

        return services;
    }

    /// <summary>Documentação da API (OpenAPI + Swagger UI), visível só para o Administrador.</summary>
    public static WebApplication MapDocumentacaoApi(this WebApplication app)
    {
        app.MapOpenApi().RequireAuthorization(Politicas.Administrador);
        app.UseWhen(c => c.Request.Path.StartsWithSegments("/swagger"), ramo => ramo.Use(ExigirAdministradorAsync));
        app.UseSwaggerUI(o =>
        {
            o.SwaggerEndpoint("/openapi/v1.json", "Agendamento API");
            o.DocumentTitle = "Agendamento - API";
        });

        return app;
    }

    static async Task ExigirAdministradorAsync(HttpContext contexto, RequestDelegate proximo)
    {
        if (!contexto.User.IsInRole(nameof(PerfilUsuario.Administrador)))
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await proximo(contexto);
    }
}
