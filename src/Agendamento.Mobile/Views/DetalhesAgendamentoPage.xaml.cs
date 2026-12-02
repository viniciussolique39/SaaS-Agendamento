using AgendamentoLocal.Mobile.ViewModels.Agenda;

namespace AgendamentoLocal.Mobile.Views;

[QueryProperty(nameof(RegistroId), "id")]
public partial class DetalhesAgendamentoPage : ContentPage
{
    readonly DetalhesAgendamentoViewModel _vm;

    public DetalhesAgendamentoPage(DetalhesAgendamentoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    public string RegistroId
    {
        set => _ = _vm.CarregarAsync(Guid.Parse(value));
    }
}
