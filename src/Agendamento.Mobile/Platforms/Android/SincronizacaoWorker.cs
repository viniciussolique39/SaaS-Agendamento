using AgendamentoLocal.Mobile.Sincronizacao;
using Android.Content;
using AndroidX.Work;

namespace AgendamentoLocal.Mobile;

/// <summary>Sincroniza em segundo plano (WorkManager), mesmo com o app fechado, quando há Wi-Fi.</summary>
public sealed class SincronizacaoWorker(Context contexto, WorkerParameters parametros) : Worker(contexto, parametros)
{
    const string Nome = "agendamento-sincronizacao";

    public override Result DoWork()
    {
        if (IPlatformApplication.Current?.Services.GetService<MotorSincronizacao>() is not { } motor)
            return Result.InvokeRetry();

        motor.SincronizarAsync().GetAwaiter().GetResult();
        return Result.InvokeSuccess();
    }

    // O Android exige no mínimo 15 minutos entre execuções periódicas.
    public static void Agendar(Context contexto)
    {
        var restricoes = new Constraints.Builder().SetRequiredNetworkType(NetworkType.Unmetered!).Build();
        var pedido = new PeriodicWorkRequest.Builder(typeof(SincronizacaoWorker), TimeSpan.FromMinutes(15)).SetConstraints(restricoes).Build();

        WorkManager.GetInstance(contexto).EnqueueUniquePeriodicWork(Nome, ExistingPeriodicWorkPolicy.Keep!, (PeriodicWorkRequest)pedido);
    }
}
