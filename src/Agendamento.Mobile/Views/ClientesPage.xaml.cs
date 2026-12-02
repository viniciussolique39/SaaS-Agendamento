using AgendamentoLocal.Mobile.ViewModels.Clientes;

namespace AgendamentoLocal.Mobile.Views;

public partial class ClientesPage : ContentPage
{
    readonly ClientesViewModel _vm;

    public ClientesPage(ClientesViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.CarregarCommand.Execute(null);
    }
}
