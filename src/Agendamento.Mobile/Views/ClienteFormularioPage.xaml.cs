using AgendamentoLocal.Mobile.ViewModels.Clientes;

namespace AgendamentoLocal.Mobile.Views;

[QueryProperty(nameof(RegistroId), "id")]
public partial class ClienteFormularioPage : ContentPage
{
    readonly ClienteFormularioViewModel _vm;

    public ClienteFormularioPage(ClienteFormularioViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public string RegistroId
    {
        set => _ = _vm.CarregarAsync(Guid.Parse(value));
    }
}
