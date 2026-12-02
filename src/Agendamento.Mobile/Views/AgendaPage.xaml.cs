using AgendamentoLocal.Mobile.ViewModels.Agenda;

namespace AgendamentoLocal.Mobile.Views;

public partial class AgendaPage : ContentPage
{
    readonly AgendaViewModel _vm;

    public AgendaPage(AgendaViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.IniciarCommand.Execute(null);
    }
}
