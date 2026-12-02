using AgendamentoLocal.Mobile.ViewModels.Clientes;

namespace AgendamentoLocal.Mobile.Views;

[QueryProperty(nameof(RegistroId), "id")]
public partial class HistoricoClientePage : ContentPage
{
    readonly HistoricoClienteViewModel _vm;
    Guid _id;

    public HistoricoClientePage(HistoricoClienteViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public string RegistroId
    {
        set => _id = Guid.Parse(value);
    }

    // Recarrega ao voltar da edição do cadastro.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = _vm.CarregarAsync(_id);
    }
}
