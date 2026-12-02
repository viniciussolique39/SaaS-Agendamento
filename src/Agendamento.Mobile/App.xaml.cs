using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Mobile.Interface;
using AgendamentoLocal.Mobile.Sincronizacao;

namespace AgendamentoLocal.Mobile;

public partial class App : Application
{
    readonly FabricaBanco _fabrica;
    readonly MotorSincronizacao _motor;
    readonly IServiceProvider _servicos;

    public App(FabricaBanco fabrica, MotorSincronizacao motor, IServiceProvider servicos)
    {
        InitializeComponent();
        (_fabrica, _motor, _servicos) = (fabrica, motor, servicos);
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // O banco local e a sessão do pareamento ficam prontos antes da primeira tela.
        Task.Run(async () =>
        {
            await _fabrica.InicializarAsync();
            await _motor.CarregarAsync();
        }).GetAwaiter().GetResult();

        return new Window(new AppShell());
    }

    protected override async void OnStart()
    {
        base.OnStart();
        var config = await ConfiguracaoSync.LerAsync(_fabrica);

        _servicos.GetRequiredService<GatilhosSincronizacao>().Iniciar(config.IntervaloMinutos);
        SincronizacaoWorker.Agendar(Platform.AppContext);
    }
}
