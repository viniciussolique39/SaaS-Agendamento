using AgendamentoLocal.Server.Auditoria;
using AgendamentoLocal.Server.Dados.Interceptadores;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AgendamentoLocal.Server.Dados;

public static class DadosExtensions
{
    public static IServiceCollection AddDados(this IServiceCollection services, string caminhoBanco)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminhoBanco)!);

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ContextoAuditoria>();
        services.AddDbContext<AgendamentoDbContext>((provedor, opcoes) => opcoes
            .UseSqlite($"Data Source={caminhoBanco}")
            .AdicionarRegrasAgendamento(
                provedor.GetRequiredService<ContextoAuditoria>(),
                provedor.GetRequiredService<TimeProvider>()));

        return services;
    }

    // A ordem importa: a exclusão vira lógica antes dos carimbos, e a auditoria vê o estado final.
    public static TBuilder AdicionarRegrasAgendamento<TBuilder>(
        this TBuilder opcoes, ContextoAuditoria contexto, TimeProvider relogio) where TBuilder : DbContextOptionsBuilder =>
        (TBuilder)opcoes
            .AddInterceptors(
                new AuditLogSomenteInclusaoInterceptor(),
                new ExclusaoLogicaInterceptor(contexto, relogio),
                new CarimboInterceptor(contexto, relogio),
                new SyncVersionInterceptor(),
                new AuditoriaInterceptor(contexto, relogio))
            .ConfigureWarnings(avisos => avisos.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
}
