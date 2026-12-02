using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Mobile.Views;

namespace AgendamentoLocal.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(Rotas.NovoAgendamento, typeof(NovoAgendamentoPage));
        Routing.RegisterRoute(Rotas.DetalhesAgendamento, typeof(DetalhesAgendamentoPage));
        Routing.RegisterRoute(Rotas.HistoricoCliente, typeof(HistoricoClientePage));
        Routing.RegisterRoute(Rotas.FormularioCliente, typeof(ClienteFormularioPage));
        Routing.RegisterRoute(Rotas.LeitorQrCode, typeof(LeitorQrPage));
        Routing.RegisterRoute(Rotas.Comanda, typeof(ComandaPage));
    }
}
