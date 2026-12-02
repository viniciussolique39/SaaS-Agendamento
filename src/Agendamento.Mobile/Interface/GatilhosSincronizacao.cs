using AgendamentoLocal.Mobile.Sincronizacao;

namespace AgendamentoLocal.Mobile.Interface;

/// <summary>Sincroniza ao conectar no Wi-Fi e a cada X minutos com o app aberto (o intervalo vem do servidor).</summary>
public sealed class GatilhosSincronizacao(MotorSincronizacao motor, IDispatcher dispatcher)
{
    IDispatcherTimer? _timer;

    public void Iniciar(int intervaloMinutos)
    {
        Connectivity.Current.ConnectivityChanged += AoMudarConexao;

        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMinutes(Math.Max(1, intervaloMinutos));
        _timer.Tick += async (_, _) => await SincronizarSeNoWiFiAsync();
        _timer.Start();

        _ = SincronizarSeNoWiFiAsync();
    }

    async void AoMudarConexao(object? remetente, ConnectivityChangedEventArgs evento) => await SincronizarSeNoWiFiAsync();

    Task SincronizarSeNoWiFiAsync() =>
        Connectivity.Current.ConnectionProfiles.Contains(ConnectionProfile.WiFi) ? motor.SincronizarAsync() : Task.CompletedTask;
}
