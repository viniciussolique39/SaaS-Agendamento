using AgendamentoLocal.Mobile.ViewModels.ListaEspera;

namespace AgendamentoLocal.Mobile.Views;

public partial class ListaEsperaPage : ContentPage
{
    readonly ListaEsperaViewModel _vm;

    public ListaEsperaPage(ListaEsperaViewModel vm)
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
