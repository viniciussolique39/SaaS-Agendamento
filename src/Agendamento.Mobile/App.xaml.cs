using AgendamentoLocal.Mobile.Dados;

namespace AgendamentoLocal.Mobile;

public partial class App : Application
{
    readonly FabricaBanco _fabrica;

    public App(FabricaBanco fabrica)
    {
        InitializeComponent();
        _fabrica = fabrica;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // O banco local é criado antes da primeira tela.
        Task.Run(_fabrica.InicializarAsync).GetAwaiter().GetResult();

        return new Window(new AppShell());
    }
}
