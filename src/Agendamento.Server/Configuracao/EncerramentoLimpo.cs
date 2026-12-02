using Microsoft.Data.Sqlite;

namespace AgendamentoLocal.Server.Configuracao;

/// <summary>Ao parar o serviço: o Kestrel termina as requisições (sincronizações) em andamento e só então o banco é fechado.</summary>
public static class EncerramentoLimpo
{
    public static void UsarEncerramentoLimpo(this WebApplication app)
    {
        var logger = app.Logger;

        app.Lifetime.ApplicationStarted.Register(() => logger.LogInformation("Servidor iniciado em {Urls}.", string.Join(", ", app.Urls)));
        app.Lifetime.ApplicationStopping.Register(() => logger.LogInformation("Parando: aguardando as requisições em andamento terminarem."));
        app.Lifetime.ApplicationStopped.Register(() =>
        {
            SqliteConnection.ClearAllPools();
            logger.LogInformation("Banco fechado. Servidor parado.");
        });
    }
}
