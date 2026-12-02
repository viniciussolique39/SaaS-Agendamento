using AgendamentoLocal.Mobile.ViewModels.Comandas;

namespace AgendamentoLocal.Mobile.Views;

[QueryProperty(nameof(RegistroId), "id")]
public partial class ComandaPage : ContentPage
{
    readonly ComandaViewModel _vm;

    public ComandaPage(ComandaViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public string RegistroId
    {
        set => _ = _vm.CarregarAsync(Guid.Parse(value));
    }
}
