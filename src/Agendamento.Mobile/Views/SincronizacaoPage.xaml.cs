using AgendamentoLocal.Mobile.ViewModels.Sincronizacao;

namespace AgendamentoLocal.Mobile.Views;

public partial class SincronizacaoPage : ContentPage
{
    readonly SincronizacaoViewModel _vm;

    public SincronizacaoPage(SincronizacaoViewModel vm)
    {
        InitializeComponent();
        vm.NomeAparelho = DeviceInfo.Current.Name;
        vm.ModeloAparelho = $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}";
        BindingContext = _vm = vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.CarregarCommand.Execute(null);
    }
}
