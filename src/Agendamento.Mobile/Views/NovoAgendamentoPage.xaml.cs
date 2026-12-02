using AgendamentoLocal.Mobile.ViewModels.Agenda;

namespace AgendamentoLocal.Mobile.Views;

public partial class NovoAgendamentoPage : ContentPage
{
    public NovoAgendamentoPage(NovoAgendamentoViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        vm.IniciarCommand.Execute(null);
    }
}
