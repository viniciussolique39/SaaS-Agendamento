using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AgendamentoLocal.Server.Dados;

public static class DadosExtensions
{
    public static IServiceCollection AddDados(this IServiceCollection services, string caminhoBanco)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminhoBanco)!);

        services.AddDbContext<AgendamentoDbContext>(opcoes => opcoes
            .UseSqlite($"Data Source={caminhoBanco}")
            .ConfigureWarnings(avisos => avisos.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

        return services;
    }
}
