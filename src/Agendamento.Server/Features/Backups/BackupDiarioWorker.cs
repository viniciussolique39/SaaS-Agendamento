using AgendamentoLocal.Server.Configuracao;

namespace AgendamentoLocal.Server.Features.Backups;

/// <summary>Confere de hora em hora: passou da HoraBackup e ainda não tem backup hoje, faz um.</summary>
public sealed class BackupDiarioWorker(IServiceScopeFactory escopos, OpcoesAgendamento opcoes, TimeProvider relogio, ILogger<BackupDiarioWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), relogio);

        do
        {
            await TentarBackupAsync();
        }
        while (await timer.WaitForNextTickAsync(parar));
    }

    async Task TentarBackupAsync()
    {
        try
        {
            await using var escopo = escopos.CreateAsyncScope();
            var backups = escopo.ServiceProvider.GetRequiredService<BackupService>();

            if (relogio.GetLocalNow().Hour >= opcoes.HoraBackup && !backups.FezBackupHoje())
                await backups.CriarAsync();
        }
        catch (Exception erro)
        {
            logger.LogError(erro, "Falha no backup automático.");
        }
    }
}
